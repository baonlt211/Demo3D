using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[BurstCompile]
public partial struct EnemyHitPlayerSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerState>();
        state.RequireForUpdate<EnemyTag>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // Get player position and radius from singleton.
        PlayerState player = SystemAPI.GetSingleton<PlayerState>();
        float3 playerPos = player.Position;
        float playerRadius = player.Radius;

        bool playerHit = false;

        // Iterate through all enemies and check circle overlap in XZ plane.
        foreach (var (lt, er, _) in SystemAPI
                     .Query<RefRO<LocalTransform>, RefRO<EnemyRadius>, RefRO<EnemyTag>>())
        {
            float3 delta = playerPos - lt.ValueRO.Position;
            delta.y = 0f;

            float sumRadius = playerRadius + er.ValueRO.Value;

            if (math.lengthsq(delta) <= sumRadius * sumRadius)
            {
                playerHit = true;
                break;
            }
        }

        if (!playerHit)
        {
            return;
        }

        // avoid call many times
        var hasReq = SystemAPI.QueryBuilder().WithAll<LoseRequest>().Build().CalculateEntityCount() > 0;
        if (hasReq)
        {
            return;
        }

        var ecb = SystemAPI
            .GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);

        Entity e = ecb.CreateEntity();
        ecb.AddComponent<LoseRequest>(e);
    }
}
