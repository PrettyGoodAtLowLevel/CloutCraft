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

        //lighting
        public bool isLightSource = false;
        public bool blocksLight = false;
        public Vector3i blockLightLevel = Vector3i.Zero;
        public int skyLightAttenuation = 15;

        //globals
        public static readonly BlockState AIR;
        static Block() { AIR = new BlockState(0); }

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
        public virtual bool RequiresRandomTicks => false;
        public virtual bool HasBlockEntity => false;
        public virtual BlockEntity CreateBlockEntity(BlockState state, Vector3i globalPosition) { throw new InvalidOperationException(); }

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

        //lighting
        public virtual bool IsLightSource(BlockState state) => isLightSource;
        public virtual bool IsLightPassable(BlockState state) => !blocksLight;
        public virtual Vector3i GetLightSourceLevel(BlockState state) => blockLightLevel;
        public virtual int GetSkyLightAttenuation(BlockState state) => skyLightAttenuation;
        public virtual bool AOSolid(BlockState state) => false;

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