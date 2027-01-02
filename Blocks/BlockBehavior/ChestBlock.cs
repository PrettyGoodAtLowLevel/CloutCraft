using CloutCraft.Blocks.BlockEntities;
using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Blocks.Meshing.BlockShapes;
using CloutCraft.World;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks.BlockBehavior
{
    public class ChestBlock : DefaultBlock
    {
        //adds the properties to THIS instance of the block
        public ChestBlock(string name, BlockShape shape) : base(name, shape) { }

        public override BlockEntity CreateBlockEntity(BlockState state, Vector3i globalPosition)
        {
            return new ChestBlockEntity { GlobalPosition = globalPosition, };
        }

        public override void PlaceBlockState(Vector3i globalPos, Vector3i hitNormal, BlockState thisBlock, ChunkManager world)
        {
            world.SetBlock(globalPos + hitNormal, DefaultState);
        }

        public override void OnPlaced(Vector3i pos, ChunkManager world, BlockState state)
        {
            BlockEntity? ent = world.TryGetBlockEntity(pos);
            if (ent == null) return;
        }

        public override bool HasBlockEntity => true;

        //adds a special chest block into the game
        public static ChestBlock RegisterChestBlock(string fileName)
        {
            DefaultBlockJson data = BlockLoader.Load<DefaultBlockJson>(fileName);
            FullBlockShape shape = new()
            {
                IsTranslucent = data.IsTranslucent,
                IsFullOpaqueBlock = !data.IsTranslucent && data.IsOpaque,
                cachedModel = BlockLoader.BakeModel(data.ModelPath)
            };
            return BlockLoader.Register(new ChestBlock(data.Name, shape), data);
        }
    }
}
