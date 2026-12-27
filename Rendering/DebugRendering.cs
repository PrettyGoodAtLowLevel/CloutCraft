using CloutCraft.Gameplay.RenderComponents;
using CloutCraft.Rendering.GpuObjects;
using OpenTK.Mathematics;

namespace CloutCraft.Rendering
{
    //helps rendering debug objects
    public static class DebugRenderer
    {
        readonly static List<DebugWireBox> WireBoxes = [];
        readonly static List<DebugBox> Boxes = [];
        readonly static List<DebugLine> Lines = [];
        readonly static List<DebugSphere> Spheres = [];
        readonly static List<DebugWireSphere> WireSpheres = [];

        //addition
        public static void AddWireBox(DebugWireBox wireBox) => WireBoxes.Add(wireBox);
        public static void AddBox(DebugBox box) => Boxes.Add(box);
        public static void AddLine(DebugLine line) => Lines.Add(line);
        public static void AddSphere(DebugSphere sphere) => Spheres.Add(sphere);
        public static void AddWireSphere(DebugWireSphere wireSphere) => WireSpheres.Add(wireSphere);

        //removal
        public static void RemoveWireBox(DebugWireBox wireBox) => WireBoxes.Remove(wireBox);
        public static void RemoveBox(DebugBox box) => Boxes.Remove(box);
        public static void RemoveLine(DebugLine line) => Lines.Remove(line);
        public static void RemoveSphere(DebugSphere sphere) => Spheres.Remove(sphere);
        public static void RemoveWireSphere(DebugWireSphere wireSphere) => WireSpheres.Remove(wireSphere);

        //draws all boxes
        public static void Draw(Camera sceneCam, Shader debugShader, Vector3d camWorldPos)
        {
            debugShader.Activate();
            sceneCam.UpdateMatrix();
            sceneCam.SendToShader(debugShader, "camMatrix");

            foreach (var line in Lines) line.mesh.Draw(debugShader, line.Transform, camWorldPos);

            foreach (var box in WireBoxes) box.mesh.Draw(debugShader, box.Transform, camWorldPos);
            foreach (var box in Boxes) box.mesh.Draw(debugShader, box.Transform, camWorldPos);

            foreach (var sphere in WireSpheres) sphere.mesh.Draw(debugShader, sphere.Transform, camWorldPos);
            foreach (var sphere in Spheres) sphere.mesh.Draw(debugShader, sphere.Transform, camWorldPos);
        }
    }
}
