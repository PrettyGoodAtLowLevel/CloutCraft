using CloutCraft.Utils;

namespace CloutCraft.Blocks.BlockInfo
{
    //default block json, this is the base for majority of all blocks
    public class BlockJson
    {
        public string Name { get; set; } = "";

        public bool IsOpaque { get; set; }
        public bool IsTranslucent { get; set; }

        public bool DetectsCollision { get; set; }
        public bool PhysicsSolid { get; set; }
        public bool Climbable { get; set; }
        public bool IsFluid { get; set; }

        public float Friction { get; set; } = PhysicsConstants.DEFAULT_FRICTION;
        public float Bounce { get; set; } = PhysicsConstants.DEFAULT_BOUNCE;
        public float WallFriction { get; set; } = PhysicsConstants.DEFAULT_WALL_FRICTION;

        public int LightR { get; set; }
        public int LightG { get; set; }
        public int LightB { get; set; }
        public int SkyLightAttenuation { get; set; }

        public bool IsLightSource { get; set; }
        public bool IsLightOpaque { get; set; }
    }

    //extends with a singular model path
    public class DefaultBlockJson : BlockJson
    {
        public string ModelPath { get; set; } = "";
    }

    //contains 3 model paths for the 3 respective slab models
    public class SlabBlockJson : BlockJson
    {
        public string ModelBottom { get; set; } = "";
        public string ModelTop { get; set; } = "";
        public string ModelDouble { get; set; } = "";
    }

    //contains info on what texture the cross block uses
    public class CrossBlockJson
    {
        public string TextureName { get; set; } = "";
    }
}
