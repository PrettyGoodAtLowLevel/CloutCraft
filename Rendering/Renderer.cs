using CloutCraft.Gameplay;
using CloutCraft.Gameplay.RenderComponents;
using CloutCraft.Rendering.ChunkRendering;
using CloutCraft.Rendering.EntityRendering;
using CloutCraft.Rendering.GpuObjects;
using CloutCraft.World;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace CloutCraft.Rendering
{
    //holds all rendering references
    public class Renderer
    {
        public static readonly Shader blockShader = new Shader();
        public static readonly Shader debugShader = new Shader();
        public static readonly Shader entityShader = new();
        public Camera? sceneCamera;

        public static readonly EntityRenderer entityRenderer = new(maxBytes: 50_000_000);
        public static readonly List<EntityRender> entityRenders = new();
        static int entityParts = 0;
        public static readonly List<EntityRender> visibleEntities = new();
        static int visibleEntityParts = 0;      

        public static readonly ChunkRenderer chunkRenderer = new(maxBytes: 1_900_000_000);
        public static readonly List<Chunk> visibleChunks = new();

        //sets up all rendering stuff
        public Renderer()
        {
            sceneCamera = Camera.sceneCam;
            ConfigureOpenGL(1920, 1080);
            LoadShaders();
        }

        //loads all shaders, currently one
        public static void LoadShaders()
        {
            blockShader.Create("block.vert", "block.frag");
            debugShader.Create("DebugDrawing/DebugAABB.vert", "DebugDrawing/DebugAABB.frag");
            entityShader.Create("EntityDrawing/Entity.vert", "EntityDrawing/Entity.frag");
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

            UpdateCamera(sceneCamera);
            DebugRenderer.Draw(sceneCamera, debugShader, sceneCamera.Transform.WorldPosition + PlayerController.headOffset);
            DrawEntityMeshes(sceneCamera);

            DrawChunks(chunks, sceneCamera);
        }

        //draws all the visible chunks in the world
        public static void DrawChunks(ChunkManager chunks, Camera sceneCamera)
        {
            blockShader.Activate();
            GetVisibleChunks(sceneCamera, chunks);

            blockShader.SetVector3("camPosition", (Vector3)sceneCamera.Transform.WorldPosition);
            chunkRenderer.BuildDrawList(visibleChunks, visibleChunks.Count, sceneCamera.Transform.WorldPosition + PlayerController.headOffset);
            chunkRenderer.Draw();
        }

        //get all visible entity meshes and draw them
        private static void DrawEntityMeshes(Camera sceneCamera)
        {
            var frustum = sceneCamera.GetFrustum();
            Vector3d camPos = sceneCamera.Transform.WorldPosition + PlayerController.headOffset;

            visibleEntityParts = 0;
            entityShader.Activate();
            visibleEntities.Clear();

            foreach (var mod in entityRenders)
            {
                Vector3d modelMin = mod.Transform.WorldPosition - new Vector3d(mod.relativeSize, mod.relativeSize, mod.relativeSize);
                Vector3d modelMax = mod.Transform.WorldPosition + new Vector3d(mod.relativeSize, mod.relativeSize, mod.relativeSize);

                Vector3 min = (Vector3)(modelMin - camPos);
                Vector3 max = (Vector3)(modelMax - camPos);

                if (!FrustumCulling.IsBoxInFrustum(frustum, min, max)) continue;
                visibleEntities.Add(mod);
                visibleEntityParts += mod.model.meshes.Count;
            }

            entityRenderer.BuildDrawList(visibleEntities, visibleEntityParts, sceneCamera.Transform.WorldPosition + PlayerController.headOffset);
            entityRenderer.Draw();
        }

        //updates the camera matrix and sends it to all shaders
        public static void UpdateCamera(Camera sceneCamera)
        {
            sceneCamera.UpdateMatrix();
            sceneCamera.SendToShader(blockShader, "camMatrix");
            sceneCamera.SendToShader(debugShader, "camMatrix");
            sceneCamera.SendToShader(entityShader, "camMatrix");
        }

        //gets all the visible chunks with region based frustum culling
        private static List<Chunk> GetVisibleChunks(Camera sceneCamera, ChunkManager world)
        {
            visibleChunks.Clear();

            Vector3d camPos = sceneCamera.Transform.WorldPosition + PlayerController.headOffset;
            var frustum = sceneCamera.GetFrustum();

            foreach (Region region in world.RegionMap.Values)
            {
                Vector3 rMin = (Vector3)(region.RegionMin - camPos);
                Vector3 rMax = (Vector3)(region.RegionMax - camPos);
                if (!FrustumCulling.IsBoxInFrustum(frustum, rMin, rMax)) continue;

                foreach (Chunk chunk in region.regionChunks.Values)
                {
                    if (chunk.GetState() != ChunkState.Render_Ready) continue;
                    if (!chunk.cpuMesh.HasVertexData()) continue;

                    Vector3 cMin = (Vector3)(chunk.chunkMin - camPos);
                    Vector3 cMax = (Vector3)(chunk.chunkMax - camPos);
                    if (!FrustumCulling.IsBoxInFrustum(frustum, cMin, cMax)) continue;
                    visibleChunks.Add(chunk);
                }
            }
            return visibleChunks;
        }

        //adjusts the screen size to new values
        public void ResizeScene(int width, int height)
        {
            if (sceneCamera == null) return;

            GL.Viewport(0, 0, width, height);
            sceneCamera.screenHeight = height;
            sceneCamera.screenWidth = width;
        }

        //adds a subchunk to the global mesh buffer
        public static void AddChunk(Chunk chunk)
        {
            if (chunk.SolidHandle.Valid)
                throw new InvalidOperationException("Attempting to upload a subchunk that already has a solid GPU allocation.");

            if (chunk.cpuMesh.HasVertexData())
            {
                if (!chunkRenderer.UploadSubChunk(chunk.cpuMesh, out GPUMeshHandle handle))
                {
                    throw new InvalidOperationException($"Solid GPU buffer full. " + $"Requested={chunk.cpuMesh.VertexCount}, " +
                    $"Free={chunkRenderer.vertices.FreeVertices}, " + $"Largest={chunkRenderer.vertices.LargestFreeBlock}");
                }

                chunk.SolidHandle = handle;
            }
        }

        //frees a subchunk from global chunk vertex buffer
        public static void FreeChunk(Chunk chunk)
        {
            chunkRenderer.Free(ref chunk.SolidHandle);
        }

        //adds an entity mesh to global entity buffer
        public static void AddEntityPart(EntityMeshTransform entPart)
        {
            if (entPart.handle.Valid)
                throw new InvalidOperationException("Attempting to upload an entity part that already has a solid GPU allocation.");

            if (entPart.mesh.HasVertexData())
            {
                if (!entityRenderer.UploadEntityMesh(entPart.mesh, out GPUMeshHandle handle))
                {
                    throw new InvalidOperationException($"Entity GPU buffer full. " + $"Requested={entPart.mesh.vertices.Count}, " +
                    $"Free={entityRenderer.vertices.FreeVertices}, " + $"Largest={entityRenderer.vertices.LargestFreeBlock}");
                }

                entPart.handle = handle;
            }
            entityParts++;
        }

        //removes an entity mesh from the global entity mesh buffer
        public static void FreeEntityPart(EntityMeshTransform entPart)
        {
            entityRenderer.Free(ref entPart.handle);
            if (entityParts > 0) entityParts--;          
        }

        //removes an entity render from the global list of entity renders
        public static void RemoveEntityRender(EntityRender render) => entityRenders.Remove(render); 
        
        //adds an entity render to the global list of entity renders
        public static void AddEntityRender(EntityRender render) => entityRenders.Add(render);
        
    }
}