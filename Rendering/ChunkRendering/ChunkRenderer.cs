using CloutCraft.Rendering.GpuObjects;
using CloutCraft.World;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using System.Runtime.InteropServices;

namespace CloutCraft.Rendering.ChunkRendering
{
    //contains all data needed for an indirect global chunk renderer
    public class ChunkRenderer
    {
        //gl objects
        private readonly BlockVAO vao;
        public readonly ChunkMeshBuffer vertices;
        private readonly GlobalQuadEBO indices;
        public readonly BlockIndirectBuffer indirect;

        //creates gl objects and sets up attributes
        public ChunkRenderer(int maxBytes)
        {
            vao = new BlockVAO();
            vao.Create();
            vao.Bind();

            vertices = new ChunkMeshBuffer(maxBytes);
            indices = new GlobalQuadEBO(100_000);

            SetupAttributes();
            indirect = new BlockIndirectBuffer();
            BlockVAO.Unbind();
        }

        //tells vertex buffer how to process vertex data and binds index data
        public void SetupAttributes()
        {
            vao.Bind();
            vertices.Bind();
            indices.Bind();

            int stride = BlockVertex.GetSize();
            IntPtr xPosOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.x));
            IntPtr yPosOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.y));
            IntPtr zPosOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.z));
            IntPtr uvOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.texUV));
            IntPtr texIDOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.texID));
            IntPtr normalOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.normal));
            IntPtr lightOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.lightValue));

            //x position (2 bytes)
            BlockVAO.LinkAttrib(vertices, 0, 1, VertexAttribPointerType.UnsignedShort, false, stride, xPosOffset);

            //y position (2 bytes)
            BlockVAO.LinkAttrib(vertices, 1, 1, VertexAttribPointerType.UnsignedShort, false, stride, yPosOffset);

            //z position (2 bytes)
            BlockVAO.LinkAttrib(vertices, 2, 1, VertexAttribPointerType.UnsignedShort, false, stride, zPosOffset);

            //texUV (4 bytes)
            BlockVAO.LinkAttrib(vertices, 3, 2, VertexAttribPointerType.HalfFloat, false, stride, uvOffset);

            //texID (2 bytes)
            BlockVAO.LinkAttribInt(vertices, 4, 1, VertexAttribIntegerType.UnsignedShort, stride, texIDOffset);

            //normal (1 byte)
            BlockVAO.LinkAttribInt(vertices, 5, 1, VertexAttribIntegerType.UnsignedByte, stride, normalOffset);

            //light value (2 bytes)
            BlockVAO.LinkAttribInt(vertices, 6, 1, VertexAttribIntegerType.UnsignedShort, stride, lightOffset);

            BlockVAO.Unbind();
        }

        //adds a new subchunkmesh to the global vertex buffer and global chunk render
        public bool UploadSubChunk(CpuChunkMesh cpuMesh, out GPUMeshHandle handle)
        {
            cpuMesh.UploadMesh();
            return vertices.TryUpload(cpuMesh.vertices, out handle);
        }

        //frees the gpu memory of a subchunk mesh
        public void Free(ref GPUMeshHandle handle)
        {
            vertices.Free(ref handle);
        }

        //creates a draw command list and position buffer list for drawing all visible chunks of a certain render type
        public void BuildDrawList(IEnumerable<Chunk> visible, int count, Vector3d cameraPosition)
        {
            indirect.Begin(count);

            foreach (Chunk chunk in visible)
            {
                var gpuMesh = chunk.SolidHandle;

                if (!gpuMesh.Valid) continue;
                if (!chunk.cpuMesh.HasVertexData()) continue;

                Vector3d relativePosition = chunk.chunkMin - cameraPosition;
                Vector4 position = new Vector4((float)relativePosition.X, (float)relativePosition.Y, (float)relativePosition.Z, 1.0f);

                uint quads = (uint)(gpuMesh.VertexCount / 4);
                uint instance = (uint)indirect.CommandCount;

                DrawElementsIndirectCommand command = new DrawElementsIndirectCommand(quads * 6, gpuMesh.VertexOffset, instance);
                indirect.Add(command, position);
            }

            indirect.Upload();
        }

        //draws all chunks in one big "multi draw indirect" call
        public void Draw()
        {
            vao.Bind();
            indirect.Bind();
            GL.MultiDrawElementsIndirect(PrimitiveType.Triangles, DrawElementsType.UnsignedInt, IntPtr.Zero, indirect.CommandCount, Marshal.SizeOf<DrawElementsIndirectCommand>());
            BlockVAO.Unbind();
        }
    }
}