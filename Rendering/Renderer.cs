using CloutCraft.Gameplay;
using CloutCraft.Rendering.GpuObjects;
using CloutCraft.World;
using OpenTK.Graphics.OpenGL4;

namespace CloutCraft.Rendering
{
    //holds all rendering references
    public class Renderer
    {
        Shader blockShader = new Shader();
        public Camera camera;

        //sets up all rendering stuff
        public Renderer(Camera camera)
        {
            this.camera = camera;
            ConfigureOpenGL(1920, 1080);
            LoadShaders();
        }

        //loads all shaders, currently one
        public void LoadShaders()
        {
            blockShader.Create("block.vert", "block.frag");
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
            GL.ClearColor(0.35f, 0.55f, 0.7f, 1);

            camera.UpdateMatrix();
            camera.SendToShader(blockShader, "camMatrix");

            foreach (var chunk in chunks.allChunks.Values)
            {
                blockShader.Activate();
                chunk.gpuMesh.Draw(blockShader, chunk.chunkMin, camera.transform.WorldPosition);
            }
        }

        //adjusts the screen size to new values
        public void ResizeScene(int width, int height)
        {
            GL.Viewport(0, 0, width, height);
            camera.screenHeight = height;
            camera.screenWidth = width;
        }
    }
}