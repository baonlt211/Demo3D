using Unity.Entities;

// Storing the physics LayerMask used for obstacles
public struct ObstacleLayerMask : IComponentData
{
    // Physics layer mask for obstacles
    public int Value;
}
