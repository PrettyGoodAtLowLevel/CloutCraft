using CloutCraft.Blocks;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Blocks.Meshing.BlockShapes;
using OpenTK.Mathematics;

namespace CloutCraft.World.Creation.Meshing
{
    //manages creating the mesh for the chunk to be rendered
    public static class ChunkBuilder
    {
        //creates the chunk mesh
        public static void BuildChunkMesh(Chunk chunk, ChunkSectionNeighbors neighbors)
        {
            const int CHUNK_SIZE = Chunk.CHUNK_SIZE;

            chunk.cpuMesh.ClearMesh();

            for (int z = 0; z < CHUNK_SIZE; z++)
            {
                for (int y = 0; y < CHUNK_SIZE; y++)
                {
                    for (int x = 0; x < CHUNK_SIZE; x++)
                    {
                        AddMeshDataToChunk(chunk, new Vector3i(x, y, z), new Vector3(x, y, z), neighbors);
                    }
                }
            }
        }

        //recreates the chunk mesh
        public static void RemeshChunk(Chunk chunk, ChunkSectionNeighbors neighbors)
        {
            BuildChunkMesh(chunk, neighbors);
            ChunkUploader.UploadChunkToGPU(chunk);
        }

        //tries to add face data to a chunk mesh based on a bitmask of the adjacent blocks also samples lighting values for blocks exposed to light
        static void AddMeshDataToChunk(Chunk chunk, Vector3i pos, Vector3 meshPos, ChunkSectionNeighbors nc)
        {
            BlockState state = chunk.GetBlockState(pos.X, pos.Y, pos.Z);
            if (state.BlockShape.Equals(typeof(EmptyBlockShape))) return;
            Block block = state.GetBlock;

            //get neighbor blocks
            NeighborBlocks nb = GetNeighborsSafe(pos, nc);

            //if surrounding blocks are all full solid cubes, and the current block is also full solid, then skip meshing entirely
            if (nb.top.BlockShape.IsFullOpaqueBlock && nb.bottom.BlockShape.IsFullOpaqueBlock
            && nb.front.BlockShape.IsFullOpaqueBlock && nb.back.BlockShape.IsFullOpaqueBlock &&
            nb.left.BlockShape.IsFullOpaqueBlock && nb.right.BlockShape.IsFullOpaqueBlock
            && block.BlockShape.IsFullOpaqueBlock) return;

            block.BlockShape.AddBlockMesh(meshPos, nb, chunk.cpuMesh);
        }

        //get all neighbor blocks in a safe fashion
        public static NeighborBlocks GetNeighborsSafe(Vector3i pos, ChunkSectionNeighbors nc)
        {
            NeighborBlocks nb = new();
            int x = pos.X;
            int y = pos.Y;
            int z = pos.Z;

            //helper to get neighbor block safely
            BlockState N(int ox, int oy, int oz) => nc.GetBlock(x + ox, y + oy, z + oz);

            //top face + top corners
            nb.thisState = N(0, 0, 0);
            nb.top = N(0, +1, 0);
            nb.bottom = N(0, -1, 0);
            nb.front = N(0, 0, +1);
            nb.back = N(0, 0, -1);
            nb.right = N(1, 0, 0);
            nb.left = N(-1, 0, 0);

            return nb;
        }
    }
}