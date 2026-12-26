using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Blocks.BlockStates;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Blocks.Meshing.BlockShapes;
using CloutCraft.World;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks.BlockBehavior
{
    //contains one property - which type of slab we are using
    public class SlabBlock : Block
    {
        public static readonly EnumProperty<SlabType> SLAB_TYPE;

        //initializes the bits for a slab state implementation
        static SlabBlock()
        {
            var layout = new PropertyLayoutBuilder();
            SLAB_TYPE = layout.AddEnum<SlabType>();
        }

        //default constructor, assigns the slab type cominations to THIS instance
        public SlabBlock(string name, BlockShape shape) : base(name, shape)
        {
            Properties.Add(SLAB_TYPE);
            PropertyLookup.Add(SLAB_TYPE, 0);
        }

        //determines how we place a slab in the world based on the block we hit
        public override void PlaceBlockState(Vector3i globalPos, Vector3i hitNormal, BlockState thisBlock, ChunkManager world)
        {
            SlabType thisBlockState = thisBlock.GetProperty(SLAB_TYPE);
            SlabType stateToPlace = SlabType.Bottom;

            if (hitNormal.Y == 1 && thisBlock.BlockID == GetBlockID() && thisBlockState == SlabType.Bottom) stateToPlace = SlabType.Double;
            else if (hitNormal.Y == -1 && thisBlock.BlockID == GetBlockID() && thisBlockState == SlabType.Top) stateToPlace = SlabType.Double;
            else if (hitNormal.Y == 1) stateToPlace = SlabType.Bottom;
            else if (hitNormal.Y == -1) stateToPlace = SlabType.Top;

            BlockState state = DefaultState.With(SLAB_TYPE, stateToPlace);
            if (stateToPlace == SlabType.Double) world.SetBlock(globalPos, state);
            else world.SetBlock(globalPos + hitNormal, state);
        }

        //adds a slab block into the game
        public static SlabBlock RegisterSlabBlock(string fileName)
        {
            SlabBlockJson data = BlockLoader.Load<SlabBlockJson>(fileName);
            SlabBlockShape shape = new()
            {
                IsTranslucent = false,
                IsFullOpaqueBlock = false,
                cachedModelBottom = BlockLoader.BakeModel(data.ModelBottom),
                cachedModelTop = BlockLoader.BakeModel(data.ModelTop),
                cachedModelDouble = BlockLoader.BakeModel(data.ModelDouble)
            };
            SlabBlock block = new SlabBlock(data.Name, shape);
            return BlockLoader.Register(block, data);
        }

        //finds the slab state
        public override void DebugState(BlockState thisBlock)
        {
            base.DebugState(thisBlock);
            SlabType slabType = thisBlock.GetProperty(SLAB_TYPE);
            Console.WriteLine(", Slab Type: " + slabType.ToString());
        }
    }
}
