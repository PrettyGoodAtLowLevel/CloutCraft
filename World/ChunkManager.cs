using CloutCraft.Blocks;
using CloutCraft.Entities;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.Rendering;
using CloutCraft.Utils;
using CloutCraft.World.Creation.Lighting;
using CloutCraft.World.Creation.Meshing;
using CloutCraft.World.Creation.TerrainGeneration;
using OpenTK.Mathematics;
using System.Collections.Concurrent;

namespace CloutCraft.World
{
    //holds all chunks and does unloading and loading
    public class ChunkManager
    {
        //world data
        public ConcurrentDictionary<ChunkCoord, Chunk> allChunks = new();
        public ConcurrentDictionary<RegionCoord, Region> RegionMap = new();
        public int renderDistance = 12; //in chunks
        public int renderHeight = 12; //in chunks

        //generation queues for different stages of chunk generation
        public ChunkWorkQueue terrainGenQueue = new();
        public ChunkWorkQueue lightingQueue = new();
        public ChunkWorkQueue meshGenQueue = new();
        public ChunkWorkQueue gpuUploadQueue = new();
        public ChunkWorkQueue modificationQueue = new();

        //multithreading systems for chunk generation and lighting
        readonly ThreadPoolSystem chunkGenThread = new ThreadPoolSystem(8, "ChunkGenThread");
        readonly ThreadPoolSystem lightingThread = new ThreadPoolSystem(1, "LightThread");

        //world tracking
        public ChunkCoord lastPlayerChunk;
        public Transform player = new();
        double reprioritizeTimer = 0.0f;

        //chunk streaming iterator and unload queue for managing chunk generation and unloading
        private const int MAX_CHUNK_CREATIONS = 16;
        private const int MAX_CHUNK_UNLOADS = 64;
        private IEnumerator<ChunkCoord>? generationIterator;
        public Queue<IEnumerator<ChunkCoord>> unloadIterators = new();
        private ChunkCoord streamingCenter;

        //initialize player
        public ChunkManager(Transform player)
        {
            this.player = player;
            lastPlayerChunk = GetPlayerChunk();

            streamingCenter = lastPlayerChunk;
            RestartStreaming(lastPlayerChunk);
        }

        //performantly get the chunks to create in a square ring pattern around the player
        private IEnumerable<ChunkCoord> EnumerateChunks(ChunkCoord center)
        {
            //horizontal square rings
            for (int r = 0; r <= renderDistance; r++)
            {
                for (int dy = 0; dy <= renderHeight; dy++)
                {
                    //center Y then above/below
                    int count = dy == 0 ? 1 : 2;

                    for (int side = 0; side < count; side++)
                    {
                        int y = center.Y + (side == 0 ? dy : -dy);

                        for (int x = -r; x <= r; x++)
                        {
                            for (int z = -r; z <= r; z++)
                            {
                                //only visit the current ring
                                if (Math.Max(Math.Abs(x), Math.Abs(z)) != r)  continue;
                                yield return new ChunkCoord(center.X + x, y, center.Z + z);
                            }
                        }
                    }
                }
            }
        }

        //performs a similar enumeration but for chunks leaving the render distance, used for unloading
        private IEnumerable<ChunkCoord> EnumerateLeavingChunks(ChunkCoord oldCenter,  ChunkCoord newCenter)
        {
            int minX = oldCenter.X - renderDistance;
            int maxX = oldCenter.X + renderDistance;
            int minY = oldCenter.Y - renderHeight;
            int maxY = oldCenter.Y + renderHeight;
            int minZ = oldCenter.Z - renderDistance;
            int maxZ = oldCenter.Z + renderDistance;

            //x slabs
            for (int x = minX; x <= maxX; x++)
            {
                if (Math.Abs(x - newCenter.X) <= renderDistance) continue;

                for (int y = minY; y <= maxY; y++)
                    for (int z = minZ; z <= maxZ; z++)
                        yield return new ChunkCoord(x, y, z);
            }

            //y slabs, excluding x slabs already visited
            for (int y = minY; y <= maxY; y++)
            {
                if (Math.Abs(y - newCenter.Y) <= renderHeight) continue;

                for (int x = minX; x <= maxX; x++)
                {
                    if (Math.Abs(x - newCenter.X) > renderDistance) continue;

                    for (int z = minZ; z <= maxZ; z++)
                        yield return new ChunkCoord(x, y, z);
                }
            }

            //z slabs, excluding xy slabs already visited
            for (int z = minZ; z <= maxZ; z++)
            {
                if (Math.Abs(z - newCenter.Z) <= renderDistance) continue;

                for (int x = minX; x <= maxX; x++)
                {
                    if (Math.Abs(x - newCenter.X) > renderDistance) continue;

                    for (int y = minY; y <= maxY; y++)
                    {
                        if (Math.Abs(y - newCenter.Y) > renderHeight)  continue;
                        yield return new ChunkCoord(x, y, z);
                    }
                }
            }
        }

        //processes the chunk generation iterator, creating new chunks within render distance
        private void ProcessChunkGeneration()
        {
            const int MAX_CHECKS = 256;

            if (generationIterator == null) return;

            int created = 0;
            int checkedCount = 0;

            ChunkCoord playerChunk = GetPlayerChunk();

            while (created < MAX_CHUNK_CREATIONS && checkedCount < MAX_CHECKS)
            {
                if (!generationIterator.MoveNext())
                {
                    generationIterator.Dispose();
                    generationIterator = null;
                    break;
                }

                checkedCount++;
                ChunkCoord coord = generationIterator.Current;

                if (!IsWithinRenderDistance(coord, playerChunk)) continue;
                if (allChunks.ContainsKey(coord)) continue;

                GenerateChunk(coord);
                created++;
            }
        }

        //processes the unload iterators, removing chunks that have left the render distance
        private void ProcessChunkUnloading()
        {
            const int MAX_CHECKS = 256;

            ChunkCoord playerChunk = GetPlayerChunk();

            int checkedCount = 0;
            int removed = 0;

            while (unloadIterators.Count > 0 && checkedCount < MAX_CHECKS && removed < MAX_CHUNK_UNLOADS)
            {
                IEnumerator<ChunkCoord> iterator = unloadIterators.Peek();

                if (!iterator.MoveNext())
                {
                    iterator.Dispose();
                    unloadIterators.Dequeue();
                    continue;
                }

                checkedCount++;

                ChunkCoord coord = iterator.Current;

                //important: player may have moved back
                if (IsWithinRenderDistance(coord, playerChunk)) continue;
                if (!allChunks.ContainsKey(coord)) continue;

                DeleteChunk(coord);
                removed++;
            }
        }

        //restarts the streaming process when the player moves to a new chunk, enqueueing chunks that have left the render distance for unloading
        private void RestartStreaming(ChunkCoord newCenter)
        {
            ChunkCoord oldCenter = streamingCenter;

            if (newCenter != oldCenter)
            {
                unloadIterators.Enqueue(EnumerateLeavingChunks(oldCenter, newCenter).GetEnumerator());
            }

            streamingCenter = newCenter;
            generationIterator?.Dispose();
            generationIterator = EnumerateChunks(newCenter).GetEnumerator();
        }

        //tries to get a new region
        public Region GetOrCreateRegion(RegionCoord coord)
        {
            return RegionMap.GetOrAdd(coord, static c => new Region(c));
        }

        //adds a chunk to a region
        public void AddChunkToRegion(Chunk chunk)
        {
            RegionCoord regionCoord = GetRegionCoord(chunk.chunkPosition);
            Region region = GetOrCreateRegion(regionCoord);
            region.TryAddChunk(chunk);
        }

        //tries to remove a chunk from a region
        public bool RemoveChunkFromRegion(Chunk chunk)
        {
            RegionCoord regionCoord = GetRegionCoord(chunk.chunkPosition);
            if (!RegionMap.TryGetValue(regionCoord, out Region? region)) return false;

            bool removed = region.regionChunks.TryRemove(chunk.chunkPosition, out _);
            if (removed && region.ChunkCount == 0) RegionMap.TryRemove(regionCoord, out _);

            return removed;
        }

        //deletes all chunks
        public void DeleteWorld()
        {
            chunkGenThread.Dispose();
            lightingThread.Dispose();
            foreach(var chunk in allChunks.Keys)
            {
                DeleteChunk(chunk, removeFromMap:false);
            }
            allChunks.Clear();
        }

        //updates queues & loads/unloads world when player moves between chunks
        public void Update()
        {
            const double REPRIORITIZE_INTERVAL = 10.0;

            ChunkCoord currentPlayerChunk = GetPlayerChunk();

            if (currentPlayerChunk != lastPlayerChunk)
            {
                lastPlayerChunk = currentPlayerChunk;
                RestartStreaming(currentPlayerChunk);
                ReprioritizeQueues(currentPlayerChunk);

            }
            reprioritizeTimer += Time.DeltaTime;

            if (reprioritizeTimer >= REPRIORITIZE_INTERVAL)
            {
                reprioritizeTimer = 0;
                ReprioritizeQueues(currentPlayerChunk);
            }

            ProcessChunkUnloading();
            ProcessChunkGeneration();

            //process chunk generation queues
            using (Profiler.Scope("World Update"))
            {
                ProcessTerrainGenQueue();
                ProcessLightingQueue();
                ProcessMeshGenQueue();
                ProcessGPUUploadQueue();
                ProcessModifications();
            }  
        }

        //sends available chunks to have their terrain generated on a seperate thread
        public void ProcessTerrainGenQueue()
        {
            const int MAX_SUBMITIONS = 24;

            for(int i = 0; i < MAX_SUBMITIONS && terrainGenQueue.Count != 0; i++)
            {
                if (terrainGenQueue.TryDequeue(out ChunkCoord coord))
                {
                    Chunk? chunk = GetChunk(coord);
                    if (chunk == null) continue;
                    if (chunk.Deleted()) continue;
                    if (chunk.Working()) continue;

                    Interlocked.Exchange(ref chunk.generatingTerrain, true);
                    AddChunkToRegion(chunk);

                    chunkGenThread.Submit(() => {

                        using (Profiler.Scope("Terrain Generation"))
                        {
                            ChunkGenerator.GenerateChunk(chunk);
                            chunk.SetState(ChunkState.Terrain_Set);                           
                        };          

                        if (!chunk.Deleted())
                            lightingQueue.Enqueue(coord, GetPlayerChunk());

                        Interlocked.Exchange(ref chunk.generatingTerrain, false);
                    });

                }
            }          
        }

        //sends chunks with block data to have their block lighting algorithm run on them
        public void ProcessLightingQueue()
        {
            const int MAX_SUBMITIONS = 24;

            for (int i = 0; i < MAX_SUBMITIONS && lightingQueue.Count != 0; i++)
            {
                if (lightingQueue.TryDequeue(out ChunkCoord coord))
                {
                    Chunk? chunk = GetChunk(coord);
                    if (chunk == null) continue;
                    if (chunk.Deleted()) continue;
                    if (!chunk.HasBlocks()) continue;

                    //wait if chunk is already being processed
                    if (chunk.Working())
                    {
                        lightingQueue.Enqueue(coord, GetPlayerChunk());
                        continue;
                    }

                    Interlocked.Exchange(ref chunk.lighting, true);

                    lightingThread.Submit(() => {

                        using (Profiler.Scope("Block Lighting"))
                        {
                            VoxelLightingEngine.LightChunk(chunk, this);
                            chunk.SetState(ChunkState.Lit);

                            //update neighbors to have new mesh computed
                            meshGenQueue.Enqueue(coord, GetPlayerChunk());
                            UpdateNeighbors(chunk.chunkPosition);
                        };

                        Interlocked.Exchange(ref chunk.lighting, false);
                    });

                }
            }
        }

        //sends available chunks to have their mesh generated on a seperate thread
        public void ProcessMeshGenQueue()
        {
            const int MAX_SUBMITIONS = 24;

            for (int i = 0; i < MAX_SUBMITIONS && meshGenQueue.Count != 0; i++)
            {
                if (meshGenQueue.TryDequeue(out ChunkCoord coord))
                {
                    Chunk? chunk = GetChunk(coord);
                    if (chunk == null) continue;
                    if (chunk.Deleted()) continue;
                    if (!chunk.Lit()) continue;

                    //wait if chunk is already being processed
                    if (chunk.Working())
                    {
                        meshGenQueue.Enqueue(coord, GetPlayerChunk());
                        continue;
                    }

                    Interlocked.Exchange(ref chunk.generatingMesh, true);
                    ChunkSectionNeighbors neighbors = GetNeighbors(chunk, coord);

                    chunkGenThread.Submit(() =>
                    {
                        using (Profiler.Scope("Mesh Generation"))
                            ChunkBuilder.BuildChunkMesh(chunk, neighbors);
                        if (chunk.state != ChunkState.Render_Ready)
                            chunk.SetState(ChunkState.Mesh_Built);

                        if (!chunk.Deleted())
                            gpuUploadQueue.Enqueue(coord, GetPlayerChunk());

                        Interlocked.Exchange(ref chunk.generatingMesh, false);
                    });
                }
            }
        }

        //gets available chunks and uploads their mesh to the gpu
        public void ProcessGPUUploadQueue()
        {
            const int MAX_UPLOADS = 24;

            for (int i = 0; i < MAX_UPLOADS && gpuUploadQueue.Count != 0; i++)
            {
                if (gpuUploadQueue.TryDequeue(out ChunkCoord coord))
                {
                    Chunk? chunk = GetChunk(coord);
                    if (chunk == null) continue;
                    if (chunk.Deleted()) continue;
                    if (!chunk.HasMesh()) continue;

                    //wait if chunk is currently working
                    if (chunk.Working())
                    {
                        gpuUploadQueue.Enqueue(coord, GetPlayerChunk());
                        continue;
                    }

                    using (Profiler.Scope("GPU Upload")) ChunkUploader.UploadChunkToGPU(chunk);
                    chunk.SetState(ChunkState.Render_Ready);
                }
            }
        }

        //gets all available modifiable chunks and remeshes them
        public void ProcessModifications()
        {
            while(modificationQueue.TryDequeue(out ChunkCoord coord))
            {
                Chunk? chunk = GetChunk(coord);
                if (chunk == null || !chunk.Remeshable()) continue;
                RemeshChunk(chunk);
            }
        }

        //sends a chunk to be generated through various stages
        public void GenerateChunk(ChunkCoord coord)
        {
            if (allChunks.ContainsKey(coord))
                return;

            Chunk newChunk = new Chunk(coord);
            newChunk.SetState(ChunkState.Empty);

            if (allChunks.TryAdd(coord, newChunk))
                terrainGenQueue.Enqueue(coord, GetPlayerChunk());
        }

        //deletes a chunk and removes it from the world
        public void DeleteChunk(ChunkCoord coord, bool removeFromMap = true)
        {
            Chunk? chunk = GetChunk(coord);
            if (chunk == null) return;

            ChunkState oldState = chunk.GetState();
            chunk.SetState(ChunkState.Deleted);

            //remove queued work belonging to this chunk
            terrainGenQueue.Remove(coord);
            lightingQueue.Remove(coord);
            meshGenQueue.Remove(coord);
            gpuUploadQueue.Remove(coord);
            modificationQueue.Remove(coord);

            if (oldState == ChunkState.Render_Ready) Renderer.FreeChunk(chunk);   
            if (removeFromMap) allChunks.TryRemove(coord, out _);
            if (removeFromMap) RemoveChunkFromRegion(chunk);
        }

        //gets the chunk the player is in
        public ChunkCoord GetPlayerChunk()
        {
            const int size = Chunk.CHUNK_SIZE;
            var pos = player.WorldPosition;

            return new ChunkCoord((int)Math.Floor(pos.X / size),
            (int)Math.Floor(pos.Y / size),
            (int)Math.Floor(pos.Z / size));
        }

        //tries to get a chunk from a coordinate
        public Chunk? GetChunk(ChunkCoord coord)
        {
            if (allChunks.TryGetValue(coord, out Chunk? value)) return value;         
            else return null;          
        }

        private bool IsWithinRenderDistance(ChunkCoord coord, ChunkCoord center)
        {
            return Math.Abs(coord.X - center.X) <= renderDistance &&
            Math.Abs(coord.Y - center.Y) <= renderHeight &&
            Math.Abs(coord.Z - center.Z) <= renderDistance;
        }

        //gets the chunk from xyz
        public static ChunkCoord WorldToChunk(Vector3i worldCoord)
        {
            return new ChunkCoord(VoxelMath.FloorDiv(worldCoord.X, Chunk.CHUNK_SIZE),
            VoxelMath.FloorDiv(worldCoord.Y, Chunk.CHUNK_SIZE),
            VoxelMath.FloorDiv(worldCoord.Z, Chunk.CHUNK_SIZE));
        }

        //converts chunk coord to region coord
        public static RegionCoord GetRegionCoord(ChunkCoord chunkCoord)
        {
            return new RegionCoord(VoxelMath.FloorDiv(chunkCoord.X, Region.REGION_SIZE_IN_CHUNKS),
            VoxelMath.FloorDiv(chunkCoord.Y, Region.REGION_SIZE_IN_CHUNKS),
            VoxelMath.FloorDiv(chunkCoord.Z, Region.REGION_SIZE_IN_CHUNKS));
        }

        //get block state
        public BlockState GetBlock(Vector3d pos)
        {
            const int SIZE = Chunk.CHUNK_SIZE;

            //world to chunk coord
            int chunkX = (int)Math.Floor(pos.X / SIZE);
            int chunkY = (int)Math.Floor(pos.Y / SIZE);
            int chunkZ = (int)Math.Floor(pos.Z / SIZE);
            Chunk? chunk = GetChunk(new ChunkCoord(chunkX, chunkY, chunkZ));

            if (chunk == null || !chunk.HasBlocks()) return new BlockState(0);

            //get local coords
            int lx = Mod((int)Math.Floor(pos.X), SIZE);
            int ly = Mod((int)Math.Floor(pos.Y), SIZE);
            int lz = Mod((int)Math.Floor(pos.Z), SIZE);

            return chunk.GetBlockState(lx, ly, lz);
        }

        //helper to try to fetch block entities in a chunk
        public BlockEntity? TryGetBlockEntity(Vector3d pos)
        {
            const int SIZE = Chunk.CHUNK_SIZE;
            int chunkX = (int)Math.Floor(pos.X / SIZE);
            int chunkY = (int)Math.Floor(pos.Y / SIZE);
            int chunkZ = (int)Math.Floor(pos.Z / SIZE);

            Chunk? chunk = GetChunk(new ChunkCoord(chunkX, chunkY, chunkZ));
            if (chunk == null || !chunk.HasBlocks()) return null;

            //get local coords
            int lx = Mod((int)Math.Floor(pos.X), SIZE);
            int ly = Mod((int)Math.Floor(pos.Y), SIZE);
            int lz = Mod((int)Math.Floor(pos.Z), SIZE);

            int localIndex = VoxelMath.ToBlockEntityIndex(lx, ly, lz);
            chunk.TryGetBlockEntity(localIndex, out BlockEntity? entity);
            return entity;
        }

        //try set block in a 3D chunk
        public void SetBlock(Vector3d pos, BlockState state)
        {
            const int SIZE = Chunk.CHUNK_SIZE;

            //world to chunk coords
            int chunkX = (int)Math.Floor(pos.X / SIZE);
            int chunkY = (int)Math.Floor(pos.Y / SIZE);
            int chunkZ = (int)Math.Floor(pos.Z / SIZE);

            Chunk? chunk = GetChunk(new ChunkCoord(chunkX, chunkY, chunkZ));

            if (chunk == null || !chunk.Remeshable()) return;

            //get local chunk positions
            int lx = Mod((int)Math.Floor(pos.X), SIZE);
            int ly = Mod((int)Math.Floor(pos.Y), SIZE);
            int lz = Mod((int)Math.Floor(pos.Z), SIZE);

            BlockState prev = chunk.GetBlockState(lx, ly, lz);
            chunk.SetBlock(new Vector3i(lx, ly, lz), state);

            if (prev.IsLightSource) VoxelLightingEngine.RemoveBlockLight(this, chunk, (Vector3i)pos);        
            if (!state.LightPassable) VoxelLightingEngine.RemoveBlockLight(this, chunk, (Vector3i)pos);
            else if (!prev.LightPassable) VoxelLightingEngine.RemoveLightBlocker(this, (Vector3i)pos);

            if (state.IsLightSource) VoxelLightingEngine.AddBlockLight(this, chunk, state, (Vector3i)pos);

            //remesh current chunk
            QueueRemesh(chunk.chunkPosition);

            //remesh neighboring chunks if block is on an edge
            if (lx == SIZE - 1) QueueRemesh(new ChunkCoord(chunkX + 1, chunkY, chunkZ));
            if (lx == 0) QueueRemesh(new ChunkCoord(chunkX - 1, chunkY, chunkZ));

            if (ly == SIZE - 1) QueueRemesh(new ChunkCoord(chunkX, chunkY + 1, chunkZ));
            if (ly == 0) QueueRemesh(new ChunkCoord(chunkX, chunkY - 1, chunkZ));

            if (lz == SIZE - 1) QueueRemesh(new ChunkCoord(chunkX, chunkY, chunkZ + 1));
            if (lz == 0) QueueRemesh(new ChunkCoord(chunkX, chunkY, chunkZ - 1));
        }

        //tries to remesh a 3D chunk
        private void RemeshChunk(Chunk? chunk)
        {
            if (chunk == null) return;
            ChunkSectionNeighbors neighbors = GetNeighbors(chunk, chunk.chunkPosition);

            if (neighbors.CenterModifyable())
                ChunkBuilder.RemeshChunk(chunk, neighbors);
        }

        //finds all chunk neighbors for a center chunk
        public ChunkSectionNeighbors GetNeighbors(Chunk chunk, ChunkCoord coord)
        {
            ChunkSectionNeighbors neighbors = new(chunk);
            int x = coord.X;
            int y = coord.Y;
            int z = coord.Z;

            neighbors.topC = GetChunk(new ChunkCoord(x, y + 1, z));
            neighbors.bottomC = GetChunk(new ChunkCoord(x, y - 1, z));
            neighbors.leftC = GetChunk(new ChunkCoord(x - 1, y, z));
            neighbors.rightC = GetChunk(new ChunkCoord(x + 1, y, z));
            neighbors.frontC = GetChunk(new ChunkCoord(x, y, z + 1));
            neighbors.backC = GetChunk(new ChunkCoord(x, y, z - 1));

            return neighbors;
        }

        //update neighbors after chunk lit
        public void UpdateNeighbors(ChunkCoord coord)
        {
            for(int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        ChunkCoord neighborCoord = new ChunkCoord(coord.X + x, coord.Y + y, coord.Z + z);

                        Chunk? chunk = GetChunk(neighborCoord);
                        if (chunk == null || chunk.Deleted()) continue;

                        if (chunk.Lit()) meshGenQueue.Enqueue(neighborCoord, GetPlayerChunk());
                    }
                }
            }
        }

        //sends a chunk to be remeshed when modified by the player
        public void QueueRemesh(ChunkCoord coord)
        {
            modificationQueue.Enqueue(coord, GetPlayerChunk());
        }

        //organizes the queues to be favored towards the chunk the player is in
        private void ReprioritizeQueues(ChunkCoord playerChunk)
        {
            terrainGenQueue.Reprioritize(playerChunk);
            lightingQueue.Reprioritize(playerChunk);
            meshGenQueue.Reprioritize(playerChunk);
            gpuUploadQueue.Reprioritize(playerChunk);
        }
        
        //math helper
        private static int Mod(int a, int b) => (a % b + b) % b;       
    }
}