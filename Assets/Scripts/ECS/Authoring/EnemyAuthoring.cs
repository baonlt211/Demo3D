using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

public class EnemyAuthoring : MonoBehaviour
{
    [Header("Enemy Settings")]
    [Tooltip("Movement speed of the enemy (units per second).")]
    [SerializeField] private float m_speed;

    [Tooltip("Collision radius of the enemy, used for spawn checks and player overlap.")]
    [SerializeField] private float m_radius;

    [Header("Visual Prefab")]
    [Tooltip("Prefab containing the Mesh and Animator for the enemy's visual representation.")]
    [SerializeField] private GameObject[] m_visualPrefabs;

    class Baker : Baker<EnemyAuthoring>
    {
        public override void Bake(EnemyAuthoring authoring)
        {
            // Create an ECS entity for this enemy
            var entity = GetEntity(TransformUsageFlags.Dynamic);

            // Tag to identify this entity as an Enemy
            AddComponent<EnemyTag>(entity);

            // Movement speed of the enemy
            AddComponent(entity, new EnemySpeed { Value = authoring.m_speed });

            // Collision radius, with a minimum clamp to avoid zero
            AddComponent(entity, new EnemyRadius { Value = math.max(0.01f, authoring.m_radius) });

            // LocalTransform is for position/rotation/scale updates
            AddComponent<LocalTransform>(entity);

            // Store the whole visual set
            // Pick randomly in EnemyPresentationSystem.
            if (authoring.m_visualPrefabs != null && authoring.m_visualPrefabs.Length > 0)
            {
                AddComponentObject(entity, new EnemyVisualSet { Prefabs = authoring.m_visualPrefabs });
            }
        }
    }
}
