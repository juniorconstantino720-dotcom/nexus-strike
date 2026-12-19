using System.Collections.Generic;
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
    // QA (336): travadas acima de 50 ms na partida atual. Um FPS medio
    // bonito com travadas e o que o jogador sente como "jogo pesado".
    public static int HitchCount { get; private set; }
    public static float WorstFrameMs { get; private set; }
    private readonly List<Transform> siteMarkers = new List<Transform>();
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
        float frameMs = Time.unscaledDeltaTime * 1000f;
        if (frameMs > WorstFrameMs) WorstFrameMs = frameMs;
        if (frameMs > 50f) HitchCount++;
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
        // 337 (absorvido de 295/322/329): cobertura legivel nas tres
        // rotas, com colisao e chao por raycast (Cover ja faz isso).
        Vector3 toA = a.position - mid; toA.y = 0f;
        Vector3 toB = b.position - mid; toB.y = 0f;
        Cover(mid + toA * 0.45f + new Vector3(1.6f, 0f, 0f), "RotaA_Meio");
        Cover(mid + toA * 0.45f + new Vector3(-1.6f, 0f, 0f), "RotaA_Meio2");
        Cover(mid + toB * 0.45f + new Vector3(1.6f, 0f, 0f), "RotaB_Meio");
        Cover(mid + toB * 0.45f + new Vector3(-1.6f, 0f, 0f), "RotaB_Meio2");
        // Level design (336): leitura de mapa de FPS tatico profissional.
        // Marcador A/B sobre cada site + faixa de rota no chao ligando o
        // meio aos sites. O jogador novo entende para onde ir sem tutorial;
        // cores sobrias, nada de neon, nada flutuando (chao por raycast).
        SiteMarker(a.position, "A", new Color(0.16f, 0.30f, 0.42f));
        SiteMarker(b.position, "B", new Color(0.45f, 0.26f, 0.14f));
        RouteLane(mid, a.position, new Color(0.30f, 0.42f, 0.52f), "Rota_Meio_A");
        RouteLane(mid, b.position, new Color(0.55f, 0.38f, 0.24f), "Rota_Meio_B");
    }

    private void LateUpdate()
    {
        if (siteMarkers.Count == 0) return;
        Camera cam = NexusBootstrap.MainCamera;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        for (int i = 0; i < siteMarkers.Count; i++)
        {
            Transform marker = siteMarkers[i];
            if (marker == null) continue;
            Vector3 away = marker.position - cam.transform.position;
            if (away.sqrMagnitude > 0.01f)
                marker.rotation = Quaternion.LookRotation(away);
        }
    }

    private void SiteMarker(Vector3 site, string letter, Color plate)
    {
        GameObject root = new GameObject("SiteMarker_" + letter);
        root.transform.position = site + Vector3.up * 3.4f;
        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Placa";
        board.transform.SetParent(root.transform, false);
        board.transform.localScale = new Vector3(1.15f, 1.15f, 0.06f);
        Collider boardCollider = board.GetComponent<Collider>();
        if (boardCollider != null) Destroy(boardCollider);
        Renderer boardRenderer = board.GetComponent<Renderer>();
        Material boardMaterial = NexusBootstrap.GetLitMaterial(plate);
        if (boardRenderer != null && boardMaterial != null)
            boardRenderer.sharedMaterial = boardMaterial;
        GameObject textGo = new GameObject("Letra");
        textGo.transform.SetParent(root.transform, false);
        textGo.transform.localPosition = new Vector3(0f, 0f, -0.06f);
        TextMesh text = textGo.AddComponent<TextMesh>();
        text.text = letter;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.characterSize = 0.5f;
        text.fontSize = 96;
        text.color = new Color(0.94f, 0.96f, 0.97f);
        siteMarkers.Add(root.transform);
    }

    private void RouteLane(Vector3 from, Vector3 to, Color color, string name)
    {
        Vector3 mid = (from + to) * 0.5f;
        if (Physics.Raycast(mid + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            mid.y = hit.point.y;
        Vector3 delta = to - from;
        delta.y = 0f;
        float length = delta.magnitude;
        if (length < 1f) return;
        GameObject lane = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lane.name = name;
        lane.transform.position = mid + Vector3.up * 0.03f;
        lane.transform.rotation = Quaternion.Euler(0f,
            Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg, 0f);
        lane.transform.localScale = new Vector3(0.4f, 0.02f, length);
        lane.isStatic = true;
        Collider laneCollider = lane.GetComponent<Collider>();
        if (laneCollider != null) Destroy(laneCollider);
        Renderer laneRenderer = lane.GetComponent<Renderer>();
        Material laneMaterial = NexusBootstrap.GetLitMaterial(color);
        if (laneRenderer != null && laneMaterial != null)
            laneRenderer.sharedMaterial = laneMaterial;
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
