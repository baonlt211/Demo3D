using Unity.Entities;
using UnityEngine;

// Update ECS with the player's current position and radius
// This allows ECS systems to query PlayerState instead of relying on GameObject.
public class PlayerStateBridge : MonoBehaviour
{
    [SerializeField] private float m_radius;
    private EntityManager _entityManager;
    private Entity _entity;

    private void Awake()
    {
        _entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
        _entity = _entityManager.CreateEntity(typeof(PlayerState));
    }

    private void LateUpdate()
    {
        if (!_entityManager.Exists(_entity))
        {
            return;
        }

        _entityManager.SetComponentData(_entity, new PlayerState
        {
            Position = transform.position,
            Radius = m_radius
        });
    }
}
