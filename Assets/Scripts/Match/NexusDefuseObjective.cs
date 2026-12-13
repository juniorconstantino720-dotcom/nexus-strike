using UnityEngine;

/// <summary>
/// Defuse-mode foundation (plant/defuse), original implementation.
/// Inert unless PlayerPrefs "NEXUS_MODE" == "defuse", so deathmatch and
/// squad modes are untouched. Sites come from "Site_A"/"Site_B" markers
/// when present; otherwise the two farthest Bot_Spawn_ markers are used.
/// Player or an enemy bot plants by holding position inside a site;
/// the player or a friendly bot defuses by holding position on the device.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusDefuseObjective : MonoBehaviour
{
    private const float SiteRadius = 3.2f;
    private const float PlantSeconds = 3f;
    private const float DefuseSeconds = 5f;
    private const float BombSeconds = 40f;

    private Vector3 siteA;
    private Vector3 siteB;
    private bool hasSites;
    private bool planted;
    private Vector3 plantedAt;
    private float bombEndsAt;
    private float holdProgress;
    private float nextBeepAt;
    private FPSPlayerController player;
    private NexusBotAI assignedBot;
    private float botHoldProgress;
    private float nextBotScanAt;
    private bool plantedByEnemy;
    private int roundNumber = 1;
    private int playerRounds;
    private int enemyRounds;
    private float roundEndsAt;
    private const float RoundSeconds = 100f;
    private const int RoundsPerHalf = 3;
    private const int RoundsToWin = 4;

    public bool IsActive => hasSites;
    public bool IsPlanted => planted;
    public float BombRemaining => planted ? Mathf.Max(0f, bombEndsAt - Time.time) : 0f;
    public int RoundNumber => roundNumber;
    public int PlayerRounds => playerRounds;
    public int EnemyRounds => enemyRounds;
    // Sides swap every half; the player attacks first.
    public bool PlayerAttacking => ((roundNumber - 1) / RoundsPerHalf) % 2 == 0;
    // Round 7 minimap markers.
    public bool HasSites => hasSites;
    public Vector3 SiteAPosition => siteA;
    public Vector3 SiteBPosition => siteB;
    public Vector3 PlantedPosition => plantedAt;

    private void Start()
    {
        ActivateIfSelected();
    }

    /// <summary>Called from the lobby when Defuse is picked after scene load.</summary>
    public void ActivateIfSelected()
    {
        if (PlayerPrefs.GetString("NEXUS_MODE", "") != "defuse")
        {
            enabled = false;
            return;
        }
        enabled = true;
        if (!hasSites)
            ResolveSites();
        if (hasSites)
        {
            roundEndsAt = Time.time + RoundSeconds;
            NexusStandoffHUD.ShowBanner(
                PlayerAttacking ? "DEFUSE: ATAQUE - PLANTE NO SITE A OU B"
                                : "DEFUSE: DEFENDA OS SITES A E B", 3f);
        }
    }

    private void ResolveSites()
    {
        Transform a = null, b = null;
        Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        System.Collections.Generic.List<Transform> spawns =
            new System.Collections.Generic.List<Transform>();
        foreach (Transform t in all)
        {
            if (t.name == "Site_A") a = t;
            else if (t.name == "Site_B") b = t;
            else if (t.name.StartsWith("Bot_Spawn_")) spawns.Add(t);
        }
        if (a != null && b != null)
        {
            siteA = a.position; siteB = b.position; hasSites = true;
            return;
        }
        if (spawns.Count >= 2)
        {
            // Farthest pair of spawn markers approximates opposite sites.
            float best = -1f;
            foreach (Transform x in spawns)
                foreach (Transform y in spawns)
                {
                    float d = Vector3.Distance(x.position, y.position);
                    if (d > best) { best = d; siteA = x.position; siteB = y.position; }
                }
            hasSites = best > 8f;
        }
    }

    private void Update()
    {
        if (!hasSites) return;
        if (player == null) player = FindObjectOfType<FPSPlayerController>();
        if (player == null) return;

        Vector3 pos = player.transform.position;
        UpdateBots();
        if (!planted && roundEndsAt > 0f && Time.time >= roundEndsAt)
        {
            EndRound(!PlayerAttacking, "TEMPO ESGOTADO");
            return;
        }
        if (!planted)
        {
            bool inSite = PlayerAttacking &&
                          (FlatDistance(pos, siteA) <= SiteRadius ||
                           FlatDistance(pos, siteB) <= SiteRadius);
            holdProgress = inSite ? holdProgress + Time.deltaTime : 0f;
            if (holdProgress >= PlantSeconds)
            {
                planted = true;
                plantedByEnemy = false;
                plantedAt = pos;
                bombEndsAt = Time.time + BombSeconds;
                holdProgress = 0f;
                NexusStandoffHUD.ShowBanner("DISPOSITIVO PLANTADO: DEFENDA!", 2.5f);
                NexusAccountProgression.AddXP(75);
                NexusMatchEconomy.Instance?.AddCredits(300);
            }
            return;
        }

        // Accelerating beeps telegraph the timer like a tactical shooter.
        if (Time.time >= nextBeepAt)
        {
            float remaining = BombRemaining;
            nextBeepAt = Time.time + Mathf.Clamp(remaining / 20f, 0.12f, 1f);
            NexusGameAudio.PlayFootstep(plantedAt, 0.7f);
        }

        bool onDevice = plantedByEnemy &&
                        FlatDistance(pos, plantedAt) <= SiteRadius * 0.7f;
        holdProgress = onDevice ? holdProgress + Time.deltaTime : 0f;
        if (holdProgress >= DefuseSeconds)
        {
            NexusAccountProgression.AddXP(100);
            EndRound(true, "DEFUSADO! +100 XP");
            return;
        }

        if (Time.time >= bombEndsAt)
        {
            NexusGameAudio.PlayExplosion(plantedAt);
            EndRound(!plantedByEnemy, "DETONOU!");
        }
    }

    private void UpdateBots()
    {
        if (Time.time < nextBotScanAt && assignedBot != null &&
            assignedBot.gameObject.activeInHierarchy)
        {
            // Still accumulate hold progress between scans.
        }
        else
        {
            nextBotScanAt = Time.time + 1.5f;
            int playerTeam = NexusTeamMember.ResolveTeam(player.gameObject);
            NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
            NexusBotAI chosen = null;
            float bestDistance = float.MaxValue;
            Vector3 goal = planted ? plantedAt :
                (Random.value < 0.5f ? siteA : siteB);
            foreach (NexusBotAI bot in bots)
            {
                if (bot == null || !bot.gameObject.activeInHierarchy) continue;
                bool enemy = playerTeam < 0 || bot.TeamId != playerTeam;
                // Not planted: an enemy bot attacks a site. Planted by enemy:
                // a friendly bot helps defuse. Planted by player: enemies rush it.
                bool wanted = !planted ? (enemy && !PlayerAttacking)
                    : (plantedByEnemy ? !enemy : enemy);
                if (!wanted) continue;
                float d = FlatDistance(bot.transform.position, goal);
                if (d < bestDistance) { bestDistance = d; chosen = bot; }
            }
            if (assignedBot != null && assignedBot != chosen)
                assignedBot.ClearObjectiveDestination();
            assignedBot = chosen;
            if (assignedBot != null)
                assignedBot.SetObjectiveDestination(goal);
        }

        if (assignedBot == null || !assignedBot.gameObject.activeInHierarchy)
        {
            botHoldProgress = 0f;
            return;
        }

        if (!planted)
        {
            Vector3 botPos = assignedBot.transform.position;
            bool inSite = FlatDistance(botPos, siteA) <= SiteRadius ||
                          FlatDistance(botPos, siteB) <= SiteRadius;
            botHoldProgress = inSite ? botHoldProgress + Time.deltaTime : 0f;
            if (botHoldProgress >= PlantSeconds)
            {
                planted = true;
                plantedByEnemy = true;
                plantedAt = botPos;
                bombEndsAt = Time.time + BombSeconds;
                botHoldProgress = 0f;
                nextBotScanAt = 0f;
                NexusStandoffHUD.ShowBanner("INIMIGO PLANTOU: DEFUSE!", 3f);
            }
        }
        else if (plantedByEnemy)
        {
            bool onDevice = FlatDistance(assignedBot.transform.position, plantedAt) <=
                SiteRadius * 0.7f;
            botHoldProgress = onDevice ? botHoldProgress + Time.deltaTime : 0f;
            if (botHoldProgress >= DefuseSeconds)
            {
                NexusAccountProgression.AddXP(50);
                EndRound(true, "ALIADO DEFUSOU!");
            }
        }
    }


    private void EndRound(bool playerWonRound, string reason)
    {
        if (playerWonRound) playerRounds++;
        else enemyRounds++;
        planted = false;
        plantedByEnemy = false;
        holdProgress = 0f;
        botHoldProgress = 0f;
        nextBotScanAt = 0f;
        if (assignedBot != null)
            assignedBot.ClearObjectiveDestination();
        assignedBot = null;
        // Round economy: win pays more, loss still keeps the next round playable.
        NexusMatchEconomy.Instance?.ApplyRoundResult(playerWonRound);
        bool matchOver = playerRounds >= RoundsToWin || enemyRounds >= RoundsToWin;
        string score = "VOCE " + playerRounds + " x " + enemyRounds;
        if (matchOver)
        {
            NexusStandoffHUD.ShowBanner(
                (playerRounds > enemyRounds ? "VITORIA NO DEFUSE! " : "DERROTA NO DEFUSE. ") + score, 4f);
            NexusAccountProgression.AddXP(playerRounds > enemyRounds ? 300 : 100);
            roundNumber = 1;
            playerRounds = 0;
            enemyRounds = 0;
        }
        else
        {
            roundNumber++;
            bool swapped = ((roundNumber - 1) % RoundsPerHalf) == 0;
            NexusStandoffHUD.ShowBanner(
                reason + "  " + score +
                (swapped ? (PlayerAttacking ? "  - VOCE ATACA" : "  - VOCE DEFENDE") : ""), 3f);
        }
        roundEndsAt = Time.time + RoundSeconds;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
