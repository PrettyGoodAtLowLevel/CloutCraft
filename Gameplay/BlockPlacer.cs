using CloutCraft.Blocks;
using CloutCraft.Blocks.BlockInfo;
using CloutCraft.Entities;
using CloutCraft.Gameplay.RenderComponents;
using CloutCraft.Physics.PhysicsData;
using CloutCraft.Physics.System;
using CloutCraft.World;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace CloutCraft.Gameplay
{
    //contains helpers for placing and destroying blocks
    public class BlockPlacer : Component
    {
        byte currentBlock = 1;
        float reach = 4;
        int entCounter = 0;

        //breaks and places blocks for you
        public override void OnUpdate(ChunkManager world, KeyboardState kb, MouseState ms)
        {
            if (Game.Escaped) return;

            ScrollBlocks(ms);
            RayCastInput(ms, world);
            TrySpawnEntity(kb);
        }

        //gets what the player is looking at
        public void RayCastInput(MouseState ms, ChunkManager world)
        {
            bool hitBlock = RaycastSystem.Raycast(world, Transform.WorldPosition + PlayerController.headOffset, Transform.Forward, reach, out RaycastHit hit, Entity.GetComponent<PhysicsObj>());

            if (ms.IsButtonPressed(MouseButton.Left) )
            {
                if (hitBlock && hit.type == RaycastHitType.Block)
                {
                    TryBreakBlock(world, hit);
                }
                else if (hitBlock && hit.type == RaycastHitType.Entity)
                {
                    PhysicsObj obj = hit.entity;
                    obj.AddImpulse(Transform.Forward * 20);
                }
            }
            if (ms.IsButtonPressed(MouseButton.Right) && hit.type == RaycastHitType.Block)
            {
                if (hitBlock)
                {
                    TryPlaceBlock(world, hit);
                }
            }
        }

        //allows the user to switch blocks
        public void ScrollBlocks(MouseState ms)
        {
            if (currentBlock > BlockRegistry.BlockCount - 1) currentBlock = 1;
            if (currentBlock < 1) currentBlock = 1;

            if (ms.ScrollDelta.Y < 0) currentBlock--;
            if (ms.ScrollDelta.Y > 0) currentBlock++;
        }

        //tries to remove a block from the world by setting it with air
        public static void TryBreakBlock(ChunkManager world, RaycastHit hit)
        {
            BlockState air = BlockRegistry.GetBlock("air").DefaultState;
            world.SetBlock(hit.blockPos, air);
        }

        //tries to place a block in the world if we are not colliding with where the block will be
        public void TryPlaceBlock(ChunkManager world, RaycastHit hit)
        {
            PhysicsObj? rb = Entity.GetComponent<PhysicsObj>();
            if (rb == null) return;

            CollisionShape predictedShape = BlockRegistry.GetBlock(currentBlock).GetPredictedCollisionShape(hit.blockPos, hit.faceNormal,
            world.GetBlock(hit.blockPos), world);

            if (!rb.noClip && BlockRegistry.GetBlock(currentBlock).physicsSolid)
                foreach (var aabb in predictedShape.aabbs)
                    if (AABBHelpers.IntersectsLocal(aabb, AABBHelpers.GetAABB(rb.position, rb.boundsMin, rb.boundsMax), hit.blockPos + hit.faceNormal, Vector3d.Zero)) return;

            BlockRegistry.GetBlock(currentBlock).PlaceBlockState(hit.blockPos, hit.faceNormal, world.GetBlock(hit.blockPos), world);
        }

        //spawns in a dummy rigid body into the world
        public void TrySpawnEntity(KeyboardState kb)
        {
            const int throwForce = 30;
            if (kb.IsKeyPressed(Keys.Y))
            {
                if (entCounter >= 500) return;

                entCounter++;
                Entity testEntity = EntityManager.AddEntity("physicsOBJ" + entCounter);
                testEntity.Transform.localPosition = Transform.WorldPosition;
                PhysicsObj rb = testEntity.AddComponent<PhysicsObj>();

                rb.boundsMin = new(-0.3, 0, -0.3);
                rb.boundsMax = new(0.3, 1.8, 0.3);

                DebugWireBox box = testEntity.AddComponent<DebugWireBox>();
                box.min = new(-0.3f, 0f, -0.3f);
                box.max = new(0.3f, 1.8f, 0.3f);
                box.SetUpRenderBox(color: new(1, 0, 0));

                EntityRender render = testEntity.AddComponent<EntityRender>();
                render.LoadModel("cloveModel.json", "Wither_Skeleten");
                testEntity.AddComponent<ZombieAnimation>();

                rb.AddImpulse(Transform.Forward.Normalized() * throwForce);
            }
        }
    }
}