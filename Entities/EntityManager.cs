using CloutCraft.Gameplay;
using CloutCraft.Gameplay.RenderComponents;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.Physics.System;
using CloutCraft.Utils;
using CloutCraft.World;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace CloutCraft.Entities
{
    //global entity manager, updates, removes, and adds new entities with helpers for getting and iterating entities
    public class EntityManager
    {
        static readonly double physTick = PhysicsConstants.PHYSICS_TICK;
        static readonly double maxAccum = PhysicsConstants.MAX_ACCUM;

        public static double Accum { get; private set; } = 0.0;
        public static double Alpha { get; private set; } = 0.0;

        readonly static Dictionary<string, Entity> Entities = [];
        readonly static List<Entity> ents = new(512); 
        readonly static List<Entity> pendingRemoval = new();
        readonly static List<Entity> pendingAddition = new();

        public static string PlayerEntityName { get; private set; } = "Player";
        public static int EntityCount => Entities.Count;

        //tries to get an entity, gives null if not found
        public static Entity? GetEntity(string name)
        {
            if (Entities.TryGetValue(name, out Entity? value)) return value;
            return null;
        }

        //adds an entity if non existent and returns it
        //if entity already exists, returns existing entity
        public static Entity AddEntity(string name)
        {
            if (!Entities.TryGetValue(name, out Entity? entity))
            {
                entity = new Entity(name, EntityCount);

                if (pendingAddition.Contains(entity))
                    return entity;

                pendingAddition.Add(entity);
            }
            else
            {
                Console.WriteLine($"Entity '{name}' already exists, returning existing instance.");
            }

            return entity;
        }

        //removes entity if not player entity
        public static void RemoveEntity(string name)
        {
            if (name.Equals(PlayerEntityName))
            {
                Console.WriteLine($"Cannot remove entity '{name}' since that is the current Player Entity");
                return;
            }

            if (Entities.TryGetValue(name, out Entity? value))
            {
                if (pendingRemoval.Contains(value))
                    return;

                value.Destroy();
                pendingRemoval.Add(value);
            }        
        }

        static void ProcessRemovals()
        {
            foreach (Entity entity in pendingRemoval)
            {
                Entities.Remove(entity.Name);
                ents.Remove(entity);
            }

            pendingRemoval.Clear();
        }

        static void ProcessAdditions()
        {
            foreach(Entity entity in pendingAddition)
            {
                Entities.TryAdd(entity.Name, entity);
                ents.Add(entity);
            }
            pendingAddition.Clear();
        }

        //sets the player entity
        public static void SetPlayerEntity(string name)
        {
            PlayerEntityName = name;
        }

        //creates the player entity
        public static void InitPlayer()
        {
            Entity player = AddEntity("Player");
            player.Transform.localPosition = new Vector3d(0.5, 120, 0.5);
            player.AddComponent<Camera>();
            player.AddComponent<BlockPlacer>();
            player.AddComponent<PhysicsObj>();
            player.AddComponent<PlayerController>();

            SetPlayerEntity("Player");
        }

        //starts all current systems created before runtime
        public static void Start()
        {
            ProcessAdditions();

            foreach (var entity in ents)
            {
                entity.OnStart();
            }

            ProcessRemovals();
        }

        //updates all systems
        public static void Update(ChunkManager world, KeyboardState kb, MouseState ms)
        {
            ProcessAdditions();

            //update entities
            foreach(var entity in ents)
            {
                entity.OnUpdate(world, kb, ms);
            }

            ProcessRemovals();
        }

        //update physics every fixed timestep using accumlation
        public static void FixedUpdate(ChunkManager world)
        {
            Accum += Time.DeltaTime;
            if (Accum > maxAccum) Accum = maxAccum;

            while (Accum >= physTick)
            {
                ProcessAdditions();
                foreach (var entity in ents)
                {
                    entity.OnFixedUpdate(world);
                }
                PhysicsSystem.StepPhysics(world);
                ProcessRemovals();
                Accum -= physTick;
            }
            Alpha = Accum / physTick;
        }
    }
}