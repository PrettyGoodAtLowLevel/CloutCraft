using CloutCraft.Blocks.Meshing;

namespace CloutCraft.Blocks
{
    //the core of the world, one block takes up a 1m^3 position
    public class Block
    {
        string name = "new block";
        bool isSolid = true;
        ushort ID = 0;
        public BlockTextureData textureData = new BlockTextureData();

        //default constructor
        public Block(string name, ushort id, bool isSolid, BlockTextureData textureData)
        {
            this.name = name;
            ID = id;
            this.isSolid = isSolid;
            this.textureData = textureData;

            if (this.isSolid)
            {
                this.textureData.GetTextureIndices();
            }
        }

        //getters
        public string GetBlockName() => name;
        public ushort GetBlockID() => ID;

        //setters
        public void SetID(ushort id)
        {
            ID = id;
        }
    }
}
