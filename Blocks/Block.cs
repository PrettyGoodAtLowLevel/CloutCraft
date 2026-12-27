using CloutCraft.Blocks.BlockStates;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.World;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks
{
    //the core of the world, one block takes up a 1m^3 position
    public abstract class Block
    {
        //base data
        string name = "new block";
        ushort ID = 0;
        public BlockShape BlockShape;     
        
        //properties
        public BlockState DefaultState => StateContainer?.DefaultState ?? new BlockState(ID, 0); //block id with no meta
        public List<IBlockProperty> Properties = [];
        public Dictionary<IBlockProperty, byte> PropertyLookup = [];
        public BlockStateContainer StateContainer = new();

        //physics
        public bool detectsCollision = false;
        public bool physicsSolid = false;
        public bool isFluid = false;
        public bool climbable = false;

        public float friction = 10.0f;
        public float wallFriction = 0.0f;
        public float bounce = 0.0f;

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

        //world and player interactions
        public virtual void OnInteract(Vector3i pos, ChunkManager world, BlockState state) { }
        public virtual void RandomTick(Vector3i pos, ChunkManager world, BlockState state) { }
        public virtual void ScheduledTick(Vector3i pos, ChunkManager world, BlockState state) { }
        public virtual void OnNeighborChanged(Vector3i pos, ChunkManager world, BlockState state) { }
        public virtual void OnPlaced(Vector3i pos, ChunkManager world, BlockState state) { }
        public virtual void OnRemoved(Vector3i pos, ChunkManager world, BlockState state) { }

        //block state stuff
        public virtual void PlaceBlockState(Vector3i globalPos, Vector3i hitNormal, BlockState thisBlock, ChunkManager world) { }
        public virtual void DebugState(BlockState state) { Console.Write("\n" + DefaultState.Name); }
        public bool HasProperty(IBlockProperty prop) => PropertyLookup.ContainsKey(prop);
        public virtual CollisionShape GetPredictedCollisionShape(Vector3 globalPos, Vector3 hitNormal, BlockState thisBlock, ChunkManager world)
        { return DefaultState.GetCollisionShape(); }

        //physics
        public virtual bool DetectsCollision(BlockState state) => detectsCollision; //detects collisions
        public virtual bool IsPhysicsSolid(BlockState state) => physicsSolid;   //cant walk past
        public virtual bool IsFluid(BlockState state) => isFluid;
        public virtual CollisionShape GetCollisionShape(BlockState state) => CollisionShapeData.Empty;
        public virtual bool Replaceable(BlockState blockState) => false;
        public virtual BlockPhysics GetBlockPhysics(BlockState state)
        {
            BlockPhysics physics = new()
            { friction = friction, bounce = bounce, wallFriction = wallFriction };
            return physics;
        }   
    }
}