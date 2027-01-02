using CloutCraft.Physics.PhysicsData;
using CloutCraft.World;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace CloutCraft.Entities
{
    //3d object in the game world
    public class Entity
    {
        //entity identification
        public long EntityID { get; init; }
        public string Name { get; init; }

        //all entities are 3d
        public Transform Transform = new Transform();

        //all components
        readonly List<Component> Components = [];
        public int ComponentCount => Components.Count;

        //list of all components waiting to be removed, and waiting to be added
        readonly List<Component> pendingRemoval = new();
        readonly List<Component> pendingAdd = new();

        //default constructor
        public Entity(string name, long entID)
        {
            Name = name;
            EntityID = entID;
        }

        //initalizes all components before runtime
        public void OnStart()
        {
            ProcessAdditions();
            foreach (var component in Components)
            {
                component.OnStart();
            }
            ProcessRemovals();
        }

        //update is called every frame
        public void OnUpdate(ChunkManager world, KeyboardState kb, MouseState ms)
        {
            ProcessAdditions();
            foreach (var comp in Components)
            {
                comp.OnUpdate(world, kb, ms);
            }
            ProcessRemovals();
        }

        //fixed update is called once per fixed timestep
        public void OnFixedUpdate(ChunkManager world)
        {
            ProcessAdditions();
            foreach (var comp in Components)
            {
                comp.OnFixedUpdate(world);
            }
            ProcessRemovals();     
        }

        //attempts to add a component to the entity
        public T AddComponent<T>(bool debug = false) where T : Component, new()
        {
            //check if component exists
            foreach (var comp in Components)
                if (comp is T t)
                {
                    if (debug)
                        Console.WriteLine($"Component '{typeof(T)}' already exists, Returning current instance");
                    return t;
                }

            //create component internally and assign it its entity refrence
            T component = new() { Entity = this };        
            pendingAdd.Add(component);
            component.OnCreation();

            //give back the component
            return component;
        }

        //attempts to retrieve a component from the entity
        public T? GetComponent<T>() where T : Component
        {
            foreach (var component in Components) if (component is T t) return t;
            foreach(var component in pendingAdd) if (component is T t) return t;
            return null;
        }

        //attempts to remove the instance of a component from the entity
        public void RemoveComponent<T>() where T : Component
        {
            //removes the first case of the component in the components list
            for (int i = 0; i < Components.Count; i++)
            {
                if (Components[i] is T t)
                {
                    pendingRemoval.Add(Components[i]);
                    return;
                }
            }
        }

        //defers component removal to avoid collection modified exception
        void ProcessRemovals()
        {
            foreach (Component comp in pendingRemoval)
            {               
                Components.Remove(comp);
            }

            pendingRemoval.Clear();
        }

        //deferse component addition to avoid collection modified exception
        void ProcessAdditions()
        {
            foreach(Component comp in pendingAdd)
            {
                Components.Add(comp);               
            }
           
            pendingAdd.Clear();
        }

        //unregisters all components
        public void Destroy()
        {
            for (int i = Components.Count - 1; i >= 0; i--)
            {
                Components[i].OnDestroy();
            }
            Components.Clear();
        }
    }
}