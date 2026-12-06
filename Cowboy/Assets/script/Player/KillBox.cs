using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public class KillBox : MonoBehaviour
{
    // Empty = restart. Add to this later to show the result screen instead.
    [SerializeField] private UnityEvent onPlayerTouched;

    private bool used;

    private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    private void Awake() => GetComponent<BoxCollider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        // Only the real player has both of these
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (used || player == null || other.GetComponent<CharacterController>() == null) return;

        used = true;

        if (onPlayerTouched.GetPersistentEventCount() > 0)
            onPlayerTouched.Invoke();
        else
            Restart();
    }

    public void Restart()
    {
        if (TakeManager.Instance != null)
        {
            TakeManager.Instance.CutAndRestart();
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0f, 0f, 0.25f);
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}