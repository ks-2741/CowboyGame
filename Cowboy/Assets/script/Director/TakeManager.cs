using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Clapperboard at the start of every take, and "CUT!" when the player dies
public class TakeManager : MonoBehaviour
{
    [Header("Clapperboard text")]
    [SerializeField] private string production = "UNTITLED WESTERN";
    [SerializeField] private string director = "THE DIRECTOR";
    [SerializeField] private string sceneNumber = "1";

    [Header("Timing")]
    [SerializeField] private float clapAt = 1.1f;
    [SerializeField] private float slateTime = 2f;
    [SerializeField] private float cutHold = 1.3f;

    [Header("Sound (optional)")]
    [SerializeField] private AudioClip clapSound;
    [SerializeField] private AudioClip cutSound;

    public static TakeManager Instance { get; private set; }
    public static int Take { get; private set; }
    public static bool Slating { get; private set; }   // clapperboard is showing
    public static bool IsCutting { get; private set; } // player has died

    private AudioSource audioSource;
    private CanvasGroup slateGroup;
    private RectTransform stick;
    private Image flash, cutFade;
    private TextMeshProUGUI cutText;

    // Statics survive between Play sessions when domain reload is off
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Take = 0;
        Slating = false;
        IsCutting = false;
    }

    private void Awake()
    {
        Instance = this;
        Take++; // every scene load is a new take
        Slating = true;
        IsCutting = false;

        // Hold the whole scene (animations, physics) until the clapperboard is gone,
        // and clear any slow motion left over from the last take
        Time.timeScale = 0f;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        BuildUI();
        StartCoroutine(Slate());
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- UI ----------

    private void BuildUI()
    {
        Transform root = RuntimeUI.MakeCanvas("TakeCanvas", 100).transform;

        // Clapperboard
        RectTransform slate = RuntimeUI.Node("Slate", root);
        RuntimeUI.Stretch(slate);
        slateGroup = slate.gameObject.AddComponent<CanvasGroup>();
        slateGroup.blocksRaycasts = false;

        RuntimeUI.Stretch(RuntimeUI.Box("Back", slate, Color.black).rectTransform);

        // Board, with a white outline
        RuntimeUI.Place(RuntimeUI.Box("Outline", slate, Color.white).rectTransform,
                        new Vector2(0f, -115f), new Vector2(916f, 466f));
        Image board = RuntimeUI.Box("Board", slate, new Color(0.08f, 0.08f, 0.08f));
        RuntimeUI.Place(board.rectTransform, new Vector2(0f, -115f), new Vector2(900f, 450f));

        TextMeshProUGUI info = RuntimeUI.Text("Info", board.transform,
            $"PROD.   {production}\nDIRECTOR   {director}\nSCENE   {sceneNumber}",
            52f, Color.white, TextAlignmentOptions.TopLeft);
        RuntimeUI.Place(info.rectTransform, new Vector2(0f, 60f), new Vector2(820f, 300f));

        TextMeshProUGUI take = RuntimeUI.Text("Take", board.transform, $"TAKE {Take}",
            130f, new Color(1f, 0.85f, 0.3f), TextAlignmentOptions.Center);
        RuntimeUI.Place(take.rectTransform, new Vector2(0f, -140f), new Vector2(820f, 170f));

        // Fixed bar, then the stick that snaps shut on top of it
        MakeStripes(slate, "Bar", new Vector2(-450f, 110f), 0);
        stick = MakeStripes(slate, "Stick", new Vector2(-450f, 220f), 1);

        flash = RuntimeUI.Box("Flash", slate, new Color(1f, 1f, 1f, 0f));
        RuntimeUI.Stretch(flash.rectTransform);

        // "CUT!" screen
        cutFade = RuntimeUI.Box("CutFade", root, new Color(0f, 0f, 0f, 0f));
        RuntimeUI.Stretch(cutFade.rectTransform);

        cutText = RuntimeUI.Text("CutText", root, "CUT!", 420f, Color.white,
                                 TextAlignmentOptions.Center);
        RuntimeUI.Place(cutText.rectTransform, Vector2.zero, new Vector2(1800f, 600f));
        cutText.gameObject.SetActive(false);
    }

    // A row of black and white stripes, hinged at its bottom-left corner
    private static RectTransform MakeStripes(Transform parent, string name, Vector2 hinge, int firstColour)
    {
        RectTransform bar = RuntimeUI.Node(name, parent);
        RuntimeUI.Place(bar, hinge, new Vector2(900f, 110f), Vector2.zero);

        for (int i = 0; i < 10; i++)
        {
            Color colour = (i + firstColour) % 2 == 0 ? Color.white : Color.black;
            RuntimeUI.Place(RuntimeUI.Box("Stripe" + i, bar, colour).rectTransform,
                            new Vector2(-405f + i * 90f, 0f), new Vector2(90f, 110f));
        }
        return bar;
    }

    // ---------- Clapperboard ----------

    private IEnumerator Slate()
    {
        stick.localRotation = Quaternion.Euler(0f, 0f, 28f); // raised
        bool clapped = false;

        for (float t = 0f; t < slateTime; t += Time.unscaledDeltaTime)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) break;

            if (!clapped && t >= clapAt)
            {
                clapped = true;
                stick.localRotation = Quaternion.identity;
                Play(clapSound);
                flash.color = new Color(1f, 1f, 1f, 0.7f);
            }

            Color c = flash.color;
            c.a = Mathf.MoveTowards(c.a, 0f, 4f * Time.unscaledDeltaTime);
            flash.color = c;
            yield return null;
        }

        // The take starts as the board fades away
        Slating = false;
        if (!IsCutting) Time.timeScale = 1f;
        for (float f = 0f; f < 0.3f; f += Time.unscaledDeltaTime)
        {
            slateGroup.alpha = 1f - f / 0.3f;
            yield return null;
        }
        slateGroup.gameObject.SetActive(false);
    }

    // ---------- Death ----------

    // Slow motion, "CUT!", fade to black, then the next take
    public void CutAndRestart()
    {
        if (IsCutting) return;
        StartCoroutine(Cut());
    }

    private IEnumerator Cut()
    {
        IsCutting = true;

        // Stop the player controls, which also resets the time scale
        var focus = FindFirstObjectByType<FocusAbility>();
        if (focus != null) focus.enabled = false;
        var movement = FindFirstObjectByType<FirstPersonController>();
        if (movement != null) movement.enabled = false;
        var gun = FindFirstObjectByType<Revolver>();
        if (gun != null) gun.enabled = false;

        Time.timeScale = 0.15f;
        Play(cutSound);
        cutText.gameObject.SetActive(true);

        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
        {
            cutText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(t / 0.18f));
            cutFade.color = new Color(0f, 0f, 0f, Mathf.Clamp01((t - 0.15f) / 0.55f));
            yield return null;
        }
        cutFade.color = Color.black;

        yield return new WaitForSecondsRealtime(cutHold);

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void Play(AudioClip clip)
    {
        if (clip != null) audioSource.PlayOneShot(clip);
    }
}