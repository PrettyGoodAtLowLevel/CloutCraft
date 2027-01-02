using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Blocks.BlockStates;
using CloutCraft.Utils;
using FastNoiseLiteRef;

namespace CloutCraft.World.Creation.TerrainGeneration
{
    //helper class for generating chunks, currently only generates flat chunks
    public static class ChunkGenerator
    {
        static FastNoiseLite noise = new FastNoiseLite();
        static FastNoiseLite dampingNoise = new FastNoiseLite();

        //initalizes noise values
        static ChunkGenerator()
        {
            int seed = Random.Shared.Next(int.MaxValue);
            noise.SetSeed(seed);
            dampingNoise.SetSeed(seed/30);

            noise.SetFrequency(0.005f);
            noise.SetFractalType(FastNoiseLite.FractalType.Ridged);
            noise.SetFractalOctaves(2);

            dampingNoise.SetFrequency(0.0025f);
        }

        //creates chunk blocks using 3d noise
        public static void GenerateChunk(Chunk chunk)
        {
            const int CHUNK_SIZE = Chunk.CHUNK_SIZE;          

            chunk.blockIndices = new ByteBlockStorage(CHUNK_SIZE * CHUNK_SIZE * CHUNK_SIZE);
            int airIndex = chunk.palette.GetOrAddIndex(BlockRegistry.GetBlock("air").DefaultState);
            int stoneIndex = chunk.palette.GetOrAddIndex(BlockRegistry.GetBlock("stone").DefaultState);

            for (int x = 0; x < CHUNK_SIZE; x++)
            {
                for (int z = 0; z < CHUNK_SIZE; z++)
                {
                    int globalX = chunk.chunkPosInBlocks.X + x;
                    int globalZ = chunk.chunkPosInBlocks.Z + z;

                    float dampNoise = dampingNoise.GetNoise(globalX, globalZ);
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

                        int index = density > 0f ? stoneIndex : airIndex;
                        if (index == stoneIndex) chunk.isAllAir = false;
                        chunk.SetBlockFast(x, y, z, index);
                    }
                }
            }

            InitLightMap(chunk);
        }

        //initalizes all lightmap values for the chunk
        public static void InitLightMap(Chunk chunk)
        {
            const int CHUNK_SIZE = Chunk.CHUNK_SIZE;

            //const int sky0 = 0;
            const ushort sky15 = 0 & 0xF | (0 & 0xF) << 4 | (0 & 0xF) << 8 | (15 & 0xF) << 12;

            chunk.lightMap = new ushort[CHUNK_SIZE * CHUNK_SIZE * CHUNK_SIZE];
            for (int x = 0; x < CHUNK_SIZE; x++)
            {
                for (int z = 0; z < CHUNK_SIZE; z++)
                {
                    for (int y = 0; y < CHUNK_SIZE; y++)
                    {
                        chunk.lightMap[Chunk.FlattenLocalCoord(x, y, z)] = sky15;
                    }
                }
            }                    
        }
    }
}