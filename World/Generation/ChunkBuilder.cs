using CloutCraft.Blocks;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Rendering.ChunkRendering;
using OpenTK.Mathematics;

namespace CloutCraft.World.Generation
{
    //holds types of faces for a cube
    enum CubeFaceIndex
    {
        BOTTOM,
        TOP,
        FRONT,
        BACK,
        RIGHT,
        LEFT
    }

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
                        Block? block = chunk.GetBlock(x, y, z);

                        //skip air (ID 0)
                        if (block == null || block.GetBlockID() == 0) continue;

                        BlockTextureData tex = block.textureData;

                        //top (+Y)
                        if (ShouldRenderFace(neighbors, x, y + 1, z))
                            AddFace(x, y, z, 0, (ushort)tex.topTexIndex, chunk, normal: (int)CubeFaceIndex.TOP);

                        //bottom (-Y)
                        if (ShouldRenderFace(neighbors, x, y - 1, z))
                            AddFace(x, y, z, 1, (ushort)tex.bottomTexIndex, chunk, normal: (int)CubeFaceIndex.BOTTOM);

                        //front (+Z)
                        if (ShouldRenderFace(neighbors, x, y, z + 1))
                            AddFace(x, y, z, 2, (ushort)tex.frontTexIndex, chunk, normal: (int)CubeFaceIndex.FRONT);

                        //back (-Z)
                        if (ShouldRenderFace(neighbors, x, y, z - 1))
                            AddFace(x, y, z, 3, (ushort)tex.backTexIndex, chunk, normal: (int)CubeFaceIndex.BACK);

                        //left (-X)
                        if (ShouldRenderFace(neighbors, x - 1, y, z))
                            AddFace(x, y, z, 4, (ushort)tex.leftTexIndex, chunk, normal: (int)CubeFaceIndex.LEFT);

                        //right (+X)
                        if (ShouldRenderFace(neighbors, x + 1, y, z))
                            AddFace(x, y, z, 5, (ushort)tex.rightTexIndex, chunk, normal: (int)CubeFaceIndex.RIGHT);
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

        //compares a face with another to see if that face should be rendered or not
        private static bool ShouldRenderFace(ChunkSectionNeighbors neighbors, int x, int y, int z)
        {
            Block? neighbor = neighbors.GetBlock(x, y, z);

            //render face if neighbor is air
            return neighbor == null || neighbor.GetBlockID() == 0;
        }

        //adds a cube face to the chunk mesh
        private static void AddFace(int x, int y, int z, int face, ushort texID, Chunk chunk, byte normal = 0)
        {
            //four corners for each cube face
            //winding is counterclockwise when viewed from outside
            Vector3[] corners = face switch
            {
                //top (+Y)
                0 => [new(0, 1, 1),new(1, 1, 1), new(1, 1, 0), new(0, 1, 0),],

                //bottom (-Y)
                1 => [new(0, 0, 0), new(1, 0, 0), new(1, 0, 1), new(0, 0, 1)],

                //front (+Z)
                2 => [new(0, 0, 1), new(1, 0, 1), new(1, 1, 1), new(0, 1, 1)],

                //back (-Z)
                3 => [new(1, 0, 0), new(0, 0, 0), new(0, 1, 0), new(1, 1, 0)],

                //left (-X)
                4 => [new(0, 0, 0),new(0, 0, 1), new(0, 1, 1), new(0, 1, 0) ],

                //right (+X)
                5 => [new(1, 0, 1), new(1, 0, 0), new(1, 1, 0), new(1, 1, 1)],

                _ => throw new ArgumentOutOfRangeException(nameof(face))
            };

            Vector2[] uvs = [new(0, 0),new(1, 0), new(1, 1), new(0, 1)];
            Vector3 blockPos = new(x, y, z);

            for (int i = 0; i < 4; i++)
            {
                chunk.cpuMesh.AddChunkMeshData(new BlockVertex( pos: blockPos + corners[i], texUV: uvs[i], texID: texID, normal:normal));
            }

            chunk.cpuMesh.AddQuadIndices();
        }
    }
}
