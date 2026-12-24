using CloutCraft.Blocks;
using CloutCraft.Rendering.ChunkRendering;
using OpenTK.Mathematics;

namespace CloutCraft.World
{
    //a 16^3 CHUNK of the world, containing block data and metadata
    public class Chunk
    {
        public const int CHUNK_SIZE = 16;

        public ChunkCoord chunkPosition;
        public Vector3d chunkMin;
        public Vector3d chunkMax;
        public Vector3i chunkPosInBlocks => new Vector3i(chunkPosition.X * CHUNK_SIZE, chunkPosition.Y * CHUNK_SIZE, chunkPosition.Z * CHUNK_SIZE);

        public byte[] blockArray = new byte[0];
        public CpuChunkMesh cpuMesh;
        public GpuChunkMesh gpuMesh;

        public volatile ChunkState state;
        private int stateInt;
        public volatile bool generatingTerrain = false;
        public volatile bool generatingMesh = false;

        //creates chunk and initializes stuff
        public Chunk(ChunkCoord coord)
        {
            cpuMesh = new CpuChunkMesh();
            gpuMesh = new GpuChunkMesh();

            chunkPosition = coord;

            chunkMin = new Vector3d(coord.X * 16, coord.Y * 16, coord.Z * 16);
            chunkMax = chunkMin + new Vector3d(CHUNK_SIZE, CHUNK_SIZE, CHUNK_SIZE);
        }

        //tries to get a block from the chunk, air if none is found
        public Block GetBlock(int x, int y, int z)
        {
            const int INVALID_ID = 0;

            if ((x < 0 || x >= CHUNK_SIZE || y < 0 || y >= CHUNK_SIZE || z < 0 || z >= CHUNK_SIZE)
                || !HasBlocks())
                return BlockRegistry.GetBlock(INVALID_ID);

            int index = x + (y * CHUNK_SIZE) + (z * CHUNK_SIZE * CHUNK_SIZE);
            byte blockID = blockArray[index];

            return BlockRegistry.GetBlock(blockID);
        }

        //ties to edit a block from the chunk, returns if not valid to modify
        public void SetBlock(int x, int y, int z, byte blockID)
        {
            if ((x < 0 || x >= CHUNK_SIZE || y < 0 || y >= CHUNK_SIZE || z < 0 || z >= CHUNK_SIZE)
            || !HasBlocks())
                return;

            int index = x + (y * CHUNK_SIZE) + (z * CHUNK_SIZE * CHUNK_SIZE);
            blockArray[index] = blockID;
        }

        //sets a block in a chunk without checking if chunk has blocks or not
        public void SetBlockUnsafe(int x, int y, int z, byte blockID)
        {
            if (x < 0 || x >= CHUNK_SIZE || y < 0 || y >= CHUNK_SIZE || z < 0 || z >= CHUNK_SIZE)
                return;

            int index = x + (y * CHUNK_SIZE) + (z * CHUNK_SIZE * CHUNK_SIZE);
            blockArray[index] = blockID;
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

        //checks if the chunk has a mesh or not
        public bool HasMesh()
        {
            return state == ChunkState.Mesh_Built || state == ChunkState.Render_Ready;
        }

        //checks if the chunk is currently running an operation
        public bool Working()
        {
            return generatingTerrain || generatingMesh;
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
    }
}
