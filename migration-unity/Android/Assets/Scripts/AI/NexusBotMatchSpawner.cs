using System.Collections.Generic;
using UnityEngine;

public class NexusBotMatchSpawner : MonoBehaviour
{
    [Header("Match Setup")] public GameObject botPrefab;
    public Transform[] spawnPoints;
    [Min(1)] public int botCount = 4;
    public bool spawnOnStart = false;
    public bool matchActive;
    private readonly List<GameObject> spawnedBots = new List<GameObject>();

    private void Start() { if (spawnOnStart) StartMatch(); }

    public void StartMatch()
    {
        if (matchActive) return;
        matchActive = true;
        if (botPrefab == null || spawnPoints == null || spawnPoints.Length == 0) { Debug.LogError("NexusBotMatchSpawner: assign a bot prefab and spawn points.", this); matchActive = false; return; }
        for (int i = 0; i < botCount; i++)
        {
            Transform point = spawnPoints[i % spawnPoints.Length];
            Vector3 position = point.position;
            GameObject bot = Instantiate(botPrefab, position, point.rotation);
            bot.name = "NEXUS_Bot_" + (i + 1).ToString("00");
            if (bot.GetComponent<CharacterController>() == null) { var cc = bot.AddComponent<CharacterController>(); cc.height = 1.75f; cc.radius = 0.32f; cc.center = Vector3.zero; cc.stepOffset = 0.3f; cc.skinWidth = 0.04f; }
            spawnedBots.Add(bot);
        }
    }

    public void EndMatch()
    {
        for (int i = spawnedBots.Count - 1; i >= 0; i--) if (spawnedBots[i] != null) Destroy(spawnedBots[i]);
        spawnedBots.Clear(); matchActive = false;
    }
}
