using CloutCraft.Blocks;
using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Gameplay;
using CloutCraft.Rendering;
using CloutCraft.Rendering.ChunkRendering;
using CloutCraft.Utils;
using CloutCraft.World;
using ImGuiNET;
using OpenTK.DearImGui;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using static CloutCraft.Physics.VoxelPhysics;

namespace CloutCraft
{
    //main application layer
    public class Game : GameWindow
    {
        readonly ImGuiController debugUI;
        readonly Renderer renderer;            
        readonly ChunkManager world; 

        readonly Camera camera = new Camera(1920, 1080, new Vector3(0, 70, 0), 12.0f);
        byte currentBlock = 1;

        public static bool RenderDebugUI = true;   

        //creates application window with OpenGL context
        public Game(NativeWindowSettings nativeWindowSettings) : base(GameWindowSettings.Default, nativeWindowSettings)
        {
            CursorState = CursorState.Grabbed;
            BlockTextureManager.LoadAllTextures("C:/Users/alial/OneDrive/Desktop/CloutCraft/Resources/Textures/", debug: false);
            BlockRegistry.InitBlocks();
            Time.Reset();

            debugUI = new ImGuiController(wnd: this);
            renderer = new Renderer(camera);
            world = new ChunkManager(camera);

            world.Generate();
        }

        //any non essential load here
        protected override void OnLoad()
        {
            base.OnLoad();
        }

        //draw method
        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            //render the game scene
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            renderer.Draw(world);

            ImGuiIOPtr io = ImGui.GetIO();
            io.ConfigFlags |= ImGuiConfigFlags.ViewportsEnable;
            io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;
            if (RenderDebugUI) debugUI.Render();

            SwapBuffers();
        }

        //main update method
        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            //update game logic, handle input, etc
            Time.Increment(args);

            if (CursorState == CursorState.Grabbed)
            {
                camera.HandleInput(KeyboardState, MouseState);
                bool hitBlock = RaycastVoxel(camera.transform.WorldPosition, camera.orientation.Forward, 4.0f, (x, y, z) => world.GetBlock(new Vector3d(x, y, z)) != new BlockState(0), out VoxelRaycastHit hit);

                if (currentBlock > BlockRegistry.BlockCount - 1) currentBlock = 1;
                if (currentBlock < 1) currentBlock = 1;

                if (MouseState.ScrollDelta.Y < 0) currentBlock--;
                if (MouseState.ScrollDelta.Y > 0) currentBlock++;

                if (MouseState.IsButtonPressed(MouseButton.Left))
                {
                    if (hitBlock)
                    {
                        BlockState air = BlockRegistry.GetBlock("air").DefaultState;
                        world.SetBlock(hit.blockPos, air);
                    }
                }
                if (MouseState.IsButtonPressed(MouseButton.Right))
                {
                    if (hitBlock)
                    {
                        BlockRegistry.GetBlock(currentBlock).PlaceBlockState(hit.blockPos, hit.faceNormal, world.GetBlock(hit.blockPos), world);
                    }
                }
            }
                
            debugUI.Update((float)Time.DeltaTime);
            world.Update();

            if (RenderDebugUI)
                DebugUI.Render(camera, world);

            if (KeyboardState.IsKeyPressed(Keys.F3))
                RenderDebugUI = !RenderDebugUI;

            if (KeyboardState.IsKeyPressed(Keys.Escape))
            {
                if (CursorState == CursorState.Normal) CursorState = CursorState.Grabbed;
                else CursorState = CursorState.Normal;
            }
        }

        //changes the screen size by user input
        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);

            //resize logic here
            renderer.ResizeScene(e.Width, e.Height);
        }

        //cleans up resources, end of program
        protected override void OnUnload()
        {
            base.OnUnload();

            //clean up resources
            world.DeleteWorld();
        }
    }
}