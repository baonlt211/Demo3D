using Unity.Entities;
using UnityEngine;

public class EnemySpawnerAuthoring : MonoBehaviour
{
    [Header("Enemy Prefab")]
    [Tooltip("List of enemy prefabs (GameObjects). ECS will spawn them randomly.")]
    [SerializeField] private GameObject m_enemyPrefab;

    [Header("Spawn Settings")]
    [Min(0.01f), Tooltip("Interval between spawns in seconds.")]
    [SerializeField] private float m_spawnIntervalSeconds;

    [Min(0f), Tooltip("Minimum allowed spawn distance to the player.")]
    [SerializeField] private float m_minSpawnDistanceToPlayer;

    [Min(1), Tooltip("Maximum number of enemies that can exist at the same time.")]
    [SerializeField] private int maxEnemies;

    [Tooltip("Default spawn position")]
    [SerializeField] private Transform m_defaultSpawnTransform;

    class Baker : Baker<EnemySpawnerAuthoring>
    {
        public override void Bake(EnemySpawnerAuthoring authoring)
        {
            var spawnerEntity = CreateAdditionalEntity(TransformUsageFlags.None);

            var prefabEntity = authoring.m_enemyPrefab != null
                ? GetEntity(authoring.m_enemyPrefab, TransformUsageFlags.Dynamic | TransformUsageFlags.Renderable)
                : Entity.Null;

            var defaultSpawnPosition = authoring.m_defaultSpawnTransform != null
                ? authoring.m_defaultSpawnTransform.position
                : Vector3.zero;

            // Add spawner config
            AddComponent(spawnerEntity, new EnemySpawner
            {
                Interval = Mathf.Max(0.01f, authoring.m_spawnIntervalSeconds),
                Timer = 0f,
                MinSpawnDistToPlayer = Mathf.Max(0f, authoring.m_minSpawnDistanceToPlayer),
                MaxCount = Mathf.Max(1, authoring.maxEnemies),
                IsDisabled = false,
                Prefab = prefabEntity,
                DefaultPosition = defaultSpawnPosition
            });
        }
    }
}
