using OpenTK.Graphics.OpenGL4;

namespace CloutCraft.Rendering.ChunkRendering
{
    //holds attributes of a block of vertex memory
    public class BlockVAO
    {
        private int ID = 0;
        public BlockVAO() { ID = 0; }

        public void Create() => ID = GL.GenVertexArray();

        //float attribute (vec2/vec3...)
        public static void LinkAttrib(ChunkMeshBuffer vbo, int layout, int numComponents, VertexAttribPointerType type, bool normalize, int stride, IntPtr offset)
        {
            vbo.Bind();
            //use the IntPtr overload so offset is interpreted as a byte offset, not a pointer value accidentally.
            GL.VertexAttribPointer(layout, numComponents, type, normalize, stride, offset);
            GL.EnableVertexAttribArray(layout);
            BlockVBO.Unbind();
        }

        //integer attribute
        public static void LinkAttribInt(ChunkMeshBuffer vbo, int layout, int numComponents, VertexAttribIntegerType type, int stride, IntPtr offset)
        {
            vbo.Bind();
            GL.VertexAttribIPointer(layout, numComponents, type, stride, offset);
            GL.EnableVertexAttribArray(layout);
            BlockVBO.Unbind();
        }

        //sets current as active vao
        public void Bind() => GL.BindVertexArray(ID);

        //sets active vao to none
        public static void Unbind() => GL.BindVertexArray(0);

        //deletes gpu memory of this vao
        public void Delete()
        {
            if (ID != 0)
            {
                GL.DeleteVertexArray(ID);
                ID = 0;
            }
        }
    }
}
