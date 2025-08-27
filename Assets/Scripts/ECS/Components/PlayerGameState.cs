using Unity.Entities;
using Unity.Mathematics;

// Holds player position and collision radius for ECS systems.
public struct PlayerState : IComponentData
{
    // Player world position
    public float3 Position;

    // Player collision radius
    public float Radius;
}

// Event tag to request lose
public struct LoseRequest : IComponentData { }
