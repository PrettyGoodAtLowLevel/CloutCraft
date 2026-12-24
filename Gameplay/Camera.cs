using CloutCraft.Rendering.GpuObjects;
using CloutCraft.Utils;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;
using CloutCraft.Physics;

namespace CloutCraft.Gameplay
{
    //manipulates the vertex shader to simulate 3d
    public class Camera
    {
        //screen settings
        public int screenWidth;
        public int screenHeight;

        //3d space
        public readonly Transform transform = new Transform();
        public readonly Transform orientation = new Transform();
        Vector2 lookVector;
        Vector3d moveDir;

        //handles transformations in the shader
        private Matrix4 cameraMatrix;

        private float Speed = 10.0f;
        private float Sensitivity = 0.02f;

        private float FOV = 90f;
        private float NearPlane = 0.1f;
        private float FarPlane = 1000f;

        //methods
        public Camera(int width, int height, Vector3d position, float speed = 10f, float sensitivity = 0.02f)
        {
            screenWidth = width;
            screenHeight = height;
            transform.localPosition = position;
            Speed = speed;
            Sensitivity = sensitivity;
        }

        //updates the camera matrix with a view and perspective function
        public void UpdateMatrix()
        {
            var view = Matrix4.LookAt(Vector3.Zero, orientation.Forward, Vector3.UnitY);
            var projection = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(FOV), (float)screenWidth / screenHeight, NearPlane, FarPlane);
            cameraMatrix = view * projection;
        }

        //updates the uniform matrix value in the shader
        public void SendToShader(Shader shader, string uniformName)
        {
            shader.Activate();
            shader.SetMatrix4(uniformName, ref cameraMatrix);
        }

        //does all the movement for the camera
        public void HandleInput(KeyboardState keyboard, MouseState mouse)
        {
            UpdateRotation(mouse, orientation);
            UpdateDir(keyboard, orientation);
            if (moveDir != Vector3d.Zero)
            {
                transform.localPosition += moveDir.Normalized() * Speed * Time.DeltaTime;
            }
        }

        //update look rotation based on mouse input
        void UpdateRotation(MouseState mouse, Transform orientation)
        {
            lookVector.Y -= (mouse.Delta.X * Sensitivity);
            lookVector.X -= (mouse.Delta.Y * Sensitivity);
            lookVector.X = Math.Clamp(lookVector.X, -89f, 89f);
            lookVector.Y %= 360f;

            Quaternion pitch = Quaternion.FromAxisAngle(Vector3.UnitX, MathHelper.DegreesToRadians(lookVector.X));
            Quaternion yaw = Quaternion.FromAxisAngle(Vector3.UnitY, MathHelper.DegreesToRadians(lookVector.Y));
            orientation.localRotation = Quaternion.Normalize(yaw * pitch);
        }

        //update move direction based on input and look rotation
        void UpdateDir(KeyboardState kb, Transform orientation)
        {
            Vector3d forward = orientation.Forward;
            Vector3d right = orientation.Right;

            forward.Y = 0;
            forward.Normalize();
            right.Y = 0;
            right.Normalize();
            moveDir = Vector3d.Zero;

            if (kb.IsKeyDown(Keys.W)) moveDir += forward;
            if (kb.IsKeyDown(Keys.S)) moveDir -= forward;
            if (kb.IsKeyDown(Keys.A)) moveDir -= right;
            if (kb.IsKeyDown(Keys.D)) moveDir += right;
            if (kb.IsKeyDown(Keys.Space)) moveDir += Vector3d.UnitY;
            if (kb.IsKeyDown(Keys.LeftShift)) moveDir -= Vector3d.UnitY;
        }
    }
}
