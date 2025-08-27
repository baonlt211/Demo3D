using Unity.Entities;
using Unity.Mathematics;

// Control enemy spawner
public struct EnemySpawner : IComponentData
{
    // Time interval between spawns (seconds)
    public float Interval;
    // Internal timer accumulator used by the system
    public float Timer;
    // Minimum allowed distance from the player when spawning
    public float MinSpawnDistToPlayer;
    // Maximum number of enemies allowed in the scene
    public int MaxCount;
    // Maximum number of enemies allowed in the scene
    public bool IsDisabled;
    // The enemy prefab to instantiate
    public Entity Prefab;
    // Default spawn position
    public float3 DefaultPosition;
}
