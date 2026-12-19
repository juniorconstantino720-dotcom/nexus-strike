using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 295 (tudo numa build, referencia FPS tatico): mapa de vielas
/// bege com caixas/barris/toldos formando 3 rotas, letras A/B pequenas,
/// arma no canto inferior direito e luz quente legivel. Aditivo: nao
/// toca assinatura/login/gameplay; paredes com vaos largos para bots e
/// jogador nunca ficarem presos. Materiais compartilhados, scan unico.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound295 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private Material stucco;
    private Material stuccoDark;
    private Material wood;
    private Material barrelMat;
    private Material awningMat;
    private Material doorMat;
    private bool built;
    private float nextScanAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound295>() == null)
        {
            GameObject go = new GameObject("NexusRound295");
            go.AddComponent<NexusRound295>();
        }
    }

    private void Start()
    {
        MakeMaterials();
        BuildAlleys();
        DressSites();
        TuneLight();
        built = true;
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime < nextScanAt) return;
        nextScanAt = Time.unscaledTime + 1f;
        if (!built) { MakeMaterials(); BuildAlleys(); built = true; }
        DressSites();
        KeepViewmodelVisible();
    }

    private static Material Mat(Color color, Texture2D tex)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            else if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.12f);
        return mat;
    }

    private static Texture2D NoiseTex(Color a, Color b, int seed)
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        System.Random rng = new System.Random(seed);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = (float)rng.NextDouble() * 0.16f;
            float stain = Mathf.PerlinNoise(x * 0.045f + seed, y * 0.045f) * 0.22f;
            px[y * size + x] = Color.Lerp(a, b, Mathf.Clamp01(n + stain));
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    private static Texture2D WoodTex()
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool plank = (y % 32) < 3;
            bool frame = x < 7 || x > size - 8 || y < 7 || y > size - 8;
            float grain = Mathf.PerlinNoise(x * 0.08f, y * 0.012f) * 0.25f;
            Color c = new Color(0.62f - grain, 0.45f - grain * 0.8f, 0.26f);
            if (plank || frame) c *= 0.62f;
            px[y * size + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    private void MakeMaterials()
    {
        if (stucco != null) return;
        stucco = Mat(Color.white, NoiseTex(
            new Color(0.86f, 0.76f, 0.60f), new Color(0.68f, 0.57f, 0.42f), 7));
        stuccoDark = Mat(Color.white, NoiseTex(
            new Color(0.72f, 0.60f, 0.45f), new Color(0.54f, 0.43f, 0.31f), 13));
        wood = Mat(Color.white, WoodTex());
        barrelMat = Mat(new Color(0.30f, 0.38f, 0.34f), null);
        awningMat = Mat(new Color(0.55f, 0.30f, 0.18f), null);
        doorMat = Mat(new Color(0.16f, 0.13f, 0.10f), null);
    }

    private static void Part(Transform parent, string name, PrimitiveType type,
        Vector3 pos, Vector3 size, Material mat, float yaw, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = size;
        if (!collider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }
        go.isStatic = true;
    }

    private void Wall(Transform root, float x, float z, float len, float yaw, bool dark)
    {
        Part(root, "NEXUS_R295_Wall", PrimitiveType.Cube,
            new Vector3(x, 1.7f, z), new Vector3(len, 3.4f, 0.45f),
            dark ? stuccoDark : stucco, yaw, true);
        // Topo levemente mais escuro: leitura de parede sem custo extra.
        Part(root, "NEXUS_R295_WallTop", PrimitiveType.Cube,
            new Vector3(x, 3.48f, z), new Vector3(len, 0.16f, 0.58f),
            stuccoDark, yaw, false);
    }

    private void CrateStack(Transform root, float x, float z, float yaw)
    {
        Part(root, "NEXUS_R295_Crate", PrimitiveType.Cube,
            new Vector3(x, 0.55f, z), new Vector3(1.1f, 1.1f, 1.1f), wood, yaw, true);
        Part(root, "NEXUS_R295_Crate", PrimitiveType.Cube,
            new Vector3(x + 1.15f, 0.55f, z + 0.2f),
            new Vector3(1.1f, 1.1f, 1.1f), wood, yaw + 6f, true);
        Part(root, "NEXUS_R295_Crate", PrimitiveType.Cube,
            new Vector3(x + 0.55f, 1.65f, z + 0.1f),
            new Vector3(1.1f, 1.1f, 1.1f), wood, yaw - 5f, true);
    }

    private void Barrel(Transform root, float x, float z)
    {
        Part(root, "NEXUS_R295_Barrel", PrimitiveType.Cylinder,
            new Vector3(x, 0.45f, z), new Vector3(0.62f, 0.45f, 0.62f),
            barrelMat, 0f, true);
    }

    private void BuildAlleys()
    {
        if (GameObject.Find("NEXUS_R295_Map") != null) return;
        GameObject rootGo = new GameObject("NEXUS_R295_Map");
        Transform root = rootGo.transform;

        // Paredes de viela em segmentos com vaos largos (rotas curta/meio/
        // longa). Centro e cruzamentos livres; nada fecha spawn/site.
        float[] seg = { -42f, -26f, 26f, 42f };
        for (int i = 0; i < seg.Length; i++)
        {
            bool dark = (i % 2) == 0;
            Wall(root, 18f, seg[i], 13f, 90f, dark);
            Wall(root, -18f, seg[i], 13f, 90f, !dark);
            Wall(root, seg[i], 18f, 13f, 0f, !dark);
            Wall(root, seg[i], -18f, 13f, 0f, dark);
        }
        // Muros curtos de cobertura nas entradas das rotas.
        Wall(root, 10f, 30f, 7f, 0f, false);
        Wall(root, -10f, -30f, 7f, 0f, true);
        Wall(root, 30f, -10f, 7f, 90f, true);
        Wall(root, -30f, 10f, 7f, 90f, false);
        Wall(root, 10f, -30f, 7f, 0f, true);
        Wall(root, -10f, 30f, 7f, 0f, false);

        CrateStack(root, 14f, 14f, 12f);
        CrateStack(root, -14f, -14f, -10f);
        CrateStack(root, 14f, -14f, -14f);
        CrateStack(root, -14f, 14f, 10f);
        CrateStack(root, 36f, 6f, 0f);
        CrateStack(root, -36f, -6f, 0f);
        CrateStack(root, 6f, 36f, 90f);
        CrateStack(root, -6f, -36f, 90f);
        CrateStack(root, 48f, 28f, 18f);
        CrateStack(root, -48f, -28f, 18f);

        float[] bx = { 12f, -12f, 24f, -24f, 40f, -40f };
        for (int i = 0; i < bx.Length; i++)
        {
            Barrel(root, bx[i], 12f);
            Barrel(root, bx[i], -12f);
            Barrel(root, 12f, bx[i]);
            Barrel(root, -12f, bx[i]);
        }

        // Toldos e portas decorativas nas paredes (sem colisor extra).
        for (int i = 0; i < seg.Length; i++)
        {
            Part(root, "NEXUS_R295_Awning", PrimitiveType.Cube,
                new Vector3(17.4f, 2.6f, seg[i]), new Vector3(1.6f, 0.08f, 4.2f),
                awningMat, 0f, false);
            Part(root, "NEXUS_R295_Door", PrimitiveType.Cube,
                new Vector3(-17.7f, 1.05f, seg[i] + 3f),
                new Vector3(0.08f, 2.1f, 1.05f), doorMat, 0f, false);
            Part(root, "NEXUS_R295_Door", PrimitiveType.Cube,
                new Vector3(seg[i] - 3f, 1.05f, 17.7f),
                new Vector3(1.05f, 2.1f, 0.08f), doorMat, 0f, false);
        }

        StaticBatchingUtility.Combine(rootGo);
    }

    private void DressSites()
    {
        NexusDefuseObjective defuse = FindAnyObjectByType<NexusDefuseObjective>();
        if (defuse == null || !defuse.HasSites) return;
        SiteLetter("A", defuse.SiteAPosition);
        SiteLetter("B", defuse.SiteBPosition);
    }

    private static void SiteLetter(string letter, Vector3 site)
    {
        string name = "NEXUS_R295_Site" + letter;
        if (GameObject.Find(name) != null) return;
        GameObject go = new GameObject(name);
        go.transform.position = site + new Vector3(0f, 2.3f, 0f);
        Vector3 toCenter = -site;
        toCenter.y = 0f;
        if (toCenter.sqrMagnitude > 0.01f)
            go.transform.rotation = Quaternion.LookRotation(toCenter.normalized);
        TextMesh text = go.AddComponent<TextMesh>();
        text.text = letter;
        text.fontSize = 64;
        text.characterSize = 0.045f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = new Color(1f, 1f, 1f, 0.85f);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null) r.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static void TuneLight()
    {
        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null || lights[i].type != LightType.Directional)
                continue;
            lights[i].color = new Color(1f, 0.93f, 0.82f);
            if (lights[i].intensity < 1.6f) lights[i].intensity = 1.9f;
            lights[i].shadowStrength = 0.75f;
        }
        RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.70f);
        if (RenderSettings.fog)
        {
            RenderSettings.fogColor = new Color(0.78f, 0.84f, 0.90f);
            RenderSettings.fogDensity = Mathf.Min(RenderSettings.fogDensity, 0.004f);
        }
    }

    // Arma sempre visivel no canto inferior direito (maos/luvas ja vem
    // das camadas anteriores); so garante renderer ligado, sem mexer
    // em pose/ADS/gameplay.
    private static void KeepViewmodelVisible()
    {
        FPSWeapon weapon = FindAnyObjectByType<FPSWeapon>();
        if (weapon == null) return;
        // Rodada 304 anti-flicker: religar TODOS os renderers a cada
        // segundo ressuscitava pecas antigas/sticker/charm e piscava
        // na troca de arma. So garante o visual ATIVO visivel.
        for (int c = 0; c < weapon.transform.childCount; c++)
        {
            Transform child = weapon.transform.GetChild(c);
            if (!child.gameObject.activeSelf ||
                !child.name.StartsWith("NEXUS_Weapon_"))
                continue;
            Renderer[] renderers = child.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || renderers[i].enabled)
                    continue;
                if (renderers[i].name.StartsWith("DETAIL_Sticker") ||
                    renderers[i].name.StartsWith("DETAIL_Charm"))
                    continue;
                if (renderers[i].gameObject.activeInHierarchy)
                    renderers[i].enabled = true;
            }
        }
    }
}
