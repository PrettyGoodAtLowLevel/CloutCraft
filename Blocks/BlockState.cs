using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Blocks.BlockStates;
using CloutCraft.Blocks.Meshing;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.World;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks
{
    //block states use a property system to encode their values
    //values can be stuff like "facing:north", "powered:true"
    //these values can then be encoded to metadata so it is compact and memory effiecent
    public readonly struct BlockState
    {
        //the id in the global block array
        public readonly ushort BlockID;

        //up to 16 bits of custom data
        public readonly ushort MetaData; 

        //default constructor
        public BlockState(ushort id, ushort metadata = 0)
        {
            BlockID = id;
            MetaData = metadata;
        }

        //internal block data
        public string Name => GetBlock.GetBlockName();
        public Block GetBlock => BlockRegistry.GetBlock(BlockID);
        public bool HasBlockEntity => GetBlock.HasBlockEntity;
        public BlockShape BlockShape => GetBlock.BlockShape;

        //interatcions
        public void OnInteract(Vector3i pos, ChunkManager world) => GetBlock.OnInteract(pos, world, this);
        public void ScheduledTick(Vector3i pos, ChunkManager world) => GetBlock.ScheduledTick(pos, world, this);
        public void RandomTick(Vector3i pos, ChunkManager world) => GetBlock.RandomTick(pos, world, this);
        public void OnNeighborChanged(Vector3i pos, ChunkManager world) => GetBlock.OnNeighborChanged(pos, world, this);
        public void OnPlaced(Vector3i pos, ChunkManager world) => GetBlock.OnPlaced(pos, world, this);
        public void OnRemove(Vector3i pos, ChunkManager world) => GetBlock.OnRemoved(pos, world, this);

        //state data
        public void DebugState() => GetBlock.DebugState(this);
        public T GetProperty<T>(IBlockProperty<T> property) => property.Decode(MetaData);
        public bool SameBlock(BlockState block) => BlockID == block.BlockID;

        //lighting
        public bool IsLightSource => GetBlock.IsLightSource(this);
        public bool LightPassable => GetBlock.IsLightPassable(this);
        public Vector3i LightLevel => GetBlock.GetLightSourceLevel(this);
        public int SkyLightAttenuation => GetBlock.GetSkyLightAttenuation(this);
        public bool AOSolid => GetBlock.AOSolid(this);

        //physics
        public bool Replaceable => GetBlock.Replaceable(this);
        public bool DetectsCollision => GetBlock.DetectsCollision(this);
        public bool IsPhysicsSolid => GetBlock.IsPhysicsSolid(this);
        public bool IsFluid => GetBlock.IsFluid(this);
        public CollisionShape GetCollisionShape() => GetBlock.GetCollisionShape(this);
        public BlockPhysics GetBlockPhysics() => GetBlock.GetBlockPhysics(this);

        //hashing
        public override bool Equals(object? obj) => obj is BlockState other && BlockID == other.BlockID && MetaData == other.MetaData;       
        public override int GetHashCode() => HashCode.Combine(BlockID, MetaData);       
        public static bool operator ==(BlockState left, BlockState right) => left.BlockID == right.BlockID && left.MetaData == right.MetaData;       
        public static bool operator !=(BlockState left, BlockState right) => !(left == right);       
    }
}