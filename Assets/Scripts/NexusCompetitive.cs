using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Competitive owner (phases 1-6): metrics, route cover/callouts,
/// quick comms, first-session retention and accessibility flags.
/// No new round layer; spawned once by NexusBootstrap.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusCompetitive : MonoBehaviour
{
    public static float FpsAverage { get; private set; }
    public static float FpsMinimum { get; private set; } = 999f;
    public static int ShotsFired { get; private set; }
    public static int ShotsHit { get; private set; }
    private float fpsWindow;
    private int fpsFrames;
    private bool mapBuilt;
    private bool rewardedFirstSession;

    public static void RegisterShot(bool hit)
    {
        ShotsFired++;
        if (hit) ShotsHit++;
    }

    private void Update()
    {
        if (NexusBootstrap.Current != NexusScreenState.Match)
            return;
        fpsWindow += Time.unscaledDeltaTime;
        fpsFrames++;
        if (fpsWindow >= 1f)
        {
            FpsAverage = fpsFrames / fpsWindow;
            if (FpsAverage < FpsMinimum) FpsMinimum = FpsAverage;
            fpsWindow = 0f; fpsFrames = 0;
        }
        if (!mapBuilt) { mapBuilt = true; BuildRouteCover(); FirstSession(); }
        // Quick comms (keyboard; mobile uses HUD banners already).
        if (Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame) NexusStandoffHUD.ShowBanner("PING: INIMIGO AQUI", 1.5f);
        if (Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame) NexusStandoffHUD.ShowBanner("PING: VEM COMIGO", 1.5f);
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) NexusStandoffHUD.ShowBanner("PING: CUIDADO", 1.5f);
    }

    private void FirstSession()
    {
        if (rewardedFirstSession) return;
        rewardedFirstSession = true;
        if (PlayerPrefs.GetInt("NEXUS_FIRST_SESSION_DONE", 0) == 0)
        {
            PlayerPrefs.SetInt("NEXUS_FIRST_SESSION_DONE", 1);
            PlayerPrefs.Save();
            NexusAccountProgression.AddXP(100);
            NexusStandoffHUD.ShowBanner("BEM-VINDO! +100 XP - JOGUE O TREINO", 3f);
        }
    }

    // Three readable routes: cover grounded by raycast near each site and
    // mid, sober colors, colliders, static. Positions are site-relative so
    // nothing floats if the arena moves.
    private void BuildRouteCover()
    {
        Transform a = GameObject.Find("Site_A")?.transform;
        Transform b = GameObject.Find("Site_B")?.transform;
        if (a == null || b == null) return;
        Vector3 mid = (a.position + b.position) * 0.5f;
        Cover(a.position + new Vector3(2.5f, 0f, 0f), "RotaA_Cobertura");
        Cover(a.position + new Vector3(-2.5f, 0f, 1.5f), "RotaA_Caixa");
        Cover(b.position + new Vector3(-2.5f, 0f, 0f), "RotaB_Cobertura");
        Cover(b.position + new Vector3(2.5f, 0f, -1.5f), "RotaB_Caixa");
        Cover(mid + new Vector3(0f, 0f, 3f), "Meio_Cobertura");
        Cover(mid + new Vector3(0f, 0f, -3f), "Meio_Caixa");
    }

    private void Cover(Vector3 pos, string name)
    {
        if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            pos.y = hit.point.y;
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos + Vector3.up * 0.55f;
        go.transform.localScale = new Vector3(1.8f, 1.1f, 0.7f);
        go.isStatic = true;
        Renderer r = go.GetComponent<Renderer>();
        Material m = NexusBootstrap.GetLitMaterial(new Color(0.42f, 0.44f, 0.40f));
        if (r != null && m != null) r.sharedMaterial = m;
    }
}
