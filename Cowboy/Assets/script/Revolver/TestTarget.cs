using UnityEngine;

public class TestTarget : MonoBehaviour, IShootable
{
    public void OnShot(RaycastHit hit)
    {
        Destroy(gameObject);
    }
}
