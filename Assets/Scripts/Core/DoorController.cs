using UnityEngine;

// Controls a door that blocks the player until they collect a key.
public class DoorController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator m_doorAnimator; // Animator used to play the door opening animation
    [SerializeField] private BoxCollider m_blockCollider; // Collider that physically blocks the player until door is open
    [SerializeField] private string m_playerTag; // Tag used to identify the player object

    private bool _isDoorOpened = false; // Tracks whether the door is already open

    private void OnTriggerEnter(Collider other)
    {
        // Ignore if the collider does not belong to the player
        if (!other.CompareTag(m_playerTag))
        {
            return;
        }

        // Ignore if the door is already opened
        if (_isDoorOpened)
        {
            return;
        }

        // If the player has collected the key, open the door
        if (GameManager.Instance.HasKey)
        {
            OpenDoor();
        }
    }

    private void OpenDoor()
    {
        _isDoorOpened = true;

        if (m_doorAnimator)
        {
            m_doorAnimator.SetTrigger("Open");
        }

        if (m_blockCollider)
        {
            m_blockCollider.enabled = false;
        }
    }
}
