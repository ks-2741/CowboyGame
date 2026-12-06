using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FinalQTE : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject endScene; // camera, downed player, enemies

    [SerializeField] private CameraSequence cameraSequence;

    [Header("QTE")]
    [SerializeField] private int arrowCount = 6;
    [SerializeField] private float timePerArrow = 1.5f;
    [SerializeField] private float introDelay = 2f;

    [Header("Final Shot")]
    [SerializeField] private Transform hero;       // downed player in EndScene
    [SerializeField] private Transform boss;
    [SerializeField] private Transform heroMuzzle;
    [SerializeField] private Transform bossMuzzle;
    [SerializeField] private float shotDelay = 0.5f;
    [SerializeField] private float shotSpeed = 12f; // slow, for drama
    [SerializeField] private float bulletSize = 0.12f;
    [SerializeField] private float fallTime = 0.4f;
    [SerializeField] private float fallDrop = 0.5f; // how far a standing body sinks
    [SerializeField] private float rollTime = 0.8f;
    [SerializeField] private float rollDistance = 1.2f;

    private enum State { Waiting, Intro, Input, Shooting, Won, Lost }

    private static readonly KeyCode[] Keys =
        { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow };
    private static readonly string[] Symbols = { "↑", "↓", "←", "→" };

    private State state = State.Waiting;
    private int[] sequence;
    private int current;
    private float timeLeft;

    private void Awake() => endScene.SetActive(false);

    private void Update()
    {
        if (state == State.Input) ReadInput();
        else if ((state == State.Won || state == State.Lost) && Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Walking into this object's trigger collider starts the ending
    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerHealth>() != null) StartQTE();
    }

    public void StartQTE()
    {
        if (state != State.Waiting) return;
        state = State.Intro;

        // Remove the gameplay objects and show the staged shot
        foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
            enemy.gameObject.SetActive(false);
        foreach (Bullet bullet in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
            Destroy(bullet.gameObject);

        player.SetActive(false); // also turns off the player camera and gun
        Time.timeScale = 1f;
        endScene.SetActive(true);

        StartCoroutine(Intro());
    }

    private IEnumerator Intro()
    {
        // Play the camera moves first, or just wait if there are none
        if (cameraSequence != null) yield return cameraSequence.Play();
        else yield return new WaitForSecondsRealtime(introDelay);

        sequence = new int[arrowCount];
        for (int i = 0; i < arrowCount; i++) sequence[i] = Random.Range(0, Keys.Length);

        current = 0;
        timeLeft = timePerArrow;
        state = State.Input;
    }

    private void ReadInput()
    {
        timeLeft -= Time.unscaledDeltaTime;
        if (timeLeft <= 0f) { Finish(false); return; }

        for (int i = 0; i < Keys.Length; i++)
        {
            if (!Input.GetKeyDown(Keys[i])) continue;

            if (i != sequence[current]) { Finish(false); return; }

            current++;
            timeLeft = timePerArrow;
            if (current >= sequence.Length) Finish(true);
            return;
        }
    }

    private void Finish(bool won)
    {
        state = State.Shooting;
        Debug.Log(won ? "QTE passed" : "QTE failed");
        StartCoroutine(FinalShot(won));
    }

    private IEnumerator FinalShot(bool won)
    {
        Transform muzzle = won ? heroMuzzle : bossMuzzle;
        Transform loser = won ? boss : hero;

        yield return new WaitForSecondsRealtime(shotDelay);

        // Visual-only bullet, so it cannot miss or be blocked
        GameObject bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(bullet.GetComponent<Collider>());
        bullet.transform.localScale = Vector3.one * bulletSize;

        Vector3 from = muzzle.position;
        Vector3 to = loser.position;
        float flight = Vector3.Distance(from, to) / shotSpeed;

        for (float t = 0f; t < flight; t += Time.unscaledDeltaTime)
        {
            bullet.transform.position = Vector3.Lerp(from, to, t / flight);
            yield return null;
        }

        Destroy(bullet);
        yield return KnockDown(loser, to - from);

        yield return new WaitForSecondsRealtime(0.5f);
        state = won ? State.Won : State.Lost;

        yield return new WaitForSecondsRealtime(2f);
        if (DirectorScore.Instance != null) DirectorScore.Instance.ShowResults(won);
    }

    private IEnumerator KnockDown(Transform body, Vector3 shotDirection)
    {
        shotDirection.y = 0f;
        shotDirection.Normalize();

        // 1. A standing body falls backwards, away from the shot
        if (Vector3.Dot(body.up, Vector3.up) > 0.7f)
        {
            Quaternion startRotation = body.rotation;
            Quaternion endRotation =
                Quaternion.AngleAxis(90f, Vector3.Cross(Vector3.up, shotDirection)) * startRotation;
            Vector3 startPosition = body.position;
            Vector3 endPosition = startPosition + shotDirection * 0.5f + Vector3.down * fallDrop;

            for (float t = 0f; t < fallTime; t += Time.unscaledDeltaTime)
            {
                float p = (t / fallTime) * (t / fallTime); // speeds up like a fall
                body.SetPositionAndRotation(
                    Vector3.Lerp(startPosition, endPosition, p),
                    Quaternion.Slerp(startRotation, endRotation, p));
                yield return null;
            }

            body.SetPositionAndRotation(endPosition, endRotation);
        }

        // 2. Roll over along the ground
        Vector3 axis = body.up; // the long axis of a lying capsule
        Vector3 rollStart = body.position;
        Vector3 rollEnd = rollStart + Vector3.Cross(axis, Vector3.up).normalized * rollDistance;
        Quaternion lying = body.rotation;

        for (float t = 0f; t < rollTime; t += Time.unscaledDeltaTime)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / rollTime);
            body.SetPositionAndRotation(
                Vector3.Lerp(rollStart, rollEnd, p),
                Quaternion.AngleAxis(360f * p, axis) * lying);
            yield return null;
        }

        body.SetPositionAndRotation(rollEnd, lying);
    }

    private void OnGUI()
    {
        // The director's screen takes over
        if (DirectorScore.Instance != null && DirectorScore.Instance.IsShowing) return;

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 60,
            fontStyle = FontStyle.Bold
        };
        float middle = Screen.width * 0.5f;
        float y = Screen.height * 0.7f;

        if (state == State.Input)
        {
            float start = middle - sequence.Length * 40f;
            for (int i = 0; i < sequence.Length; i++)
            {
                GUI.color = i < current ? Color.green : i == current ? Color.yellow : Color.white;
                GUI.Label(new Rect(start + i * 80f, y, 80f, 80f), Symbols[sequence[i]], style);
            }

            // Shrinking timer bar
            float width = 300f * (timeLeft / timePerArrow);
            GUI.color = Color.red;
            GUI.DrawTexture(new Rect(middle - width * 0.5f, y + 100f, width, 12f),
                            Texture2D.whiteTexture);
        }
        else if (state == State.Won || state == State.Lost)
        {
            GUI.color = state == State.Won ? Color.green : Color.red;
            string message = state == State.Won ? "YOU WIN" : "YOU FAILED";
            GUI.Label(new Rect(0f, y, Screen.width, 80f), message, style);
            style.fontSize = 24;
            GUI.color = Color.white;
            GUI.Label(new Rect(0f, y + 80f, Screen.width, 40f), "Press R to restart", style);
        }

        GUI.color = Color.white;
    }
}