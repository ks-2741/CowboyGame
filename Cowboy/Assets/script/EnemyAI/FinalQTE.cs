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
    [SerializeField] private KeyCode testKey = KeyCode.T; // development only

    private enum State { Waiting, Intro, Input, Won, Lost }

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
        if (state == State.Waiting && Input.GetKeyDown(testKey)) StartQTE();
        else if (state == State.Input) ReadInput();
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
        state = won ? State.Won : State.Lost;
        Debug.Log(won ? "QTE passed" : "QTE failed");
    }

    private void OnGUI()
    {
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