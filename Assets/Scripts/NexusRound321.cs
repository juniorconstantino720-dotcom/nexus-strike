using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Rodada 321 (prints 320 do Gilson): quadrados rosa (poeira sem
/// material), bot verde distorcido de mao para cima, dicas sobre a
/// vida, bussola no login, GHOST no lobby, arvores bola, bandeira
/// retangulo e postes no meio. Camada corretiva aditiva (GameDev:
/// game-visuals/HUD/level-design), sem login/assinatura/vibracao.
/// </summary>
[DefaultExecutionOrder(33400)]
[DisallowMultipleComponent]
public sealed class NexusRound321 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private float nextScanAt;
    private Material leafDark;
    private Material leafLight;
    private Material camoMat;
    private readonly HashSet<Transform> dressedTrees = new HashSet<Transform>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound321>() == null)
        {
            GameObject go = new GameObject("NexusRound321");
            go.AddComponent<NexusRound321>();
        }
    }

    private void Start()
    {
        leafDark = FlatMat(new Color(0.10f, 0.20f, 0.09f));
        leafLight = FlatMat(new Color(0.18f, 0.32f, 0.13f));
        camoMat = FlatMat(new Color(0.32f, 0.36f, 0.24f));
        Scan();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScanAt)
            return;
        nextScanAt = Time.unscaledTime + 6f; // 322: scan pesado
        Scan();
    }

    private void Scan()
    {
        FixMagentaParticles();
        FixBots();
        FixTrees();
        FixPlates();
    }

    // Poeira/particulas sem material viram quadrado rosa no URP.
    private void FixMagentaParticles()
    {
        ParticleSystemRenderer[] rs =
            FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < rs.Length; i++)
        {
            ParticleSystemRenderer r = rs[i];
            if (r == null)
                continue;
            Material m = r.sharedMaterial;
            bool bad = m == null || m.shader == null ||
                m.shader.name.Contains("Error") ||
                m.shader.name == "Hidden/InternalErrorShader";
            if (!bad)
                continue;
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            if (s == null)
            {
                r.enabled = false;
                continue;
            }
            Material pm = new Material(s);
            if (pm.HasProperty("_BaseColor"))
                pm.SetColor("_BaseColor", new Color(1f, 0.9f, 0.75f, 0.35f));
            r.sharedMaterial = pm;
        }
    }

    // Bot distorcido/verde: escala uniforme, animator sem root motion,
    // material verde chapado vira camuflagem oliva.
    private void FixBots()
    {
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            NexusBotAI bot = bots[i];
            if (bot == null)
                continue;
            Transform root = bot.transform;
            if (root.localScale != Vector3.one)
                root.localScale = Vector3.one;
            Animator[] anims = root.GetComponentsInChildren<Animator>(true);
            for (int a = 0; a < anims.Length; a++)
            {
                if (anims[a] == null)
                    continue;
                anims[a].applyRootMotion = false;
                anims[a].cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            Renderer[] rs = root.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < rs.Length; j++)
            {
                Renderer r = rs[j];
                if (r == null || !r.enabled)
                    continue;
                Material m = r.sharedMaterial;
                if (m == null || m.mainTexture != null)
                    continue;
                Color c = Color.white;
                if (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
                else if (m.HasProperty("_Color")) c = m.GetColor("_Color");
                if (c.g > 0.35f && c.g > c.r * 1.7f && c.g > c.b * 1.7f)
                    r.sharedMaterial = camoMat;
            }
            // Modelo esticado (altura fora de 1.4-2.1m): normaliza o
            // grupo principal para altura humana, sem mexer no bot.
            Bounds b = new Bounds(root.position, Vector3.zero);
            bool any = false;
            for (int j = 0; j < rs.Length; j++)
            {
                if (rs[j] == null || !rs[j].enabled ||
                    rs[j] is ParticleSystemRenderer)
                    continue;
                if (!any) { b = rs[j].bounds; any = true; }
                else b.Encapsulate(rs[j].bounds);
            }
            if (any && (b.size.y > 2.15f || b.size.y < 1.25f) &&
                b.size.y > 0.2f)
            {
                for (int cIdx = 0; cIdx < root.childCount; cIdx++)
                {
                    Transform child = root.GetChild(cIdx);
                    if (child.name.Contains("Plate") ||
                        child.name.Contains("Strip"))
                        continue;
                    if (child.GetComponentsInChildren<Renderer>(true).Length == 0)
                        continue;
                    float f = Mathf.Clamp(1.8f / b.size.y, 0.5f, 1.6f);
                    child.localScale = child.localScale * f;
                    break;
                }
            }
        }
    }

    // Arvore bola: achata a copa e adiciona cachos menores offset,
    // silhueta irregular de arvore urbana em vez de esfera perfeita.
    private void FixTrees()
    {
        MeshRenderer[] rs =
            FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < rs.Length; i++)
        {
            MeshRenderer r = rs[i];
            if (r == null || !r.enabled)
                continue;
            MeshFilter f = r.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null ||
                !f.sharedMesh.name.Contains("Sphere"))
                continue;
            Bounds b = r.bounds;
            if (b.size.y < 1.4f || b.size.y > 4.5f || b.center.y < 1.8f)
                continue;
            if (r.GetComponentInParent<NexusBotAI>() != null ||
                r.GetComponentInParent<FPSPlayerController>() != null)
                continue;
            Material m = r.sharedMaterial;
            if (m == null)
                continue;
            Color c = Color.white;
            if (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
            else if (m.HasProperty("_Color")) c = m.GetColor("_Color");
            bool green = c.g > c.r * 1.15f && c.g > c.b;
            if (!green && m.mainTexture == null)
                continue;
            Transform id = r.transform;
            if (dressedTrees.Contains(id))
                continue;
            dressedTrees.Add(id);
            Vector3 s = r.transform.localScale;
            r.transform.localScale = new Vector3(s.x * 1.08f, s.y * 0.78f, s.z * 1.08f);
            Vector3 center = b.center;
            float rad = Mathf.Max(b.size.x, b.size.z) * 0.5f;
            AddCanopy(center + new Vector3(rad * 0.55f, rad * 0.28f, rad * 0.2f),
                rad * 0.95f, leafLight);
            AddCanopy(center + new Vector3(-rad * 0.5f, rad * 0.42f, -rad * 0.25f),
                rad * 0.8f, leafDark);
            AddCanopy(center + new Vector3(rad * 0.1f, rad * 0.62f, -rad * 0.45f),
                rad * 0.7f, leafLight);
        }
    }

    private static void AddCanopy(Vector3 pos, float diameter, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Nexus321Canopy";
        go.transform.position = pos;
        go.transform.localScale =
            new Vector3(diameter, diameter * 0.72f, diameter);
        Collider col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.On;
    }

    // Nameplate (GHOST etc.) nao aparece no lobby/login.
    private void FixPlates()
    {
        NexusLobbyCharacter lobby = FindAnyObjectByType<NexusLobbyCharacter>();
        bool menu = (lobby != null && lobby.IsShown) ||
            FindAnyObjectByType<NexusAccountUI>() != null;
        Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || !t.name.StartsWith("NEXUS_R12_Plate"))
                continue;
            Renderer[] rs = t.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < rs.Length; j++)
                if (rs[j] != null)
                    rs[j].enabled = !menu;
        }
    }

    // Lobby estilo FPS mobile: moldura cinematografica fina + linha
    // laranja, sem cobrir botoes/perfil.
    private void OnGUI()
    {
        NexusLobbyCharacter lobby = FindAnyObjectByType<NexusLobbyCharacter>();
        if (lobby == null || !lobby.IsShown)
            return;
        float w = Screen.width;
        float h = Screen.height;
        Color prev = GUI.color;
        GUI.color = new Color(0.01f, 0.02f, 0.03f, 0.9f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h * 0.012f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, h * 0.988f, w, h * 0.012f), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.55f, 0.15f, 0.95f);
        GUI.DrawTexture(new Rect(0f, h * 0.012f, w, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, h * 0.988f - 2f, w, 2f), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    private static Material FlatMat(Color color)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        else if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        return m;
    }
}
