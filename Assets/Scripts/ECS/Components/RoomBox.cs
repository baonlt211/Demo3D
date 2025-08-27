using Unity.Entities;
using Unity.Mathematics;

public struct RoomBox : IComponentData
{
    // Center of the room in local space (relative to the Room root transform)
    public float3 LocalCenter;

    // Half size of the room in local space (BoxCollider.size * 0.5f)
    // Used for random point generation inside the room bounds
    public float3 LocalHalfExtents;

    // Matrix to transform a point from room-local space to world space
    public float4x4 RoomToWorld;

    // Inverse matrix to transform a point from world space to room-local space
    public float4x4 WorldToRoom;

    // Y coordinate of the floor in local space (bottom face of the BoxCollider)
    public float LocalFloorY;
}
