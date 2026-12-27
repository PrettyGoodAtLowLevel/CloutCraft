using CloutCraft.Physics.PhysicsData;
using CloutCraft.World;
using OpenTK.Windowing.GraphicsLibraryFramework;
#pragma warning disable

namespace CloutCraft.Entities
{
    //components serve as logic + data for entities to hold
    public class Component
    {
        public Entity Entity { get; init; }
        public Transform Transform => this.Entity.Transform;

        //On Creation is called when a component is first initialized, (usually at the same time as register)
        public virtual void OnCreation() { }

        //On Start is called if the component exists on scene load
        public virtual void OnStart() { }

        //On Update is called once per frame
        public virtual void OnUpdate(ChunkManager world, KeyboardState kb, MouseState ms) { }

        //On FixedUpdate is called once per physics tick
        public virtual void OnFixedUpdate(ChunkManager world) { }

        //On Destroy is called once the component is removed (usually at the same time as unregister)
        public virtual void OnDestroy() { }
    }
}
