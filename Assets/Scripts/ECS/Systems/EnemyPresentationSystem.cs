using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

[UpdateInGroup(typeof(PresentationSystemGroup), OrderFirst = true)]
public partial struct EnemyPresentationSystem : ISystem
{
    public void OnCreate(ref SystemState s)
    {
        s.RequireForUpdate<EnemyTag>();
    }

    public void OnUpdate(ref SystemState s)
    {
        EntityManager em = s.EntityManager;

        // Snapshot all entities that still carry EnemyVisualSet
        NativeList<Entity> toInit = new NativeList<Entity>(Allocator.Temp);
        foreach (var (_, e) in SystemAPI.Query<EnemyVisualSet>().WithEntityAccess())
        {
            toInit.Add(e);
        }

        // Instantiate proxy GameObjects and attach Animator/Transform
        for (int i = 0; i < toInit.Length; i++)
        {
            Entity e = toInit[i];
            EnemyVisualSet set = em.GetComponentObject<EnemyVisualSet>(e);

            if (set == null || set.Prefabs == null || set.Prefabs.Length == 0)
            {
                // No valid prefab, remove marker and skip
                em.RemoveComponent<EnemyVisualSet>(e);
                continue;
            }

            // Randomly choose one prefab from the set
            GameObject chosen = set.Prefabs[Random.Range(0, set.Prefabs.Length)];
            if (chosen == null)
            {
                em.RemoveComponent<EnemyVisualSet>(e);
                continue;
            }

            // Instantiate the proxy GameObject
            GameObject go = Object.Instantiate(chosen);
            go.name = $"EnemyProxy_{e.Index}";
            go.SetActive(true);

            // Grab Animator from self or children
            Animator anim = go.GetComponentInChildren<Animator>(true);
            if (anim == null)
            {
                Debug.LogError($"[{go.name}] Missing Animator in prefab.");
                Object.Destroy(go);
                em.RemoveComponent<EnemyVisualSet>(e);
                continue;
            }

            // Initialize animator for deterministic first-frame pose
            anim.enabled = true;
            anim.applyRootMotion = false;
            anim.updateMode = AnimatorUpdateMode.Normal;          
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;  
            anim.speed = 1f;
            anim.Rebind();
            anim.Update(0f);

            // Attach managed proxies to entity
            em.AddComponentObject(e, new EnemyTransformProxy { Transform = go.transform });
            em.AddComponentObject(e, new EnemyAnimatorProxy { Animator = anim });

            // Remove authoring-time visual set to avoid re-initialization
            em.RemoveComponent<EnemyVisualSet>(e);
        }
        toInit.Dispose();

        // Sync ECS transform and Animator parameters every frame
        foreach (var (l2w, goT, goA, spd) in
                 SystemAPI.Query<RefRO<LocalToWorld>, EnemyTransformProxy, EnemyAnimatorProxy, RefRO<EnemySpeed>>())
        {
            // Sync ECS LocalToWorld -> GameObject Transform
            if (goT.Transform != null)
            {
                goT.Transform.SetPositionAndRotation(
                    (Vector3)l2w.ValueRO.Position,
                    (Quaternion)l2w.ValueRO.Rotation
                );
            }

            // Drive Animator with "Run" bool based on movement speed
            if (goA.Animator != null)
            {
                bool isRunning = spd.ValueRO.Value > 0.01f;
                goA.Animator.SetBool("Run", isRunning);
            }
        }

        // Cleanup proxies for entities marked PendingDestroy
        NativeList<Entity> toKillPending = new NativeList<Entity>(Allocator.Temp);

        foreach (var (goT, e) in SystemAPI.Query<EnemyTransformProxy>()
                                          .WithAll<PendingDestroy>()
                                          .WithEntityAccess())
        {
            if (goT.Transform != null)
            {
                Object.Destroy(goT.Transform.gameObject);
            }
            toKillPending.Add(e);
        }

        for (int i = 0; i < toKillPending.Length; i++)
        {
            Entity e = toKillPending[i];

            if (em.HasComponent<EnemyTransformProxy>(e))
            {
                em.RemoveComponent<EnemyTransformProxy>(e);
            }
            if (em.HasComponent<EnemyAnimatorProxy>(e))
            {
                em.RemoveComponent<EnemyAnimatorProxy>(e);
            }

            // Destroy entity itself
            em.DestroyEntity(e);
        }

        toKillPending.Dispose();
    }
}
