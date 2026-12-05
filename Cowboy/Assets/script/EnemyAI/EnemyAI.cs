using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour, IShootable
{
    [Header("Type")]
    [SerializeField] private bool canMove = true;

    [Header("Ranges")]
    [SerializeField] private float detectionRange = 22f;
    [SerializeField] private float preferredRange = 11f; // stops here
    [SerializeField] private float minimumRange = 7f;    // backs away inside this

    [Header("Shooting")]
    [SerializeField] private Transform muzzle;
    [SerializeField] private Bullet bulletPrefab;
    [SerializeField] private float bulletSpeed = 30f;
    [SerializeField] private float timeBetweenShots = 1.5f;
    [SerializeField] private float firstShotDelay = 0.8f;
    [SerializeField] private float spreadAngle = 3f;

    [Header("Health")]
    [SerializeField] private int health = 1;

    private NavMeshAgent agent;
    private CharacterController player;
    private bool alerted;
    private bool dead;
    private float nextShotTime;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        agent.enabled = canMove;

        PlayerHealth target = FindFirstObjectByType<PlayerHealth>();
        if (target != null) player = target.GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (player == null || dead) return;

        float distance = Vector3.Distance(transform.position, player.transform.position);
        if (!alerted)
        {
            if (distance <= detectionRange) Alert();
            return;
        }

        FacePlayer();
        bool canSee = CanSeePlayer();

        if (canMove && agent.isOnNavMesh) Move(distance, canSee);

        if (canSee && distance <= detectionRange && Time.time >= nextShotTime)
            Shoot();
    }

    private void Alert()
    {
        if (alerted) return;
        alerted = true;
        nextShotTime = Time.time + firstShotDelay;
    }

    private void Move(float distance, bool canSee)
    {
        if (distance < minimumRange)
        {
            Vector3 away = (transform.position - player.transform.position).normalized;
            agent.SetDestination(transform.position + away * 3f);
        }
        else if (distance > preferredRange || !canSee)
        {
            agent.SetDestination(player.transform.position);
        }
        else
        {
            agent.ResetPath();
        }
    }

    private void FacePlayer()
    {
        Vector3 direction = player.transform.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) return;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation, Quaternion.LookRotation(direction), 360f * Time.deltaTime);
    }

    private bool CanSeePlayer()
    {
        Vector3 toPlayer = player.bounds.center - muzzle.position;

        return Bullet.FindHit(muzzle.position, toPlayer.normalized, toPlayer.magnitude + 1f,
                              transform, out RaycastHit hit)
               && hit.transform.IsChildOf(player.transform);
    }

    private void Shoot()
    {
        nextShotTime = Time.time + timeBetweenShots;

        Quaternion aim = Quaternion.LookRotation(player.bounds.center - muzzle.position);
        Quaternion spread = Quaternion.Euler(
            Random.Range(-spreadAngle, spreadAngle),
            Random.Range(-spreadAngle, spreadAngle), 0f);

        Bullet bullet = Instantiate(bulletPrefab, muzzle.position, aim * spread);
        bullet.Launch(bulletSpeed, transform, null); // null = not the player's shot
    }

    public void Kill()
    {
        health = 1;
        OnShot(default);
    }

    public void OnShot(RaycastHit hit)
    {
        if (dead) return;

        Alert();
        health--;
        if (health <= 0)
        {
            dead = true;
            if (FocusAbility.Instance != null) FocusAbility.Instance.AddFocus(20f);
            Destroy(gameObject);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, preferredRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, minimumRange);
    }
}