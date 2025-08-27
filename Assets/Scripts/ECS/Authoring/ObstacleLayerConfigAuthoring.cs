using Unity.Entities;
using UnityEngine;

public class ObstacleLayerConfigAuthoring : MonoBehaviour
{
    [Tooltip("Physics LayerMask used to detect obstacles in the room.")]
    [SerializeField] private LayerMask m_obstacleMask;

    class Baker : Baker<ObstacleLayerConfigAuthoring>
    {
        public override void Bake(ObstacleLayerConfigAuthoring authoring)
        {
            // entity to hold the obstacle layer mask
            var entity = CreateAdditionalEntity(TransformUsageFlags.None);

            AddComponent(entity, new ObstacleLayerMask
            {
                Value = authoring.m_obstacleMask.value
            });
        }
    }
}
