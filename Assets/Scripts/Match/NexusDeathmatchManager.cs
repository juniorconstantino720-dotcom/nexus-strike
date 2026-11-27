using UnityEngine;

/// <summary>
/// Standoff-style deathmatch: timed round, score by eliminations, first to the score limit or
/// the time limit wins. Works offline with the existing bots and respawn system.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusDeathmatchManager : MonoBehaviour
{
    public static NexusDeathmatchManager Instance { get; private set; }

    [Header("Match rules")]
    [SerializeField] private float matchDuration = 300f;
    [SerializeField] private int scoreLimit = 30;
    [SerializeField] private bool autoStart = true;

    private int playerScore;
    private int enemyScore;
    private float timeLeft;
    private bool running;
    private string winner = "";

    public int PlayerScore => playerScore;
    public int EnemyScore => enemyScore;
    public float TimeLeft => Mathf.Max(0f, timeLeft);
    public int ScoreLimit => scoreLimit;
    public bool IsRunning => running;
    public string Winner => winner;

    public event System.Action MatchEnded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        NexusPlayerHealth health = FindObjectOfType<NexusPlayerHealth>();
        if (health != null) health.Died += OnPlayerDied;
        if (autoStart) Restart();
    }

    private void OnDestroy()
    {
        NexusPlayerHealth health = FindObjectOfType<NexusPlayerHealth>();
        if (health != null) health.Died -= OnPlayerDied;
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!running) return;
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            Finish();
        }
    }

    public void Restart()
    {
        playerScore = 0;
        enemyScore = 0;
        timeLeft = matchDuration;
        winner = "";
        running = true;
        NexusStandoffHUD.ClearFeed();
        NexusStandoffHUD.ShowBanner("ROUND START", 1.5f);
    }

    public static void ReportPlayerKill(string weapon, bool headshot)
    {
        if (Instance == null || !Instance.running) return;
        Instance.playerScore++;
        NexusStandoffHUD.AddKill("VOCÊ", "BOT", weapon, headshot);
        if (Instance.playerScore >= Instance.scoreLimit) Instance.Finish();
    }

    private void OnPlayerDied()
    {
        if (!running) return;
        enemyScore++;
        NexusStandoffHUD.AddKill("BOT", "VOCÊ", "", false);
        if (enemyScore >= scoreLimit) Finish();
    }

    private void Finish()
    {
        if (!running) return;
        running = false;
        winner = playerScore == enemyScore ? "EMPATE" : (playerScore > enemyScore ? "VITÓRIA" : "DERROTA");
        NexusStandoffHUD.ShowBanner(winner, 4f);
        MatchEnded?.Invoke();
    }
}
