using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Works in the Editor and Development Builds only
public class DevCheats : MonoBehaviour
{
    // Static, so cheats stay on when the scene reloads
    public static bool MaxPoints { get; private set; }
    public static bool InfiniteFocus { get; private set; }
    public static bool ToggleAim { get; private set; }
    public static bool GodMode { get; private set; }
    public static bool InfiniteAmmo { get; private set; }

    private static int pendingJump;

    [SerializeField] private bool showMenu = true; // F1 hides it

    private bool Allowed => Application.isEditor || Debug.isDebugBuild;

    private IEnumerator Start()
    {
        if (!Allowed || pendingJump == 0) yield break;

        int jump = pendingJump;
        pendingJump = 0;
        yield return null; // let every other script start first

        IntroCutscene intro = FindFirstObjectByType<IntroCutscene>();
        if (jump > 1 && intro != null) intro.Skip();

        if (jump == 2)
        {
            RoofCutscene roof = FindFirstObjectByType<RoofCutscene>();
            if (roof != null) roof.ForceStart();
        }
        else if (jump == 3)
        {
            FinalQTE finale = FindFirstObjectByType<FinalQTE>();
            if (finale != null) finale.StartQTE();
        }
    }

    private void Update()
    {
        if (!Allowed) return;

        if (Input.GetKeyDown(KeyCode.Alpha1)) JumpTo(1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) JumpTo(2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) JumpTo(3);
        if (Input.GetKeyDown(KeyCode.Alpha4)) MaxPoints = !MaxPoints;
        if (Input.GetKeyDown(KeyCode.Alpha5)) InfiniteFocus = !InfiniteFocus;
        if (Input.GetKeyDown(KeyCode.Alpha6)) ToggleAim = !ToggleAim;
        if (Input.GetKeyDown(KeyCode.Alpha7)) GodMode = !GodMode;
        if (Input.GetKeyDown(KeyCode.Alpha8)) InfiniteAmmo = !InfiniteAmmo;
        if (Input.GetKeyDown(KeyCode.Alpha9)) KillAllEnemies();
        if (Input.GetKeyDown(KeyCode.F1)) showMenu = !showMenu;
    }

    // Reloading first means a jump works from any point in the game
    private void JumpTo(int cutscene)
    {
        pendingJump = cutscene;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void KillAllEnemies()
    {
        foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
            enemy.Kill();
    }

    private void OnGUI()
    {
        if (!Allowed || !showMenu) return;

        GUI.Box(new Rect(10f, 10f, 230f, 210f),
            "DEV CHEATS (F1 hides)\n" +
            "1  Intro cutscene\n" +
            "2  Roof cutscene\n" +
            "3  Final cutscene\n" +
            $"4  Max points: {State(MaxPoints)}\n" +
            $"5  Infinite focus: {State(InfiniteFocus)}\n" +
            $"6  Toggle aim: {State(ToggleAim)}\n" +
            $"7  God mode: {State(GodMode)}\n" +
            $"8  Infinite ammo: {State(InfiniteAmmo)}\n" +
            "9  Kill all enemies");
    }

    private static string State(bool on) => on ? "ON" : "off";
}