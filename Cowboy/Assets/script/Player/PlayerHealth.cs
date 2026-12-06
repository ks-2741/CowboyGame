using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour, IShootable
{
    [SerializeField] private int maxHealth = 5;

    public int Health { get; private set; }

    private void Awake() => Health = maxHealth;

    public void Kill()
    {
        Health = Mathf.Min(Health, 1);
        OnShot(default);
    }

    public void OnShot(RaycastHit hit)
    {
        if (Health <= 0 || DevCheats.GodMode) return;

        Health--;
        Debug.Log($"Player health: {Health}/{maxHealth}");

        if (Health <= 0)
        {
            // "CUT!", then the next take
            if (TakeManager.Instance != null) TakeManager.Instance.CutAndRestart();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}