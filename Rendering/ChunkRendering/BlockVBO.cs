using OpenTK.Graphics.OpenGL4;
using System.Runtime.InteropServices;

namespace CloutCraft.Rendering.ChunkRendering
{
    //holds vertex data on the gpu
    public class BlockVBO
    {
        public int ID { get; private set; }
        public int Capacity { get; private set; }

        public BlockVBO() { ID = 0; }

        //creates empty vertex data
        public void CreateEmpty(int sizeInBytes, BufferUsageHint usage = BufferUsageHint.DynamicDraw)
        {
            ID = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, ID);
            GL.BufferData(BufferTarget.ArrayBuffer, sizeInBytes, IntPtr.Zero, usage);
            Capacity = sizeInBytes;
        }

        //uploads vertex data to gpu
        public void SubData<T>(int offsetInBytes, T[] data) where T : struct
        {
            int sizeInBytes = Marshal.SizeOf<T>() * data.Length;
            if (offsetInBytes + sizeInBytes > Capacity)
                throw new InvalidOperationException("Data upload exceeds VBO capacity!");

            GL.BindBuffer(BufferTarget.ArrayBuffer, ID);
            GL.BufferSubData(BufferTarget.ArrayBuffer, (IntPtr)offsetInBytes, sizeInBytes, data);
        }

        //sets this vbo as active block vbo
        public void Bind() => GL.BindBuffer(BufferTarget.ArrayBuffer, ID);

        //sets active vertex memory as none
        public static void Unbind() => GL.BindBuffer(BufferTarget.ArrayBuffer, 0);

        //deletes active vertex memory
        public void Delete()
        {
            if (ID != 0)
            {
                GL.DeleteBuffer(ID);
                ID = 0;
            }
        }
    }
}
