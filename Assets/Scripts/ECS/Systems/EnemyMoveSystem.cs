using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[BurstCompile]
public partial struct EnemyMoveSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState s)
    {
        s.RequireForUpdate<RoomBox>();
        s.RequireForUpdate<PlayerState>();
    }

    static float3 ClampInRoom(in RoomBox rb, float3 w)
    {
        float3 l = math.mul(rb.WorldToRoom, new float4(w, 1)).xyz;
        float3 min = rb.LocalCenter - rb.LocalHalfExtents;
        float3 max = rb.LocalCenter + rb.LocalHalfExtents;
        l.x = math.clamp(l.x, min.x, max.x);
        l.z = math.clamp(l.z, min.z, max.z);
        l.y = 0f;
        return math.mul(rb.RoomToWorld, new float4(l, 1)).xyz;
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState s)
    {
        var rb = SystemAPI.GetSingleton<RoomBox>();
        var ps = SystemAPI.GetSingleton<PlayerState>();
        float3 playerPos = ps.Position;
        float playerR = ps.Radius;

        float dt = SystemAPI.Time.DeltaTime;
        uint bucket = (uint)SystemAPI.Time.ElapsedTime & 3u;

        // Snapshot enemies for neighbor search (spatial hash)
        var q = SystemAPI.QueryBuilder()
                         .WithAll<EnemyTag, LocalTransform, EnemyRadius>()
                         .Build();

        int n = q.CalculateEntityCount();
        if (n == 0)
        {
            return;
        }

        NativeArray<Entity> ents = q.ToEntityArray(s.WorldUpdateAllocator);
        NativeArray<LocalTransform> snapsLT = q.ToComponentDataArray<LocalTransform>(s.WorldUpdateAllocator);
        NativeArray<EnemyRadius> snapsR = q.ToComponentDataArray<EnemyRadius>(s.WorldUpdateAllocator);

        // Entity -> index in snapshot
        var indexOf = new NativeParallelHashMap<Entity, int>(n, Allocator.TempJob);
        for (int i = 0; i < n; i++)
        {
            indexOf.TryAdd(ents[i], i);
        }

        // Uniform grid
        float cellSize = 2f * math.max(0.25f, AverageRadius(snapsR));
        var grid = new NativeParallelMultiHashMap<int2, int>(n, Allocator.TempJob);

        for (int i = 0; i < n; i++)
        {
            int2 c = CellOf(snapsLT[i].Position, cellSize);
            grid.Add(c, i);
        }

        // 9 neighbor cell offsets
        NativeArray<int2> offsets = new NativeArray<int2>(9, Allocator.TempJob);
        offsets[0] = new int2(-1, -1); offsets[1] = new int2(0, -1); offsets[2] = new int2(1, -1);
        offsets[3] = new int2(-1, 0); offsets[4] = new int2(0, 0); offsets[5] = new int2(1, 0);
        offsets[6] = new int2(-1, 1); offsets[7] = new int2(0, 1); offsets[8] = new int2(1, 1);

        // Move job
        var job = new MoveJob
        {
            dt = dt,
            playerPos = playerPos,
            playerR = playerR,
            rb = rb,
            bucket = bucket,

            // neighbor data (read-only snapshots)
            snapsLT = snapsLT,
            snapsR = snapsR,
            indexOf = indexOf,
            grid = grid,
            cellSize = cellSize,
            neighborOffsets = offsets,
            repelScale = 10f,
            extraPadding = 0.0f
        };

        s.Dependency = job.ScheduleParallel(s.Dependency);

        // dispose native containers after job
        indexOf.Dispose(s.Dependency);
        grid.Dispose(s.Dependency);
        offsets.Dispose(s.Dependency);
    }

    static float AverageRadius(NativeArray<EnemyRadius> r)
    {
        if (r.Length == 0)
        {
            return 0.5f;
        }
        float sum = 0f;
        for (int i = 0; i < r.Length; i++)
        {
            sum += r[i].Value;
        }
        return math.max(0.01f, sum / r.Length);
    }

    static int2 CellOf(float3 p, float cell)
    {
        return new int2((int)math.floor(p.x / cell), (int)math.floor(p.z / cell));
    }

    [BurstCompile]
    partial struct MoveJob : IJobEntity
    {
        // movement
        public float dt;
        public float3 playerPos;
        public float playerR;
        public RoomBox rb;
        public uint bucket;

        // neighbor search (snapshots)
        [ReadOnly] public NativeArray<LocalTransform> snapsLT;
        [ReadOnly] public NativeArray<EnemyRadius> snapsR;
        [ReadOnly] public NativeParallelHashMap<Entity, int> indexOf;
        [ReadOnly] public NativeParallelMultiHashMap<int2, int> grid;
        [ReadOnly] public NativeArray<int2> neighborOffsets;
        [ReadOnly] public float cellSize;

        // separation tuning
        [ReadOnly] public float repelScale;   // push speed when overlapping
        [ReadOnly] public float extraPadding; // add-on beyond r_i + r_j

        void Execute(ref LocalTransform lt, in EnemySpeed spd, in EnemyRadius er, Entity e)
        {
            // chase player
            float3 toP = playerPos - lt.Position; toP.y = 0f;
            float dist = math.length(toP);
            float3 dir = dist > 1e-4f ? toP / dist : float3.zero;

            float3 delta = dir * spd.Value * dt;
            float3 np = lt.Position + delta;

            float rSum = er.Value + playerR;
            float3 toP2 = playerPos - np; toP2.y = 0f;
            float dist2 = math.length(toP2);

            if (dist2 < rSum - 1e-4f)
            {
                float3 n = dist2 > 1e-4f ? toP2 / dist2 : float3.zero;
                np = playerPos - n * rSum;

                float dotNV = math.dot(delta, n);
                float3 vTan = delta - dotNV * n;
                np += vTan * 0.5f;
            }

            // Enemy-enemy separation
            if (indexOf.TryGetValue(e, out int myIdx))
            {
                float3 repel = 0f;
                int2 myCell = CellOf(snapsLT[myIdx].Position, cellSize);

                for (int k = 0; k < neighborOffsets.Length; k++)
                {
                    int2 c = myCell + neighborOffsets[k];
                    if (!grid.TryGetFirstValue(c, out int idx, out var it))
                    {
                        continue;
                    }
                    do
                    {
                        if (idx == myIdx)
                        {
                            continue;
                        }

                        float3 pj = snapsLT[idx].Position;
                        float rj = snapsR[idx].Value;

                        float3 d = np - pj; d.y = 0f;
                        float dlen = math.length(d);
                        float need = er.Value + rj + extraPadding;

                        if (dlen > 1e-4f && dlen < need)
                        {
                            float3 n = d / dlen;
                            float depth = need - dlen; // overlap depth
                            repel += n * depth; // accumulate push
                        }
                    }
                    while (grid.TryGetNextValue(out idx, ref it));
                }

                if (!math.all(repel == 0f))
                {
                    // scale by speed and dt (soft push)
                    np += math.normalizesafe(repel) * (repelScale * dt);
                }
            }

            // clamp in room + face player sparsely
            np = ClampInRoom(rb, np);

            if ((((uint)math.hash(lt.Position.xz)) & 3u) == bucket && dist > 1e-4f)
            {
                lt.Rotation = quaternion.LookRotationSafe(dir, math.up());
            }

            lt.Position = np;
        }
    }
}
