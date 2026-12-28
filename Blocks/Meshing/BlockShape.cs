using CloutCraft.Rendering.ChunkRendering;
using OpenTK.Mathematics;

namespace CloutCraft.Blocks.Meshing
{
    //face data to index
    public enum CubeFaces
    {
        BOTTOM,
        TOP,
        FRONT,
        BACK,
        RIGHT,
        LEFT
    }

    //face culling data for blocks to use
    public enum FaceType
    {
        AIR,
        FULLBLOCK,      //regular cube face
        CUTOUT,         //things like stairs
        BOTTOMSLAB,     //botom part of slab
        TOPSLAB,        //top slab
        INDENTED,       //faces that are not on the edge of a cube 
        WATER,          //water (duh)
        WATERTOP,
        WATERBOTTOM,
        GLASS,          //duh
        LEAVES,         //never culled
    }

    //tightly packed neighbor block state data
    public struct NeighborData
    {
        public NeighborBlocks blocks;
        public NeighborLights lights;
    }

    public struct NeighborBlocks
    {
        public BlockState thisState, bottom, top, front, back, right, left;
    }

    //tightly packed neighbor light values
    public struct NeighborLights
    {
        public ushort thisLight, bottom, top, front, back, right, left;
    }

    public class BlockShape
    {
        public bool IsFullOpaqueBlock { get; set; } = false;
        public bool IsTranslucent { get; set; } = false;

        //how does this block shape get added to the world based on state
        public virtual void AddBlockMesh(Vector3 pos, NeighborData nb, CpuChunkMesh mesh) { }

        //gets the face type from a specified block state
        public virtual FaceType GetBlockFace(CubeFaces faceSide, BlockState currentState) { return FaceType.FULLBLOCK; }

        //helpers for getting faces
        public static CubeFaces FaceNameToCubeFace(string name)
        {
            return name switch
            {
                "Bottom" => CubeFaces.BOTTOM,
                "Top" => CubeFaces.TOP,
                "Front" => CubeFaces.FRONT,
                "Back" => CubeFaces.BACK,
                "Right" => CubeFaces.RIGHT,
                "Left" => CubeFaces.LEFT,
                _ => CubeFaces.BOTTOM,
            };
        }

        //get the current face type from json string value
        public static FaceType FaceTypeFromString(string name)
        {
            return (FaceType)Enum.Parse(typeof(FaceType), name.ToUpper());
        }
    }
}
