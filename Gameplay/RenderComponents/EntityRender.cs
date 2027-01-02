using CloutCraft.Entities;
using CloutCraft.Rendering;
using CloutCraft.Rendering.EntityRendering.ModelLoading;

namespace CloutCraft.Gameplay.RenderComponents
{
    public class EntityRender : Component
    {
        public EntityModel model = new();
        public double relativeSize = 2;

        public void LoadModel(string modelPath, string texturePath)
        {
            EntityModel? res = BlockBenchModelLoader.Load(modelPath, texturePath);
            if (res != null)
            {
                model = res;
                model.root.parent = Transform;
            }
            Renderer.AddEntityRender(this);
        }

        //destroys entity mesh and cleans up gpu memory
        public override void OnDestroy()
        {
            foreach (var part in model.meshes)
            {
                Renderer.FreeEntityPart(part);
            }
            Renderer.RemoveEntityRender(this);
        }
    }
}