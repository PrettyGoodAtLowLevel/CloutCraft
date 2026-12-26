namespace CloutCraft.Blocks.Meshing.BlockShapes
{
    //empty block, no mesh data given
    public class EmptyBlockShape : BlockShape
    {   
        //get air side
        public override FaceType GetBlockFace(CubeFaces faceSide, BlockState currentState)
        {
            return FaceType.AIR;
        }
    }
}
