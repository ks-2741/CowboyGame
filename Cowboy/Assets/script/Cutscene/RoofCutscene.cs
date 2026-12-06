using System.Collections;
using UnityEngine;

public class RoofCutscene : MonoBehaviour
{
    [Header("Starts when all of these are dead")]
    [SerializeField] private EnemyAI[] gunslingers;

    [Header("Objects")]
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject cutsceneRoot; // runner and both cameras
    [SerializeField] private GameObject insideCam;
    [SerializeField] private GameObject outsideCam;
    [SerializeField] private Transform runner;
    [SerializeField] private Transform roofSpawn;

    [Header("Paths (runner follows these in order)")]
    [SerializeField] private Transform[] insidePath;  // bar to door
    [SerializeField] private Transform[] outsidePath; // door to roof

    [Header("Timing")]
    [SerializeField] private float startDelay = 1f;
    [SerializeField] private float runSpeed = 6f;
    [SerializeField] private float fadeTime = 0.5f;

    private bool started;
    private float black;

    private EnemyAI runnerAI;
    private Vector3[] insidePoints;
    private Vector3[] outsidePoints;

    private void Awake()
    {
        cutsceneRoot.SetActive(false);

        // Save positions now, so the path cannot move along with the runner
        insidePoints = System.Array.ConvertAll(insidePath, p => p.position);
        outsidePoints = System.Array.ConvertAll(outsidePath, p => p.position);

        // Move the object that holds the AI, even if a child was assigned
        runnerAI = runner.GetComponentInParent<EnemyAI>();
        if (runnerAI != null) runner = runnerAI.transform;
    }

    private void Start()
    {
        if (runnerAI != null) runnerAI.SetImmortal(true);
    }

    private void Update()
    {
        if (!started && AllDead())
        {
            started = true;
            StartCoroutine(Play());
        }
    }

    // Used by the dev cheats
    public void ForceStart()
    {
        if (started) return;
        started = true;

        // Remove the bar fight so nobody shoots at you on the roof
        foreach (EnemyAI enemy in gunslingers)
            if (enemy != null) enemy.gameObject.SetActive(false);

        StartCoroutine(Play());
    }

    private bool AllDead()
    {
        foreach (EnemyAI enemy in gunslingers)
            if (enemy != null && !enemy.IsDead) return false;

        return gunslingers.Length > 0;
    }

    private IEnumerator Play()
    {
        yield return new WaitForSecondsRealtime(startDelay);
        yield return Fade(1f);

        // 1. Inside the bar: he runs for the door
        player.SetActive(false);
        foreach (Bullet bullet in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
            Destroy(bullet.gameObject);
        Time.timeScale = 1f;

        // Stop his AI and physics from fighting the cutscene movement
        if (runnerAI != null) runnerAI.enabled = false;
        var agent = runner.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) agent.enabled = false;
        var body = runner.GetComponent<Rigidbody>();
        if (body != null) body.isKinematic = true;

        cutsceneRoot.SetActive(true);
        outsideCam.SetActive(false);
        insideCam.SetActive(true);
        yield return PlaceRunner(insidePoints);

        yield return Fade(0f);
        yield return Run(insidePoints);
        yield return Fade(1f);

        // 2. Outside: door to the roof
        insideCam.SetActive(false);
        outsideCam.SetActive(true);
        yield return PlaceRunner(outsidePoints);

        yield return Fade(0f);
        yield return Run(outsidePoints);
        yield return Fade(1f);

        // 3. Move the player to the roof while hidden
        // Switch the cameras off directly, wherever they are in the Hierarchy
        insideCam.SetActive(false);
        outsideCam.SetActive(false);
        cutsceneRoot.SetActive(false);
        player.transform.SetPositionAndRotation(
            roofSpawn.position, Quaternion.Euler(0f, roofSpawn.eulerAngles.y, 0f));
        Physics.SyncTransforms();
        player.SetActive(true);

        yield return Fade(0f);

        // Now on the roof: he can be killed and fights back
        yield return new WaitForSeconds(1.5f);
        if (runnerAI != null)
        {
            runnerAI.SetImmortal(false);
            runnerAI.enabled = true;
        }
    }

    // Hide, move, then show him, so he never appears in his old spot
    private IEnumerator PlaceRunner(Vector3[] path)
    {
        runner.gameObject.SetActive(false);
        runner.position = path[0];

        Vector3 flat = (path.Length > 1 ? path[1] : path[0]) - path[0];
        flat.y = 0f;
        if (flat.sqrMagnitude > 0.01f) runner.rotation = Quaternion.LookRotation(flat);

        Physics.SyncTransforms();
        runner.gameObject.SetActive(true);
        yield return null; // one frame, so the move is applied before the fade-in

        Debug.Log($"Runner placed at {runner.position}");
    }

    private IEnumerator Run(Vector3[] path)
    {
        for (int i = 1; i < path.Length; i++)
        {
            Vector3 flat = path[i] - runner.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f) runner.rotation = Quaternion.LookRotation(flat);

            // Timed movement, so each step always finishes
            Vector3 from = runner.position;
            Vector3 to = path[i];
            float duration = Vector3.Distance(from, to) / Mathf.Max(runSpeed, 0.1f);

            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                runner.position = Vector3.Lerp(from, to, t / duration);
                yield return null;
            }

            runner.position = to;
            Debug.Log($"Runner reached point {i} at {to}");
        }
    }

    private IEnumerator Fade(float target)
    {
        while (!Mathf.Approximately(black, target))
        {
            black = Mathf.MoveTowards(black, target, Time.unscaledDeltaTime / fadeTime);
            yield return null;
        }
    }

    private void OnGUI()
    {
        if (black <= 0f) return;

        GUI.depth = -100; // in front of everything
        GUI.color = new Color(0f, 0f, 0f, black);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}