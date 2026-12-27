using CloutCraft.Gameplay;
using CloutCraft.Gameplay.RenderComponents;
using CloutCraft.Rendering.GpuObjects;
using CloutCraft.World;
using OpenTK.Graphics.OpenGL4;

namespace CloutCraft.Rendering
{
    //holds all rendering references
    public class Renderer
    {
        Shader blockShader = new Shader();
        Shader debugShader = new Shader();
        public Camera? sceneCamera;

        //sets up all rendering stuff
        public Renderer()
        {
            sceneCamera = Camera.sceneCam;
            ConfigureOpenGL(1920, 1080);
            LoadShaders();
        }

        //loads all shaders, currently one
        public void LoadShaders()
        {
            blockShader.Create("block.vert", "block.frag");
            debugShader.Create("DebugDrawing/DebugAABB.vert", "DebugDrawing/DebugAABB.frag");
        }

        //sets up openGL to work with 3d rendering
        public static void ConfigureOpenGL(int width, int height)
        {
            GL.Enable(EnableCap.DepthTest);
            GL.Enable(EnableCap.CullFace);
            GL.CullFace(TriangleFace.Back);

            GL.Enable(EnableCap.FramebufferSrgb);
            GL.Viewport(0, 0, width, height);
        }

        //loops through all chunsk and draws them
        public void Draw(ChunkManager chunks)
        {
            if (sceneCamera == null) return;
            
            GL.ClearColor(0.35f, 0.55f, 0.7f, 1);

            DebugRenderer.Draw(sceneCamera, debugShader, sceneCamera.Transform.WorldPosition + PlayerController.headOffset);

            sceneCamera.UpdateMatrix();
            sceneCamera.SendToShader(blockShader, "camMatrix");

            foreach (var chunk in chunks.allChunks.Values)
            {
                blockShader.Activate();
                chunk.gpuMesh.Draw(blockShader, chunk.chunkMin, sceneCamera.Transform.WorldPosition + PlayerController.headOffset);
            }
        }

        //adjusts the screen size to new values
        public void ResizeScene(int width, int height)
        {
            if (sceneCamera == null) return;

            GL.Viewport(0, 0, width, height);
            sceneCamera.screenHeight = height;
            sceneCamera.screenWidth = width;
        }
    }
}