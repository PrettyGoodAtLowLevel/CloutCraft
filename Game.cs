using CloutCraft.Audio.Core;
using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Entities;
using CloutCraft.Gameplay.RenderComponents;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.Rendering;
using CloutCraft.Rendering.ChunkRendering;
using CloutCraft.Rendering.EntityRendering.ModelLoading;
using CloutCraft.Utils;
using CloutCraft.World;
using ImGuiNET;
using OpenTK.DearImGui;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace CloutCraft
{
    //main application layer
    public class Game : GameWindow
    {
        readonly ImGuiController debugUI;
        readonly Renderer renderer;            
        readonly ChunkManager world; 
        
        public static bool RenderDebugUI = true;
        public static bool Escaped = false;

        //creates application window with OpenGL context
        public Game(NativeWindowSettings nativeWindowSettings) : base(GameWindowSettings.Default, nativeWindowSettings)
        {
            CursorState = CursorState.Grabbed;
            AudioProvider.Initialize();
            BlockTextureManager.LoadAllTextures(FileConstants.BLOCK_TEXTURES_PATH, debug: false);
            EntityTextureManager.LoadAllTextures(FileConstants.ENTITY_TEXTURES_PATH);
            BlockRegistry.InitBlocks();

            Time.Reset();
            EntityManager.InitPlayer();
            EntityManager.Start();

            debugUI = new ImGuiController(wnd: this);
            renderer = new Renderer();
            world = new ChunkManager(Camera.sceneCam != null ? Camera.sceneCam.Transform: new Transform());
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

            using (Profiler.Scope("Rendering")) renderer.Draw(world);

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
            using (Profiler.Scope("Fixed Update")) EntityManager.FixedUpdate(world);
            using (Profiler.Scope("Update")) EntityManager.Update(world, KeyboardState, MouseState);
                
            debugUI.Update((float)Time.DeltaTime);
            world.Update();

            if (RenderDebugUI) DebugUI.Render(world);
            if (KeyboardState.IsKeyPressed(Keys.F3)) RenderDebugUI = !RenderDebugUI;

            if (KeyboardState.IsKeyPressed(Keys.Escape))
            {
                Escaped = !Escaped;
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
            debugUI.DestroyDeviceObjects();
            AudioProvider.Dispose();
        }
    }
}