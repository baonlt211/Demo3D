using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(PresentationSystemGroup))]
public partial struct LoseReceiveSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<LoseRequest>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var em = state.EntityManager;

        // Build a query for all LoseRequest event tag
        var q = em.CreateEntityQuery(ComponentType.ReadOnly<LoseRequest>());
        var reqs = q.ToEntityArray(Allocator.Temp);

        // Nothing to process this frame
        if (reqs.Length == 0)
        {
            return;
        }

        GameManager.Instance?.ShowLose();

        // Remove all LoseRequest entities so don't retrigger
        em.DestroyEntity(reqs);
    }
}
