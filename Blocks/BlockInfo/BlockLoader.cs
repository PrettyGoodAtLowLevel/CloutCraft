using CloutCraft.Blocks.BlockStates;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Utils;
using OpenTK.Mathematics;
using System.Text.Json;

namespace CloutCraft.Blocks.BlockInfo
{
    //contains helpers for loading blocks
    public static class BlockLoader
    {
        //file handling helpers
        private static readonly string blockFilePath = "C:/Users/alial/OneDrive/Desktop/CloutCraft/Resources/Data/Blocks/";
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        //generic load method
        public static T Load<T>(string fileName)
        {
            string path = blockFilePath + fileName;
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<T>(json, JsonOptions) ?? throw new Exception("Invalid block file: " + path);
        }

        //bakes block model for you
        public static CachedBlockModel BakeModel(string path) => CachedBlockModel.BakeBlockModel(BlockModel.Load(path));

        //generic block register
        public static T Register<T>(T block, BlockJson data) where T : Block
        {
            ushort id = (ushort)BlockRegistry.BlockCount;
            block.SetID(id);
            block.StateContainer = BlockStateExtensions.GenerateStates(block);

            block.detectsCollision = data.DetectsCollision;
            block.physicsSolid = data.PhysicsSolid;
            block.isFluid = data.IsFluid;
            block.climbable = data.Climbable;

            block.friction = data.Friction;
            block.bounce = data.Bounce;
            block.wallFriction = data.WallFriction;

            block.isLightSource = data.IsLightSource;
            block.blocksLight = data.IsLightOpaque;

            block.blockLightLevel = new Vector3i(data.LightR, data.LightG, data.LightB);
            block.skyLightAttenuation = data.IsLightOpaque ? LightConstants.MAX_ATTENUATION : data.SkyLightAttenuation;

            BlockRegistry.AddBlockList(block);
            BlockRegistry.AddBlockRegistry(block.GetBlockName(), block);

            return block;
        }
    }
}
