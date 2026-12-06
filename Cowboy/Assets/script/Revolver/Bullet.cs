using UnityEngine;

// Anything that counts as a hit: enemies, bottles, barrels, dynamite
public interface IShootable
{
    void OnShot(RaycastHit hit);
}

public class Bullet : MonoBehaviour
{
    [SerializeField] private float lifetime = 3f;

    private float speed;
    private float age;
    private Transform owner;
    private Revolver gun;

    public void Launch(float bulletSpeed, Transform bulletOwner, Revolver sourceGun)
    {
        speed = bulletSpeed;
        owner = bulletOwner;
        gun = sourceGun;
    }

    private void Update()
    {
        float step = speed * Time.deltaTime;

        // Check the path ahead so fast bullets cannot pass through objects
        // gun == null means an enemy shot this, so it passes through other enemies
        if (FindHit(transform.position, transform.forward, step, owner, out RaycastHit hit, gun == null))
        {
            IShootable target = hit.collider.GetComponentInParent<IShootable>();
            target?.OnShot(hit);
            Finish(target != null);
            return;
        }

        transform.position += transform.forward * step;
        age += Time.deltaTime;
        if (age >= lifetime) Finish(false);
    }

    private void Finish(bool wasHit)
    {
        if (gun != null) gun.RegisterResult(wasHit);
        enabled = false;
        Destroy(gameObject);
    }

    // Closest solid hit that is not part of the shooter
    public static bool FindHit(Vector3 origin, Vector3 direction, float distance,
                               Transform ignore, out RaycastHit closest,
                               bool ignoreEnemies = false)
    {
        closest = default;
        float best = float.MaxValue;

        foreach (RaycastHit hit in Physics.RaycastAll(origin, direction, distance,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (ignore != null && hit.transform.IsChildOf(ignore)) continue;
            if (ignoreEnemies && hit.collider.GetComponentInParent<EnemyAI>() != null) continue;
            if (hit.distance < best)
            {
                best = hit.distance;
                closest = hit;
            }
        }

        return best < float.MaxValue;
    }
}