using CloutCraft.Rendering.DebugRendering;
using OpenTK.Mathematics;
using CloutCraft.Entities;
using CloutCraft.Rendering;

namespace CloutCraft.Gameplay.RenderComponents
{
    //represents a renderable debug wireframe aabb mesh component
    public class DebugWireBox : Component
    {
        public Vector3 min = new(-0.4f, -0.9f, -0.4f);
        public Vector3 max = new(0.4f, 0.9f, 0.4f);
        public WireBoxMesh mesh = new();

        //build mesh
        public void SetUpRenderBox(Vector3 color)
        {
            mesh.SetUpMesh(max, min, color);
            DebugRenderer.AddWireBox(this);
        }

        public override void OnDestroy()
        {
            DebugRenderer.RemoveWireBox(this);
            mesh.vao.Delete();
            mesh.vbo.Delete();
            mesh.ebo.Delete();     
        }
    }
}
