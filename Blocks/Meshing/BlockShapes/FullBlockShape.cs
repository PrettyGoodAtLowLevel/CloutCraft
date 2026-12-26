using CloutCraft.Rendering.ChunkRendering;
using CloutCraft.World.Creation.Meshing;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks.Meshing.BlockShapes
{
    //default cube block
    public class FullBlockShape : BlockShape
    {
        public CachedBlockModel cachedModel = new();

        public FullBlockShape()
        {
            IsFullOpaqueBlock = true;
        }

        //just build a full cube block, nothing crazy
        public override void AddBlockMesh(Vector3 pos, NeighborBlocks nb, CpuChunkMesh mesh)
        {
            BlockMeshBuilder.BuildFromCachedModel(cachedModel, pos, nb, mesh);
        }

        //full block face getting is simple
        public override FaceType GetBlockFace(CubeFaces faceSide, BlockState currentState)
        {
            return cachedModel.FaceCull[(byte)faceSide];
        }
    }
}
