using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject m_win;
    [SerializeField] private GameObject m_lose;
    [SerializeField] private Button m_retry;

    private void Awake()
    {
        if (m_retry != null)
        {
            m_retry.onClick.AddListener(OnRetryClicked);
        }
    }

    public void ShowWin()
    {
        if (m_win)
        {
            m_win.SetActive(true);
        }

        if (m_lose)
        {
            m_lose.SetActive(false);
        }
    }

    public void ShowLose()
    {
        if (m_win)
        {
            m_win.SetActive(false);
        }

        if (m_lose)
        {
            m_lose.SetActive(true);
        }
    }

    private void OnRetryClicked()
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world != null)
        {
            var entityManager = world.EntityManager;

            // Destroy any existing PlayerState entities
            using var qPlayer = entityManager.CreateEntityQuery(ComponentType.ReadOnly<PlayerState>());
            entityManager.DestroyEntity(qPlayer);
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
