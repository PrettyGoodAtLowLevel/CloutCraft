using CloutCraft.Rendering.GpuObjects;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using System.Runtime.InteropServices;

namespace CloutCraft.Rendering.ChunkRendering
{
    public class BlockIndirectBuffer
    {
        private readonly int buffer;
        private readonly int positionBuffer;

        private DrawElementsIndirectCommand[] commands = [];
        private Vector4[] positions = [];

        private int capacity = 0;
        private int commandCount = 0;

        private static readonly int CommandSize = Marshal.SizeOf<DrawElementsIndirectCommand>();
        private static readonly int PositionSize = Marshal.SizeOf<Vector4>();

        public int CommandCount => commandCount;

        public BlockIndirectBuffer()
        {
            buffer = GL.GenBuffer();
            positionBuffer = GL.GenBuffer();
        }

        private void EnsureCapacity(int required)
        {
            if (required <= capacity) return;

            int newCapacity = Math.Max(256, capacity);
            while (newCapacity < required) newCapacity *= 2;

            Array.Resize(ref commands, newCapacity);
            Array.Resize(ref positions, newCapacity);

            capacity = newCapacity;

            //allocate GPU storage only when growing
            GL.BindBuffer(BufferTarget.DrawIndirectBuffer, buffer);
            GL.BufferData(BufferTarget.DrawIndirectBuffer, capacity * CommandSize, IntPtr.Zero, BufferUsageHint.DynamicDraw);

            GL.BindBuffer(BufferTarget.ShaderStorageBuffer, positionBuffer);
            GL.BufferData(BufferTarget.ShaderStorageBuffer, capacity * PositionSize, IntPtr.Zero, BufferUsageHint.DynamicDraw);
        }

        public void Begin(int expectedCount)
        {
            EnsureCapacity(expectedCount);
            commandCount = 0;
        }

        public void Add(DrawElementsIndirectCommand command, Vector4 position)
        {
            EnsureCapacity(commandCount + 1);

            commands[commandCount] = command;
            positions[commandCount] = position;

            commandCount++;
        }

        public void Upload()
        {
            if (commandCount == 0) return;

            GL.BindBuffer(BufferTarget.DrawIndirectBuffer, buffer);
            GL.BufferSubData(BufferTarget.DrawIndirectBuffer, IntPtr.Zero, commandCount * CommandSize, commands);

            GL.BindBuffer(BufferTarget.ShaderStorageBuffer, positionBuffer);
            GL.BufferSubData(BufferTarget.ShaderStorageBuffer, IntPtr.Zero, commandCount * PositionSize, positions);

            GL.BindBufferBase(BufferRangeTarget.ShaderStorageBuffer, SSBOData.BlockPositionSSBO, positionBuffer);
            GL.BindBuffer(BufferTarget.ShaderStorageBuffer, 0);
        }

        public void Bind()
        {
            GL.BindBuffer(BufferTarget.DrawIndirectBuffer, buffer);
            GL.BindBufferBase(BufferRangeTarget.ShaderStorageBuffer, SSBOData.BlockPositionSSBO, positionBuffer);
        }
    }
}
