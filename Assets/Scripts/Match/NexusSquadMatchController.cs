using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class NexusSquadMatchController : MonoBehaviour
{
    [Header("Squad Setup")]
    [SerializeField] private NexusBotMatchSpawner botSpawner;
    [SerializeField, Min(1)] private int allyCount = 4;
    [SerializeField] private string allySpawnPrefix = "Round1_Alpha_Spawn_";

    public bool IsActive { get; private set; }
    public int AliveAllies { get; private set; }
    public int AliveEnemies { get; private set; }

    private FPSPlayerController player;
    private NexusPlayerHealth playerHealth;
    private GameObject temporarySpawnRoot;
    private bool resultShown;

    private void Awake()
    {
        ResolveReferences();
    }

    private void Start()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (botSpawner == null)
            botSpawner = GetComponent<NexusBotMatchSpawner>();
        if (botSpawner == null)
            botSpawner = FindObjectOfType<NexusBotMatchSpawner>();

        if (player == null)
            player = FindObjectOfType<FPSPlayerController>();
        if (playerHealth == null)
            playerHealth = FindObjectOfType<NexusPlayerHealth>();
    }

    public void StartMatch(bool respawnEnemies = false)
    {
        if (IsActive)
            return;

        ResolveReferences();
        if (botSpawner == null || botSpawner.BotPrefab == null)
        {
            Debug.LogError("NEXUS SQUAD: bot spawner or soldier prefab is missing.", this);
            return;
        }

        if (player == null)
        {
            Debug.LogError("NEXUS SQUAD: FPS player was not found in the scene.", this);
            return;
        }

        EnsurePlayerTeam(player.gameObject);

        // Enemy team uses ID 1; player and allied AI use ID 0.
        // Tactical squad rounds do not respawn eliminated enemies.
        botSpawner.SetEnemyRespawnEnabled(respawnEnemies);
        botSpawner.StartMatch();
        if (!botSpawner.matchActive)
        {
            botSpawner.SetEnemyRespawnEnabled(true);
            return;
        }

        Transform[] allySpawns = FindAllySpawns();
        botSpawner.SpawnAdditionalBots(0, allyCount, allySpawns, "NEXUS_Ally");
        if (temporarySpawnRoot != null)
        {
            Destroy(temporarySpawnRoot);
            temporarySpawnRoot = null;
        }

        resultShown = false;
        NexusMatchEconomy.Instance?.ResetForMatch();
        IsActive = true;
        UpdateAliveCounts();

        NexusStandoffHUD.ClearFeed();
        NexusStandoffHUD.ShowBanner("SQUAD VS BOTS", 2f);
        Debug.Log(
            "[NEXUS STRIKE] Squad match started: player + " + AliveAllies +
            " allies versus " + AliveEnemies + " enemy bots.", this);
    }

    private void Update()
    {
        if (!IsActive)
            return;

        UpdateAliveCounts();

        if (AliveEnemies <= 0)
        {
            FinishMatch(true);
            return;
        }

        // The player can respawn, but a simultaneous player knockout and loss of every
        // ally ends the round rather than leaving an unwinnable squad running.
        if (AliveAllies <= 0 && playerHealth != null && playerHealth.IsDead)
            FinishMatch(false);
    }

    private void UpdateAliveCounts()
    {
        AliveAllies = 0;
        AliveEnemies = 0;
        if (botSpawner == null)
            return;

        IReadOnlyList<GameObject> bots = botSpawner.SpawnedBots;
        for (int i = 0; i < bots.Count; i++)
        {
            GameObject bot = bots[i];
            if (bot == null || !bot.activeInHierarchy)
                continue;

            FPSDamageable damageable = bot.GetComponent<FPSDamageable>();
            if (damageable != null && damageable.health <= 0)
                continue;

            NexusTeamMember member = bot.GetComponent<NexusTeamMember>();
            if (member == null)
                continue;

            if (member.TeamId == 0)
                AliveAllies++;
            else if (member.TeamId == 1)
                AliveEnemies++;
        }
    }

    public void EndMatch()
    {
        if (botSpawner != null)
        {
            botSpawner.EndMatch();
            botSpawner.SetEnemyRespawnEnabled(true);
        }

        if (temporarySpawnRoot != null)
        {
            Destroy(temporarySpawnRoot);
            temporarySpawnRoot = null;
        }

        IsActive = false;
        AliveAllies = 0;
        AliveEnemies = 0;
        resultShown = false;
        NexusStandoffHUD.ShowBanner("PARTIDA ENCERRADA", 1.5f);
    }

    private void FinishMatch(bool won)
    {
        if (resultShown)
            return;

        resultShown = true;
        IsActive = false;
        if (botSpawner != null)
        {
            botSpawner.EndMatch();
            botSpawner.SetEnemyRespawnEnabled(true);
        }

        if (temporarySpawnRoot != null)
        {
            Destroy(temporarySpawnRoot);
            temporarySpawnRoot = null;
        }

        AliveAllies = 0;
        AliveEnemies = 0;

        NexusMatchEconomy.Instance?.AwardMatchResult(won);
        NexusAccountProgression.AddXP(won ? 150 : 75);
        string result = won ? "VITÓRIA DO SQUAD" : "SQUAD ELIMINADO";
        NexusStandoffHUD.ShowBanner(result, 3.5f);
        Debug.Log("[NEXUS STRIKE] Squad match finished: " + result + ".", this);
    }

    private static void EnsurePlayerTeam(GameObject playerObject)
    {
        NexusTeamMember team = playerObject.GetComponent<NexusTeamMember>();
        if (team == null)
            team = playerObject.AddComponent<NexusTeamMember>();
        team.SetTeam(0);

        FPSDamageable damageable = playerObject.GetComponent<FPSDamageable>();
        if (damageable == null)
            damageable = playerObject.AddComponent<FPSDamageable>();

        NexusPlayerHealth health = playerObject.GetComponent<NexusPlayerHealth>();
        if (health != null)
            damageable.health = health.CurrentHealth;

        if (playerObject.GetComponent<NexusWorldBoundsGuard>() == null)
            playerObject.AddComponent<NexusWorldBoundsGuard>();
    }

    private Transform[] FindAllySpawns()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        List<Transform> found = new List<Transform>();

        foreach (Transform item in all)
        {
            if (item != null && item.name.StartsWith(allySpawnPrefix))
                found.Add(item);
        }

        found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        if (found.Count >= allyCount)
            return found.ToArray();

        // Fallback markers are kept alive until SpawnAdditionalBots instantiates the allies.
        temporarySpawnRoot = new GameObject("NEXUS_Temporary_Ally_Spawns");
        temporarySpawnRoot.hideFlags = HideFlags.HideAndDontSave;

        Vector3 center = player != null ? player.transform.position : Vector3.zero;
        Vector3[] offsets =
        {
            new Vector3(-4f, 0f, -4f),
            new Vector3(4f, 0f, -4f),
            new Vector3(-4f, 0f, 4f),
            new Vector3(4f, 0f, 4f)
        };

        Transform[] fallback = new Transform[Mathf.Max(allyCount, 1)];
        for (int i = 0; i < fallback.Length; i++)
        {
            GameObject marker = new GameObject("AllySpawn_" + (i + 1));
            marker.transform.SetParent(temporarySpawnRoot.transform, false);
            marker.transform.position = center + offsets[i % offsets.Length];
            fallback[i] = marker.transform;
        }

        return fallback;
    }
}
