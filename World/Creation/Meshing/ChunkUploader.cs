using CloutCraft.Rendering;

namespace CloutCraft.World.Creation.Meshing
{
    //manages uploading chunks into the gpu
    public static class ChunkUploader
    {
        //uploads the chunks mesh data to the GPU
        public static void UploadChunkToGPU(Chunk chunk)
        {
            if (chunk.buildCount != 0) Renderer.FreeChunk(chunk);
            chunk.cpuMesh.UploadMesh();
            Renderer.AddChunk(chunk);

            chunk.buildCount++;
            chunk.cpuMesh.ClearMesh();
        }
    }
}