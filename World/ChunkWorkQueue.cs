namespace CloutCraft.World
{
    //thread safe helper class for managing the queueing of chunks
    public sealed class ChunkWorkQueue
    {
        private readonly object queueLock = new();

        private PriorityQueue<ChunkCoord, long> queue = new();
        private readonly HashSet<ChunkCoord> pending = new();

        //get active amount of queued chunks that are not stale
        public int Count
        {
            get
            {
                lock (queueLock)
                    return pending.Count;
            }
        }

        //enqueues a new coordinate into the queue
        public void Enqueue(ChunkCoord coord, ChunkCoord playerChunk)
        {
            lock (queueLock)
            {
                if (!pending.Add(coord))
                    return;

                long priority = GetPriority(coord, playerChunk);
                queue.Enqueue(coord, priority);
            }
        }

        //dequeues a new coordinate into the queue
        public bool TryDequeue(out ChunkCoord coord)
        {
            lock (queueLock)
            {
                while (queue.TryDequeue(out coord, out _))
                {
                    if (pending.Remove(coord))
                        return true;
                }

                coord = default;
                return false;
            }
        }

        //reorganizes the queue to be closest to player
        public void Reprioritize(ChunkCoord playerChunk)
        {
            lock (queueLock)
            {
                var newQueue = new PriorityQueue<ChunkCoord, long>();

                foreach (var coord in pending)
                {
                    long priority = GetPriority(coord, playerChunk);
                    newQueue.Enqueue(coord, priority);
                }

                queue = newQueue;
            }
        }

        //removes a coordinate from the queue
        public void Remove(ChunkCoord coord)
        {
            lock (queueLock)
                pending.Remove(coord);
        }

        //gets how close the coordinate is to the player with squared distance
        private static long GetPriority(ChunkCoord coord, ChunkCoord player)
        {
            long dx = (long)coord.X - player.X;
            long dy = (long)coord.Y - player.Y;
            long dz = (long)coord.Z - player.Z;

            return dx * dx + dy * dy + dz * dz;
        }
    }
}
