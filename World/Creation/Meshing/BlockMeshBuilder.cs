using CloutCraft.Blocks;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Rendering.ChunkRendering;
using OpenTK.Mathematics;

namespace CloutCraft.World.Creation.Meshing
{
    //helper to create block meshes for us
    public static class BlockMeshBuilder
    {
        //builds geometry from cached block model uses ao helper methods and uv sampling helpers
        public static void BuildFromCachedModel(CachedBlockModel model, Vector3 pos, NeighborBlocks nb, CpuChunkMesh mesh)
        {
            //neighbors array indexed by CubeFaces order used across your code
            BlockState[] neighbors = [nb.bottom, nb.top, nb.front, nb.back, nb.right, nb.left];

            //iterate cuboids and faces
            foreach (var cuboid in model.Cuboids)
            {
                for (int f = 0; f < 6; f++)
                {
                    CubeFaces faceDir = (CubeFaces)f;
                    CachedFace face = cuboid.Faces[f];

                    //if the face is cullable, check visibility rule
                    if (face.Cullable)
                    {
                        //check if block is visible or not
                        BlockState neighborState = neighbors[f];
                        if (!FaceCuller.IsFaceVisible(nb.thisState, neighborState, faceDir)) continue;
                    }

                    ushort texID = (ushort)face.TextureID;
                    AddModelFace(pos, cuboid, faceDir, face.UV.X, face.UV.Y, face.UV.Z, face.UV.W, mesh, texID);
                }
            }
        }
        
        //adds a model face to the chunk mesh
        private static void AddModelFace(Vector3 blockPos, CachedCuboid cuboid, CubeFaces face, float u0, float v0, float u1, float v1,
        CpuChunkMesh mesh, ushort texID)
        {
            CachedCuboid c = cuboid;

            switch (face)
            {
                case CubeFaces.BOTTOM:
                    AddQuadUV(blockPos, c.bv0p, c.bv1p, c.bv2p, c.bv3p, u0, v0, u1, v1, mesh, face, texID);
                    break;

                case CubeFaces.TOP:
                    AddQuadUV(blockPos, c.tv0p, c.tv1p, c.tv2p, c.tv3p, u0, v0, u1, v1, mesh, face, texID);
                    break;

                case CubeFaces.FRONT:
                    AddQuadUV(blockPos, c.fv0p, c.fv1p, c.fv2p, c.fv3p, u0, v0, u1, v1, mesh, face, texID);
                    break;

                case CubeFaces.BACK:
                    AddQuadUV(blockPos, c.bcv0p, c.bcv1p, c.bcv2p, c.bcv3p, u0, v0, u1, v1, mesh, face, texID);
                    break;

                case CubeFaces.RIGHT:
                    AddQuadUV(blockPos, c.rv0p, c.rv1p, c.rv2p, c.rv3p, u0, v0, u1, v1, mesh, face, texID);
                    break;

                case CubeFaces.LEFT:
                    AddQuadUV(blockPos, c.lv0p, c.lv1p, c.lv2p, c.lv3p, u0, v0, u1, v1, mesh, face, texID);
                    break;
            }
        }
        
        //adds a quad with proper uv coordinates
        private static void AddQuadUV(Vector3 pos, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
        float u0, float v0, float u1, float v1, CpuChunkMesh mesh, CubeFaces face, ushort texID)
        {
            mesh.AddChunkMeshData(new BlockVertex(pos + p0, new Vector2(u0, v0), texID, (byte)face));
            mesh.AddChunkMeshData(new BlockVertex(pos + p1, new Vector2(u1, v0), texID, (byte)face));
            mesh.AddChunkMeshData(new BlockVertex(pos + p2, new Vector2(u1, v1), texID, (byte)face));
            mesh.AddChunkMeshData(new BlockVertex(pos + p3, new Vector2(u0, v1), texID, (byte)face));
            mesh.AddQuadIndices();
        }

        //x shaped blocks are hard to represent in cuboids so this is a sole helper method for adding them
        public static void BuildXBlock(Vector3 pos, ushort texID, CpuChunkMesh mesh)
        {
            float eps = 0.001f; //small inset to avoid z-fighting

            //first diagonal (\)
            AddXQuad(pos, new Vector3(0.0f + eps, 0.0f, 0.0f + eps), new Vector3(1.0f - eps, 0.0f, 1.0f - eps),
            new Vector3(1.0f - eps, 1.0f, 1.0f - eps), new Vector3(0.0f + eps, 1.0f, 0.0f + eps),
            texID, mesh);

            AddXQuad(pos, new Vector3(1.0f - eps, 0.0f, 1.0f - eps), new Vector3(0.0f + eps, 0.0f, 0.0f + eps),
            new Vector3(0.0f + eps, 1.0f, 0.0f + eps), new Vector3(1.0f - eps, 1.0f, 1.0f - eps),
            texID, mesh);

            //second diagonal (/)
            AddXQuad(pos, new Vector3(1.0f - eps, 0.0f, 0.0f + eps), new Vector3(0.0f + eps, 0.0f, 1.0f - eps),
            new Vector3(0.0f + eps, 1.0f, 1.0f - eps), new Vector3(1.0f - eps, 1.0f, 0.0f + eps),
            texID, mesh);

            AddXQuad(pos, new Vector3(0.0f + eps, 0.0f, 1.0f - eps), new Vector3(1.0f - eps, 0.0f, 0.0f + eps),
            new Vector3(1.0f - eps, 1.0f, 0.0f + eps), new Vector3(0.0f + eps, 1.0f, 1.0f - eps),
            texID, mesh);
        }

        //add quad from raw vertices
        private static void AddXQuad(Vector3 pos, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, ushort texID, CpuChunkMesh mesh)
        {
            mesh.AddChunkMeshData(new BlockVertex(pos + v0,
            new Vector2(0, 0), texID, (byte)CubeFaces.FRONT));

            mesh.AddChunkMeshData(new BlockVertex(pos + v1,
            new Vector2(1, 0), texID, (byte)CubeFaces.FRONT));

            mesh.AddChunkMeshData(new BlockVertex(pos + v2,
            new Vector2(1, 1), texID, (byte)CubeFaces.FRONT));

            mesh.AddChunkMeshData(new BlockVertex(pos + v3,
            new Vector2(0, 1), texID, (byte)CubeFaces.FRONT));
            mesh.AddQuadIndices();
        }
    }
}