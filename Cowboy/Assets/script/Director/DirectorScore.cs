using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DirectorScore : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Revolver revolver;

    [Header("Canvas")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text gradeText;
    [SerializeField] private TMP_Text verdictText;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private TMP_Text totalText;
    [SerializeField] private TMP_Text shoutText;

    [Header("Points")]
    [SerializeField] private int shotKill = 100;
    [SerializeField] private int explosionKill = 400;
    [SerializeField] private int multiKillBonus = 250; // per extra enemy in one blast
    [SerializeField] private float focusMultiplier = 1.5f;
    [SerializeField] private int finaleBonus = 1000;

    [Header("Accuracy")]
    [SerializeField] private int accuracyBonus = 500;  // 80% or better
    [SerializeField] private int missPenalty = 25;     // per miss, below 50%

    [Header("Grades (minimum score)")]
    [SerializeField] private int sGrade = 4000;
    [SerializeField] private int aGrade = 3000;
    [SerializeField] private int bGrade = 2000;
    [SerializeField] private int cGrade = 1000;

    public static DirectorScore Instance { get; private set; }
    public bool IsShowing { get; private set; }

    private enum Trick { None, Shot, Explosion }

    private Trick lastTrick;
    private int score;
    private int shotKills, explosionKills;

    private float shoutEnd;

    private int total, accuracyChange, finalePoints;
    private float accuracy;
    private string grade, verdict;

    private void Awake()
    {
        Instance = this;
        resultPanel.SetActive(false);
        shoutText.text = "";
    }

    private void Update()
    {
        // Unscaled, so comments still clear during slow motion
        if (shoutText.text != "" && Time.unscaledTime >= shoutEnd) shoutText.text = "";
    }

    public void RegisterShotKill()
    {
        shotKills++;
        Add(shotKill, Trick.Shot, "Nice shot...", "BORING! Show me something new!");
    }

    public void RegisterExplosion(int kills)
    {
        if (kills <= 0) return;

        explosionKills += kills;
        int points = kills * explosionKill + (kills - 1) * multiKillBonus;
        Add(points, Trick.Explosion, "YES! More fire!", "Another explosion? Mix it up!");
    }

    private void Add(int points, Trick trick, string praise, string complaint)
    {
        bool repeated = trick == lastTrick;
        lastTrick = trick;

        if (repeated) points /= 2;
        if (FocusAbility.Instance != null && FocusAbility.Instance.IsActive)
            points = Mathf.RoundToInt(points * focusMultiplier);

        score += points;
        shoutText.text = $"\"{(repeated ? complaint : praise)}\"  +{points}";
        shoutEnd = Time.unscaledTime + 2f;
    }

    public void ShowResults(bool wonFinale)
    {
        if (IsShowing) return;
        IsShowing = true;

        int fired = revolver != null ? revolver.ShotsFired : 0;
        int hits = revolver != null ? revolver.ShotsHit : 0;
        int missed = revolver != null ? revolver.ShotsMissed : 0;
        accuracy = hits + missed > 0 ? (float)hits / (hits + missed) : 0f;

        accuracyChange = 0;
        if (fired > 0 && accuracy >= 0.8f) accuracyChange = accuracyBonus;
        else if (fired > 0 && accuracy < 0.5f) accuracyChange = -missed * missPenalty;

        finalePoints = wonFinale ? finaleBonus : 0;
        total = Mathf.Max(0, score + accuracyChange + finalePoints);

        if (DevCheats.MaxPoints) total = 99999;

        if (total >= sGrade) { grade = "S"; verdict = "PRINT IT! Somebody get me an award!"; }
        else if (total >= aGrade) { grade = "A"; verdict = "YES! Look at that fire! Beautiful!"; }
        else if (total >= bGrade) { grade = "B"; verdict = "Okay... now we've got something."; }
        else if (total >= cGrade) { grade = "C"; verdict = "I've seen more drama in a queue. Again!"; }
        else { grade = "D"; verdict = "CUT! My grandmother shoots better!"; }

        Color mood = total >= bGrade ? Color.green : Color.red;
        gradeText.text = grade;
        gradeText.color = mood;
        verdictText.text = $"\"{verdict}\"";
        verdictText.color = mood;
        statsText.text = $"Shot kills: {shotKills}\nExplosion kills: {explosionKills}\n" +
                         $"Accuracy: {accuracy:P0} ({accuracyChange:+0;-0;0})\n" +
                         $"Finale bonus: {finalePoints}";
        totalText.text = $"TOTAL: {total}";

        shoutText.text = "";
        resultPanel.SetActive(true);
        FreezeGame();
    }

    private void FreezeGame()
    {
        // Switch off player controls if the player is still active
        var focus = FindFirstObjectByType<FocusAbility>();
        if (focus != null) focus.enabled = false;
        var movement = FindFirstObjectByType<FirstPersonController>();
        if (movement != null) movement.enabled = false;
        if (revolver != null) revolver.enabled = false;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Hook this up to the Replay button
    public void Replay()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}