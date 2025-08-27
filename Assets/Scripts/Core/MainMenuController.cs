using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Button m_play;

    private void Awake()
    {
        if (m_play != null)
        {
            m_play.onClick.AddListener(OnPlayClicked);
        }
    }

    private void OnPlayClicked()
    {
        SceneManager.LoadScene("Game");
    }
}
