using CloutCraft.Rendering.ChunkRendering;
using CloutCraft.World.Creation.Meshing;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks.Meshing.BlockShapes
{
    //cross quad block shape block shape
    public class XBlockShape : BlockShape
    {
        public int Tex { get; set; } = 0;

        //we want all faces on a cross quad block to be visible
        public override FaceType GetBlockFace(CubeFaces faceSide, BlockState currentState)
        {
            return FaceType.INDENTED;
        }

        //add x shaped cross quad mesh data to chunk
        public override void AddBlockMesh(Vector3 pos, NeighborData nb, CpuChunkMesh mesh)
        {
            BlockMeshBuilder.BuildXBlock(pos, (ushort)Tex, mesh, nb.lights.thisLight);
        }
    }
}
