using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Blocks.Meshing.BlockShapes;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.World;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks.BlockBehavior
{
    //base cube block with no state and one block model
    public class DefaultBlock : Block
    {
        public DefaultBlock(string name, BlockShape shape) : base(name, shape) { }

        //simply places the block based on the hit normal
        public override void PlaceBlockState(Vector3i globalPos, Vector3i hitNormal, BlockState thisBlock, ChunkManager world)
        {
            world.SetBlock(globalPos + hitNormal, DefaultState);
        }

        //physics getters
        public override bool IsFluid(BlockState state) => isFluid;
        public override bool DetectsCollision(BlockState state) => detectsCollision;
        public override bool IsPhysicsSolid(BlockState state) => physicsSolid;
        public override CollisionShape GetCollisionShape(BlockState state) => CollisionShapeData.FullBlock;

        //gets the current physical properties of the block
        public override BlockPhysics GetBlockPhysics(BlockState state)
        {
            return new BlockPhysics()
            {
                friction = friction,
                wallFriction = wallFriction,
                bounce = bounce,
                isFluid = isFluid,
                isClimbable = climbable
            };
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
