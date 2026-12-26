using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Blocks.Meshing.BlockShapes;
using CloutCraft.World;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks.BlockBehavior
{
    //base cube block
    public class DefaultBlock : Block
    {
        public DefaultBlock(string name, BlockShape shape) : base(name, shape) { }

        public override void PlaceBlockState(Vector3i globalPos, Vector3i hitNormal, BlockState thisBlock, ChunkManager world)
        {
            world.SetBlock(globalPos + hitNormal, DefaultState);
        }

        //adds a default cube block to game
        public static DefaultBlock RegisterDefaultBlock(string fileName)
        {
            DefaultBlockJson data = BlockLoader.Load<DefaultBlockJson>(fileName);
            FullBlockShape shape = new()
            {
                IsTranslucent = data.IsTranslucent,
                IsFullOpaqueBlock = !data.IsTranslucent && data.IsOpaque,
                cachedModel = BlockLoader.BakeModel(data.ModelPath)
            };
            return BlockLoader.Register(new DefaultBlock(data.Name, shape), data);
        }
    }
}
