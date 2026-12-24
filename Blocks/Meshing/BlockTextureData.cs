using CloutCraft.Rendering.ChunkRendering;

namespace CloutCraft.Blocks.Meshing
{
    //reperesents the textures of a block for meshing
    public struct BlockTextureData
    {
        public string topTexture = "";
        public string bottomTexture = "";

        public string frontTexture = "";
        public string backTexture = "";

        public string leftTexture = "";
        public string rightTexture = "";

        public int topTexIndex = 0;
        public int bottomTexIndex = 0;
        public int frontTexIndex = 0;
        public int backTexIndex = 0;
        public int leftTexIndex = 0;
        public int rightTexIndex = 0;

        public BlockTextureData()
        {
        }

        //one texture block
        public BlockTextureData(string texture)
        {
            topTexture = texture;
            bottomTexture = texture;
            frontTexture = texture;
            backTexture = texture;
            leftTexture = texture;
            rightTexture = texture;
        }

        //assigns all textures seperately
        public BlockTextureData(string top, string bottom, string front, string back, string left, string right)
        {
            topTexture = top;
            bottomTexture = bottom;
            frontTexture = front;
            backTexture = back;
            leftTexture = left;
            rightTexture = right;
        }

        //finds the texture indices used in the rendering code from the texture registry
        public void GetTextureIndices()
        {
            topTexIndex = BlockTextureManager.GetTextureIndex(topTexture);
            bottomTexIndex = BlockTextureManager.GetTextureIndex(bottomTexture);
            frontTexIndex = BlockTextureManager.GetTextureIndex(frontTexture);
            backTexIndex = BlockTextureManager.GetTextureIndex(backTexture);
            leftTexIndex = BlockTextureManager.GetTextureIndex(leftTexture);
            rightTexIndex = BlockTextureManager.GetTextureIndex(rightTexture);
        }
    }
}
