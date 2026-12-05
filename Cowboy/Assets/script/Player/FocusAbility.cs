using UnityEngine;

public class FocusAbility : MonoBehaviour
{
    [Header("Slow Motion")]
    [SerializeField] private KeyCode focusKey = KeyCode.Mouse1; // hold right click
    [SerializeField, Range(0.1f, 1f)] private float slowScale = 0.3f;
    [SerializeField] private float blendSpeed = 6f;

    [SerializeField] private bool toggleAim = false;     // click on, click off

    [Header("Development")]
    [SerializeField] private bool infiniteFocus = false; // bar never drains

    [Header("Focus Meter")]
    [SerializeField] private float maxFocus = 100f;
    [SerializeField] private float drainPerSecond = 25f;
    [SerializeField] private float regenPerSecond = 5f;
    [SerializeField] private float minimumToStart = 15f;

    public static FocusAbility Instance { get; private set; }
    public float Normalised => focus / maxFocus;
    public bool IsActive { get; private set; }

    private float focus;
    private float defaultFixedDelta;

    private void Awake()
    {
        Instance = this;
        focus = maxFocus;
        defaultFixedDelta = Time.fixedDeltaTime;
    }

    private void Update()
    {
        if (infiniteFocus) focus = maxFocus;

        if (Input.GetKeyDown(focusKey))
        {
            if (toggleAim && IsActive) IsActive = false;
            else if (focus >= minimumToStart) IsActive = true;
        }

        if (!toggleAim && !Input.GetKey(focusKey)) IsActive = false;
        if (focus <= 0f) IsActive = false; // forced out when empty

        // Unscaled time, so the meter runs in real seconds
        float change = IsActive ? -drainPerSecond : regenPerSecond;
        if (!infiniteFocus) AddFocus(change * Time.unscaledDeltaTime);

        float target = IsActive ? slowScale : 1f;
        SetTimeScale(Mathf.MoveTowards(Time.timeScale, target, blendSpeed * Time.unscaledDeltaTime));
    }

    public void AddFocus(float amount)
    {
        focus = Mathf.Clamp(focus + amount, 0f, maxFocus);
    }

    private void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        Time.fixedDeltaTime = defaultFixedDelta * scale; // keeps physics smooth
    }

    // Stops slow motion carrying over after death or a scene change
    private void OnDisable()
    {
        IsActive = false;
        SetTimeScale(1f);
    }

    // Placeholder bar until you build proper UI
    private void OnGUI()
    {
        Rect back = new Rect(20f, Screen.height - 40f, 250f, 18f);
        GUI.color = Color.black;
        GUI.DrawTexture(back, Texture2D.whiteTexture);
        GUI.color = IsActive ? Color.yellow : Color.cyan;
        GUI.DrawTexture(new Rect(back.x, back.y, back.width * Normalised, back.height),
                        Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}