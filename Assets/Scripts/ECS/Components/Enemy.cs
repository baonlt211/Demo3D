using Unity.Entities;
using UnityEngine;

// Tag to mark an entity as an Enemy
public struct EnemyTag : IComponentData { }

// Tag component to mark an entity for destruction.
// Systems can check for this tag and safely clean up the entity
public struct PendingDestroy : IComponentData { }

// Enemy movement speed
public struct EnemySpeed : IComponentData
{
    public float Value;
}

// Per-enemy cooldown timer to prevent animation spamming.
public struct AttackCooldown : IComponentData
{
    public float Time;
}

// Enemy collision radius (used for spacing / overlap checks)
public struct EnemyRadius : IComponentData
{
    public float Value;
}

// Managed component holding multiple visuals
public class EnemyVisualSet : IComponentData
{
    public GameObject[] Prefabs;
}

// Runtime reference to the spawned GameObject’s Transform
public class EnemyTransformProxy : IComponentData
{
    public Transform Transform;
}

// Runtime reference to the Animator on the spawned GameObject
public class EnemyAnimatorProxy : IComponentData
{
    public Animator Animator;
}