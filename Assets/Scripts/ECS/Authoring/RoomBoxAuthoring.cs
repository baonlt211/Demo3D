using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class RoomBoxAuthoring : MonoBehaviour
{
    [SerializeField] private BoxCollider m_roomBoxCollider;

    class Baker : Baker<RoomBoxAuthoring>
    {
        public override void Bake(RoomBoxAuthoring a)
        {
            var entity = CreateAdditionalEntity(TransformUsageFlags.None);
            var tr = a.m_roomBoxCollider.transform;

            AddComponent(entity, new RoomBox
            {
                // Center of the room in local space (relative to room root)
                LocalCenter = a.m_roomBoxCollider.center,

                // Half size (extents) of the room in local space
                LocalHalfExtents = a.m_roomBoxCollider.size * 0.5f,

                // Matrix to convert from local space (room) to world space
                RoomToWorld = tr.localToWorldMatrix,

                // Matrix to convert from world space back to local space (room)
                WorldToRoom = math.inverse(tr.localToWorldMatrix),

                // Floor Y coordinate in local space (bottom face of the room collider)
                LocalFloorY = a.m_roomBoxCollider.center.y - a.m_roomBoxCollider.size.y * 0.5f
            });
        }
    }
}
