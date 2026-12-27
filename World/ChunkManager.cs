using CloutCraft.Blocks;
using CloutCraft.Entities;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.Utils;
using CloutCraft.World.Creation.Meshing;
using CloutCraft.World.Creation.TerrainGeneration;
using OpenTK.Mathematics;
using System.Collections.Concurrent;

namespace CloutCraft.World
{
    //holds all chunks and does unloading and loading
    public class ChunkManager
    {
        public ConcurrentDictionary<ChunkCoord, Chunk> allChunks = new();
        public int renderDistance = 12; //in chunks
        public int renderHeight = 6; //in chunks

        public ChunkWorkQueue terrainGenQueue = new();
        public ChunkWorkQueue meshGenQueue = new();
        public ChunkWorkQueue remeshQueue = new();
        public ChunkWorkQueue gpuUploadQueue = new();
        
        readonly ThreadPoolSystem chunkGenThread = new ThreadPoolSystem(8, "ChunkGenThread");

        public ChunkCoord lastPlayerChunk;
        public Transform player = new();
        double reprioritizeTimer = 0.0f;

        //initialize player
        public ChunkManager(Transform player)
        {
            this.player = player;
            lastPlayerChunk = GetPlayerChunk();
            Generate();
        }

        //creates all chunks around the player render distance volume (might change this later)
        public void Generate()
        {
            ChunkCoord playerChunk = GetPlayerChunk();
            for (int x = playerChunk.X - renderDistance; x <= playerChunk.X + renderDistance; x++)
            {
                for (int y = playerChunk.Y - renderHeight; y <= playerChunk.Y + renderHeight; y++)
                {
                    for (int z = playerChunk.Z - renderDistance; z <= playerChunk.Z + renderDistance; z++)
                    {
                        ChunkCoord coord = new ChunkCoord(x, y, z);
                        GenerateChunk(coord);
                    }
                }              
            }
        }

        //loops through all chunks and find the far ones to remove (might change this later as well)
        public void UnloadFarChunks()
        {
            ChunkCoord playerChunk = GetPlayerChunk();
            foreach (var chunk in allChunks)
            {
                ChunkCoord coord = chunk.Key;
                if (Math.Abs(coord.X - playerChunk.X) > renderDistance ||
                    Math.Abs(coord.Y - playerChunk.Y) > renderHeight ||
                    Math.Abs(coord.Z - playerChunk.Z) > renderDistance)
                {
                    DeleteChunk(coord);
                }
            }
        }

        public void DeleteWorld()
        {
            chunkGenThread.Dispose();
            foreach(var chunk in allChunks.Keys)
            {
                DeleteChunk(chunk, removeFromMap:false);
            }
            allChunks.Clear();
        }

        //updates queues & loads/unloads world when player moves between chunks
        public void Update()
        {
            const double REPRIORITIZE_INTERVAL = 10.0f;

            ChunkCoord currentPlayerChunk = GetPlayerChunk();

            if (currentPlayerChunk != lastPlayerChunk)
            {
                lastPlayerChunk = currentPlayerChunk;         
                using (Profiler.Scope("World Update"))
                {
                    UnloadFarChunks();
                    Generate();

                    ReprioritizeQueues(GetPlayerChunk());
                };
            }

            reprioritizeTimer += Time.DeltaTime;

            if (reprioritizeTimer >= REPRIORITIZE_INTERVAL)
            {
                reprioritizeTimer = 0;
                ReprioritizeQueues(currentPlayerChunk);
            }

            ProcessTerrainGenQueue();
            ProcessMeshGenQueue();
            ProcessGPUUploadQueue();
        }

        //sends available chunks to have their terrain generated on a seperate thread
        public void ProcessTerrainGenQueue()
        {
            const int MAX_SUBMITIONS = 96;

            for(int i = 0; i < MAX_SUBMITIONS && terrainGenQueue.Count != 0; i++)
            {
                if (terrainGenQueue.TryDequeue(out ChunkCoord coord))
                {
                    Chunk? chunk = GetChunk(coord);
                    if (chunk == null) continue;
                    if (chunk.Deleted()) continue;
                    if (chunk.Working()) continue;

                    Interlocked.Exchange(ref chunk.generatingTerrain, true);

                    chunkGenThread.Submit(() => {

                        using (Profiler.Scope("Terrain Generation"))
                        {
                            ChunkGenerator.GenerateChunk(chunk);
                            chunk.SetState(ChunkState.Terrain_Set);

                            //update neighbors to have new mesh computed
                            ChunkSectionNeighbors neighbors = GetNeighbors(chunk, coord);
                            foreach (var neighbor in neighbors.neighbors)
                            {
                                if (neighbor == null || neighbor.Deleted()) continue;

                                if (neighbor.HasBlocks())
                                {
                                    meshGenQueue.Enqueue(neighbor.chunkPosition, GetPlayerChunk());
                                }
                            }
                        };          

                        if (!chunk.Deleted())
                            meshGenQueue.Enqueue(coord, GetPlayerChunk());

                        Interlocked.Exchange(ref chunk.generatingTerrain, false);
                    });

                }
            }
            
        }

        //sends available chunks to have their mesh generated on a seperate thread
        public void ProcessMeshGenQueue()
        {
            const int MAX_SUBMITIONS = 96;

            for (int i = 0; i < MAX_SUBMITIONS && meshGenQueue.Count != 0; i++)
            {
                if (meshGenQueue.TryDequeue(out ChunkCoord coord))
                {
                    Chunk? chunk = GetChunk(coord);
                    if (chunk == null) continue;
                    if (chunk.Deleted()) continue;
                    if (!chunk.HasBlocks()) continue;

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
            const int MAX_UPLOADS = 96;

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

        //sends a chunk to be generated through various stages
        public void GenerateChunk(ChunkCoord coord)
        {
            Chunk newChunk = new Chunk(coord);
            newChunk.SetState(ChunkState.Empty);

            if (allChunks.TryAdd(coord, newChunk))
            {
                terrainGenQueue.Enqueue(coord, GetPlayerChunk());
            }
        }

        //deletes a chunk and removes it from the world
        public void DeleteChunk(ChunkCoord coord, bool removeFromMap = true)
        {
            Chunk? chunk = GetChunk(coord);
            if (chunk == null) return;

            chunk.SetState(ChunkState.Deleted);

            //remove queued work belonging to this chunk
            terrainGenQueue.Remove(coord);
            meshGenQueue.Remove(coord);
            remeshQueue.Remove(coord);
            gpuUploadQueue.Remove(coord);

            chunk.gpuMesh.Delete(); //clear up vram (no gpu garbage collector)       
            if (removeFromMap)
                allChunks.TryRemove(coord, out _);                 
        }

        //gets the chunk the player is in
        public ChunkCoord GetPlayerChunk()
        {
            const int size = Chunk.CHUNK_SIZE;
            var pos = player.WorldPosition;

            return new ChunkCoord(
                (int)Math.Floor(pos.X / size),
                (int)Math.Floor(pos.Y / size),
                (int)Math.Floor(pos.Z / size));
        }

        //tries to get a chunk from a coordinate
        public Chunk? GetChunk(ChunkCoord coord)
        {
            if (allChunks.TryGetValue(coord, out Chunk? value)) return value;         
            else return null;          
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

        //try set block in a 3D chunk
        public void SetBlock(Vector3d pos, BlockState block)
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

            chunk.SetBlock(lx, ly, lz, block);

            //remesh current chunk
            RemeshChunk(chunk);

            //remesh neighboring chunks if block is on an edge
            if (lx == SIZE - 1)
                RemeshChunk(GetChunk(new ChunkCoord(chunkX + 1, chunkY, chunkZ)));

            if (lx == 0)
                RemeshChunk(GetChunk(new ChunkCoord(chunkX - 1, chunkY, chunkZ)));

            if (ly == SIZE - 1)
                RemeshChunk(GetChunk(new ChunkCoord(chunkX, chunkY + 1, chunkZ)));

            if (ly == 0)
                RemeshChunk(GetChunk(new ChunkCoord(chunkX, chunkY - 1, chunkZ)));

            if (lz == SIZE - 1)
                RemeshChunk(GetChunk(new ChunkCoord(chunkX, chunkY, chunkZ + 1)));

            if (lz == 0)
                RemeshChunk(GetChunk(new ChunkCoord(chunkX, chunkY, chunkZ - 1)));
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

        //organizes the queues to be favored towards the chunk the player is in
        private void ReprioritizeQueues(ChunkCoord playerChunk)
        {
            terrainGenQueue.Reprioritize(playerChunk);
            meshGenQueue.Reprioritize(playerChunk);
            remeshQueue.Reprioritize(playerChunk);
            gpuUploadQueue.Reprioritize(playerChunk);
        }
        
        //math helpers
        private static int Mod(int a, int b)
        {
            return (a % b + b) % b;
        }
    }
}