using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 285 (prints build 287): o personagem original voltou, mas o
/// procedural verde ficou JUNTO, sobreposto (lobby e bots: dois bonecos
/// um dentro do outro, braco levantado). Causas: as camadas R282/R283
/// continuavam vivas recriando/religando o procedural, a R284 so
/// desligava renderers (nunca o GameObject procedural) e religava TODOS
/// os renderers nao-procedurais do prefab em bloco (inclusive um segundo
/// modelo escondido dentro do prefab).
///
/// Esta camada garante UM personagem so:
///  - desativa (SetActive false) as raizes procedurais R8/R283/R12-detail
///    e o fallback R282 do lobby, em bots, lobby e camera;
///  - se o prefab tiver mais de um grupo de modelo em altura humana,
///    mantem so o grupo principal (mais skinned/texturizado) e desativa
///    os outros; arma na mao e nameplate sao preservados;
///  - assume faca de aco, alinhamento da nameplate e capsula vermelha
///    (antes na R282, que nao e mais instanciada, assim como a R283);
///  - FPS: alvo minimo 60 e sombra curta (prints: 30 FPS a 68%).
/// Nunca desativa player/camera/bot, sem vibracao, sem assinatura/login.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound285 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao e mais instanciada; essencial
    // absorvido nos donos (Visuals/AssetDressing/Competitive/BotSpawner/
    // LobbyCharacter/WeaponSystem). Nada deletado.
    public const bool Frozen337 = true;
    private const int LobbyLayer = 5;
    private float nextScanAt;
    private Material steelMat;

    private static readonly string[] ProceduralRoots =
    {
        "NEXUS_R8_Soldier",
        "NEXUS_R283_Soldier",
        "NEXUS_R12_Detail",
        "NEXUS_R282_Lobby_Soldier"
    };

    private void Start()
    {
        if (Frozen337) { enabled = false; return; } // 337
        if (Application.targetFrameRate < 60)
            Application.targetFrameRate = 60;
        QualitySettings.shadowDistance =
            Mathf.Min(QualitySettings.shadowDistance, 30f);
        steelMat = MakeMat(new Color(0.62f, 0.66f, 0.70f));
        Scan();
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime < nextScanAt)
            return;
        nextScanAt = Time.unscaledTime + 0.25f;
        Scan();
    }

    private void Scan()
    {
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] == null)
                continue;
            Transform root = bots[i].transform;
            KillProcedural(root);
            KeepSingleCharacter(root);
            AlignPlate(root);
        }
        FixLobby();
        FixKnife();
        HideRedCapsules();
    }

    private static Material MakeMat(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
        return mat;
    }

    private static bool IsProceduralName(string n)
    {
        return n.StartsWith("NEXUS_R8_") || n.StartsWith("NEXUS_R283_") ||
               n.StartsWith("NEXUS_R282_") || n == "NEXUS_R12_Detail" ||
               n.StartsWith("NEXUS_R12_Part");
    }

    // Desliga o GameObject procedural inteiro (nao so o renderer), para
    // nenhuma camada antiga conseguir religar o boneco verde.
    private static void KillProcedural(Transform root)
    {
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t == root)
                continue;
            for (int j = 0; j < ProceduralRoots.Length; j++)
            {
                if (t.name == ProceduralRoots[j] && t.gameObject.activeSelf)
                    t.gameObject.SetActive(false);
            }
        }
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r != null && IsProceduralName(r.transform.name))
                r.enabled = false;
        }
    }

    private static Transform TopChild(Transform root, Transform t)
    {
        Transform cur = t;
        while (cur != null && cur.parent != null && cur.parent != root)
            cur = cur.parent;
        return cur;
    }

    private sealed class Group
    {
        public Transform Top;
        public int Renderers;
        public int Skinned;
        public int Textured;
        public float Height;
        public bool KeepAlways;
        public bool Meshy;
    }

    // Um personagem so: entre os grupos de modelo em altura humana do
    // prefab, mantem o principal e desativa os demais (o segundo boneco
    // escondido que a R284 religou junto). Arma e nameplate ficam.
    private static void KeepSingleCharacter(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        List<Group> groups = new List<Group>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null)
                continue;
            string n = r.transform.name;
            if (IsProceduralName(n) || n.StartsWith("NEXUS_R12_Plate"))
                continue;
            Transform top = TopChild(root, r.transform);
            if (top == null || top == root)
                continue;
            Group g = null;
            for (int j = 0; j < groups.Count; j++)
                if (groups[j].Top == top)
                    g = groups[j];
            if (g == null)
            {
                g = new Group { Top = top };
                groups.Add(g);
            }
            g.Renderers++;
            if (r is SkinnedMeshRenderer)
                g.Skinned++;
            Material m = r.sharedMaterial;
            if (m != null && m.mainTexture != null)
                g.Textured++;
            if (r.bounds.size.y > g.Height)
                g.Height = r.bounds.size.y;
            string tn = top.name;
            if (tn.StartsWith("NEXUS_Meshy_"))
                g.Meshy = true;
            if (tn.IndexOf("Weapon", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                tn.IndexOf("Gun", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                tn.IndexOf("Rifle", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                tn.IndexOf("Plate", System.StringComparison.OrdinalIgnoreCase) >= 0)
                g.KeepAlways = true;
        }

        // Round 298 (print lobby vazio): o soldado Meshy do lobby tem 1
        // renderer texturizado e PERDIA a disputa de score pro original
        // skinned, que o Meshy ja tinha escondido -> lobby sem personagem,
        // so a plaquinha. Grupo Meshy em altura humana e o personagem
        // escolhido: fica ele, os outros grupos humanos saem.
        for (int i = 0; i < groups.Count; i++)
        {
            Group g = groups[i];
            if (!g.Meshy || g.Height < 1.0f)
                continue;
            if (!g.Top.gameObject.activeSelf)
                g.Top.gameObject.SetActive(true);
            Renderer[] meshyRenderers =
                g.Top.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < meshyRenderers.Length; j++)
                if (meshyRenderers[j] != null)
                    meshyRenderers[j].enabled = true;
            for (int j = 0; j < groups.Count; j++)
            {
                Group other = groups[j];
                if (other == g || other.KeepAlways || other.Height < 1.0f)
                    continue;
                if (other.Top.gameObject.activeSelf)
                    other.Top.gameObject.SetActive(false);
            }
            return;
        }

        Group best = null;
        int humanGroups = 0;
        for (int i = 0; i < groups.Count; i++)
        {
            Group g = groups[i];
            if (g.KeepAlways || g.Height < 1.0f)
                continue;
            humanGroups++;
            int score = g.Skinned * 4 + g.Textured * 2 + g.Renderers;
            int bestScore = best == null ? -1 :
                best.Skinned * 4 + best.Textured * 2 + best.Renderers;
            if (score > bestScore)
                best = g;
        }
        if (humanGroups < 2 || best == null)
            return;
        for (int i = 0; i < groups.Count; i++)
        {
            Group g = groups[i];
            if (g == best || g.KeepAlways || g.Height < 1.0f)
                continue;
            if (g.Top.gameObject.activeSelf)
                g.Top.gameObject.SetActive(false);
        }
    }

    private static void AlignPlate(Transform root)
    {
        Transform plate = root.Find("NEXUS_R12_Plate");
        if (plate == null)
            return;
        plate.localPosition = new Vector3(0f, 1.96f, 0f);
        plate.localScale = Vector3.one * 0.85f;
    }

    // Lobby: so o operador original no pedestal; fallback procedural e
    // qualquer segundo modelo somem de vez.
    private static void FixLobby()
    {
        GameObject fallback = GameObject.Find("NEXUS_R282_Lobby_Soldier");
        if (fallback != null && fallback.activeSelf)
            fallback.SetActive(false);
        Camera cam = Camera.main;
        if (cam != null)
            KillProcedural(cam.transform);
        GameObject model = GameObject.Find("NEXUS_Lobby_Operator_Model");
        if (model == null)
            return;
        if (!model.activeSelf)
            model.SetActive(true);
        KillProcedural(model.transform);
        KeepSingleCharacter(model.transform);
        Transform[] all = model.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
            if (all[i] != null && all[i].gameObject.activeInHierarchy)
                all[i].gameObject.layer = LobbyLayer;
    }

    // Faca verde blocada (antes R282): lamina de aco.
    private void FixKnife()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t.name != "NEXUS_Weapon_Knife")
                continue;
            MeshRenderer[] renderers =
                t.GetComponentsInChildren<MeshRenderer>(true);
            for (int j = 0; j < renderers.Length; j++)
            {
                MeshRenderer r = renderers[j];
                if (r == null || r.transform.name.Contains("Hands") ||
                    r.transform.name.Contains("Glove"))
                    continue;
                Material mat = r.sharedMaterial;
                if (mat == null)
                    continue;
                Color c = Color.white;
                if (mat.HasProperty("_BaseColor"))
                    c = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color"))
                    c = mat.GetColor("_Color");
                if (c.g > 0.35f && c.g > c.r * 1.6f)
                {
                    r.sharedMaterial = steelMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }
    }

    // Capsula vermelha restante (antes R282): so esse renderer some.
    private static void HideRedCapsules()
    {
        MeshRenderer[] renderers =
            FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer r = renderers[i];
            if (r == null || !r.enabled)
                continue;
            MeshFilter filter = r.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                continue;
            if (!filter.sharedMesh.name.Contains("Capsule"))
                continue;
            if (r.transform.GetComponentInParent<NexusLobbyCharacter>() != null)
                continue;
            Material mat = r.sharedMaterial;
            if (mat == null)
                continue;
            Color c = Color.white;
            if (mat.HasProperty("_BaseColor"))
                c = mat.GetColor("_BaseColor");
            else if (mat.HasProperty("_Color"))
                c = mat.GetColor("_Color");
            bool red = c.r > 0.45f && c.r > c.g * 1.8f && c.r > c.b * 1.8f;
            if (red && r.bounds.size.y > 1.1f)
                r.enabled = false;
        }
    }
}
