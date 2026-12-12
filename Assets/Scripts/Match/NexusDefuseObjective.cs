using UnityEngine;

/// <summary>
/// Defuse-mode foundation (plant/defuse), original implementation.
/// Inert unless PlayerPrefs "NEXUS_MODE" == "defuse", so deathmatch and
/// squad modes are untouched. Sites come from "Site_A"/"Site_B" markers
/// when present; otherwise the two farthest Bot_Spawn_ markers are used.
/// Player plants by holding position inside a site, then must defend;
/// standing on the planted device defuses it (training/defense loop).
/// Bot plant/defuse behaviour is roadmap, not faked here.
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

    public bool IsActive => hasSites;
    public bool IsPlanted => planted;
    public float BombRemaining => planted ? Mathf.Max(0f, bombEndsAt - Time.time) : 0f;

    private void Start()
    {
        if (PlayerPrefs.GetString("NEXUS_MODE", "") != "defuse")
        {
            enabled = false;
            return;
        }
        ResolveSites();
        if (hasSites)
            NexusStandoffHUD.ShowBanner("MODO DEFUSE: PLANTE NO SITE A OU B", 3f);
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
        if (!planted)
        {
            bool inSite = FlatDistance(pos, siteA) <= SiteRadius ||
                          FlatDistance(pos, siteB) <= SiteRadius;
            holdProgress = inSite ? holdProgress + Time.deltaTime : 0f;
            if (holdProgress >= PlantSeconds)
            {
                planted = true;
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

        bool onDevice = FlatDistance(pos, plantedAt) <= SiteRadius * 0.7f;
        holdProgress = onDevice ? holdProgress + Time.deltaTime : 0f;
        if (holdProgress >= DefuseSeconds)
        {
            planted = false;
            holdProgress = 0f;
            NexusStandoffHUD.ShowBanner("DEFUSADO! +100 XP", 2.5f);
            NexusAccountProgression.AddXP(100);
            return;
        }

        if (Time.time >= bombEndsAt)
        {
            planted = false;
            holdProgress = 0f;
            NexusGameAudio.PlayExplosion(plantedAt);
            NexusStandoffHUD.ShowBanner("DETONOU!", 2.5f);
        }
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
