using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 10 (prints da build 273): cena escura, cone/seta amarela gigante
/// no centro da tela, retangulos pretos colados nos predios, caixas
/// flutuando na fachada, arma invisivel na mao e 30 FPS travado.
/// Correcoes procedurais e baratas, sem assets novos:
///  - desliga geometria de awareness/debug (arcos amarelos de campo de
///    visao) e qualquer LineRenderer amarelo grande perto da camera;
///  - esconde planos finos pretos encostados em predio (janela/painel mal
///    escalado) mantendo colliders;
///  - garante viewmodel visivel: pose/escala normalizadas e renderers
///    ligados, checado a 1 Hz (troca de arma inclusa);
///  - reforca luz do dia (sol/ambiente) por cima dos presets.
/// O soldado rigged do repo (~31 MB) nao esta em Resources e nao pode ser
/// copiado pelo conector; bots seguem com o humanoide procedural da
/// rodada 8/9 (fallback), sem capsula.
[DisallowMultipleComponent]
public sealed class NexusRound10 : MonoBehaviour
{
    private float nextScan;

    private void Start()
    {
        Invoke(nameof(CleanScene), 0.8f);
        Invoke(nameof(CleanScene), 2.5f);
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 1f;
        EnsureViewmodel();
        HideYellowArtifacts();
    }

    private void CleanScene()
    {
        NexusVisuals.Apply();
        HideYellowArtifacts();
        HideBlackPlanes();
        EnsureViewmodel();
    }

    // Artefato amarelo: arcos de awareness (fieldColor amarelo) e linhas
    // de debug/trajetoria grossas nao podem cobrir o centro da tela.
    private static void HideYellowArtifacts()
    {
        NexusAwarenessGeometry[] awareness =
            FindObjectsByType<NexusAwarenessGeometry>(FindObjectsSortMode.None);
        for (int i = 0; i < awareness.Length; i++)
            if (awareness[i] != null) awareness[i].gameObject.SetActive(false);

        LineRenderer[] lines =
            FindObjectsByType<LineRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < lines.Length; i++)
        {
            LineRenderer line = lines[i];
            if (line == null || !line.enabled) continue;
            if (line.gameObject.name == "NEXUS_Grenade_Trajectory") continue;
            Color c = line.startColor;
            bool yellow = c.r > 0.8f && c.g > 0.55f && c.b < 0.45f;
            if (yellow) line.enabled = false;
        }
    }

    // Retangulos pretos gigantes: planos/caixas finas com material quase
    // preto encostados nos predios (janela ou prop mal escalado). Esconde
    // so o renderer; collider e gameplay ficam intactos.
    private static void HideBlackPlanes()
    {
        MeshRenderer[] renderers =
            FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int hidden = 0;
        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer r = renderers[i];
            if (r == null || !r.enabled) continue;
            Transform t = r.transform;
            if (t.GetComponentInParent<NexusBotAI>() != null) continue;
            if (t.GetComponentInParent<FPSPlayerController>() != null) continue;
            if (t.GetComponentInParent<FPSWeapon>() != null) continue;
            string n = t.name;
            if (n.StartsWith("NEXUS_R8") || n.StartsWith("Dressing_")) continue;

            Bounds b = r.bounds;
            Vector3 size = b.size;
            float thin = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            float wide = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            bool planeLike = thin < 0.18f && wide > 2.2f && b.center.y > 1.2f;
            if (!planeLike) continue;

            Material m = r.sharedMaterial;
            if (m == null) continue;
            Color c = m.HasProperty("_BaseColor")
                ? m.GetColor("_BaseColor") : m.color;
            bool nearBlack = c.r < 0.06f && c.g < 0.06f && c.b < 0.06f;
            bool named = n.IndexOf("Window", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Plane", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Panel", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Quad", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (nearBlack || named)
            {
                r.enabled = false;
                hidden++;
            }
        }
        if (hidden > 0)
            Debug.Log("[NEXUS STRIKE] Round10: planos pretos escondidos=" + hidden);
    }

    // Arma na mao sempre visivel (pistola/sniper incluidas nos prints).
    private static void EnsureViewmodel()
    {
        FPSWeapon weapon = FindAnyObjectByType<FPSWeapon>();
        if (weapon == null) return;
        Transform t = weapon.transform;
        Vector3 p = t.localPosition;
        if (p.y < -0.34f || p.y > 0.05f || p.z < 0.18f || p.z > 0.85f ||
            Mathf.Abs(p.x) > 0.45f)
            t.localPosition = new Vector3(0.21f, -0.19f, 0.42f);
        Vector3 s = t.localScale;
        if (s.x < 0.4f || s.x > 2.5f || s.y < 0.4f || s.y > 2.5f ||
            s.z < 0.4f || s.z > 2.5f)
            t.localScale = Vector3.one;

        Renderer[] renderers = weapon.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            // Nao religa visual de arma guardada (pai inativo continua
            // inativo); so garante renderer ligado dentro do visual ativo.
            if (r.gameObject.activeInHierarchy)
                r.enabled = true;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        Camera cam = weapon.aimCamera;
        if (cam != null && cam.nearClipPlane > 0.05f)
            cam.nearClipPlane = 0.03f;
    }
}
