using CloutCraft.Blocks;
using CloutCraft.Utils;
using OpenTK.Mathematics;
using System.Collections.Concurrent;

namespace CloutCraft.World.Creation.Lighting
{
    //contains the bfs algorithm for block lights and helpers for seeding the bfs block light algorithm
    public static class BlockLightingEngine
    {
        const int CHUNK_SIZE = Chunk.CHUNK_SIZE;
        const int MIN_LIGHT = LightConstants.MIN_LIGHT;
        const int LOW_LIGHT = LightConstants.MIN_LIGHT + 1;

        //seeds block lights from the outer boundaries surrounding a center chunk
        public static void SeedBlockLights(ChunkManager world, Chunk chunk, ConcurrentQueue<LightNode> blockLights)
        {
            if (chunk == null || !chunk.HasBlocks() || chunk.Deleted()) return;
            ChunkCoord center = chunk.chunkPosition;

            //seed light sources inside the center chunk
            SeedCenterChunk(chunk, blockLights);

            //iterate through the 3x3x3 neighborhood, excluding the center
            for (int xOffset = -1; xOffset <= 1; xOffset++)
            {
                for (int yOffset = -1; yOffset <= 1; yOffset++)
                {
                    for (int zOffset = -1; zOffset <= 1; zOffset++)
                    {
                        if (xOffset == 0 && yOffset == 0 && zOffset == 0) continue;

                        ChunkCoord neighborPos = new ChunkCoord(center.X + xOffset, center.Y + yOffset, center.Z + zOffset);
                        Chunk? neighbor = world.GetChunk(neighborPos);

                        if (neighbor == null || !neighbor.HasBlocks() || neighbor.Deleted())
                            continue;

                        //determine the boundary coordinates facing the center
                        int startX = xOffset == 0 ? 0 : (xOffset > 0 ? 0 : CHUNK_SIZE - 1);
                        int endX = xOffset == 0 ? CHUNK_SIZE : startX + 1;

                        int startY = yOffset == 0 ? 0 : (yOffset > 0 ? 0 : CHUNK_SIZE - 1);
                        int endY = yOffset == 0 ? CHUNK_SIZE : startY + 1;

                        int startZ = zOffset == 0 ? 0 : (zOffset > 0 ? 0 : CHUNK_SIZE - 1);
                        int endZ = zOffset == 0 ? CHUNK_SIZE : startZ + 1;

                        for (int x = startX; x < endX; x++)
                        {
                            for (int y = startY; y < endY; y++)
                            {
                                for (int z = startZ; z < endZ; z++)
                                {
                                    ushort packed = neighbor.GetLight(x, y, z);
                                    Vector3i existing = VoxelMath.UnpackLight16Block(packed);

                                    if (existing.X <= LOW_LIGHT && existing.Y <= LOW_LIGHT && existing.Z <= LOW_LIGHT)
                                        continue;

                                    int globalX = neighborPos.X * CHUNK_SIZE + x;
                                    int globalY = neighborPos.Y * CHUNK_SIZE + y;
                                    int globalZ = neighborPos.Z * CHUNK_SIZE + z;

                                    blockLights.Enqueue(new LightNode(globalX, globalY, globalZ, existing));
                                }
                            }
                        }
                    }
                }
            }
        }

        //finds all of the light sources in the chunk and seeds them
        public static void SeedCenterChunk(Chunk chunk, ConcurrentQueue<LightNode> blockLights)
        {
            if (chunk == null || !chunk.HasBlocks() || chunk.Deleted()) return;

            for (int x = 0; x < CHUNK_SIZE; x++)
            {
                for (int y = 0; y < CHUNK_SIZE; y++)
                {
                    for (int z = 0; z < CHUNK_SIZE; z++)
                    {
                        BlockState state = chunk.GetBlockState(x, y, z);
                        if (state.IsLightSource == false) continue;

                        Vector3i lightValue = state.LightLevel;

                        int globalX = chunk.chunkPosition.X * CHUNK_SIZE + x;
                        int globalY = chunk.chunkPosition.Y * CHUNK_SIZE + y;
                        int globalZ = chunk.chunkPosition.Z * CHUNK_SIZE + z;

                        chunk.SetBlockLight(x, y, z, lightValue);
                        blockLights.Enqueue(new LightNode(globalX, globalY, globalZ, lightValue));
                    }
                }
            }
        }

        //flood fill bfs for all block lights in chunks
        public static void PropagateBlockLights(ChunkManager world, ConcurrentQueue<LightNode> blockLights, bool dirty = false)
        {
            //directions
            Span<(int dx, int dy, int dz)> dirs =
            [
                ( 1, 0, 0), (-1, 0, 0), //right left
                ( 0, 1, 0), ( 0,-1, 0), //up down
                ( 0, 0, 1), ( 0, 0,-1)  //front back
            ];
            HashSet<ChunkCoord> dirtyChunks = new();

            //bfs algorithm
            while (blockLights.TryDequeue(out var node))
            {
                //get current light
                Vector3i light = node.light;

                //spread across each direction
                foreach (var (dx, dy, dz) in dirs)
                {
                    int wx = node.x + dx;
                    int wy = node.y + dy;
                    int wz = node.z + dz;

                    //determine chunk position coordinates
                    int cx = VoxelMath.FloorDivPow2(wx, CHUNK_SIZE);
                    int cy = VoxelMath.FloorDivPow2(wy, CHUNK_SIZE);
                    int cz = VoxelMath.FloorDivPow2(wz, CHUNK_SIZE);

                    //get current chunk
                    Chunk? chunk = world.GetChunk(new ChunkCoord(cx, cy, cz));
                    if (chunk == null || !chunk.HasBlocks() || chunk.Deleted())
                        continue; //dont propagate if chunk doesnt have block data                
                    
                    //convert to chunk-local coordinates
                    int lx = VoxelMath.ModPow2(wx, CHUNK_SIZE);
                    int ly = VoxelMath.ModPow2(wy, CHUNK_SIZE);
                    int lz = VoxelMath.ModPow2(wz, CHUNK_SIZE);

                    BlockState state = chunk.GetBlockState(lx, ly, lz);
                    if (!state.LightPassable) continue; //dont propagate through solid blocks

                    //decrease light
                    Vector3i newLight = new Vector3i(Math.Max(MIN_LIGHT, light.X - 1),
                    Math.Max(MIN_LIGHT, light.Y - 1), Math.Max(MIN_LIGHT, light.Z - 1));
                    if (newLight.X <= MIN_LIGHT && newLight.Y <= MIN_LIGHT && newLight.Z <= MIN_LIGHT)
                        continue; //dont propagate if new light is too weak

                    //current light at new block
                    ushort existingPacked = chunk.GetLight(lx, ly, lz);
                    Vector3i existing = VoxelMath.UnpackLight16Block(existingPacked);

                    //only propagate stronger light
                    if (existing.X >= newLight.X && existing.Y >= newLight.Y && existing.Z >= newLight.Z)
                        continue;

                    //use brighter of the two
                    Vector3i finalLight = new Vector3i(Math.Max(existing.X, newLight.X),
                    Math.Max(existing.Y, newLight.Y), Math.Max(existing.Z, newLight.Z));

                    //modify the chunk & enqueue world coordinates for BFS on newly set light
                    chunk.SetBlockLight(lx, ly, lz, finalLight);
                    if (dirty) dirtyChunks.Add(new ChunkCoord(cx, cy, cz));
                    blockLights.Enqueue(new LightNode(wx, wy, wz, finalLight));
                }
            }

            if (dirty)
            {
                foreach (ChunkCoord coord in dirtyChunks)
                {
                    world.QueueRemesh(coord);
                }
            }
        }

        //propagates darkness and requeues lights that werent effected by darkness
        public static void PropagateBlockLightRemoval(ChunkManager world, ConcurrentQueue<RemoveLightNode> removeQueue, ConcurrentQueue<LightNode> reAddQueue)
        {
            Span<(int dx, int dy, int dz)> dirs =
            [
                ( 1, 0, 0), (-1, 0, 0), ( 0, 1, 0),//right left up
                ( 0,-1, 0), ( 0, 0, 1), ( 0, 0,-1) //down front back
            ];
            HashSet<ChunkCoord> dirtyChunks = new();

            while (removeQueue.TryDequeue(out var node))
            {
                Vector3i light = node.light;

                foreach (var (dx, dy, dz) in dirs)
                {
                    int wx = node.x + dx;
                    int wy = node.y + dy;
                    int wz = node.z + dz;

                    //get chunk coords, dont propagate if chunk doesnt have block data
                    int cx = VoxelMath.FloorDivPow2(wx, CHUNK_SIZE);
                    int cy = VoxelMath.FloorDivPow2(wy, CHUNK_SIZE);
                    int cz = VoxelMath.FloorDivPow2(wz, CHUNK_SIZE);
                    Chunk? chunk = world.GetChunk(new ChunkCoord(cx, cy, cz));
                    if (chunk == null || !chunk.HasBlocks() || chunk.Deleted()) continue;

                    //get chunk local coords
                    int lx = VoxelMath.ModPow2(wx, CHUNK_SIZE);
                    int ly = VoxelMath.ModPow2(wy, CHUNK_SIZE);
                    int lz = VoxelMath.ModPow2(wz, CHUNK_SIZE);

                    //get current light of chunk
                    ushort packed = chunk.GetLight(lx, ly, lz);
                    Vector3i existing = VoxelMath.UnpackLight16Block(packed);
                    if (existing == Vector3i.Zero) continue; //dont propagate darkness if already dark

                    //per rgb channel darkness propagation
                    Vector3i survivors = existing; //what remains after removal
                    Vector3i nextRemoval = Vector3i.Zero; //what to propagate outward
                    bool anyRemoved = false;
                    bool anySurvive = false;

                    if (existing.X < light.X)
                    {
                        anyRemoved = true;
                        nextRemoval.X = Math.Max(MIN_LIGHT, existing.X);
                        survivors.X = MIN_LIGHT;
                    }
                    else if (existing.X > MIN_LIGHT) anySurvive = true;


                    if (existing.Y < light.Y)
                    {
                        anyRemoved = true;
                        nextRemoval.Y = Math.Max(MIN_LIGHT, existing.Y);
                        survivors.Y = MIN_LIGHT;
                    }
                    else if (existing.Y > MIN_LIGHT) anySurvive = true;


                    if (existing.Z < light.Z)
                    {
                        anyRemoved = true;
                        nextRemoval.Z = Math.Max(MIN_LIGHT, existing.Z);
                        survivors.Z = MIN_LIGHT;
                    }
                    else if (existing.Z > MIN_LIGHT) anySurvive = true;

                    //if nothing was removed, this neighbor is independent and re-add its full existing light
                    if (!anyRemoved)
                    {
                        reAddQueue.Enqueue(new LightNode(wx, wy, wz, existing));
                        continue;
                    }

                    //write back survivors
                    chunk.SetBlockLight(lx, ly, lz, survivors);
                    dirtyChunks.Add(new ChunkCoord(cx, cy, cz));

                    //if any channel survived, re-add that partial light to restore propagation paths
                    if (anySurvive) reAddQueue.Enqueue(new LightNode(wx, wy, wz, survivors));

                    //propagate the per-channel removal outward
                    if (nextRemoval != Vector3i.Zero) removeQueue.Enqueue(new RemoveLightNode(wx, wy, wz, nextRemoval));
                }
            }

            foreach (ChunkCoord coord in dirtyChunks)
            {
                world.QueueRemesh(coord);
            }
        }
    }
}