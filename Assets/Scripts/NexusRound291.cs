using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 291: partida com cara de jogo real, sem tocar em assinatura/login.
/// - bots ganham sombra de contato + anel do time (leitura tatica tipo FPS
///   competitivo, personagem original intacto, um so);
/// - poeira ambiente leve ao redor da camera (vida no mapa, 1 draw call);
/// - feixe translucido nos sites A/B quando encontrados (leitura de objetivo);
/// - limpa indevido: linhas de debug amarelas e geometria de awareness somem
///   (so renderers/filhos, nunca player/camera/HUD);
/// - performance: decoracao longe para de projetar sombra (histerese 32/42m)
///   e nameplate some alem de 38m;
/// - lobby: anel luminoso no pedestal do operador original.
/// Aditivo e barato: scan 2x/s, materiais compartilhados, sem vibracao.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound291 : MonoBehaviour
{
    private float nextScanAt;
    private Material blobMat;
    private Material ringCyanMat;
    private Material ringOrangeMat;
    private Material beaconMat;
    private Material lobbyRingMat;
    private Transform dust;
    private readonly HashSet<MeshRenderer> shadowOffByUs =
        new HashSet<MeshRenderer>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindAnyObjectByType<NexusRound291>() == null)
        {
            GameObject go = new GameObject("NexusRound291");
            go.AddComponent<NexusRound291>();
        }
    }

    private void Start()
    {
        blobMat = MakeTransparent(new Color(0f, 0f, 0f, 0.38f));
        ringCyanMat = MakeTransparent(new Color(0.10f, 0.75f, 0.95f, 0.55f));
        ringOrangeMat = MakeTransparent(new Color(1f, 0.45f, 0.10f, 0.55f));
        beaconMat = MakeTransparent(new Color(1f, 0.62f, 0.15f, 0.10f));
        lobbyRingMat = MakeTransparent(new Color(0.10f, 0.85f, 0.95f, 0.65f));
        CreateDust();
        Scan();
    }

    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (dust != null && cam != null)
        {
            Vector3 p = cam.transform.position;
            dust.position = new Vector3(p.x, Mathf.Max(1.2f, p.y), p.z);
        }
        if (Time.unscaledTime < nextScanAt) return;
        nextScanAt = Time.unscaledTime + 0.5f;
        Scan();
    }

    private void Scan()
    {
        DressBots();
        DressSites();
        DressLobby();
        CleanDebug();
        ShadowLod();
    }

    private static Material MakeTransparent(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", 5f);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", 10f);
        if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_ALPHATEST_ON");
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        mat.renderQueue = 3000;
        return mat;
    }

    private static GameObject Disc(string name, Transform parent, Vector3 localPos,
        float radius, float height, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.transform.SetParent(parent, false);
        // Compensa a escala do pai: sites sao planos enormes e o filho
        // herdava essa escala, virando um cilindro laranja gigante.
        Vector3 ps = parent.lossyScale;
        float sx = Mathf.Abs(ps.x) > 0.0001f ? ps.x : 1f;
        float sy = Mathf.Abs(ps.y) > 0.0001f ? ps.y : 1f;
        float sz = Mathf.Abs(ps.z) > 0.0001f ? ps.z : 1f;
        go.transform.localPosition = new Vector3(
            localPos.x / sx, localPos.y / sy, localPos.z / sz);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = new Vector3(
            radius * 2f / sx, height / sy, radius * 2f / sz);
        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        return go;
    }

    // Bots: sombra de contato (ancora o personagem no chao mesmo com sombra
    // curta de performance) + anel da cor do time pra leitura rapida.
    private void DressBots()
    {
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        Camera cam = Camera.main;
        for (int i = 0; i < bots.Length; i++)
        {
            NexusBotAI bot = bots[i];
            if (bot == null) continue;
            if (bot.transform.Find("NEXUS_R291_TeamRing") == null)
            {
                Material ring = (bot.TeamId % 2 == 0) ? ringCyanMat : ringOrangeMat;
                Disc("NEXUS_R291_TeamRing", bot.transform,
                    new Vector3(0f, 0.015f, 0f), 0.50f, 0.012f, ring);
                Disc("NEXUS_R291_BlobShadow", bot.transform,
                    new Vector3(0f, 0.03f, 0f), 0.42f, 0.012f, blobMat);
            }
            // Nameplate longe nao ajuda e polui: some alem de 38m.
            if (cam != null)
            {
                Transform plate = bot.transform.Find("NEXUS_R12_Plate");
                if (plate != null)
                {
                    float d = Vector3.Distance(cam.transform.position, bot.transform.position);
                    bool show = d < 38f;
                    if (plate.gameObject.activeSelf != show)
                        plate.gameObject.SetActive(show);
                }
            }
        }
    }

    // Sites: feixe de luz translucido marca o objetivo de longe, como nos
    // FPS taticos. Sem collider, sem tocar no gameplay do Defuse.
    private void DressSites()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null) continue;
            string n = t.name;
            bool site = n.IndexOf("SiteA", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("SiteB", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("BombSite", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("PlantSite", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (!site) continue;
            if (t.Find("NEXUS_R291_SiteBeacon") != null) continue;
            Disc("NEXUS_R291_SiteBeacon", t, new Vector3(0f, 3f, 0f),
                0.85f, 3f, beaconMat);
            Disc("NEXUS_R291_SiteRing", t, new Vector3(0f, 0.04f, 0f),
                1.15f, 0.02f, ringOrangeMat);
        }
    }

    private void DressLobby()
    {
        GameObject model = GameObject.Find("NEXUS_Lobby_Operator_Model");
        if (model == null) return;
        if (model.transform.Find("NEXUS_R291_LobbyRing") != null) return;
        GameObject ring = Disc("NEXUS_R291_LobbyRing", model.transform,
            new Vector3(0f, 0.03f, 0f), 0.62f, 0.02f, lobbyRingMat);
        ring.layer = 5;
        Renderer r = ring.GetComponent<Renderer>();
        if (r != null) r.gameObject.layer = 5;
    }

    // Indevido fora: linha amarela de debug e geometria de awareness.
    // So desliga renderer/filho nomeado; o host (player/camera) nunca.
    private static void CleanDebug()
    {
        LineRenderer[] lines = FindObjectsByType<LineRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < lines.Length; i++)
        {
            LineRenderer line = lines[i];
            if (line == null || !line.enabled) continue;
            Color c = line.startColor;
            bool yellow = c.r > 0.7f && c.g > 0.6f && c.b < 0.35f;
            string n = line.transform.name;
            if (yellow || n.IndexOf("Debug", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Awareness", System.StringComparison.OrdinalIgnoreCase) >= 0)
                line.enabled = false;
        }
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled) continue;
            string n = r.transform.name;
            if (n.StartsWith("Awareness_") || n.StartsWith("NEXUS_Debug"))
                r.enabled = false;
        }
    }

    // Performance: decoracao pequena longe nao projeta sombra. Histerese
    // evita ligar/desligar na borda. Bots/player/arma/lobby intactos.
    private void ShadowLod()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 camPos = cam.transform.position;
        MeshRenderer[] renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer r = renderers[i];
            if (r == null || !r.enabled) continue;
            Transform t = r.transform;
            if (t.GetComponentInParent<NexusBotAI>() != null) continue;
            if (t.GetComponentInParent<FPSPlayerController>() != null) continue;
            if (t.GetComponentInParent<FPSWeapon>() != null) continue;
            if (t.GetComponentInParent<Camera>() != null) continue;
            if (t.name.StartsWith("NEXUS_R291_")) continue;
            Bounds b = r.bounds;
            if (b.size.y > 8f) continue; // predio mantem sombra
            float d = Vector3.Distance(camPos, b.center);
            if (d > 42f && r.shadowCastingMode != ShadowCastingMode.Off)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                shadowOffByUs.Add(r);
            }
            else if (d < 32f && shadowOffByUs.Contains(r))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                shadowOffByUs.Remove(r);
            }
        }
    }

    // Poeira dourada no ar: vida e profundidade com 1 sistema barato.
    private void CreateDust()
    {
        GameObject go = new GameObject("NEXUS_R291_Dust");
        dust = go.transform;
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.startLifetime = 6f;
        main.startSpeed = 0.12f;
        main.startSize = 0.035f;
        main.maxParticles = 140;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(1f, 0.92f, 0.75f, 0.35f);
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 22f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(26f, 5f, 26f);
        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = 0.18f;
        vel.y = -0.03f;
        vel.z = 0.06f;
        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                Material mat = new Material(shader);
                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", new Color(1f, 0.92f, 0.75f, 0.35f));
                else if (mat.HasProperty("_Color"))
                    mat.SetColor("_Color", new Color(1f, 0.92f, 0.75f, 0.35f));
                renderer.sharedMaterial = mat;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        ps.Play();
    }
}
