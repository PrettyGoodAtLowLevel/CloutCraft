using CloutCraft.Blocks;
using CloutCraft.Blocks.BlockStates;
using CloutCraft.Rendering.ChunkRendering;
using OpenTK.Mathematics;

namespace CloutCraft.World
{
    //a 16^3 CHUNK of the world, containing block data and metadata
    public class Chunk
    {
        public const int CHUNK_SIZE = 16;

        //positioning
        public ChunkCoord chunkPosition;
        public Vector3d chunkMin;
        public Vector3d chunkMax;
        public Vector3i chunkPosInBlocks => new Vector3i(chunkPosition.X * CHUNK_SIZE, chunkPosition.Y * CHUNK_SIZE, chunkPosition.Z * CHUNK_SIZE);

        //block and light data
        public IBlockIndexStorage blockIndices;
        public BlockPalette palette;
        public ushort[] lightMap = new ushort[0];

        //mesh data
        public CpuChunkMesh cpuMesh;
        public GpuChunkMesh gpuMesh;

        //state tracking
        public volatile ChunkState state;
        private int stateInt;
        public volatile bool generatingTerrain = false;
        public volatile bool lighting = false;
        public volatile bool generatingMesh = false;

        //creates chunk and initializes stuff
        public Chunk(ChunkCoord coord)
        {
            cpuMesh = new CpuChunkMesh();
            gpuMesh = new GpuChunkMesh();

            palette = new BlockPalette();
            blockIndices = new ByteBlockStorage(0);
            chunkPosition = coord;

            chunkMin = new Vector3d(coord.X * 16, coord.Y * 16, coord.Z * 16);
            chunkMax = chunkMin + new Vector3d(CHUNK_SIZE, CHUNK_SIZE, CHUNK_SIZE);
        }

        //returns the block state at the given coordinates
        public BlockState GetBlockState(int x, int y, int z)
        {
            if (!PosValid(x, y, z) || !HasBlocks()) return new BlockState(0);

            int index = FlattenLocalCoord(x, y, z);
            int paletteIndex = blockIndices.Get(index);
            return palette.GetState(paletteIndex);
        }

        //allows to get a block state before chunk is fully generated
        public BlockState GetBlockStateUnsafe(int x, int y, int z)
        {
            if (!PosValid(x, y, z)) return new BlockState(0);

            int index = FlattenLocalCoord(x, y, z);
            int paletteIndex = blockIndices.Get(index);
            return palette.GetState(paletteIndex);
        }

        //sets a block state at the given coordinates, updating light sources and storage as needed
        public void SetBlockState(int x, int y, int z, BlockState state)
        {
            if (!PosValid(x, y, z) || !HasBlocks()) return;

            int index = FlattenLocalCoord(x, y, z);
            int paletteIndex = palette.GetOrAddIndex(state);

            //auto-upgrade to ushort
            if (paletteIndex > byte.MaxValue && blockIndices is ByteBlockStorage) UpgradeStorage();

            blockIndices.Set(index, paletteIndex);
        }

        //allows to modify the blockstate of a chunk before full generation
        public void SetBlockStateUnsafe(int x, int y, int z, BlockState state)
        {
            if (!PosValid(x,y,z)) return;

            int index = FlattenLocalCoord(x, y, z);
            int paletteIndex = palette.GetOrAddIndex(state);

            //auto-upgrade to ushort
            if (paletteIndex > byte.MaxValue && blockIndices is ByteBlockStorage) UpgradeStorage();

            blockIndices.Set(index, paletteIndex);
        }

        //really quick setblock, (like during density generation)
        public void SetBlockFast(int x, int y, int z, int paletteIndex)
        {
            int index = FlattenLocalCoord(x, y, z);
            blockIndices.Set(index, paletteIndex);
        }

        //gets the light value for a block, returns 0 if chunk is not fully generated or position is invalid
        public ushort GetLight(int x, int y, int z)
        {
            if (HasBlocks() == false || !PosValid(x, y, z)) return 0;
            return lightMap[FlattenLocalCoord(x,y,z)];
        }    

        //sets the block light value for a block, preserving the skylight values
        public void SetBlockLight(int x, int y, int z, Vector3i value)
        {
            if (HasBlocks() == false || !PosValid(x, y, z)) return;

            //preserve the upper 4 bits for skylight
            ushort current = lightMap[FlattenLocalCoord(x, y, z)];
            ushort preserved = (ushort)(current & 0xF000);

            //pack blocklight into the lower 12 bits
            ushort packed = (ushort)(value.X & 0xF |
            (value.Y & 0xF) << 4 | (value.Z & 0xF) << 8);

            lightMap[FlattenLocalCoord(x, y, z)] = (ushort)(preserved | packed);
        }

        //sets the skylight value for a block, preserving the block light values
        public void SetSkyLight(int x, int y, int z, int value, bool notSafe = false)
        {
            if ((HasBlocks() == false && !notSafe) || !PosValid(x, y, z)) return;

            //read the current light value
            ushort current = lightMap[FlattenLocalCoord(x, y, z)];

            //rreserve the lower 12 bits of block lights
            ushort preservedBlockLight = (ushort)(current & 0x0FFF);
            ushort newSkyLight = (ushort)((value & 0xF) << 12);

            //combine preserved block light with new sky light
            lightMap[FlattenLocalCoord(x, y, z)] = (ushort)(preservedBlockLight | newSkyLight);
        }

        //flattens 3d coordinates to 1d index
        public static int FlattenLocalCoord(int x, int y, int z)
        {
            return x + CHUNK_SIZE * (y + CHUNK_SIZE * z);
        }

        //change index data to support more block states
        private void UpgradeStorage()
        {
            var oldStorage = (ByteBlockStorage)blockIndices;
            var newStorage = new UShortBlockStorage(oldStorage.Length);

            for (int i = 0; i < oldStorage.Length; i++) newStorage.Set(i, oldStorage.Get(i));
            blockIndices = newStorage;
        }

        //gets the current state of the chunk
        public ChunkState GetState()
        {
            return state;
        }

        //atomically modifies the state of the chunk, ignores if chunk is deleted
        public void SetState(ChunkState state)
        {
            if (this.state == ChunkState.Deleted) return;
            Interlocked.Exchange(ref stateInt, (int)state);
            this.state = (ChunkState)Volatile.Read(ref stateInt);
        }

        //checks if the chunk has blocks or not
        public bool HasBlocks()
        {
            return state != ChunkState.Empty && state != ChunkState.Deleted;
        }

        //checks if the block lighting algorithm has run on this chunk
        public bool Lit()
        {
            return state != ChunkState.Empty && state != ChunkState.Deleted && state != ChunkState.Terrain_Set;
        }

        //checks if the chunk has a mesh or not
        public bool HasMesh()
        {
            return state == ChunkState.Mesh_Built || state == ChunkState.Render_Ready;
        }

        //checks if the chunk is currently running an operation
        public bool Working()
        {
            return generatingTerrain || generatingMesh || lighting;
        }

        //checks if the chunk is deleted or not
        public bool Deleted()
        {
            return state == ChunkState.Deleted;
        }

        //checks if a chunk can currently be modified from player
        public bool Remeshable()
        {
            return state == ChunkState.Render_Ready;
        }

        //helpers
        public static bool PosValid(int x, int y, int z)
        {
            return x >= 0 && x < CHUNK_SIZE
            && z >= 0 && z < CHUNK_SIZE
            && y >= 0 && y < CHUNK_SIZE;
        }

    }
}