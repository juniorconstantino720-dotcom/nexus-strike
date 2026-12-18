using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Rodada 322 (video 321 do Gilson): FPS caiu pra 30, fumaca ovo
/// gigante, muzzle bolas gigantes, mapa vazio com predios repetidos,
/// menus sobrepostos no lobby. GameDev: performance (medir e cortar
/// custo), game-feel (efeito pequeno e legivel), level-design
/// (cobertura variada no meio), game-ui-ux (uma camada por vez).
/// Sem login/assinatura/vibracao.
/// </summary>
[DefaultExecutionOrder(33500)]
[DisallowMultipleComponent]
public sealed class NexusRound322 : MonoBehaviour
{
    private bool optimized;
    private bool dressed;
    private float nextCheckAt;
    private Material[] palette;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindAnyObjectByType<NexusRound322>() == null)
        {
            GameObject go = new GameObject("NexusRound322");
            go.AddComponent<NexusRound322>();
        }
    }

    private void Start()
    {
        palette = new[]
        {
            Flat(new Color(0.72f, 0.42f, 0.20f)),
            Flat(new Color(0.20f, 0.42f, 0.55f)),
            Flat(new Color(0.35f, 0.48f, 0.30f)),
            Flat(new Color(0.62f, 0.58f, 0.50f)),
            Flat(new Color(0.45f, 0.30f, 0.22f)),
            Flat(new Color(0.85f, 0.65f, 0.25f)),
        };
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheckAt)
            return;
        nextCheckAt = Time.unscaledTime + 2f;
        if (!optimized)
        {
            optimized = true;
            Optimize();
        }
        if (!dressed && FindAnyObjectByType<FPSPlayerController>() != null)
        {
            dressed = true;
            DressMap();
        }
        KillGiantFx();
    }

    // FPS: sombra curta, 1 luz pixel, decor longe sem sombra,
    // poeira limitada, lampadas de dia desligadas.
    private void Optimize()
    {
        QualitySettings.shadowDistance = 20f;
        QualitySettings.pixelLightCount = 1;
        QualitySettings.antiAliasing = 0;
        Renderer[] rs = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null)
                continue;
            Vector3 c = r.bounds.center;
            float dist = Mathf.Sqrt(c.x * c.x + c.z * c.z);
            if (dist > 26f || c.y > 9f)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            if (r is ParticleSystemRenderer)
            {
                ParticleSystem ps = r.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    ParticleSystem.MainModule main = ps.main;
                    if (main.maxParticles > 70)
                        main.maxParticles = 70;
                    ParticleSystem.EmissionModule em = ps.emission;
                    if (em.rateOverTime.constant > 14f)
                        em.rateOverTime = 14f;
                }
            }
        }
        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null || l.type != LightType.Point)
                continue;
            if (l.gameObject.name.Contains("Lamp"))
                l.enabled = false;
            else if (l.range > 6f)
                l.range = 6f;
        }
    }

    // Rede de seguranca: nenhum efeito esfera gigante na tela.
    private void KillGiantFx()
    {
        GameObject[] found = GameObject.FindGameObjectsWithTag("Untagged");
        for (int i = 0; i < found.Length; i++)
        {
            GameObject go = found[i];
            if (go == null || !go.activeSelf)
                continue;
            bool fx = go.name == "NEXUS_Smoke_Cloud" ||
                go.name == "NEXUS_R12_MuzzleFlash" ||
                go.name == "NEXUS_R12_Smoke" ||
                go.name == "NEXUS_Grenade_Burst";
            if (!fx)
                continue;
            Vector3 s = go.transform.localScale;
            float max = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            float cap = go.name == "NEXUS_Smoke_Cloud" ? 2.2f : 0.22f;
            if (max > cap)
                go.transform.localScale = s * (cap / max);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }
    }

    // Mapa vazio: cobertura variada e colorida no meio da arena,
    // barracas, containers, caixas e placas, tudo com colisao e
    // material compartilhado (poucos draw calls novos).
    private void DressMap()
    {
        Transform root = new GameObject("Nexus322Map").transform;
        float[,] spots =
        {
            { -8f, -6f }, { 8f, -6f }, { -8f, 6f }, { 8f, 6f },
            { 0f, -11f }, { 0f, 11f }, { -13f, 0f }, { 13f, 0f },
            { -5f, 0f }, { 5f, 0f }, { -11f, -11f }, { 11f, 11f },
            { -11f, 11f }, { 11f, -11f }, { 0f, -5f }, { 0f, 5f },
        };
        for (int i = 0; i < spots.GetLength(0); i++)
        {
            float x = spots[i, 0];
            float z = spots[i, 1];
            Material mat = palette[i % palette.Length];
            int kind = i % 4;
            if (kind == 0)
            {
                Box(root, new Vector3(x, 0.65f, z),
                    new Vector3(2.6f, 1.3f, 1.1f), mat, i * 23f);
                Box(root, new Vector3(x, 1.55f, z),
                    new Vector3(1.1f, 0.5f, 1.1f),
                    palette[(i + 2) % palette.Length], i * 23f + 12f);
            }
            else if (kind == 1)
            {
                Box(root, new Vector3(x, 1.0f, z),
                    new Vector3(3.2f, 2.0f, 1.6f), mat, i * 31f);
                Box(root, new Vector3(x, 2.25f, z),
                    new Vector3(3.6f, 0.12f, 2.2f),
                    palette[(i + 3) % palette.Length], i * 31f);
            }
            else if (kind == 2)
            {
                Box(root, new Vector3(x - 0.8f, 0.45f, z),
                    new Vector3(0.9f, 0.9f, 0.9f), mat, i * 17f);
                Box(root, new Vector3(x + 0.5f, 0.45f, z + 0.4f),
                    new Vector3(0.9f, 0.9f, 0.9f),
                    palette[(i + 1) % palette.Length], i * 17f + 20f);
                Box(root, new Vector3(x - 0.2f, 1.3f, z + 0.2f),
                    new Vector3(0.8f, 0.8f, 0.8f),
                    palette[(i + 4) % palette.Length], i * 17f + 40f);
            }
            else
            {
                Box(root, new Vector3(x, 0.55f, z),
                    new Vector3(2.2f, 1.1f, 0.5f), mat, i * 41f);
                Box(root, new Vector3(x, 1.45f, z),
                    new Vector3(1.6f, 0.55f, 0.12f),
                    palette[(i + 5) % palette.Length], i * 41f);
            }
        }
        // Variacao nos predios repetidos: tinta por altura/posicao.
        MeshRenderer[] rs =
            FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        for (int i = 0; i < rs.Length; i++)
        {
            MeshRenderer r = rs[i];
            if (r == null || r.bounds.size.y < 6f)
                continue;
            if (r.GetComponentInParent<NexusBotAI>() != null)
                continue;
            float h = Mathf.Abs(Mathf.Sin(r.bounds.center.x * 12.9898f +
                r.bounds.center.z * 78.233f));
            Color tint = Color.Lerp(new Color(0.82f, 0.76f, 0.70f),
                new Color(1.08f, 0.96f, 0.82f), h);
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", tint);
            block.SetColor("_Color", tint);
            r.SetPropertyBlock(block);
        }
    }

    private static void Box(Transform parent, Vector3 pos, Vector3 scale,
        Material mat, float yaw)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Nexus322Prop";
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
        }
    }

    private static Material Flat(Color color)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        else if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        return m;
    }
}
