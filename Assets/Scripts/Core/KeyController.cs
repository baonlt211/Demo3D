using System.Collections;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

public class KeyController : MonoBehaviour
{
    [SerializeField] private float m_spawnDelaySeconds;
    [SerializeField] private LayerMask m_obstacleMask;
    [SerializeField] private string m_playerTag;
    [SerializeField] private GameObject m_keyEffect;

    [Tooltip("Default drop position")]
    [SerializeField] private Transform m_defaultDropTransform;

    // cache from RoomBox
    private Matrix4x4 _roomToWorld;
    private Vector3 _centerLocal, _halfExtentsLocal;
    private float _floorYLocal;

    private EntityManager _entityManager;
    private EntityQuery _roomBoxQuery;

    private void OnEnable()
    {
        _entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
        _roomBoxQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<RoomBox>());
        StartCoroutine(InitRoomAndDropKey());
    }

    private void OnDisable()
    {
        if (_roomBoxQuery != null)
        {
            _roomBoxQuery.Dispose();
        }
    }

    private IEnumerator InitRoomAndDropKey()
    {
        // Wait SubScene convert and create RoomBox entity done
        while (_roomBoxQuery.CalculateEntityCount() == 0)
        {
            yield return null;
        }

        var roomBox = _roomBoxQuery.GetSingleton<RoomBox>();
        _roomToWorld = roomBox.RoomToWorld;
        _centerLocal = roomBox.LocalCenter;
        _halfExtentsLocal = roomBox.LocalHalfExtents;
        _floorYLocal = roomBox.LocalFloorY;

        m_keyEffect.SetActive(false);
        GetComponent<MeshRenderer>().enabled = false;
        GetComponent<Collider>().enabled = false;
    
        yield return new WaitForSeconds(Mathf.Max(0f, m_spawnDelaySeconds));

        SpawnKey();
    }

    private void SpawnKey()
    {
        Vector3 pos = GetDropPosition();
        transform.position = pos;
        GetComponent<MeshRenderer>().enabled = true;
        GetComponent<Collider>().enabled = true;
        m_keyEffect.SetActive(true);
    }

    // Find a valid drop position inside the room.
    // The position must not overlap with obstacles, the player, or other enemies.
    private Vector3 GetDropPosition()
    {
        const int MaxTries = 64; // Maximum attempts to find a valid position

        // BoxCollider of this room (used to get half size in world space)
        var box = GetComponent<BoxCollider>();
        Vector3 halfSize = Vector3.Scale(box.size * 0.5f, transform.lossyScale);

        // Default values
        Vector3 playerPos = Vector3.zero;
        float playerR = 0.5f;

        // If there is a PlayerState singleton in ECS, fetch real values
        if (_entityManager.HasComponent<PlayerState>(_entityManager.CreateEntityQuery(typeof(PlayerState)).GetSingletonEntity()))
        {
            var ps = _entityManager.CreateEntityQuery(typeof(PlayerState)).GetSingleton<PlayerState>();
            playerPos = ps.Position;
            playerR = ps.Radius;
        }

        // Query ECS for all enemies' transforms and radius
        var qEnemy = _entityManager.CreateEntityQuery(typeof(EnemyTag), typeof(LocalTransform), typeof(EnemyRadius));
        var enemyPositions = qEnemy.ToComponentDataArray<LocalTransform>(Allocator.Temp);
        var enemyRadii = qEnemy.ToComponentDataArray<EnemyRadius>(Allocator.Temp);

        // Try multiple times to find a valid spawn point
        for (int i = 0; i < MaxTries; i++)
        {
            // Pick a random local position inside the box
            float lx = UnityEngine.Random.Range(_centerLocal.x - _halfExtentsLocal.x, _centerLocal.x + _halfExtentsLocal.x);
            float lz = UnityEngine.Random.Range(_centerLocal.z - _halfExtentsLocal.z, _centerLocal.z + _halfExtentsLocal.z);
            float ly = _floorYLocal + halfSize.y; // floor height

            // Convert to world position
            Vector3 w = _roomToWorld.MultiplyPoint3x4(new Vector3(lx, ly, lz));

            // Avoid obstacles
            if (Physics.CheckBox(w, halfSize, Quaternion.identity, m_obstacleMask, QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            // Avoid overlapping with the player
            float2 dP = new float2(w.x - playerPos.x, w.z - playerPos.z);
            float playerMinGap = playerR + halfSize.magnitude;
            if (math.lengthsq(dP) < playerMinGap * playerMinGap)
            {
                continue;
            }

            // Avoid overlapping with enemies
            bool nearEnemy = false;
            for (int j = 0; j < enemyPositions.Length; j++)
            {
                Vector3 ep = enemyPositions[j].Position;
                float r = enemyRadii[j].Value + halfSize.magnitude;
                float2 dE = new float2(w.x - ep.x, w.z - ep.z);

                if (math.lengthsq(dE) < r * r)
                {
                    nearEnemy = true;
                    break;
                }
            }

            if (nearEnemy)
            {
                continue;
            }

            enemyPositions.Dispose();
            enemyRadii.Dispose();
            return w;
        }

        // No valid position found after all attempts
        enemyPositions.Dispose();
        enemyRadii.Dispose();
        return m_defaultDropTransform.position;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(m_playerTag))
        {
            return;
        }

        gameObject.SetActive(false);
        GameManager.Instance.CleanupEnemiesAndSpawner();
        GameManager.Instance.CollectKey();
    }
}
