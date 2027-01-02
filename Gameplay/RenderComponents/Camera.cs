using CloutCraft.Entities;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.Rendering;
using CloutCraft.Rendering.GpuObjects;
using OpenTK.Mathematics;

namespace CloutCraft.Gameplay.RenderComponents
{
    //manipulates the vertex shader to simulate 3d
    public class Camera : Component
    {
        //screen settings
        public int screenWidth;
        public int screenHeight;

        //handles transformations in the shader
        private Matrix4 cameraMatrix;

        private float FOV = 90f;
        private float NearPlane = 0.1f;
        private float FarPlane = 1000f;
      
        public static Camera? sceneCam;

        //get frustum of camera
        public FrustumCulling.FrustumPlane[] GetFrustum()
        {
            return FrustumCulling.ExtractFrustumPlanes(cameraMatrix);
        }

        //sets the global scene camera as this reference, realistcally, only one camera should exist
        public override void OnStart()
        {
            sceneCam = this;
        }

        //updates the camera matrix with a view and perspective function
        public void UpdateMatrix()
        {
            var view = Matrix4.LookAt(Vector3.Zero, Transform.Forward, Vector3.UnitY);
            var projection = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(FOV), (float)screenWidth / screenHeight, NearPlane, FarPlane);
            cameraMatrix = view * projection;
        }

        //updates the uniform matrix value in the shader
        public void SendToShader(Shader shader, string uniformName)
        {
            shader.Activate();
            shader.SetMatrix4(uniformName, ref cameraMatrix);
        }
    }
}