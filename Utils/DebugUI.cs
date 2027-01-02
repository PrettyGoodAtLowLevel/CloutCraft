using CloutCraft.Entities;
using CloutCraft.Gameplay;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.Physics.System;
using CloutCraft.Rendering;
using CloutCraft.World;
using ImGuiNET;
using OpenTK.Mathematics;

namespace CloutCraft.Utils
{
    //manages what is drawn to the debug ui and how it is organized
    public static class DebugUI
    {
        static bool slowmo = false;
        static int currentFPS = 0;
        static double currentTime = 0.0;

        //renders the entire debugUI
        public static void Render(ChunkManager chunkManager)
        {
            ImGui.Begin("Debug UI");
            currentTime += Time.DeltaTime;
            if (currentTime > 1.0f)
            {
                currentFPS = (int)(1 / Time.DeltaTime);
                currentTime = 0.0;
            }

            if (ImGui.BeginTabBar("Engine Debug"))
            {
                RenderPerformance();
                RenderECS();
                RenderPhysics();
                RenderPlayer(chunkManager);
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
                ImGui.Text($"FPS {currentFPS}");
                ImGui.Text($"Render Time: {Profiler.GetProfileEntry("Rendering").LastMs:F2} ms");
                ImGui.Text($"ECS Update Time: {Profiler.GetProfileEntry("Update").LastMs:F2} ms");
                ImGui.Text($"Fixed Update Time: {Profiler.GetProfileEntry("Fixed Update").LastMs:F2} ms");
                ImGui.Text($"World Update: {Profiler.GetProfileEntry("World Update").LastMs:F2} ms");

                ImGui.Separator();

                ImGui.Text($"Visible Entities: {Renderer.visibleEntities.Count}");
                ImGui.Text($"Visible Chunks: {Renderer.visibleChunks.Count}");

                ImGui.Separator();

                ImGui.Text($"Average Terrain Generation Time: {Profiler.GetProfileEntry("Terrain Generation").AverageMs:F2} ms");
                ImGui.Text($"Average Block Lighting Time: {Profiler.GetProfileEntry("Block Lighting").AverageMs:F2} ms");
                ImGui.Text($"Average Mesh Gen Time: {Profiler.GetProfileEntry("Mesh Generation").AverageMs:F2} ms");
                ImGui.Text($"Average GPU Upload TIme: {Profiler.GetProfileEntry("Gpu Upload").AverageMs:F2} ms");
                ImGui.EndTabItem();
            }
        }

        //renders ecs data to debug window
        private static void RenderECS()
        {
            if (ImGui.BeginTabItem("ECS"))
            {
                ImGui.Checkbox("Activate Slowmo", ref slowmo);
                Time.TimeScale = slowmo ? 0.25 : 1;

                ImGui.Text($"Total Entities: {EntityManager.EntityCount}");
                ImGui.Text($"Player Entity Name: {EntityManager.PlayerEntityName}");
                ImGui.Text($"Physics Alpha: {EntityManager.Alpha:F3}");
                ImGui.Text($"Physics Accumulation: {EntityManager.Accum:F3}");

                ImGui.EndTabItem();
            }
        }

        //renders physics info to the debug window
        private static void RenderPhysics()
        {
            if (ImGui.BeginTabItem("Physics"))
            {
                Entity? ent = EntityManager.GetEntity(EntityManager.PlayerEntityName);
                PhysicsObj? obj = ent?.GetComponent<PhysicsObj>();

                ImGui.Text($"Physics Alpha: {EntityManager.Alpha:F3}");
                ImGui.Text($"Physics Accumulation: {EntityManager.Accum:F3}");

                ImGui.Separator();

                ImGui.Text($"Physics Tick: {PhysicsConstants.PHYSICS_TICK:F3}");
                ImGui.Text($"Physics Max Accum: {PhysicsConstants.MAX_ACCUM:F3}");

                ImGui.Separator();

                ImGui.Text($"Active Bodies: {PhysicsSystem.ActiveBodies}");
                ImGui.Text($"Gravity: {PhysicsConstants.GRAVITY:F3}");

                ImGui.Separator();

                Vector3d position = obj?.position ?? Vector3d.Zero;
                Vector3d velocity = obj?.velocity ?? Vector3d.Zero;
                Vector3d derviedVelocity = obj?.DerivedVelocity ?? Vector3d.Zero;
                Vector3d acceleration = obj?.DerivedAcceleration ?? Vector3d.Zero;
                bool grounded = obj?.grounded ?? false;
                bool inFluid = obj?.inFluid ?? false;
                bool underWater = obj?.underWater ?? false;
                bool touchingClimbable = obj?.touchingClimbable ?? false;
                bool sneaking = obj?.sneaking ?? false;
                bool noClip = obj?.noClip ?? false;

                ImGui.Text($"Player Position: {position:F3}");
                ImGui.Text($"Player Velocity: {velocity:F3}");
                ImGui.Text($"Player Derived Velocity: {derviedVelocity:F3}");
                ImGui.Text($"Player Acceleration: {acceleration:F3}");
                ImGui.Text($"Player Grounded: {grounded}");
                ImGui.Text($"Player In Fluid: {inFluid}");
                ImGui.Text($"Player Under Water: {underWater}");
                ImGui.Text($"Player Touching Climbable: {touchingClimbable}");
                ImGui.Text($"Player Sneaking: {sneaking}");
                ImGui.Text($"Player No Clip: {noClip}");

                ImGui.EndTabItem();
            }
        }

        //debugs chunk features
        public static void RenderChunkDebug(ChunkManager world)
        {
            if (ImGui.BeginTabItem("Chunk Debug"))
            {
                ImGui.Text($"Total Chunks: {world.allChunks.Count}");
                ImGui.Text($"Total Regions: {world.RegionMap.Count}");
                ImGui.Text($"Terrain Gen Queue: {world.terrainGenQueue.Count}");
                ImGui.Text($"Mesh Gen Queue: {world.meshGenQueue.Count}");
                ImGui.Text($"Light Queue: {world.lightingQueue.Count}");
                ImGui.Text($"GPU Upload Queue: {world.gpuUploadQueue.Count}");
                ImGui.Text($"Pending Unload Scans: {world.unloadIterators.Count}");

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
                    ImGui.Text($"Placed Unique Blocks: {chunk.palette.Count}");
                    ImGui.Text($"Block Entities: {chunk.BlockEntities.Count}");
                }
                ImGui.EndTabItem();
            }
        }

        //renders player data to the debug window
        private static void RenderPlayer(ChunkManager world)
        {
            if (ImGui.BeginTabItem("Player"))
            {
                ChunkCoord playerChunk = world.GetPlayerChunk();
                Entity? ent = EntityManager.GetEntity(EntityManager.PlayerEntityName);
                PlayerController? playerMovement = ent?.GetComponent<PlayerController>();
                PhysicsObj? obj = ent?.GetComponent<PhysicsObj>();

                Vector3d playerPos = obj?.position ?? Vector3d.Zero;
                Vector2 lookVector = playerMovement?.LookVector ?? Vector2.Zero;

                int lx = VoxelMath.ModPow2((int)Math.Floor(playerPos.X), Chunk.CHUNK_SIZE);
                int ly = VoxelMath.ModPow2((int)Math.Floor(playerPos.Y), Chunk.CHUNK_SIZE);
                int lz = VoxelMath.ModPow2((int)Math.Floor(playerPos.Z), Chunk.CHUNK_SIZE);

                ImGui.Text($"Player Chunk: {playerChunk}");
                ImGui.Text($"Player Position: {(Vector3i)playerPos}");
                ImGui.Text($"Section Position: {new Vector3i(lx, ly, lz)}");
                ImGui.Text($"Player Orientation: {(ent != null ? ent.Transform.Forward.Normalized() : Vector3.Zero):F3}");
                ImGui.Text($"Pitch: {lookVector.X:F3}");
                ImGui.Text($"Yaw: {lookVector.Y:F3}");
                ImGui.Text($"Component Count: {(ent != null ? ent.ComponentCount : 0)}");

                ImGui.EndTabItem();
            }
        }
    }
}