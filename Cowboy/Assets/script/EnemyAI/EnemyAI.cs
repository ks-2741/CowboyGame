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

    [Header("Debug")]
    [SerializeField] private bool showDebug = false;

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

        FindPlayer();
    }

    // Only accept an object with BOTH PlayerHealth and a CharacterController
    private void FindPlayer()
    {
        foreach (PlayerHealth target in FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None))
        {
            CharacterController found = target.GetComponent<CharacterController>();
            if (found != null) player = found;
        }
    }

    private float nextDebugTime;

    private void DebugState(string message)
    {
        if (!showDebug || Time.unscaledTime < nextDebugTime) return;
        nextDebugTime = Time.unscaledTime + 1f;
        Debug.Log($"{name}: {message}", this);
    }

    private void Update()
    {
        if (dead) return;
        if (player == null) FindPlayer();
        if (player == null || !player.gameObject.activeInHierarchy)
        {
            DebugState("no active player found");
            return;
        }

        float distance = Vector3.Distance(transform.position, player.transform.position);
        if (!alerted)
        {
            if (distance <= detectionRange) Alert();
            return;
        }

        FacePlayer();
        bool canSee = CanSeePlayer();
        DebugState($"distance {distance:F1}, can see player: {canSee}");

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
                              transform, out RaycastHit hit, true)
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

    private bool immortal;

    [Header("Death Roll")]
    [SerializeField] private float fallTime = 0.4f;
    [SerializeField] private float fallDrop = 0.5f;
    [SerializeField] private float rollTime = 0.8f;
    [SerializeField] private float rollDistance = 1.2f;

    public bool IsDead => dead;

    private void Die()
    {
        // Explosion kills are counted together by the Explosive script
        if (!killedByExplosion && DirectorScore.Instance != null)
            DirectorScore.Instance.RegisterShotKill();

        // Stop moving, and let bullets pass through the body
        if (agent != null) agent.enabled = false;
        foreach (Collider col in GetComponentsInChildren<Collider>()) col.enabled = false;

        StartCoroutine(KnockDown());
    }

    // Uses scaled time, so deaths play in slow motion during focus
    private System.Collections.IEnumerator KnockDown()
    {
        // 1. Fall backwards
        Vector3 back = -transform.forward;
        back.y = 0f;
        back.Normalize();

        Quaternion startRotation = transform.rotation;
        Quaternion lying =
            Quaternion.AngleAxis(90f, Vector3.Cross(Vector3.up, back)) * startRotation;
        Vector3 startPosition = transform.position;
        Vector3 landing = startPosition + back * 0.5f + Vector3.down * fallDrop;

        for (float t = 0f; t < fallTime; t += Time.deltaTime)
        {
            float p = (t / fallTime) * (t / fallTime);
            transform.SetPositionAndRotation(
                Vector3.Lerp(startPosition, landing, p),
                Quaternion.Slerp(startRotation, lying, p));
            yield return null;
        }

        // 2. Roll over
        Vector3 axis = lying * Vector3.up;
        Vector3 rollEnd = landing + Vector3.Cross(axis, Vector3.up).normalized * rollDistance;

        for (float t = 0f; t < rollTime; t += Time.deltaTime)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / rollTime);
            transform.SetPositionAndRotation(
                Vector3.Lerp(landing, rollEnd, p),
                Quaternion.AngleAxis(360f * p, axis) * lying);
            yield return null;
        }

        transform.SetPositionAndRotation(rollEnd, lying);
    }

    public void SetImmortal(bool value) => immortal = value;

    private bool killedByExplosion;

    // Used by explosions
    public void Kill()
    {
        killedByExplosion = true;
        health = 1;
        OnShot(default);
        if (!dead) killedByExplosion = false;
    }

    public void OnShot(RaycastHit hit)
    {
        if (dead) return;

        Alert();
        if (immortal) return;
        health--;
        if (health <= 0)
        {
            dead = true;
            if (FocusAbility.Instance != null) FocusAbility.Instance.AddFocus(20f);
            Die();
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