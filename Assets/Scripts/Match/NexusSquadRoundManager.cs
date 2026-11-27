using System.Collections.Generic;
using UnityEngine;

public class NexusSquadRoundManager : MonoBehaviour
{

private void Awake()
    {
        if (botSpawner == null)
            botSpawner = GetComponent<NexusBotMatchSpawner>();
    }

    [System.Serializable]
    public class SquadSetup
    {
        public string squadName = "Squad";
        public GameObject memberPrefab;
        [Min(1)] public int membersPerSquad = 4;
        public Transform[] spawnPoints;
    }

    [System.Serializable]
    public class RoundSetup
    {
        public string roundName = "Round";
        public GameObject mapRoot;
        public SquadSetup[] squads = new SquadSetup[4]
        {
            new SquadSetup { squadName = "Alpha" },
            new SquadSetup { squadName = "Bravo" },
            new SquadSetup { squadName = "Charlie" },
            new SquadSetup { squadName = "Delta" }
        };
    }

    [Header("Round Configuration")]
    [SerializeField] private RoundSetup[] rounds;
    
    [SerializeField] private NexusBotMatchSpawner botSpawner;
[SerializeField] private bool startFirstRoundOnStart;

    private readonly List<GameObject> spawnedMembers = new List<GameObject>();
    private int currentRoundIndex = -1;

    public bool IsRoundActive { get; private set; }
    public int CurrentRoundIndex => currentRoundIndex;
    public int RoundCount => rounds == null ? 0 : rounds.Length;

    private void Start()
    {
        if (startFirstRoundOnStart && RoundCount > 0)
            StartRound(0);
    }

    public bool StartRound(int roundIndex)
    {
        if (rounds == null || roundIndex < 0 || roundIndex >= rounds.Length)
        {
            Debug.LogError("NexusSquadRoundManager: invalid round index.", this);
            return false;
        }

        RoundSetup round = rounds[roundIndex];
        if (round == null || round.mapRoot == null)
        {
            Debug.LogError("NexusSquadRoundManager: assign a map root to this round.", this);
            return false;
        }

        if (IsRoundActive)
            EndRound();

        for (int i = 0; i < rounds.Length; i++)
        {
            if (rounds[i] != null && rounds[i].mapRoot != null)
                rounds[i].mapRoot.SetActive(i == roundIndex);
        }

        currentRoundIndex = roundIndex;
        round.mapRoot.SetActive(true);
        
        if (botSpawner != null)
            botSpawner.StartMatch();
SpawnSquads(round);
        IsRoundActive = true;
        Debug.Log("NEXUS STRIKE: " + round.roundName + " started.", this);
        return true;
    }

    private void SpawnSquads(RoundSetup round)
    {
        if (round.squads == null)
            return;

        int squadCount = Mathf.Min(4, round.squads.Length);
        for (int squadIndex = 0; squadIndex < squadCount; squadIndex++)
        {
            SquadSetup squad = round.squads[squadIndex];
            if (squad == null || squad.memberPrefab == null ||
                squad.spawnPoints == null || squad.spawnPoints.Length == 0)
            {
                Debug.LogWarning("NexusSquadRoundManager: squad " + (squadIndex + 1) +
                    " needs a member prefab and at least one spawn point.", this);
                continue;
            }

            int memberCount = Mathf.Max(1, squad.membersPerSquad);
            for (int memberIndex = 0; memberIndex < memberCount; memberIndex++)
            {
                Transform spawn = squad.spawnPoints[memberIndex % squad.spawnPoints.Length];
                if (spawn == null)
                    continue;

                Vector3 spawnPosition = spawn.position;
                RaycastHit groundHit;
                if (Physics.Raycast(spawn.position + Vector3.up * 2f, Vector3.down, out groundHit, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    spawnPosition.y = groundHit.point.y;
                GameObject member = Instantiate(
                    squad.memberPrefab, spawnPosition, spawn.rotation, round.mapRoot.transform);

                member.name = "NEXUS_" + squad.squadName + "_R" +
                    (currentRoundIndex + 1) + "_" + (memberIndex + 1).ToString("00");

                spawnedMembers.Add(member);
            }
        }
    }

    public void EndRound()
    {
        for (int i = spawnedMembers.Count - 1; i >= 0; i--)
        {
            if (spawnedMembers[i] != null)
                Destroy(spawnedMembers[i]);
        }

        

        if (botSpawner != null)
            botSpawner.EndMatch();
spawnedMembers.Clear();

        if (rounds != null && currentRoundIndex >= 0 && currentRoundIndex < rounds.Length)
        {
            GameObject mapRoot = rounds[currentRoundIndex]?.mapRoot;
            if (mapRoot != null)
                mapRoot.SetActive(false);
        }

        IsRoundActive = false;
    }

    public bool AdvanceRound()
    {
        int nextRound = currentRoundIndex + 1;
        if (nextRound < 0 || nextRound >= RoundCount)
            return false;

        return StartRound(nextRound);
    }
}
