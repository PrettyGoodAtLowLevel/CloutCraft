namespace CloutCraft.World.Creation.Meshing
{
    //manages uploading chunks into the gpu
    public static class ChunkUploader
    {
        //uploads the chunks mesh data to the GPU
        public static void UploadChunkToGPU(Chunk chunk)
        {
            chunk.gpuMesh.SetupMesh(chunk.cpuMesh.vertices, chunk.cpuMesh.indices);
            chunk.cpuMesh.ClearMesh();
        }
    }
}