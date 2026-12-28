using CloutCraft.Blocks;
using CloutCraft.Utils;
using OpenTK.Mathematics;
using System.Collections.Concurrent;

namespace CloutCraft.World.Creation.Lighting
{
    //does all lighting calculations for us
    public static class VoxelLightingEngine
    {
        const int CHUNK_SIZE = Chunk.CHUNK_SIZE;

        //const vars
        public const int MAX_LIGHT = LightConstants.MAX_LIGHT;
        public const int MIN_LIGHT = LightConstants.MIN_LIGHT;

        //seeds the flood fill lighting from a chunk and computes it
        public static void LightChunk(Chunk chunk, ChunkManager world)
        {
            ConcurrentQueue<LightNode> blockLights = new ConcurrentQueue<LightNode>();

            //do block lights
            BlockLightingEngine.SeedBlockLights(world, chunk, blockLights);
            BlockLightingEngine.PropagateBlockLights(world, blockLights);
        }

        //adds a block light into the world after inital load
        public static void AddBlockLight(ChunkManager world, Chunk chunk, BlockState state, Vector3i globalPos)
        {
            //get current light
            Vector3i lightLevel = state.LightLevel;
            if (lightLevel == Vector3i.Zero) return;

            //convert to chunk-local coordinates and set light
            int lx = VoxelMath.ModPow2(globalPos.X, CHUNK_SIZE);
            int ly = VoxelMath.ModPow2(globalPos.Y, CHUNK_SIZE);
            int lz = VoxelMath.ModPow2(globalPos.Z, CHUNK_SIZE);
            chunk.SetBlockLight(lx, ly, lz, lightLevel);

            //add to lights
            ConcurrentQueue<LightNode> lights = new();
            lights.Enqueue(new LightNode(globalPos.X, globalPos.Y, globalPos.Z, lightLevel));
            BlockLightingEngine.PropagateBlockLights(world, lights, dirty: true);
        }

        //removes a block light from the world
        public static void RemoveBlockLight(ChunkManager world, Chunk chunk, Vector3i globalPos)
        {
            int lx = VoxelMath.ModPow2(globalPos.X, CHUNK_SIZE);
            int ly = VoxelMath.ModPow2(globalPos.Y, CHUNK_SIZE);
            int lz = VoxelMath.ModPow2(globalPos.Z, CHUNK_SIZE);

            ushort packed = chunk.GetLight(lx, ly, lz);
            Vector3i oldLight = VoxelMath.UnpackLight16Block(packed);
            if (oldLight == Vector3i.Zero) return;
            
            //remove the source
            chunk.SetBlockLight(lx, ly, lz, Vector3i.Zero);

            ConcurrentQueue<RemoveLightNode> removeQueue = new();
            ConcurrentQueue<LightNode> reAddQueue = new();

            removeQueue.Enqueue(new RemoveLightNode(globalPos.X, globalPos.Y,
            globalPos.Z, oldLight));

            //re-propagate surviving lights
            BlockLightingEngine.PropagateBlockLightRemoval(world, removeQueue, reAddQueue);
            BlockLightingEngine.PropagateBlockLights(world, reAddQueue, dirty: true);
        }

        //allows for light values to repropagate through old solid block
        public static void RemoveLightBlocker(ChunkManager world, Vector3i globalPos)
        {
            ConcurrentQueue<LightNode> lights = new();

            Span<(int dx, int dy, int dz)> dirs =
            [
                ( 1, 0, 0), (-1, 0, 0), ( 0, 1, 0),
                ( 0,-1, 0), ( 0, 0, 1), ( 0, 0,-1)
            ];

            foreach (var (dx, dy, dz) in dirs)
            {
                int wx = globalPos.X + dx;
                int wy = globalPos.Y + dy;
                int wz = globalPos.Z + dz;

                int cx = VoxelMath.FloorDivPow2(wx, CHUNK_SIZE);
                int cy = VoxelMath.FloorDivPow2(wy, CHUNK_SIZE);
                int cz = VoxelMath.FloorDivPow2(wz, CHUNK_SIZE);
                Chunk? chunk = world.GetChunk(new ChunkCoord(cx, cy, cz));
                if (chunk == null || !chunk.HasBlocks() || chunk.Deleted()) continue;

                int lx = VoxelMath.ModPow2(wx, CHUNK_SIZE);
                int ly = VoxelMath.ModPow2(wy, CHUNK_SIZE);
                int lz = VoxelMath.ModPow2(wz, CHUNK_SIZE);

                ushort packed = chunk.GetLight(lx, ly, lz);
                Vector3i existing = VoxelMath.UnpackLight16Block(packed);

                if (existing != Vector3i.Zero) lights.Enqueue(new LightNode(wx, wy, wz, existing));
            }

            //propogate newly visible light
            BlockLightingEngine.PropagateBlockLights(world, lights, dirty: true);
        }
    }
}