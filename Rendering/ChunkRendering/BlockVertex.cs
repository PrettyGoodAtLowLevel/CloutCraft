using OpenTK.Mathematics;
using System.Runtime.InteropServices;

namespace CloutCraft.Rendering.ChunkRendering
{
    //base vertex settings for blocks
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BlockVertex
    {
        //assumes in local chunk coordinates
        public BlockVertex(Vector3 pos, Vector2 texUV, ushort texID = 0, byte normal = 0, ushort lightValue = 0)
        {
            x = EncodeToShort(pos.X);
            y = EncodeToShort(pos.Y);
            z = EncodeToShort(pos.Z);

            this.texUV = new Vector2h(texUV);
            this.texID = texID;
            this.normal = normal;

            this.lightValue = lightValue;
        }

        //byte location = 0
        public ushort x;
        public ushort y;
        public ushort z;

        //byte location = 6    
        public Vector2h texUV; //since only 0-1 coords, half precision float works fine

        //byte location = 10
        public ushort texID = 0;

        //byte location 12
        public byte normal;

        //byte location 13
        public ushort lightValue;

        //always updates when adding new vertex properties
        public static int GetSize()
        {
            return Marshal.SizeOf<BlockVertex>();
        }

        //converts float values from 0-chunksize to shorts, which are then converted again in the shader
        static ushort EncodeToShort(float value, float chunkSize = 16)
        {
            //normalize [0, chunkSize) -> [0, 1)
            float normalized = value / chunkSize;
            //scale to short range
            return (ushort)(normalized * ushort.MaxValue);
        }
    }
}