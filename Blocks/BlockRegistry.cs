using CloutCraft.Blocks.Meshing;

namespace CloutCraft.Blocks
{
    //holds all blocks and their ids
    public static class BlockRegistry
    {
        //all blocks
        static readonly List<Block> blocks = [];

        //map of string to block ids
        static readonly Dictionary<string, ushort> blockRegistry = [];

        //properties
        public static int BlockCount => blocks.Count;
        public static int MaxBlockID => blocks.Count - 1;

        //getters
        public static Block GetBlock(int ID) => blocks[ID];
        public static void AddBlockList(Block block) => blocks.Add(block);
        public static void AddBlockRegistry(string name, ushort id) => blockRegistry.TryAdd(name, id);
        public static ushort GetBlockID(string name) => blockRegistry[name];

        //loads all blocks into the registry, called at startup
        public static void InitBlocks()
        {
            Register(new Block("air", id: 0, isSolid: false, new BlockTextureData()));

            Register(new Block("stone", id: 1, isSolid: true, new BlockTextureData("Stone")));

            Register(new Block("dirt", id: 2, isSolid: true, new BlockTextureData("Dirt")));

            Register(new Block("grass block", id: 3, isSolid:true, new BlockTextureData("Grass_Top", "Dirt", "Grass_Side", "Grass_Side", "Grass_Side", "Grass_Side")));
        }

        //adds a block into the registry
        public static T Register<T>(T block) where T : Block
        {
            ushort id = (ushort)BlockCount;
            block.SetID(id);

            AddBlockList(block);
            AddBlockRegistry(block.GetBlockName(), id);

            return block;
        }
    }
}
