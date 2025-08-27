using UnityEngine;

// Marks an "outside" win zone placed beyond the door
// When the player enters this trigger area, win game
public class OutDoorController : MonoBehaviour
{
    [Header("Player Settings")]
    [Tooltip("Tag used to identify the player GameObject.")]
    [SerializeField] private string m_playerTag;

    void OnTriggerEnter(Collider other)
    {
        // Ignore non-player objects
        if (!other.CompareTag(m_playerTag))
        {
            return;
        }

        GameManager.Instance.ShowWin();
    }
}
