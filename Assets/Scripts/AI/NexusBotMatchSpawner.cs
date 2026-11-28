using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class NexusBotMatchSpawner : MonoBehaviour
{
    [Header("Match Setup")]
    public GameObject botPrefab;
    public Transform[] spawnPoints;
    [Min(1)] public int botCount = 4;
    public bool spawnOnStart = false;
    public bool matchActive;

    private readonly List<GameObject> spawnedBots = new List<GameObject>();

    public GameObject BotPrefab => botPrefab;
    public IReadOnlyList<GameObject> SpawnedBots => spawnedBots;

    private void Awake()
    {
        ResolveSpawnPoints();
    }

    private void Start()
    {
        if (spawnOnStart)
            StartMatch();
    }

    public void StartMatch()
    {
        if (matchActive)
            return;

        if (botPrefab == null)
        {
            Debug.LogError("NexusBotMatchSpawner: botPrefab is not assigned.", this);
            return;
        }

        ResolveSpawnPoints();
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("NexusBotMatchSpawner: no bot spawn points were found.", this);
            return;
        }

        // Remove stale instances from a previous interrupted session before spawning a new team.
        CleanupDestroyedReferences();
        if (spawnedBots.Count > 0)
            EndMatch();

        SpawnAdditionalBots(1, botCount, spawnPoints, "NEXUS_Enemy");
        matchActive = spawnedBots.Count > 0;

        if (!matchActive)
            Debug.LogError("NexusBotMatchSpawner: no enemy bots could be spawned.", this);
    }

    public void SpawnAdditionalBots(int teamId, int count, Transform[] points, string namePrefix)
    {
        if (botPrefab == null || points == null || points.Length == 0 || count <= 0)
        {
            Debug.LogWarning("NexusBotMatchSpawner: squad could not spawn; prefab, points or count are invalid.", this);
            return;
        }

        int spawned = 0;
        for (int i = 0; i < count; i++)
        {
            Transform point = points[i % points.Length];
            if (point == null)
                continue;

            Vector3 position = ResolveGroundPosition(point.position);
            GameObject bot = Instantiate(botPrefab, position, point.rotation);
            bot.name = namePrefix + "_" + (i + 1).ToString("00");

            EnsureBotComponents(bot, teamId);
            spawnedBots.Add(bot);
            spawned++;
        }

        Debug.Log("[NEXUS STRIKE] Spawned " + spawned + " member(s) for team " + teamId + ".", this);
    }

    private static Vector3 ResolveGroundPosition(Vector3 requestedPosition)
    {
        // Squad spawn markers may be authored above ground for the old round system.
        // Snap the character root to the first solid floor directly below the marker.
        Vector3 origin = requestedPosition + Vector3.up * 2.5f;
        if (Physics.Raycast(
            origin,
            Vector3.down,
            out RaycastHit hit,
            8f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            requestedPosition.y = hit.point.y;
        }

        return requestedPosition;
    }

    private static void EnsureBotComponents(GameObject bot, int teamId)
    {
        if (bot == null)
            return;

        CharacterController controller = bot.GetComponent<CharacterController>();
        if (controller == null)
            controller = bot.AddComponent<CharacterController>();

        bool wasEnabled = controller.enabled;
        controller.enabled = false;
        controller.height = 1.86f;
        controller.radius = 0.29f;
        controller.center = new Vector3(0f, 0.93f, 0f);
        controller.stepOffset = 0.28f;
        controller.skinWidth = 0.035f;
        controller.slopeLimit = 50f;
        controller.minMoveDistance = 0f;
        controller.enabled = wasEnabled;

        FPSDamageable damageable = bot.GetComponent<FPSDamageable>();
        if (damageable == null)
            damageable = bot.AddComponent<FPSDamageable>();
        damageable.health = 100;

        NexusTeamMember team = bot.GetComponent<NexusTeamMember>();
        if (team == null)
            team = bot.AddComponent<NexusTeamMember>();
        team.SetTeam(teamId);

        if (bot.GetComponent<NexusWorldBoundsGuard>() == null)
            bot.AddComponent<NexusWorldBoundsGuard>();

        if (bot.GetComponent<NexusBotAI>() == null)
            bot.AddComponent<NexusBotAI>();
    }

    private void ResolveSpawnPoints()
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
            return;

        Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        List<Transform> found = new List<Transform>();
        foreach (Transform item in all)
        {
            if (item != null && item.name.StartsWith("Bot_Spawn_"))
                found.Add(item);
        }

        found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        if (found.Count > 0)
            spawnPoints = found.ToArray();
    }

    private void CleanupDestroyedReferences()
    {
        for (int i = spawnedBots.Count - 1; i >= 0; i--)
        {
            if (spawnedBots[i] == null)
                spawnedBots.RemoveAt(i);
        }
    }

    public void EndMatch()
    {
        for (int i = spawnedBots.Count - 1; i >= 0; i--)
        {
            if (spawnedBots[i] != null)
                Destroy(spawnedBots[i]);
        }

        spawnedBots.Clear();
        matchActive = false;
    }
}
