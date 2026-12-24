using CloutCraft.Blocks;
using CloutCraft.Utils;
using FastNoiseLiteRef;

namespace CloutCraft.World.Generation
{
    //helper class for generating chunks, currently only generates flat chunks
    public static class ChunkGenerator
    {
        static FastNoiseLite noise = new FastNoiseLite();
        static FastNoiseLite dampingNoise = new FastNoiseLite();

        //initalizes noise values
        static ChunkGenerator()
        {
            noise.SetFrequency(0.005f);
            noise.SetFractalType(FastNoiseLite.FractalType.FBm);
            noise.SetFractalOctaves(3);
            dampingNoise.SetFrequency(0.0025f);
        }

        //creates chunk blocks using 3d noise
        public static void GenerateChunk(Chunk chunk)
        {
            const int CHUNK_SIZE = Chunk.CHUNK_SIZE;

            ushort AirID = BlockRegistry.GetBlockID("air");
            ushort StoneID = BlockRegistry.GetBlockID("stone");
            ushort DirtID = BlockRegistry.GetBlockID("dirt");
            ushort GrassBlockID = BlockRegistry.GetBlockID("grass block");

            chunk.blockArray = new byte[CHUNK_SIZE * CHUNK_SIZE * CHUNK_SIZE];

            for (int x = 0; x < CHUNK_SIZE; x++)
            {
                for (int z = 0; z < CHUNK_SIZE; z++)
                {
                    int globalX = chunk.chunkPosInBlocks.X + x;
                    int globalZ = chunk.chunkPosInBlocks.Z + z;

                    float dampNoise = noise.GetNoise(globalX, globalZ);
                    float normalizedDamp = (dampNoise + 1f) / 2f;

                    float maxHeight = VoxelMath.Lerp(0, 400, normalizedDamp);
                    float minHeight =  -10f;

                    for (int y = 0; y < CHUNK_SIZE; y++)
                    {
                        int globalY = chunk.chunkPosInBlocks.Y + y;

                        float noiseValue = noise.GetNoise(globalX, globalY, globalZ);

                        //0 at minHeight, 1 at maxHeight
                        float heightFactor = (globalY - minHeight) / (maxHeight - minHeight);
                        heightFactor *= 2;
                        //positive bias at bottom, negative bias at top
                        float densityBias = VoxelMath.Lerp(1f, -1f, heightFactor);

                        float density = noiseValue + densityBias;
                        int id = density > 0f ? StoneID : AirID;

                        chunk.SetBlockUnsafe(x, y, z, (byte)id);
                    }
                }
            }
        }
    }
}
