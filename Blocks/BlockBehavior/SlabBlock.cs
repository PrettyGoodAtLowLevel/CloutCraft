using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Blocks.BlockStates;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Blocks.Meshing.BlockShapes;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.World;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks.BlockBehavior
{
    //half block in the world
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

        //constructs an AABB based on state + world position
        public override CollisionShape GetCollisionShape(BlockState state)
        {
            SlabType thisState = state.GetProperty(SLAB_TYPE);

            if (thisState == SlabType.Double) return CollisionShapeData.FullBlock;
            if (thisState == SlabType.Bottom) return CollisionShapeData.BottomHalfSlab;

            return CollisionShapeData.TopHalfSlab;
        }

        //get the AABB if slab was placed in world spot
        public override CollisionShape GetPredictedCollisionShape(Vector3 globalPos, Vector3 hitNormal, BlockState thisBlock, ChunkManager world)
        {
            SlabType thisBlockState = thisBlock.GetProperty(SLAB_TYPE);
            SlabType stateToPlace = SlabType.Bottom;
            
            if (hitNormal.Y == 1 && thisBlock.BlockID == GetBlockID() && thisBlockState == SlabType.Bottom) stateToPlace = SlabType.Double;
            else if (hitNormal.Y == -1 && thisBlock.BlockID == GetBlockID() && thisBlockState == SlabType.Top) stateToPlace = SlabType.Double;
            else if (hitNormal.Y == 1) stateToPlace = SlabType.Bottom;
            else if (hitNormal.Y == -1) stateToPlace = SlabType.Top;

            BlockState state = DefaultState.With(SLAB_TYPE, stateToPlace);

            //move down double slab by hit normal since double slab will be in old slab place, not offset by hitnormal
            if (stateToPlace == SlabType.Double) return new CollisionShape(boxes: [new AABB(Vector3d.Zero - hitNormal, Vector3d.One - hitNormal)]);
            //just give back regular old collision shape then
            else return state.GetCollisionShape();
        }

        //slabs detect collision like any other block
        public override bool DetectsCollision(BlockState state) => true;

        //slabs are physical blocks
        public override bool IsPhysicsSolid(BlockState state) => true;

        //finds the slab state
        public override void DebugState(BlockState thisBlock)
        {
            base.DebugState(thisBlock);

            SlabType slabType = thisBlock.GetProperty(SLAB_TYPE);
            Console.WriteLine(", Slab Type: " + slabType.ToString());
        }
    }
}