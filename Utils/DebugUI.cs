using CloutCraft.Gameplay;
using CloutCraft.World;
using ImGuiNET;

namespace CloutCraft.Utils
{
    //manages what is drawn to the debug ui and how it is organized
    public static class DebugUI
    {
        //renders the entire debugUI
        public static void Render(Camera cam, ChunkManager chunkManager)
        {
            ImGui.Begin("Debug UI");

            if (ImGui.BeginTabBar("Engine Debug"))
            {
                RenderPerformance();
                RenderCameraDebug(cam);
                RenderChunkDebug(chunkManager);

                ImGui.EndTabBar();             
            }

            ImGui.End();
        }

        //debugs game features
        public static void RenderPerformance()
        {
            if (ImGui.BeginTabItem("Performance"))
            {
                ImGui.Text($"FPS {1 / Time.DeltaTime}");
                ImGui.Text($"World Update: {Profiler.GetProfileEntry("World Update").AverageMs:F2} ms");
                ImGui.Text($"Average Terrain Generation Time: {Profiler.GetProfileEntry("Terrain Generation").AverageMs:F2} ms");
                ImGui.Text($"Average Mesh Gen Time: {Profiler.GetProfileEntry("Mesh Generation").AverageMs:F2} ms");
                ImGui.Text($"Average GPU Upload TIme: {Profiler.GetProfileEntry("Gpu Upload").AverageMs:F2} ms");
                ImGui.EndTabItem();
            }
        }

        //debugs camera features
        public static void RenderCameraDebug(Camera cam)
        {  
            if (ImGui.BeginTabItem("Camera Debug"))
            {
                ImGui.Text($"Position: {cam.transform.WorldPosition:F3}");
                ImGui.Text($"Rotation: {cam.orientation.WorldRotation:F3}");
                ImGui.Text($"Forward: {cam.orientation.Forward:F3}");
                ImGui.Text($"Up: {cam.orientation.Up:F3}");
                ImGui.Text($"Right: {cam.orientation.Right:F3}");
                ImGui.EndTabItem();
            }
        }

        //debugs chunk features
        public static void RenderChunkDebug(ChunkManager world)
        {
            if (ImGui.BeginTabItem("Chunk Debug"))
            {
                ImGui.Text($"Total Chunks: {world.allChunks.Count}");
                ImGui.Text($"Terrain Gen Queue: {world.terrainGenQueue.Count}");
                ImGui.Text($"Mesh Gen Queue: {world.meshGenQueue.Count}");
                ImGui.Text($"Remesh Queue: {world.remeshQueue.Count}");
                ImGui.Text($"GPU Upload Queue: {world.gpuUploadQueue.Count}");

                ChunkCoord coord = world.GetPlayerChunk();
                Chunk? chunk = world.GetChunk(coord);

                ImGui.Separator();

                if (chunk == null)
                    ImGui.TextColored(new System.Numerics.Vector4(1f, 0.3f, 0.3f, 1f), "Chunk not loaded.");                
                else
                {
                    ImGui.Text($"Chunk Coord: {coord}");
                    ImGui.Text($"State: {chunk.GetState()}");
                    ImGui.Text($"Currently Generating: {chunk.Working()}");
                }
                ImGui.EndTabItem();
            }
        }
    }
}
