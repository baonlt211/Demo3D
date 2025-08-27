using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

// Checks if enemies are close enough to the player to trigger the "Attack" animation.
// Runs after EnemyPresentationSystem so Animator proxies exist.
[UpdateInGroup(typeof(PresentationSystemGroup))]
[UpdateAfter(typeof(EnemyPresentationSystem))]
[BurstCompile]
public partial struct EnemyAttackAnimSystem : ISystem
{
    private const float ATTACK_COOLDOWN = 0.35f;

    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerState>();
        state.RequireForUpdate<EnemyTag>();
    }

    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingleton<PlayerState>(out var playerState))
        {
            return;
        }

        float3 playerPos = playerState.Position;
        float  playerRadius = playerState.Radius;
        float  deltaTime = SystemAPI.Time.DeltaTime;

        // Create an ECB to record structural changes safely during iteration
        var ecb = SystemAPI
            .GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);

        // For fast HasComponent checks without structural writes
        var cooldownLookup = state.GetComponentLookup<AttackCooldown>(true);

        foreach (var (localTransform, enemyRadius, animatorProxy, entity) in
                 SystemAPI.Query<RefRO<LocalTransform>, RefRO<EnemyRadius>, EnemyAnimatorProxy>()
                          .WithAll<EnemyTag>()
                          .WithEntityAccess())
        {
            float3 toEnemy = playerPos - localTransform.ValueRO.Position;
            toEnemy.y = 0f;
            float combinedRadius = enemyRadius.ValueRO.Value + playerRadius;

            bool inRange = math.lengthsq(toEnemy) <= (combinedRadius * combinedRadius);
            if (!inRange)
            {
                continue;
            }

            if (animatorProxy.Animator == null)
            {
                continue;
            }

            // Read cooldown if exists; if not, treat as 0
            float cd = 0f;
            if (cooldownLookup.HasComponent(entity))
            {
                cd = cooldownLookup[entity].Time;
            }

            if (cd <= 0f)
            {
                animatorProxy.Animator.SetTrigger("Attack");

                // If cooldown exists -> set; if not -> add
                if (cooldownLookup.HasComponent(entity))
                {
                    ecb.SetComponent(entity, new AttackCooldown { Time = ATTACK_COOLDOWN });
                }
                else
                {
                    ecb.AddComponent(entity, new AttackCooldown { Time = ATTACK_COOLDOWN });
                }
            }
            else
            {
                cd -= deltaTime;
                ecb.SetComponent(entity, new AttackCooldown { Time = cd });
            }
        }
    }
}
