using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Round 297 (prints da 295/296): paredes/chao com textura na escala do
/// mundo (sem esticar), caixas laranja/azul e arvores-bola recoloridas
/// para materiais de mapa tatico, retangulos pretos viram vidro, e
/// orcamento de FPS mais leve (sombra curta/1024, sem MSAA no preset
/// equilibrado, cast shadow so no que importa). Aditivo: nunca desativa
/// player/camera/HUD/bots/arma; nao toca assinatura/login/gameplay,
/// sem vibracao. Scan a cada 2s, so renderers grandes ou saturados
/// recebem material/tiling (draw calls nao explodem).
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound297 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private Material asphalt;
    private Material concrete;
    private Material stucco;
    private Material wood;
    private Material foliage;
    private Material glass;
    private readonly HashSet<int> done = new HashSet<int>();
    private float nextScanAt;
    private bool tuned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound297>() == null)
        {
            GameObject go = new GameObject("NexusRound297");
            go.AddComponent<NexusRound297>();
        }
    }

    private void Start()
    {
        MakeMaterials();
        TunePerformance();
        Scan();
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime < nextScanAt) return;
        nextScanAt = Time.unscaledTime + 2f;
        if (!tuned) TunePerformance();
        Scan();
    }

    // ---------- performance (prints: 48-55 FPS a 55-83%) ----------

    private void TunePerformance()
    {
        tuned = true;
        if (!Application.isMobilePlatform) return;
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        QualitySettings.pixelLightCount = 0;
        QualitySettings.shadowDistance = 26f;
        QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Low;
        QualitySettings.shadowCascades = 1;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        QualitySettings.lodBias = 0.75f;
        QualitySettings.globalTextureMipmapLimit = 1;
        if (NexusMobilePerformance.QualityPreset < 2)
            QualitySettings.antiAliasing = 0;
        if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp)
        {
            urp.shadowDistance = 26f;
            urp.shadowCascadeCount = 1;
            urp.mainLightShadowmapResolution = 1024;
            if (NexusMobilePerformance.QualityPreset < 2)
                urp.msaaSampleCount = 1;
        }
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] == null) continue;
            cameras[i].allowHDR = false;
            cameras[i].allowMSAA = NexusMobilePerformance.QualityPreset >= 2;
            if (cameras[i].farClipPlane > 170f)
                cameras[i].farClipPlane = 170f;
            cameras[i].useOcclusionCulling = true;
        }
    }

    // ---------- materiais procedurais com escala conhecida ----------

    private static Material Mat(Color color, Texture2D tex, float smoothness)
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
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        return mat;
    }

    private static Texture2D NoiseTex(Color a, Color b, int seed, float freq, float amp)
    {
        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 1;
        System.Random rng = new System.Random(seed);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Mathf.PerlinNoise(x * freq + seed, y * freq) * amp;
            float grain = (float)rng.NextDouble() * 0.05f;
            px[y * size + x] = Color.Lerp(a, b, Mathf.Clamp01(n + grain));
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    private static Texture2D AsphaltTex()
    {
        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 1;
        System.Random rng = new System.Random(31);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Mathf.PerlinNoise(x * 0.03f, y * 0.03f) * 0.35f;
            float grain = (float)rng.NextDouble() * 0.10f;
            bool joint = (x % 128) < 2 || (y % 128) < 2;
            Color c = Color.Lerp(new Color(0.23f, 0.23f, 0.24f),
                new Color(0.38f, 0.38f, 0.39f), Mathf.Clamp01(n + grain));
            if (joint) c *= 0.72f;
            px[y * size + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    private static Texture2D WoodTex()
    {
        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 1;
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool plank = (y % 64) < 4;
            bool frame = x < 12 || x > size - 13 || y < 12 || y > size - 13;
            float grain = Mathf.PerlinNoise(x * 0.05f, y * 0.008f) * 0.28f;
            Color c = new Color(0.58f - grain, 0.42f - grain * 0.8f, 0.25f);
            if (plank || frame) c *= 0.60f;
            px[y * size + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    private void MakeMaterials()
    {
        if (asphalt != null) return;
        asphalt = Mat(Color.white, AsphaltTex(), 0.05f);
        concrete = Mat(Color.white, NoiseTex(
            new Color(0.62f, 0.61f, 0.58f), new Color(0.47f, 0.46f, 0.43f),
            17, 0.02f, 0.55f), 0.08f);
        stucco = Mat(Color.white, NoiseTex(
            new Color(0.82f, 0.73f, 0.58f), new Color(0.66f, 0.56f, 0.42f),
            23, 0.025f, 0.5f), 0.10f);
        wood = Mat(Color.white, WoodTex(), 0.10f);
        foliage = Mat(Color.white, NoiseTex(
            new Color(0.16f, 0.30f, 0.14f), new Color(0.28f, 0.42f, 0.20f),
            41, 0.09f, 0.8f), 0.05f);
        glass = Mat(new Color(0.22f, 0.34f, 0.44f), null, 0.65f);
    }

    // ---------- scan do mapa ----------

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
                n.Contains("R12_") || n.Contains("Soldier"))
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

    private static bool Saturated(Color c)
    {
        float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        float min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
        return max - min > 0.32f && max > 0.35f;
    }

    private static void SetTiling(Renderer r, float repeatX, float repeatY)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        Vector4 st = new Vector4(
            Mathf.Clamp(repeatX, 1f, 40f), Mathf.Clamp(repeatY, 1f, 40f), 0f, 0f);
        block.SetVector("_BaseMap_ST", st);
        block.SetVector("_MainTex_ST", st);
        r.SetPropertyBlock(block);
    }

    private void Scan()
    {
        if (asphalt == null) MakeMaterials();
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled) continue;
            if (r is SpriteRenderer || r is ParticleSystemRenderer) continue;
            int id = r.gameObject.GetHashCode();
            if (done.Contains(id)) continue;
            if (Excluded(r.transform)) { done.Add(id); continue; }

            Bounds b = r.bounds;
            Vector3 s = b.size;
            float horiz = Mathf.Max(s.x, s.z);
            float longest = Mathf.Max(horiz, s.y);
            Material mat = r.sharedMaterial;
            Color color = BaseColor(mat);
            bool hasTex = mat != null &&
                ((mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null) ||
                 (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null));
            bool saturated = !hasTex && Saturated(color);
            bool nearBlack = !hasTex && color.r < 0.06f &&
                color.g < 0.06f && color.b < 0.08f;
            bool greenBall = !hasTex && color.g > 0.35f &&
                color.g > color.r + 0.18f && color.g > color.b + 0.18f &&
                s.y > 1.2f && Mathf.Abs(s.x - s.y) < s.y * 0.45f;

            bool ground = s.y < 0.35f && horiz > 7f && b.center.y < 1.2f;
            bool wall = s.y > 2.4f && horiz > 3.5f;
            bool cover = s.y >= 0.65f && s.y <= 2.4f &&
                horiz >= 1.0f && horiz <= 9f && b.min.y < 0.6f;
            bool thinPanel = nearBlack && s.y > 1.0f &&
                (s.x < 0.35f || s.z < 0.35f) && horiz > 1.0f;

            if (!ground && !wall && !cover && !greenBall && !thinPanel)
            {
                // So marca como feito o que ja e pequeno/neutro; o resto
                // pode nascer depois (lobby/match) e entra no proximo scan.
                if (longest < 3.5f && !saturated) done.Add(id);
                continue;
            }

            if (ground)
            {
                // Chao/calcada: asfalto ou concreto com junta a cada ~4m,
                // nunca textura esticada pela praca inteira nem laje bege lisa.
                bool light = color.r > 0.55f && color.g > 0.5f;
                r.sharedMaterial = light ? concrete : asphalt;
                SetTiling(r, s.x / 4f, s.z / 4f);
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
            else if (thinPanel)
            {
                r.sharedMaterial = glass;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            else if (greenBall)
            {
                r.sharedMaterial = foliage;
                SetTiling(r, 3f, 3f);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (wall)
            {
                if (saturated)
                {
                    // Predio azul/laranja chapado vira estuque bege.
                    r.sharedMaterial = stucco;
                    SetTiling(r, horiz / 5f, s.y / 5f);
                }
                else if (hasTex)
                {
                    // Fachada com janelas: repete a cada ~7m de largura e
                    // ~9m de altura em vez de esticar pela parede toda.
                    SetTiling(r, horiz / 7f, s.y / 9f);
                }
                if (longest > 13f)
                    r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
            else if (cover && saturated)
            {
                // Caixa/muro laranja-marrom-azul: madeira ou concreto.
                bool warm = color.r >= color.b;
                r.sharedMaterial = warm ? wood : concrete;
                SetTiling(r, Mathf.Max(1f, horiz / 1.6f),
                    Mathf.Max(1f, s.y / 1.6f));
                r.receiveShadows = true;
            }
            else if (cover && hasTex && horiz > 3f)
            {
                SetTiling(r, horiz / 3f, s.y / 3f);
            }

            if (longest < 0.8f)
                r.shadowCastingMode = ShadowCastingMode.Off;
            done.Add(id);
        }
    }
}
