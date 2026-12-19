using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 291: partida com cara de jogo real, sem tocar em assinatura/login.
/// - bots ganham so sombra de contato (personagem original intacto, um so);
/// - sem beacon/disco colorido de site nem anel arcade (visual limpo,
///   referencia FPS tatico realista: HUD/mapa/arma sem poluicao);
/// - limpa indevido: linhas de debug amarelas e geometria de awareness somem
///   (so renderers/filhos, nunca player/camera/HUD);
/// - performance: decoracao longe para de projetar sombra (histerese 32/42m)
///   e nameplate some alem de 38m;
/// Aditivo e barato: scan 2x/s, materiais compartilhados, sem vibracao.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound291 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private float nextScanAt;
    private Material blobMat;
    private readonly HashSet<MeshRenderer> shadowOffByUs =
        new HashSet<MeshRenderer>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound291>() == null)
        {
            GameObject go = new GameObject("NexusRound291");
            go.AddComponent<NexusRound291>();
        }
    }

    private void Start()
    {
        blobMat = MakeTransparent(new Color(0f, 0f, 0f, 0.38f));
        Scan();
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime < nextScanAt) return;
        nextScanAt = Time.unscaledTime + 0.5f;
        Scan();
    }

    private void Scan()
    {
        DressBots();
        CleanArcade();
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
    // curta de performance), sem anel colorido de time.
    private void DressBots()
    {
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        Camera cam = Camera.main;
        for (int i = 0; i < bots.Length; i++)
        {
            NexusBotAI bot = bots[i];
            if (bot == null) continue;
            if (bot.transform.Find("NEXUS_R291_BlobShadow") == null)
            {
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

    // Limpeza arcade (prints 293): sem beacon laranja, sem disco azul/
    // laranja de site, sem anel de time/lobby. Se algo recriar, some.
    // So destroi filhos nomeados nossos e desliga renderer do disco de
    // site; nunca player/camera/HUD, gameplay dos sites intacto.
    private static void CleanArcade()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null) continue;
            string n = t.name;
            if (n == "NEXUS_R291_SiteBeacon" || n == "NEXUS_R291_SiteRing"
                || n == "NEXUS_R291_TeamRing" || n == "NEXUS_R291_LobbyRing"
                || n == "NEXUS_R291_Dust"
                || n.StartsWith("NEXUS_R12_Site"))
            {
                Destroy(t.gameObject);
            }
        }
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

}
