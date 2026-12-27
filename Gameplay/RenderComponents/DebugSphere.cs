using OpenTK.Mathematics;
using CloutCraft.Entities;
using CloutCraft.Rendering.DebugRendering;
using CloutCraft.Rendering;

namespace CloutCraft.Gameplay.RenderComponents
{
    //draws a sphere mesh
    public class DebugSphere : Component
    {
        public Vector3 center = new(0, 0, 0);
        public float radius = 5;
        public SphereMesh mesh = new();

        //build mesh
        public void SetUpSphere(Vector3 color)
        {
            mesh.SetUpMesh(center, radius, color);
            DebugRenderer.AddSphere(this);
        }

        public override void OnDestroy()
        {
            DebugRenderer.RemoveSphere(this);
            mesh.vao.Delete();
            mesh.vbo.Delete();
            mesh.ebo.Delete();
        }
    }
}
