namespace CloutCraft.Blocks.BlockStates
{
    //allows to stack properties ontop of eachother without worrying about order and bit count
    public class PropertyLayoutBuilder
    {
        private int currentOffset = 0;
        public int BitsUsed => currentOffset;

        //add enum, increase bitcount by how many elements in enum
        public EnumProperty<T> AddEnum<T>() where T : Enum
        {
            int count = Enum.GetValues(typeof(T)).Length;
            int bitCount = Math.Max(1, (int)Math.Ceiling(Math.Log(count, 2)));
            var prop = new EnumProperty<T>(currentOffset, bitCount);
            currentOffset += bitCount;
            return prop;
        }

        //add bool property, increase bitcount by 1
        public BoolProperty AddBool()
        {
            var prop = new BoolProperty(currentOffset);
            currentOffset += 1;
            return prop;
        }

        //add byte property, increase bitcount by 8
        public ByteProperty AddByte()
        {
            var prop = new ByteProperty(currentOffset);
            currentOffset += 8; return prop;
        }
    }

    //contains the default block state, state lookup, and all possible state combinations
    public class BlockStateContainer
    {
        //all possible states (ordered by metadata)
        public BlockState[] States = [];

        //default state (metadata == 0)
        public BlockState DefaultState;

        //lookup by metadata value (0 .. MetaSize-1)
        public BlockState[] MetaLookup = [];

        //optional dictionary for quick existence checks or other uses
        public Dictionary<ushort, BlockState> StateLookup = [];
    }

    //contains helper methods for easily using blockstates
    public static class BlockStateExtensions
    {
        //fluent wrapper that uses the block's container to return a cached state
        public static BlockState With<T>(this BlockState state, IBlockProperty<T> property, T value)
        {
            var block = state.GetBlock;
            var container = block.StateContainer;

            //return if property doesnt exist
            if (!block.HasProperty(property)) return container.DefaultState;

            //compute new metadata using the property's Encode
            ushort newMeta = property.Encode(state.MetaData, value);
            if (newMeta < container.MetaLookup.Length) return container.MetaLookup[newMeta];

            return container.DefaultState;
        }

        //generate all states for a block and return a container, found this code online not mine
        public static BlockStateContainer GenerateStates(Block block)
        {
            //compute total bits used by summing property bit counts
            int bitsUsed = block.Properties.Sum(p => p.BitCount);
            int metaSize = 1 << bitsUsed;

            //number of metadata combinations
            var allStates = new BlockState[metaSize];

            //create every metadata combination
            for (int meta = 0; meta < metaSize; meta++)
            {
                allStates[meta] = new BlockState(block.GetBlockID(), (ushort)meta);
            }
            var container = new BlockStateContainer
            {
                States = allStates,
                MetaLookup = allStates,
                StateLookup = new Dictionary<ushort, BlockState>(metaSize)
            };
            //fill dictionary and default state
            for (ushort i = 0; i < allStates.Length; i++)
            {
                container.StateLookup[i] = allStates[i];
            }
            container.DefaultState = container.States[0];
            
            return container;
        }
    }    
}