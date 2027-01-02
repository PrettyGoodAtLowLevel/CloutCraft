namespace CloutCraft.Rendering.ChunkRendering
{ 
    //holds mesh data temporarily on the cpu
    public class CpuChunkMesh
    {
        //mesh data
        public readonly List<BlockVertex> vertices = [];
        public uint IndexCount { get; private set; } = 0;
        public int VertexCount { get; private set; } = 0;

        //add a vertex safely to vertices
        public void AddChunkMeshData(BlockVertex v)
        {
            vertices.Add(v);
            VertexCount++;
        }

        public void UploadMesh() => VertexCount = vertices.Count;

        //get if has mesh
        public bool HasVertexData() => VertexCount > 0;

        //clear mesh and set capacity to 0
        public void ClearMesh()
        {
            vertices.Clear();
            if (vertices.Count == 0) vertices.Capacity = 0;
            IndexCount = 0;
        }
    }
}