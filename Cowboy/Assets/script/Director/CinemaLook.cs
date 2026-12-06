using UnityEngine;
using UnityEngine.UI;

// Letterbox bars, film grain and a vignette, built from code
public class CinemaLook : MonoBehaviour
{
    [Header("Letterbox")]
    [SerializeField] private float barHeight = 110f; // in 1920x1080 units
    [SerializeField] private float barSpeed = 400f;
    [SerializeField] private bool barsInFocus = true;

    [Header("Film grain")]
    [SerializeField, Range(0f, 0.3f)] private float grain = 0.08f;
    [SerializeField] private float grainFps = 24f;

    [Header("Vignette")]
    [SerializeField, Range(0f, 1f)] private float vignette = 0.45f;

    private RectTransform top, bottom;
    private RawImage grainImage;
    private Texture2D grainTexture, vignetteTexture;
    private GameObject player;
    private float barSize;
    private float nextGrain;

    private void Awake()
    {
        Transform root = RuntimeUI.MakeCanvas("CinemaCanvas", 20).transform;

        // Drawn in this order: vignette, grain, then the bars on top
        vignetteTexture = MakeVignette();
        RawImage vig = RuntimeUI.Node("Vignette", root).gameObject.AddComponent<RawImage>();
        vig.texture = vignetteTexture;
        vig.color = new Color(1f, 1f, 1f, vignette);
        vig.raycastTarget = false;
        RuntimeUI.Stretch(vig.rectTransform);

        grainTexture = MakeNoise();
        grainImage = RuntimeUI.Node("Grain", root).gameObject.AddComponent<RawImage>();
        grainImage.texture = grainTexture;
        grainImage.raycastTarget = false;
        RuntimeUI.Stretch(grainImage.rectTransform);

        top = MakeBar("TopBar", root, true);
        bottom = MakeBar("BottomBar", root, false);
    }

    // Start, so inactive objects can be searched once everything exists
    private void Start()
    {
        foreach (PlayerHealth found in FindObjectsByType<PlayerHealth>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (found.GetComponent<CharacterController>() != null) player = found.gameObject;
    }

    private void OnDestroy()
    {
        if (grainTexture != null) Destroy(grainTexture);
        if (vignetteTexture != null) Destroy(vignetteTexture);
    }

    private void Update()
    {
        // Bars slide in and out
        float target = BarsWanted() ? barHeight : 0f;
        barSize = Mathf.MoveTowards(barSize, target, barSpeed * Time.unscaledDeltaTime);
        top.sizeDelta = new Vector2(0f, barSize);
        bottom.sizeDelta = new Vector2(0f, barSize);

        // Grain jumps to a new spot a few times a second, like real film
        grainImage.enabled = grain > 0f;
        if (Time.unscaledTime >= nextGrain)
        {
            nextGrain = Time.unscaledTime + 1f / Mathf.Max(grainFps, 1f);
            grainImage.uvRect = new Rect(Random.value, Random.value,
                                         Screen.width / 512f, Screen.height / 512f);
            grainImage.color = new Color(1f, 1f, 1f, grain * Random.Range(0.8f, 1.2f));
        }
    }

    private bool BarsWanted()
    {
        if (DirectorScore.Instance != null && DirectorScore.Instance.IsShowing) return false;
        if (TakeManager.Slating) return false;
        if (TakeManager.IsCutting) return true;

        // The player is switched off during cutscenes
        if (player != null && !player.activeInHierarchy) return true;

        return barsInFocus && FocusAbility.Instance != null && FocusAbility.Instance.IsActive;
    }

    // ---------- Built from code ----------

    private static RectTransform MakeBar(string name, Transform parent, bool atTop)
    {
        Image bar = RuntimeUI.Box(name, parent, Color.black);
        RectTransform rt = bar.rectTransform;
        float edge = atTop ? 1f : 0f;
        rt.anchorMin = new Vector2(0f, edge);
        rt.anchorMax = new Vector2(1f, edge);
        rt.pivot = new Vector2(0.5f, edge);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        return rt;
    }

    // Random black and white specks with random strength, so the average stays neutral
    private static Texture2D MakeNoise()
    {
        const int size = 256;
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            byte v = Random.value > 0.5f ? (byte)255 : (byte)0;
            pixels[i] = new Color32(v, v, v, (byte)Random.Range(0, 256));
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Point
        };
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    // Transparent in the middle, dark at the corners
    private static Texture2D MakeVignette()
    {
        const int size = 128;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x / (size - 1f) - 0.5f;
                float dy = y / (size - 1f) - 0.5f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                byte alpha = (byte)(Mathf.SmoothStep(0.45f, 1.25f, distance) * 255f);
                pixels[y * size + x] = new Color32(0, 0, 0, alpha);
            }
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}