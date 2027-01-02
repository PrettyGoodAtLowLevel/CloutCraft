using CloutCraft.Blocks.BlockBehavior;

namespace CloutCraft.Blocks.BlockInfo
{
    //holds all blocks and their ids
    public static class BlockRegistry
    {
        //all blocks
        static readonly List<Block> blocks = [];

        //map of string to block ids
        static readonly Dictionary<string, Block> blockRegistry = [];

        //properties
        public static int BlockCount => blocks.Count;
        public static int MaxBlockID => blocks.Count - 1;

        //getters
        public static Block GetBlock(int ID) => blocks[ID];
        public static Block GetBlock(string name) => blockRegistry[name];
        public static void AddBlockList(Block block) => blocks.Add(block);
        public static void AddBlockRegistry(string name, Block block) => blockRegistry.TryAdd(name, block);
 
        //loads all blocks into the registry, called at startup
        public static void InitBlocks()
        {
            AirBlock.RegisterAirBlock(name:"air");
            DefaultBlock.RegisterDefaultBlock(fileName: "StoneBlock.json");
            DefaultBlock.RegisterDefaultBlock(fileName: "DirtBlock.json");
            DefaultBlock.RegisterDefaultBlock(fileName: "GrassBlock.json");
            SlabBlock.RegisterSlabBlock(fileName: "OakSlab.json");
            DefaultBlock.RegisterDefaultBlock(fileName: "LapizBlock.json");
            DefaultBlock.RegisterDefaultBlock(fileName: "EmeraldBlock.json");
            DefaultBlock.RegisterDefaultBlock(fileName: "RedstoneBlock.json");
            ChestBlock.RegisterChestBlock(fileName: "ChestBlock.json");
        }
    }
}
