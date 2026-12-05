using UnityEngine;

// Put this on the Player, next to FocusAbility
[RequireComponent(typeof(FocusAbility))]
public class FocusTint : MonoBehaviour
{
    [SerializeField] private Color tint = new Color(0.8f, 0.5f, 0.15f, 0.25f); // warm sepia
    [SerializeField] private float fadeSpeed = 5f;

    private FocusAbility focus;
    private float amount;

    private void Awake() => focus = GetComponent<FocusAbility>();

    private void Update()
    {
        float target = focus.IsActive ? 1f : 0f;
        // Unscaled time, so the fade is not slowed by focus
        amount = Mathf.MoveTowards(amount, target, fadeSpeed * Time.unscaledDeltaTime);
    }

    private void OnGUI()
    {
        if (amount <= 0f) return;

        GUI.depth = 10; // draws behind the focus bar
        Color colour = tint;
        colour.a *= amount;
        GUI.color = colour;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}