using OpenTK.Mathematics;
using CloutCraft.Entities;
using CloutCraft.Rendering.DebugRendering;
using CloutCraft.Rendering;

namespace CloutCraft.Gameplay.RenderComponents
{
    //draws a wire sphere mesh
    public class DebugWireSphere : Component
    {
        public Vector3 center = new(0, 0, 0);
        public float radius = 5;
        public WireSphereMesh mesh = new();

        //build mesh
        public void SetUpSphere(Vector3 color)
        {
            mesh.SetUpMesh(center, radius, color);
            DebugRenderer.AddWireSphere(this);
        }

        public override void OnDestroy()
        {
            DebugRenderer.RemoveWireSphere(this);
            mesh.vao.Delete();
            mesh.vbo.Delete();
            mesh.ebo.Delete();       
        }
    }
}
