using StarterAssets;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private GameOverController m_gameOverController;
    [SerializeField] private ThirdPersonController m_playerController;

    public static GameManager Instance { get; private set; }
    public bool HasKey { get; private set; } = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }

        HasKey = false;
    }

    public void CollectKey()
    {
        HasKey = true;
    }

    public void ShowLose()
    {
        CleanupEnemiesAndSpawner();
        m_playerController.enabled = false;
        m_gameOverController.gameObject.SetActive(true);
        m_gameOverController.ShowLose();
    }

    public void ShowWin()
    {
        m_playerController.enabled = false;
        m_gameOverController.gameObject.SetActive(true);
        m_gameOverController.ShowWin();
    }

    public void CleanupEnemiesAndSpawner()
    {
        var em = World.DefaultGameObjectInjectionWorld.EntityManager;

        // Disable spawner
        var qSpawn = em.CreateEntityQuery(ComponentType.ReadOnly<EnemySpawner>());
        if (qSpawn.CalculateEntityCount() > 0)
        {
            var spawnerE = qSpawn.GetSingletonEntity();
            var sp = em.GetComponentData<EnemySpawner>(spawnerE);
            sp.IsDisabled = true;
            em.SetComponentData(spawnerE, sp);
        }
        qSpawn.Dispose();

        // Mark all enemies PendingDestroy (so presentation system destroys proxy GameObjects too)
        var qEnemy = em.CreateEntityQuery(ComponentType.ReadOnly<EnemyTag>());
        using (var arr = qEnemy.ToEntityArray(Allocator.Temp))
        {
            foreach (var e in arr)
            {
                if (!em.HasComponent<PendingDestroy>(e))
                {
                    em.AddComponent<PendingDestroy>(e);
                }
            }
        }
        qEnemy.Dispose();
    }
}
