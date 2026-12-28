using CloutCraft.Blocks.BlockBehavior;
using CloutCraft.Blocks.BlockStates;
using CloutCraft.Rendering.ChunkRendering;
using CloutCraft.World.Creation.Meshing;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks.Meshing.BlockShapes
{
    //reads block state from slab to determine which slab variant to put in the chunk mesh
    public class SlabBlockShape : BlockShape
    {
        public CachedBlockModel cachedModelDouble = new();
        public CachedBlockModel cachedModelTop = new();
        public CachedBlockModel cachedModelBottom = new();

        public SlabBlockShape()
        {
            IsFullOpaqueBlock = false;
        }

        //add slab type mesh
        public override void AddBlockMesh(Vector3 pos, NeighborData nb, CpuChunkMesh mesh)
        {
            SlabType type = nb.blocks.thisState.GetProperty(SlabBlock.SLAB_TYPE);

            switch (type)
            {
                case SlabType.Double: BlockMeshBuilder.BuildFromCachedModel(cachedModelDouble, pos, nb, mesh); break;
                case SlabType.Top: BlockMeshBuilder.BuildFromCachedModel(cachedModelTop, pos, nb, mesh); break;
                default: BlockMeshBuilder.BuildFromCachedModel(cachedModelBottom, pos, nb, mesh); break;
            }
        }

        //find which slab type it is, then return the respective face
        public override FaceType GetBlockFace(CubeFaces faceSide, BlockState state)
        {
            SlabType type = SlabBlock.SLAB_TYPE.Decode(state.MetaData);

            return type switch
            {
                SlabType.Double => cachedModelDouble.FaceCull[(byte)faceSide],
                SlabType.Top => cachedModelTop.FaceCull[(byte)faceSide],
                _ => cachedModelBottom.FaceCull[(byte)faceSide],
            };
        }
    }
}
