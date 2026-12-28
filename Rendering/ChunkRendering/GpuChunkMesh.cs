using CloutCraft.Rendering.GpuObjects;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using System.Runtime.InteropServices;

namespace CloutCraft.Rendering.ChunkRendering
{
    //chunk on the gpu mesh
    public class GpuChunkMesh
    {
        //gl objects
        private readonly BlockVAO vao;
        private readonly BlockVBO vbo;
        private readonly EBO ebo;

        //mesh stats
        private uint indexSize = 0;
        private uint vertexCount = 0;

        //initialize everything
        public GpuChunkMesh()
        {
            vao = new BlockVAO();
            vbo = new BlockVBO();
            ebo = new EBO();
        }

        //send mesh data to gpu
        public void SetupMesh(List<BlockVertex> vertices, List<uint> indices)
        {         
            if (vertices.Count == vertexCount && vertices.Count == 0)
            {
                return; //dont update if empty
            }
            vertexCount = (uint)vertices.Count;

            //delete gl objects if already created
            Delete();

            vao.Create();
            vao.Bind();

            vbo.CreateEmpty(vertices.Count * BlockVertex.GetSize());
            vbo.SubData(0, vertices.ToArray());
            ebo.Create();
            ebo.BufferData(indices.ToArray());

            int stride = BlockVertex.GetSize();
            IntPtr xPosOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.x));
            IntPtr yPosOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.y));
            IntPtr zPosOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.z));
            IntPtr uvOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.texUV));
            IntPtr texIDOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.texID));
            IntPtr normalOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.normal));
            IntPtr lightOffset = Marshal.OffsetOf<BlockVertex>(nameof(BlockVertex.lightValue));

            //x position (2 bytes)
            BlockVAO.LinkAttrib(vbo, 0, 1, VertexAttribPointerType.UnsignedShort, false, stride, xPosOffset);

            //y position (2 bytes)
            BlockVAO.LinkAttrib(vbo, 1, 1, VertexAttribPointerType.UnsignedShort, false, stride, yPosOffset);

            //z position (2 bytes)
            BlockVAO.LinkAttrib(vbo, 2, 1, VertexAttribPointerType.UnsignedShort, false, stride, zPosOffset);

            //texUV (4 bytes)
            BlockVAO.LinkAttrib(vbo, 3, 2, VertexAttribPointerType.HalfFloat, false, stride, uvOffset);

            //texID (2 bytes)
            BlockVAO.LinkAttribInt(vbo, 4, 1, VertexAttribIntegerType.UnsignedShort, stride, texIDOffset);

            //normal (1 byte)
            BlockVAO.LinkAttribInt(vbo, 5, 1, VertexAttribIntegerType.UnsignedByte, stride, normalOffset);

            //light value (2 bytes)
            BlockVAO.LinkAttribInt(vbo, 6, 1, VertexAttribIntegerType.UnsignedShort, stride, lightOffset);

            BlockVAO.Unbind();
            BlockVBO.Unbind();
            EBO.Unbind();
            indexSize = (uint)indices.Count;
        }

        //clear mesh and rebuild as empty
        public void ClearMesh()
        {
            indexSize = 0;
            vertexCount = 0;
        }

        //clear gl objects
        public void Delete()
        {
            vao.Delete();
            vbo.Delete();
            ebo.Delete();
        }

        //get if has mesh
        public bool HasMesh()
        {
            return vertexCount > 0;
        }

        //draw with shader
        public void Draw(Shader shader, Vector3d position, Vector3d camPosition)
        {
            if (!HasMesh()) return;
            shader.Activate();

            //set uniform model matrix for vshader
            Vector3d relativePosition = position - camPosition;
            Matrix4 modelMat = Matrix4.CreateTranslation((Vector3)relativePosition);
            GL.UniformMatrix4(GL.GetUniformLocation(shader.ID, "model"), false, ref modelMat);

            //bind vertex data and textures
            vao.Bind();

            //draw
            GL.DrawElements(PrimitiveType.Triangles, (int)indexSize, DrawElementsType.UnsignedInt, IntPtr.Zero);
            BlockVAO.Unbind();
        }
    }
}