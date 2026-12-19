using UnityEngine;

/// <summary>
/// Offline deathmatch loop with explicit lobby start, enemy spawning,
/// timed scoring, cleanup and restart support.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusDeathmatchManager : MonoBehaviour
{
    public static NexusDeathmatchManager Instance { get; private set; }

    [Header("Match rules")]
    [SerializeField] private float matchDuration = 300f;
    [SerializeField] private int scoreLimit = 30;
    [SerializeField] private bool autoStart = false;

    private int playerScore;
    private int enemyScore;
    private float timeLeft;
    private bool running;
    private string winner = "";
    private NexusBotMatchSpawner botSpawner;
    private NexusPlayerHealth playerHealth;
    private Coroutine returnToLobbyRoutine;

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
        ResolveReferences();
        if (playerHealth != null)
            playerHealth.Died += OnPlayerDied;
        if (autoStart)
            Restart();
    }

    private void OnDestroy()
    {
        if (returnToLobbyRoutine != null)
            StopCoroutine(returnToLobbyRoutine);
        if (playerHealth != null)
            playerHealth.Died -= OnPlayerDied;
        if (Instance == this)
            Instance = null;
    }

    private void ResolveReferences()
    {
        if (botSpawner == null)
            botSpawner = FindObjectOfType<NexusBotMatchSpawner>();
        if (playerHealth == null)
            playerHealth = FindObjectOfType<NexusPlayerHealth>();
    }

    private void Update()
    {
        if (!running)
            return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            Finish();
        }
    }

    public void Restart()
    {
        if (returnToLobbyRoutine != null)
        {
            StopCoroutine(returnToLobbyRoutine);
            returnToLobbyRoutine = null;
        }

        ResolveReferences();
        if (botSpawner == null)
        {
            Debug.LogError("NEXUS DEATHMATCH: bot spawner was not found.");
            running = false;
            return;
        }

        botSpawner.EndMatch();
        botSpawner.SetEnemyRespawnEnabled(true); // 342 DM/Treino respawna
        botSpawner.StartMatch();
        if (!botSpawner.matchActive)
        {
            Debug.LogError("NEXUS DEATHMATCH: enemy squad failed to spawn. Check prefab and spawn markers.");
            running = false;
            return;
        }

        NexusMatchEconomy.Instance?.ResetForMatch();
        playerScore = 0;
        enemyScore = 0;
        timeLeft = matchDuration;
        winner = "";
        running = true;
        NexusStandoffHUD.ClearFeed();
        NexusStandoffHUD.ShowBanner("NEXUS STRIKE  |  DEATHMATCH", 2f);
        Debug.Log("[NEXUS STRIKE] Deathmatch started with " + botSpawner.ActiveEnemyCount + " enemy bots.");
    }

    public void StopMatchToLobby()
    {
        if (returnToLobbyRoutine != null)
        {
            StopCoroutine(returnToLobbyRoutine);
            returnToLobbyRoutine = null;
        }

        running = false;
        winner = string.Empty;
        timeLeft = 0f;
        if (botSpawner != null)
            botSpawner.EndMatch();
    }

    public static void ReportPlayerKill(string weapon, bool headshot)
    {
        if (Instance == null || !Instance.running)
            return;

        Instance.playerScore++;
        NexusMatchEconomy.Instance?.RewardKill();
        NexusAccountProgression.AddXP(50);
        NexusStandoffHUD.AddKill("VOCE", "INIMIGO", weapon, headshot);
        NexusStandoffHUD.AddKillMarker(headshot);
        if (Instance.playerScore >= Instance.scoreLimit)
            Instance.Finish();
    }

    private void OnPlayerDied()
    {
        if (!running)
            return;

        enemyScore++;
        NexusStandoffHUD.ResetKillStreak();
        NexusStandoffHUD.AddKill("INIMIGO", "VOCE", "", false);
        if (enemyScore >= scoreLimit)
            Finish();
    }

    private void Finish()
    {
        if (!running)
            return;

        running = false;
        winner = playerScore == enemyScore ? "EMPATE" : (playerScore > enemyScore ? "VITORIA" : "DERROTA");
        NexusMatchEconomy.Instance?.AwardMatchResult(playerScore > enemyScore);
        NexusMatchEconomy.Instance?.ApplyRoundResult(playerScore > enemyScore);
        NexusAccountProgression.AddXP(playerScore > enemyScore ? 150 : 75);
        if (botSpawner != null)
            botSpawner.EndMatch();

        NexusStandoffHUD.ShowBanner(winner + "  |  " + playerScore + " : " + enemyScore, 4f);
        MatchEnded?.Invoke();
        Debug.Log("[NEXUS STRIKE] Deathmatch finished: " + winner + ".");

        // Gameplay loop closure: automatically return to the lobby so the
        // player can pick another mode instead of being stuck in a dead match.
        if (returnToLobbyRoutine != null)
            StopCoroutine(returnToLobbyRoutine);
        returnToLobbyRoutine = StartCoroutine(ReturnToLobbyAfter(4.5f));
    }

    private System.Collections.IEnumerator ReturnToLobbyAfter(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        returnToLobbyRoutine = null;

        // A new deathmatch or another mode may have started during the result banner.
        // Never pull the player out of an active match because of an old finish timer.
        if (running)
            yield break;

        NexusSquadMatchController squad = FindObjectOfType<NexusSquadMatchController>();
        if (squad != null && squad.IsActive)
            yield break;

        NexusSquadRoundManager round = FindObjectOfType<NexusSquadRoundManager>();
        if (round != null && round.IsRoundActive)
            yield break;

        NexusLobbyUI lobby = NexusLobbyUI.Instance;
        if (lobby != null && !lobby.IsVisible)
            lobby.ReturnToLobby();
    }
}
