using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Blocks.BlockStates;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Blocks.Meshing.BlockShapes;

namespace CloutCraft.Blocks.BlockBehavior
{
    //empty block
    public class AirBlock : Block
    {
        //empty ctor
        public AirBlock(string name, BlockShape shape) : base(name, shape) { }

        //register THE air block, only one for the engine
        public static AirBlock RegisterAirBlock(string name)
        {
            EmptyBlockShape emptyBlockShape = new EmptyBlockShape()
            { 
                IsFullOpaqueBlock = false,
                IsTranslucent = false 
            };

            ushort id = (ushort)BlockRegistry.BlockCount;
            AirBlock block = new AirBlock(name, emptyBlockShape);

            block.SetID(id);
            block.StateContainer = BlockStateExtensions.GenerateStates(block);
            BlockRegistry.AddBlockList(block);
            BlockRegistry.AddBlockRegistry(block.GetBlockName(), block);

            return block;
        }

        //air can be replaced with other blocks when placing blocks
        public override bool Replaceable(BlockState blockState)
        {
            return true;
        }
    }
}
