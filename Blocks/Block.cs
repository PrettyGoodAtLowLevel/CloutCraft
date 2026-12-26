using CloutCraft.Blocks.BlockStates;
using CloutCraft.Blocks.Meshing;
using CloutCraft.World;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks
{
    //the core of the world, one block takes up a 1m^3 position
    public abstract class Block
    {
        string name = "new block";
        ushort ID = 0;
        public BlockShape BlockShape;     
        
        //properties
        public BlockState DefaultState => StateContainer?.DefaultState ?? new BlockState(ID, 0); //block id with no meta
        public List<IBlockProperty> Properties = [];
        public Dictionary<IBlockProperty, byte> PropertyLookup = [];
        public BlockStateContainer StateContainer = new();

        //default constructor
        public Block(string name, BlockShape shape)
        {
            BlockShape = shape;
            this.name = name;
            ID = 0;
        }

        //base block data
        public string GetBlockName() => name;
        public ushort GetBlockID() => ID;
        public void SetID(ushort id) => ID = id;

        //block state stuff
        public virtual void PlaceBlockState(Vector3i globalPos, Vector3i hitNormal, BlockState thisBlock, ChunkManager world) { }
        public virtual void DebugState(BlockState state) { Console.Write("\n" + DefaultState.Name); }
        public bool HasProperty(IBlockProperty prop) => PropertyLookup.ContainsKey(prop);
    }
}