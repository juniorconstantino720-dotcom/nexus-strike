using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 300 (video da 299): o chao lia como desenho animado (trincas em
/// loop gigante, placas claras demais), o tijolo da viela estava cartoon,
/// arvores eram bolas verdes lisas, barreiras listradas saturadas e
/// arma/bots escuros contra o sol. Esta camada reaplica superficies com
/// grao fino e contraste baixo na escala real, dessatura fachada/folhagem/
/// cobertura, poe uma luz de preenchimento fraca na camera (arma e bots
/// proximos legiveis) e clareia levemente o tint dos bots. Aditivo: nunca
/// desativa player/camera/HUD; nao toca assinatura/login/gameplay, sem
/// vibracao, sem copiar assets/IP. Materiais compartilhados, scan leve.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound300 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private Material pavement;
    private Material asphalt;
    private Material alleyWall;
    private Material facade;
    private Material foliage;
    private Material concrete;
    private Material smokeMat;
    private Light fill;
    private float nextScanAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound300>() == null)
        {
            GameObject go = new GameObject("NexusRound300");
            go.AddComponent<NexusRound300>();
        }
    }

    private void Start()
    {
        MakeMaterials();
        // Horizonte mais suave: menos saturacao de ceu/chao estourado.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0042f;
        RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.84f);
        RenderSettings.ambientLight = new Color(0.62f, 0.64f, 0.66f);
        nextScanAt = Time.unscaledTime + 1.1f;
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime < nextScanAt) return;
        nextScanAt = Time.unscaledTime + 2.3f;
        EnsureFillLight();
        Scan();
    }

    private void EnsureFillLight()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        if (fill == null)
        {
            GameObject go = new GameObject("R300_CameraFill");
            fill = go.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.intensity = 5.5f;
            fill.range = 7f;
            fill.color = new Color(1f, 0.94f, 0.86f);
            fill.shadows = LightShadows.None;
        }
        if (fill.transform.parent != cam.transform)
            fill.transform.SetParent(cam.transform, false);
        fill.transform.localPosition = new Vector3(0f, 0.25f, 0.4f);
    }

    // ---------- materiais / texturas de grao fino ----------

    private static Material Mat(Texture2D tex, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            else if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        return mat;
    }

    private static Texture2D NewTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 4;
        return tex;
    }

    private static float Hash(int x, int y, int seed)
    {
        int h = x * 374761393 + y * 668265263 + seed * 974634211;
        h = (h ^ (h >> 13)) * 1274126177;
        return ((h ^ (h >> 16)) & 1023) / 1023f;
    }

    // Calcada tile 2.5m: concreto cinza quente, placas 1.25m, junta fina,
    // grao de areia e mancha larga e fraca. Sem trinca em contorno.
    private static Texture2D PavementTex()
    {
        const int size = 512;
        Texture2D tex = NewTex(size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float broad = Mathf.PerlinNoise(x * 0.006f + 3f, y * 0.006f);
            float mid = Mathf.PerlinNoise(x * 0.03f + 11f, y * 0.03f);
            float grain = Hash(x, y, 13);
            float v = 0.50f + (broad - 0.5f) * 0.10f + (mid - 0.5f) * 0.07f
                      + (grain - 0.5f) * 0.055f;
            if (grain > 0.965f) v += 0.06f;        // pedrisco claro raro
            else if (grain < 0.03f) v -= 0.05f;    // grao escuro raro
            Color c = new Color(v * 1.02f, v, v * 0.94f);
            int jx = x % 256;
            int jy = y % 256;
            if (jx < 2 || jy < 2) c *= 0.72f;      // junta fina
            else if (jx < 4 || jy < 4) c *= 0.94f;
            px[y * size + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    private static Texture2D AsphaltTex()
    {
        const int size = 512;
        Texture2D tex = NewTex(size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float broad = Mathf.PerlinNoise(x * 0.008f + 8f, y * 0.008f);
            float grain = Hash(x, y, 19);
            float v = 0.27f + (broad - 0.5f) * 0.07f + (grain - 0.5f) * 0.09f;
            if (grain > 0.94f) v += 0.10f;
            px[y * size + x] = new Color(v, v, v * 1.03f);
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    // Viela: estuque dessaturado, falha de tijolo pequena e apagada.
    private static Texture2D AlleyTex()
    {
        const int size = 512;
        Texture2D tex = NewTex(size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float v01 = y / (float)size;
            float broad = Mathf.PerlinNoise(x * 0.01f + 5f, y * 0.01f);
            float grain = Hash(x, y, 7);
            Color c = Color.Lerp(new Color(0.74f, 0.66f, 0.52f),
                new Color(0.60f, 0.52f, 0.40f),
                Mathf.Clamp01(broad * 0.8f + grain * 0.12f));
            float patch = Mathf.PerlinNoise(x * 0.02f + 21f, y * 0.02f + 8f);
            if (patch > 0.74f)
            {
                int row = y / 18;
                int offset = (row % 2) * 28;
                bool mortar = (y % 18) < 2 || ((x + offset) % 56) < 2;
                Color brick = mortar ? new Color(0.66f, 0.60f, 0.50f)
                                     : new Color(0.55f, 0.36f, 0.27f);
                c = Color.Lerp(c, brick, 0.75f);
            }
            if (v01 < 0.08f) c *= Mathf.Lerp(0.68f, 1f, v01 / 0.08f);
            px[y * size + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    // Fachada tile 6x9m dessaturada: janela menor, vidro cinza-azulado.
    private static Texture2D FacadeTex()
    {
        const int size = 512;
        Texture2D tex = NewTex(size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = x / (float)size;
            float v = y / (float)size;
            float broad = Mathf.PerlinNoise(x * 0.012f + 9f, y * 0.012f);
            float grain = Hash(x, y, 3);
            Color c = Color.Lerp(new Color(0.72f, 0.63f, 0.49f),
                new Color(0.58f, 0.50f, 0.38f),
                Mathf.Clamp01(broad * 0.85f + grain * 0.10f));
            float floorPos = (v * 3f) % 1f;
            if (floorPos < 0.03f) c *= 0.82f;
            float cellU = (u * 4f) % 1f;
            float cellV = (v * 3f) % 1f;
            int col = Mathf.FloorToInt(u * 4f);
            int row = Mathf.FloorToInt(v * 3f);
            bool frame = cellU > 0.26f && cellU < 0.74f && cellV > 0.38f && cellV < 0.84f;
            bool glass = cellU > 0.30f && cellU < 0.70f && cellV > 0.42f && cellV < 0.80f;
            if (frame) c = new Color(0.34f, 0.32f, 0.29f);
            if (glass)
            {
                float lit = Hash(col, row, 11);
                float sheen = Mathf.Clamp01(1f - Mathf.Abs(cellU - 0.44f) * 3.5f) * 0.10f;
                c = lit > 0.90f
                    ? new Color(0.85f, 0.64f, 0.34f)
                    : new Color(0.16f + sheen, 0.22f + sheen, 0.28f + sheen);
                if (Mathf.Abs(cellU - 0.5f) < 0.016f) c *= 0.6f;
            }
            if (cellU > 0.23f && cellU < 0.77f && cellV > 0.335f && cellV <= 0.38f)
                c = new Color(0.80f, 0.75f, 0.64f);
            if (v < 0.04f) c *= Mathf.Lerp(0.62f, 1f, v / 0.04f);
            px[y * size + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    private static Texture2D NoiseTex(Color a, Color b, int seed, float freq)
    {
        const int size = 256;
        Texture2D tex = NewTex(size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Mathf.PerlinNoise(x * freq + seed, y * freq);
            float leaf = Hash(x / 3, y / 3, seed);
            px[y * size + x] = Color.Lerp(a, b,
                Mathf.Clamp01(n * 0.65f + leaf * 0.35f));
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    private void MakeMaterials()
    {
        if (pavement != null) return;
        pavement = Mat(PavementTex(), 0.06f);
        asphalt = Mat(AsphaltTex(), 0.04f);
        alleyWall = Mat(AlleyTex(), 0.08f);
        facade = Mat(FacadeTex(), 0.12f);
        foliage = Mat(NoiseTex(new Color(0.10f, 0.18f, 0.09f),
            new Color(0.22f, 0.32f, 0.15f), 41, 0.09f), 0.03f);
        concrete = Mat(NoiseTex(new Color(0.55f, 0.54f, 0.50f),
            new Color(0.42f, 0.41f, 0.38f), 29, 0.05f), 0.08f);
        smokeMat = Mat(null, 0f);
        Color sc = new Color(0.82f, 0.84f, 0.86f, 0.32f);
        if (smokeMat.HasProperty("_BaseColor")) smokeMat.SetColor("_BaseColor", sc);
        if (smokeMat.HasProperty("_Surface")) smokeMat.SetFloat("_Surface", 1f);
        smokeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        smokeMat.SetOverrideTag("RenderType", "Transparent");
        smokeMat.renderQueue = 3000;
        if (smokeMat.HasProperty("_SrcBlend"))
            smokeMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (smokeMat.HasProperty("_DstBlend"))
            smokeMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (smokeMat.HasProperty("_ZWrite")) smokeMat.SetInt("_ZWrite", 0);
    }

    // ---------- scan ----------

    private static bool HasAncestor(Transform t, string part)
    {
        for (Transform p = t; p != null; p = p.parent)
            if (p.name.Contains(part)) return true;
        return false;
    }

    private static bool Excluded(Transform t)
    {
        return HasAncestor(t, "Weapon") || HasAncestor(t, "Player") ||
               HasAncestor(t, "Lobby") || HasAncestor(t, "Operator") ||
               HasAncestor(t, "HUD") || HasAncestor(t, "Canvas") ||
               HasAncestor(t, "Meshy") || HasAncestor(t, "Camera") ||
               HasAncestor(t, "Nameplate") || HasAncestor(t, "Site");
    }

    private static Color BaseColor(Material m)
    {
        if (m == null) return Color.white;
        if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
        if (m.HasProperty("_Color")) return m.GetColor("_Color");
        return Color.white;
    }

    private static void SetTiling(Renderer r, float repeatX, float repeatY)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        Vector4 st = new Vector4(Mathf.Clamp(repeatX, 0.5f, 64f),
            Mathf.Clamp(repeatY, 0.5f, 64f), 0f, 0f);
        block.SetVector("_BaseMap_ST", st);
        block.SetVector("_MainTex_ST", st);
        r.SetPropertyBlock(block);
    }

    private void Apply(Renderer r, Material mat, float tileX, float tileY)
    {
        if (r.sharedMaterial == mat) return;
        r.sharedMaterial = mat;
        SetTiling(r, tileX, tileY);
        r.receiveShadows = true;
    }

    private void BrightenBot(Renderer r)
    {
        Color baseCol = BaseColor(r.sharedMaterial);
        Color tint = new Color(
            Mathf.Min(baseCol.r * 1.35f + 0.06f, 1.45f),
            Mathf.Min(baseCol.g * 1.35f + 0.06f, 1.45f),
            Mathf.Min(baseCol.b * 1.32f + 0.06f, 1.42f), baseCol.a);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetColor("_BaseColor", tint);
        block.SetColor("_Color", tint);
        r.SetPropertyBlock(block);
    }

    private void Scan()
    {
        if (pavement == null) MakeMaterials();
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled) continue;
            if (r is SpriteRenderer || r is ParticleSystemRenderer) continue;

            if (HasAncestor(r.transform, "Bot") || HasAncestor(r.transform, "Soldier"))
            {
                if (!HasAncestor(r.transform, "Nameplate")) BrightenBot(r);
                continue;
            }
            if (r is SkinnedMeshRenderer) continue;
            if (Excluded(r.transform)) continue;

            Bounds b = r.bounds;
            Vector3 s = b.size;
            float horiz = Mathf.Max(s.x, s.z);
            string name = r.gameObject.name;
            Color color = BaseColor(r.sharedMaterial);

            bool ground = s.y < 0.35f && horiz > 7f && b.center.y < 1.2f;
            bool alley = name.Contains("R295_Wall") && !name.Contains("WallTop");
            bool building = s.y > 4.5f && horiz > 4f;
            bool greenBall = color.g > 0.30f &&
                color.g > color.r + 0.14f && color.g > color.b + 0.14f &&
                s.y > 1.2f && Mathf.Abs(s.x - s.y) < s.y * 0.5f;
            float maxC = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            float minC = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
            bool barrier = name.Contains("Barrier") || name.Contains("Barricade") ||
                           name.Contains("Striped");
            bool cover = s.y >= 0.5f && s.y <= 2.6f &&
                horiz >= 0.8f && horiz <= 9f && b.min.y < 0.6f &&
                !name.Contains("Crate") && !name.Contains("Barrel") &&
                (barrier || (maxC - minC > 0.28f && maxC > 0.35f));
            bool smokeBall = name.Contains("Smoke") && s.y > 0.5f &&
                             color.r > 0.8f && color.g > 0.8f && color.b > 0.8f;

            if (smokeBall)
            {
                Apply(r, smokeMat, 1f, 1f);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (ground)
            {
                bool light = color.r > 0.40f && color.g > 0.38f;
                Apply(r, light ? pavement : asphalt, s.x / 2.5f, s.z / 2.5f);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (alley)
            {
                Apply(r, alleyWall, horiz / 3.4f, s.y / 3.4f);
            }
            else if (building)
            {
                Apply(r, facade, horiz / 6f, s.y / 9f);
                if (horiz > 13f) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (greenBall || r.sharedMaterial == foliage)
            {
                Apply(r, foliage, 4f, 4f);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (cover)
            {
                Apply(r, concrete, horiz / 1.8f, s.y / 1.8f);
            }
        }
    }
}
