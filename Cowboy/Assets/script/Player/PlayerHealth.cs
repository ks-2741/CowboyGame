using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour, IShootable
{
    [SerializeField] private int maxHealth = 5;

    public int Health { get; private set; }

    private void Awake() => Health = maxHealth;

    public void OnShot(RaycastHit hit)
    {
        if (Health <= 0) return;

        Health--;
        Debug.Log($"Player health: {Health}/{maxHealth}");

        if (Health <= 0)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}