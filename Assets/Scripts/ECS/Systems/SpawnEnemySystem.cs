using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
public partial struct SpawnEnemySystem : ISystem
{
    // Random generator for enemy spawn positions
    private Unity.Mathematics.Random _randomSpawnPositionGenerator;

    [BurstCompile]
    public void OnCreate(ref SystemState s)
    {
        // Require these components to exist before the system can run
        s.RequireForUpdate<RoomBox>();          // Defines playable room area
        s.RequireForUpdate<ObstacleLayerMask>(); // Contains LayerMask for obstacle checks
        s.RequireForUpdate<EnemySpawner>();     // Spawner config (interval, max count, etc.)
        s.RequireForUpdate<PlayerState>();      // Player position + radius

        // Initialize random generator with fixed seed
        _randomSpawnPositionGenerator = new Unity.Mathematics.Random(0xA1B2C3D4);
    }

    // Pick a random point inside the room bounds in local space,
    // then convert it to world space
    static float3 RandInRoom(in RoomBox roomBox, ref Unity.Mathematics.Random randomGenerator)
    {
        float3 l = roomBox.LocalCenter + randomGenerator.NextFloat3(-roomBox.LocalHalfExtents, roomBox.LocalHalfExtents);
        l.y = roomBox.LocalFloorY; // Align to floor
        return math.mul(roomBox.RoomToWorld, new float4(l, 1)).xyz;
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState s)
    {
        // Room info (bounds and transforms)
        var roomBox = SystemAPI.GetSingleton<RoomBox>();

        // Obstacle collision layers (used for Physics.CheckSphere)
        var obstacleCollisionLayerMask = SystemAPI.GetSingleton<ObstacleLayerMask>();

        // Spawner
        var spawnerEntity = SystemAPI.GetSingletonEntity<EnemySpawner>();
        var enemySpawner = SystemAPI.GetComponent<EnemySpawner>(spawnerEntity);

        if (enemySpawner.IsDisabled)
        {
            return; // Spawner disabled (after picking up a key)
        }

        // enemy prefab
        if (enemySpawner.Prefab == Entity.Null)
        {
            return;
        }

        // Limit max enemies alive
        int enemyCount = SystemAPI.QueryBuilder()
                                  .WithAll<EnemyTag>()
                                  .Build()
                                  .CalculateEntityCount();
        if (enemyCount >= enemySpawner.MaxCount)
        {
            return;
        }

        // Handle spawn timer
        enemySpawner.Timer += SystemAPI.Time.DeltaTime;
        if (enemySpawner.Timer < enemySpawner.Interval)
        {
            SystemAPI.SetComponent(spawnerEntity, enemySpawner);
            return;
        }

        enemySpawner.Timer -= enemySpawner.Interval;
        SystemAPI.SetComponent(spawnerEntity, enemySpawner);

        // Get player info
        var playerState = SystemAPI.GetSingleton<PlayerState>();
        var playerPosition = playerState.Position;
        var playerRadius = playerState.Radius;

        // Use enemy radius (for safe spawn distance)
        float enemyRadius = 0.7f; // fallback radius if no enemy exists
        foreach (var (radius, _) in SystemAPI.Query<RefRO<EnemyRadius>, RefRO<EnemyTag>>())
        {
            enemyRadius = radius.ValueRO.Value;
            break;
        }

        // Try multiple times to find valid spawn position
        const int MaxTries = 24;
        float3 pos = enemySpawner.DefaultPosition;

        for (int i = 0; i < MaxTries; i++)
        {
            var randomPosition = RandInRoom(roomBox, ref _randomSpawnPositionGenerator);

            // Check distance from player
            float minGap = enemySpawner.MinSpawnDistToPlayer + playerRadius + enemyRadius;
            float2 d = new float2(randomPosition.x - playerPosition.x, randomPosition.z - playerPosition.z);

            if (math.lengthsq(d) < minGap * minGap)
            {
                continue;
            }

            // Check collision with obstacles
            const float epsilon = 0.02f;
            if (Physics.CheckSphere(randomPosition, enemyRadius + epsilon, obstacleCollisionLayerMask.Value, QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            pos = randomPosition;
            break;
        }

        var enemyPrefab = enemySpawner.Prefab;

        // Preserve prefab rotation/scale
        var prefabLocalTransform = SystemAPI.GetComponent<LocalTransform>(enemyPrefab);

        // Place on floor
        pos.y = FloorYWorld(roomBox);

        // Instantiate enemy
        var ecb = new EntityCommandBuffer(Allocator.Temp);
        var e = ecb.Instantiate(enemyPrefab);
        ecb.SetComponent(e, LocalTransform.FromPositionRotationScale(
            pos,
            prefabLocalTransform.Rotation,
            prefabLocalTransform.Scale
        ));
        ecb.Playback(s.EntityManager);
        ecb.Dispose();
    }

    // Returns world Y coordinate of the room’s floor
    static float FloorYWorld(in RoomBox rb)
    {
        float4 w = math.mul(rb.RoomToWorld,
                   new float4(rb.LocalCenter.x, rb.LocalFloorY, rb.LocalCenter.z, 1));
        return w.y;
    }
}
