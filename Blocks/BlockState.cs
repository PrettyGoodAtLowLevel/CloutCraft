using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Blocks.BlockStates;
using CloutCraft.Blocks.Meshing;

namespace CloutCraft.Blocks
{
    //block states use a property system to encode their values
    //values can be stuff like "facing:north", "powered:true"
    //these values can then be encoded to metadata so it is compact and memory effiecent
    public readonly struct BlockState
    {
        public readonly ushort BlockID;  //the id in the global block array
        public readonly ushort MetaData; //up to 16 bits of custom data

        //default constructor
        public BlockState(ushort id, ushort metadata = 0)
        {
            BlockID = id;
            MetaData = metadata;
        }

        //internal block data
        public string Name => GetBlock.GetBlockName();
        public Block GetBlock => BlockRegistry.GetBlock(BlockID);
        public BlockShape BlockShape => GetBlock.BlockShape;

        //state data
        public void DebugState() => GetBlock.DebugState(this);
        public T GetProperty<T>(IBlockProperty<T> property) => property.Decode(MetaData);
        public bool SameBlock(BlockState block) => BlockID == block.BlockID;

        public override bool Equals(object? obj)
        {
            return obj is BlockState other && BlockID == other.BlockID && MetaData == other.MetaData;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(BlockID, MetaData);
        }

        public static bool operator ==(BlockState left, BlockState right)
        {
            return left.BlockID == right.BlockID && left.MetaData == right.MetaData;
        }

        public static bool operator !=(BlockState left, BlockState right)
        {
            return !(left == right);
        }
    }
}
