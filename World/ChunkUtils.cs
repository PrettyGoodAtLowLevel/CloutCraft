using CloutCraft.Blocks;

namespace CloutCraft.World
{
    //represents a chunk position
    public struct ChunkCoord : IEquatable<ChunkCoord>
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Z { get; set; }

        public ChunkCoord(int x, int y, int z)
        {
            X = x; Y = y; Z = z;
        }

        public static bool operator ==(ChunkCoord one, ChunkCoord other)
        {
            return one.X == other.X && one.Y == other.Y && one.Z == other.Z;
        }

        public static bool operator !=(ChunkCoord one, ChunkCoord other)
        {
            return !(one == other);
        }

        //hashing
        public readonly override bool Equals(object? obj)
        {
            return obj is ChunkCoord other && Equals(other);
        }

        public readonly bool Equals(ChunkCoord other)
        {
            return this == other;
        }

        public readonly override int GetHashCode()
        {
            unchecked //allows wraparound on overflow
            {
                int hash = 17;
                hash = hash * 31 + X;
                hash = hash * 31 + Y;
                hash = hash * 31 + Z;
                return hash;
            }
        }

        public override readonly string ToString()
        {
            return $"X: {X}, Y: {Y} Z: {Z}";
        }
    }

    //represents a region position
    public struct RegionCoord : IEquatable<RegionCoord>
    {
        public int X { get; private set; }
        public int Y { get; private set; }
        public int Z { get; private set; }

        public RegionCoord(int x, int y, int z)
        {
            X = x; Y = y; Z = z;
        }

        public static bool operator ==(RegionCoord one, RegionCoord other)
        {
            return one.X == other.X && one.Y == other.Y && one.Z == other.Z;
        }

        public static bool operator !=(RegionCoord one, RegionCoord other)
        {
            return !(one == other);
        }

        public override readonly string ToString()
        {
            return $"X: {X}, Z: {Z}";
        }

        //hashing
        public readonly override bool Equals(object? obj)
        {
            return obj is RegionCoord other && Equals(other);
        }

        public readonly bool Equals(RegionCoord other)
        {
            return this == other;
        }

        public readonly override int GetHashCode()
        {
            unchecked //allows wraparound on overflow
            {
                int hash = 17;
                hash = hash * 31 + X;
                hash = hash * 31 + Y;
                hash = hash * 31 + Z;
                return hash;
            }
        }
    }

    //represents a chunks generation state
    public enum ChunkState
    {
        Empty,
        Terrain_Set,
        Lit,
        Mesh_Built,
        Render_Ready,
        Deleted
    }

    //holds chunk neighbors, initialize once, pass refrence around during whole mesh operation
    public class ChunkSectionNeighbors
    {
        public Chunk center;
        public Chunk? leftC, rightC, frontC, backC;
        public Chunk? topC, bottomC;

        public Chunk?[] neighbors => [leftC, rightC, frontC, backC, topC, bottomC];

        public ChunkSectionNeighbors(Chunk center)
        {
            this.center = center;
        }

        //checks if the chunk is modifyable
        public bool CenterModifyable()
        {
            foreach (var neighbor in neighbors)
            {
                if (neighbor == null) return false;
                if (neighbor.Remeshable() == false) return false;
            }
            return center.Remeshable();
        }

        //gets a block from the center chunk or its neighbors
        public BlockState GetBlock(int x, int y, int z)
        {
            const int CHUNK_SIZE = Chunk.CHUNK_SIZE;

            Chunk? chunk = center;

            //get neighboring chunk if outside center bounds
            if (x < 0)
            {
                chunk = leftC;
                x += CHUNK_SIZE;
            }
            else if (x >= CHUNK_SIZE)
            {
                chunk = rightC;
                x -= CHUNK_SIZE;
            }
            else if (y < 0)
            {
                chunk = bottomC;
                y += CHUNK_SIZE;
            }
            else if (y >= CHUNK_SIZE)
            {
                chunk = topC;
                y -= CHUNK_SIZE;
            }
            else if (z < 0)
            {
                chunk = backC;
                z += CHUNK_SIZE;
            }
            else if (z >= CHUNK_SIZE)
            {
                chunk = frontC;
                z -= CHUNK_SIZE;
            }

            //treat missing or ungenerated chunks as air
            if (chunk == null || !chunk.HasBlocks())
                return new BlockState(0);

            return chunk.GetBlockState(x, y, z);
        }

        //gets lighting data safely from a chunk neighbor
        public ushort GetLight(int x, int y, int z)
        {
            const int CHUNK_SIZE = Chunk.CHUNK_SIZE;

            Chunk? chunk = center;

            //get neighboring chunk if outside center bounds
            if (x < 0)
            {
                chunk = leftC;
                x += CHUNK_SIZE;
            }
            else if (x >= CHUNK_SIZE)
            {
                chunk = rightC;
                x -= CHUNK_SIZE;
            }
            else if (y < 0)
            {
                chunk = bottomC;
                y += CHUNK_SIZE;
            }
            else if (y >= CHUNK_SIZE)
            {
                chunk = topC;
                y -= CHUNK_SIZE;
            }
            else if (z < 0)
            {
                chunk = backC;
                z += CHUNK_SIZE;
            }
            else if (z >= CHUNK_SIZE)
            {
                chunk = frontC;
                z -= CHUNK_SIZE;
            }

            //treat missing or ungenerated chunks as air
            if (chunk == null || !chunk.HasBlocks())
                return 0;

            return chunk.GetLight(x, y, z);
        }
    }
}