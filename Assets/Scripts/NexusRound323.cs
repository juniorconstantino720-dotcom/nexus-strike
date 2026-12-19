using UnityEngine;

/// <summary>
/// Rodada 323 (capacidade maxima, GameDev + playlists FPS IA):
/// estado de tela (login/lobby sem HUD de partida), lobby economico,
/// batching estatico dos props e validacao anti-magenta.
/// Sem login/assinatura/vibracao, sem custo por frame.
/// </summary>
[DefaultExecutionOrder(33600)]
[DisallowMultipleComponent]
public sealed class NexusRound323 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private float nextCheckAt;
    private bool batched;
    private bool wasMenu = true;
    private Material safeMat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound323>() == null)
        {
            GameObject go = new GameObject("NexusRound323");
            go.AddComponent<NexusRound323>();
        }
    }

    private void Start()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        if (s != null)
        {
            safeMat = new Material(s);
            Color c = new Color(0.45f, 0.48f, 0.45f);
            if (safeMat.HasProperty("_BaseColor"))
                safeMat.SetColor("_BaseColor", c);
            else if (safeMat.HasProperty("_Color"))
                safeMat.SetColor("_Color", c);
        }
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheckAt)
            return;
        nextCheckAt = Time.unscaledTime + 1.5f;
        NexusLobbyCharacter lobby =
            FindAnyObjectByType<NexusLobbyCharacter>();
        bool menu = (lobby != null && lobby.IsShown) ||
            FindAnyObjectByType<NexusAccountUI>() != null;
        if (menu != wasMenu)
        {
            wasMenu = menu;
Application.targetFrameRate = Mathf.Max(60, NexusMobilePerformance.TargetFrameRate);
            ApplyScreenState(menu);
        }
        if (!batched)
        {
            batched = true;
            BatchProps();
            FixMagenta();
        }
    }

    private static void ApplyScreenState(bool menu)
    {
        Transform[] all =
            FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null)
                continue;
            if (!t.name.StartsWith("NEXUS_R12_Plate") &&
                !t.name.Contains("Nameplate"))
                continue;
            Renderer[] rs = t.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < rs.Length; j++)
                if (rs[j] != null)
                    rs[j].enabled = !menu;
        }
    }

    private static void BatchProps()
    {
        GameObject root = GameObject.Find("Nexus322Map");
        if (root != null)
            StaticBatchingUtility.Combine(root);
    }

    private void FixMagenta()
    {
        if (safeMat == null)
            return;
        Renderer[] rs =
            FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || r is ParticleSystemRenderer)
                continue;
            Material m = r.sharedMaterial;
            if (m == null || m.shader == null ||
                m.shader.name.Contains("Error") ||
                m.shader.name == "Hidden/InternalErrorShader")
                r.sharedMaterial = safeMat;
        }
    }
}
