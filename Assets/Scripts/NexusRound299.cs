using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 299 (prints da 298): o mapa ainda lia como praca bege lisa com
/// fachada esticada. Esta camada troca as superficies grandes por textura
/// procedural na escala do mundo: fachada com grade de janelas/moldura/
/// peitoril/ar-condicionado/sujeira (tile 6x9m), parede de viela em estuque
/// com tijolo aparente e base escura, calcada em placas de concreto com
/// junta/trinca/mancha (tile 4m) e asfalto com agregado/remendo. Reaplica
/// se outra camada trocar o material. Aditivo: nunca desativa
/// player/camera/HUD/bots/arma/lobby; nao toca assinatura/login/gameplay,
/// sem vibracao, sem copiar assets/IP. Materiais compartilhados, scan leve.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound299 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private Material facade;
    private Material alleyWall;
    private Material pavement;
    private Material asphalt;
    private Material concreteCover;
    private Material foliage;
    private float nextScanAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound299>() == null)
        {
            GameObject go = new GameObject("NexusRound299");
            go.AddComponent<NexusRound299>();
        }
    }

    private void Start()
    {
        MakeMaterials();
        nextScanAt = Time.unscaledTime + 0.6f;
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime < nextScanAt) return;
        nextScanAt = Time.unscaledTime + 1.7f;
        Scan();
    }

    // ---------- materiais ----------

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
        tex.anisoLevel = 2;
        return tex;
    }

    private static float Hash(int x, int y, int seed)
    {
        int h = x * 374761393 + y * 668265263 + seed * 974634211;
        h = (h ^ (h >> 13)) * 1274126177;
        return ((h ^ (h >> 16)) & 1023) / 1023f;
    }

    // Fachada: tile = 6m x 9m, 4 janelas por andar, 3 andares.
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
            float n = Mathf.PerlinNoise(x * 0.018f + 9f, y * 0.018f) * 0.16f;
            float grain = Hash(x, y, 3) * 0.045f;
            Color c = Color.Lerp(new Color(0.80f, 0.70f, 0.54f),
                new Color(0.63f, 0.53f, 0.39f), Mathf.Clamp01(n + grain));

            // Faixa de laje entre andares + sombra sob ela.
            float floorPos = (v * 3f) % 1f;
            if (floorPos < 0.035f) c *= 0.78f;
            else if (floorPos < 0.07f) c *= 0.92f;

            // Grade de janelas: celula 1.5m x 3m.
            float cellU = (u * 4f) % 1f;
            float cellV = (v * 3f) % 1f;
            int col = Mathf.FloorToInt(u * 4f);
            int row = Mathf.FloorToInt(v * 3f);
            bool frame = cellU > 0.20f && cellU < 0.80f && cellV > 0.30f && cellV < 0.86f;
            bool glass = cellU > 0.25f && cellU < 0.75f && cellV > 0.35f && cellV < 0.81f;
            if (frame) c = new Color(0.36f, 0.33f, 0.29f);
            if (glass)
            {
                float lit = Hash(col, row, 11);
                float sheen = Mathf.Clamp01(1f - Mathf.Abs(cellU - 0.42f) * 3.2f) * 0.16f;
                c = lit > 0.86f
                    ? new Color(0.98f, 0.72f, 0.30f)          // janela acesa
                    : new Color(0.10f + sheen, 0.20f + sheen, 0.30f + sheen);
                if (Mathf.Abs(cellU - 0.5f) < 0.018f) c *= 0.55f;   // montante
                if (Mathf.Abs(cellV - 0.58f) < 0.014f) c *= 0.60f;  // travessa
            }
            // Peitoril claro sob a janela.
            if (cellU > 0.17f && cellU < 0.83f && cellV > 0.255f && cellV <= 0.30f)
                c = new Color(0.88f, 0.83f, 0.72f);
            // Caixa de ar-condicionado em algumas janelas.
            if (Hash(col, row, 23) > 0.55f &&
                cellU > 0.56f && cellU < 0.80f && cellV > 0.10f && cellV < 0.24f)
            {
                c = new Color(0.62f, 0.64f, 0.63f);
                if (((int)(cellV * 90f) % 3) == 0) c *= 0.72f;      // grade
            }
            // Cano de descida vertical + sujeira escorrendo.
            if (cellU < 0.035f) c *= 0.70f;
            float streak = Mathf.PerlinNoise(x * 0.35f, y * 0.012f + 4f);
            if (streak > 0.72f) c *= 0.90f;
            // Base mais escura (respingo de rua).
            if (v < 0.045f) c *= Mathf.Lerp(0.55f, 1f, v / 0.045f);

            px[y * size + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    // Parede de viela: estuque bege, tijolo aparente em falhas, base escura.
    private static Texture2D AlleyTex()
    {
        const int size = 256;
        Texture2D tex = NewTex(size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float v = y / (float)size;
            float n = Mathf.PerlinNoise(x * 0.03f + 5f, y * 0.03f) * 0.20f;
            float grain = Hash(x, y, 7) * 0.06f;
            Color c = Color.Lerp(new Color(0.84f, 0.74f, 0.57f),
                new Color(0.65f, 0.54f, 0.39f), Mathf.Clamp01(n + grain));
            // Falhas no reboco mostrando tijolo.
            float patch = Mathf.PerlinNoise(x * 0.016f + 21f, y * 0.016f + 8f);
            if (patch > 0.68f)
            {
                int brickRow = y / 14;
                int offset = (brickRow % 2) * 22;
                bool mortar = (y % 14) < 2 || ((x + offset) % 44) < 2;
                c = mortar ? new Color(0.72f, 0.66f, 0.55f)
                           : new Color(0.62f - grain, 0.34f, 0.24f);
            }
            // Fio de sombra horizontal (junta de concretagem).
            if ((y % 128) < 2) c *= 0.82f;
            if (v < 0.10f) c *= Mathf.Lerp(0.58f, 1f, v / 0.10f);
            px[y * size + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    // Calcada: tile 4m, placas 2x2m com junta, trinca, mancha e desgaste.
    private static Texture2D PavementTex()
    {
        const int size = 256;
        Texture2D tex = NewTex(size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int slabX = x / 128;
            int slabY = y / 128;
            float tone = Hash(slabX, slabY, 31) * 0.10f;
            float n = Mathf.PerlinNoise(x * 0.035f + 3f, y * 0.035f) * 0.18f;
            float grain = Hash(x, y, 13) * 0.07f;
            Color c = Color.Lerp(new Color(0.58f, 0.56f, 0.51f),
                new Color(0.42f, 0.41f, 0.38f), Mathf.Clamp01(n + grain + tone));
            // Junta entre placas + chanfro claro ao lado.
            int jx = x % 128;
            int jy = y % 128;
            if (jx < 3 || jy < 3) c *= 0.58f;
            else if (jx < 6 || jy < 6) c *= 1.08f;
            // Manchas de oleo/agua.
            float stain = Mathf.PerlinNoise(x * 0.012f + 17f, y * 0.012f + 6f);
            if (stain > 0.70f) c *= 0.78f;
            // Trinca fina serpenteando.
            float crack = Mathf.Abs(Mathf.PerlinNoise(x * 0.02f + 40f, y * 0.02f) - 0.5f);
            if (crack < 0.008f) c *= 0.55f;
            px[y * size + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    // Asfalto: agregado, remendos retangulares e linhas de piche.
    private static Texture2D AsphaltTex()
    {
        const int size = 256;
        Texture2D tex = NewTex(size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Mathf.PerlinNoise(x * 0.025f + 8f, y * 0.025f) * 0.30f;
            float agg = Hash(x, y, 19);
            Color c = Color.Lerp(new Color(0.20f, 0.20f, 0.21f),
                new Color(0.34f, 0.34f, 0.35f), Mathf.Clamp01(n + agg * 0.16f));
            if (agg > 0.93f) c *= 1.35f;                 // pedrisco claro
            // Remendo retangular mais escuro com borda de piche.
            bool patch = x > 150 && x < 238 && y > 30 && y < 118;
            bool patchEdge = patch && (x < 155 || x > 233 || y < 35 || y > 113);
            if (patch) c *= patchEdge ? 0.55f : 0.80f;
            float tar = Mathf.Abs(Mathf.PerlinNoise(x * 0.015f + 55f, y * 0.015f) - 0.5f);
            if (tar < 0.012f) c *= 0.60f;
            px[y * size + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    private static Texture2D NoiseTex(Color a, Color b, int seed, float freq)
    {
        const int size = 128;
        Texture2D tex = NewTex(size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Mathf.PerlinNoise(x * freq + seed, y * freq) * 0.7f;
            px[y * size + x] = Color.Lerp(a, b,
                Mathf.Clamp01(n + Hash(x, y, seed) * 0.12f));
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    private void MakeMaterials()
    {
        if (facade != null) return;
        facade = Mat(FacadeTex(), 0.14f);
        alleyWall = Mat(AlleyTex(), 0.10f);
        pavement = Mat(PavementTex(), 0.08f);
        asphalt = Mat(AsphaltTex(), 0.05f);
        concreteCover = Mat(NoiseTex(new Color(0.60f, 0.59f, 0.55f),
            new Color(0.44f, 0.43f, 0.40f), 29, 0.05f), 0.10f);
        foliage = Mat(NoiseTex(new Color(0.13f, 0.26f, 0.12f),
            new Color(0.26f, 0.40f, 0.18f), 41, 0.14f), 0.05f);
    }

    // ---------- scan ----------

    private static bool Excluded(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            string n = p.name;
            if (n.Contains("Weapon") || n.Contains("Player") ||
                n.Contains("Bot") || n.Contains("Lobby") ||
                n.Contains("Operator") || n.Contains("HUD") ||
                n.Contains("Canvas") || n.Contains("Meshy") ||
                n.Contains("Camera") || n.Contains("Nameplate") ||
                n.Contains("Soldier") || n.Contains("Site"))
                return true;
        }
        return false;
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
        Vector4 st = new Vector4(Mathf.Clamp(repeatX, 0.5f, 48f),
            Mathf.Clamp(repeatY, 0.5f, 48f), 0f, 0f);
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

    private void Scan()
    {
        if (facade == null) MakeMaterials();
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled) continue;
            if (r is SpriteRenderer || r is ParticleSystemRenderer) continue;
            if (r is SkinnedMeshRenderer) continue;
            if (Excluded(r.transform)) continue;

            Bounds b = r.bounds;
            Vector3 s = b.size;
            float horiz = Mathf.Max(s.x, s.z);
            string name = r.gameObject.name;
            Material mat = r.sharedMaterial;
            Color color = BaseColor(mat);
            bool hasTex = mat != null &&
                ((mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null) ||
                 (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null));

            bool ground = s.y < 0.35f && horiz > 7f && b.center.y < 1.2f;
            bool alley = name.Contains("R295_Wall") && !name.Contains("WallTop");
            bool building = s.y > 4.5f && horiz > 4f;
            bool greenBall = !hasTex && color.g > 0.35f &&
                color.g > color.r + 0.18f && color.g > color.b + 0.18f &&
                s.y > 1.2f && Mathf.Abs(s.x - s.y) < s.y * 0.45f;
            bool cover = s.y >= 0.65f && s.y <= 2.4f &&
                horiz >= 1.0f && horiz <= 9f && b.min.y < 0.6f &&
                !name.Contains("Crate") && !name.Contains("Barrel");

            if (ground)
            {
                bool light = color.r > 0.45f && color.g > 0.42f;
                Apply(r, light ? pavement : asphalt, s.x / 4f, s.z / 4f);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (alley)
            {
                Apply(r, alleyWall, horiz / 3.4f, s.y / 3.4f);
            }
            else if (building)
            {
                // Predio: fachada com janela na escala real (tile 6x9m),
                // nao importa a textura esticada que veio antes.
                Apply(r, facade, horiz / 6f, s.y / 9f);
                if (horiz > 13f) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (greenBall)
            {
                Apply(r, foliage, 3f, 3f);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (cover && !hasTex)
            {
                float max = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
                float min = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
                if (max - min > 0.30f && max > 0.35f)
                    Apply(r, concreteCover, horiz / 1.8f, s.y / 1.8f);
            }
        }
    }
}
