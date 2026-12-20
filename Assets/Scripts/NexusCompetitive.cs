using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Competitive owner (phases 1-6): metrics, route cover/callouts,
/// quick comms, first-session retention and accessibility flags.
/// No new round layer; spawned once by NexusBootstrap.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusCompetitive : MonoBehaviour
{
    public static float FpsAverage { get; private set; }
    public static float FpsMinimum { get; private set; } = 999f;
    public static int ShotsFired { get; private set; }
    public static int ShotsHit { get; private set; }
    // QA (336): travadas acima de 50 ms na partida atual. Um FPS medio
    // bonito com travadas e o que o jogador sente como "jogo pesado".
    public static int HitchCount { get; private set; }
    public static float WorstFrameMs { get; private set; }
    private readonly List<Transform> siteMarkers = new List<Transform>();
    private float fpsWindow;
    private int fpsFrames;
    private bool mapBuilt;
    private int dressPasses;
    private float nextDressAt;
    private bool rewardedFirstSession;

    public static void RegisterShot(bool hit)
    {
        ShotsFired++;
        if (hit) ShotsHit++;
    }

    private void Update()
    {
        if (NexusBootstrap.Current != NexusScreenState.Match)
            return;
        float frameMs = Time.unscaledDeltaTime * 1000f;
        if (frameMs > WorstFrameMs) WorstFrameMs = frameMs;
        if (frameMs > 50f) HitchCount++;
        fpsWindow += Time.unscaledDeltaTime;
        fpsFrames++;
        if (fpsWindow >= 1f)
        {
            FpsAverage = fpsFrames / fpsWindow;
            if (FpsAverage < FpsMinimum) FpsMinimum = FpsAverage;
            fpsWindow = 0f; fpsFrames = 0;
        }
        if (!mapBuilt) { mapBuilt = true; FixExactSceneObjects(); BuildRouteCover(); FirstSession(); }
        // 358: props 3D prontos chegam async depois do primeiro
        // frame da partida; revestir superficies/cones algumas
        // vezes (idempotente) pega bloco laranja/container que
        // nasceu depois do scan unico (prints 357).
        // 359: uma passada extra so (props async); scan da cena
        // inteira a cada 5s era travada periodica no print 358.
        if (dressPasses < 1 && Time.unscaledTime >= nextDressAt)
        {
            nextDressAt = Time.unscaledTime + 5f;
            dressPasses++;
            FixExactSceneObjects();
            DressFlatSurfaces();
        }
        // Quick comms (keyboard; mobile uses HUD banners already).
        if (Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame) NexusStandoffHUD.ShowBanner("PING: INIMIGO AQUI", 1.5f);
        if (Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame) NexusStandoffHUD.ShowBanner("PING: VEM COMIGO", 1.5f);
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) NexusStandoffHUD.ShowBanner("PING: CUIDADO", 1.5f);
    }

    private void FirstSession()
    {
        if (rewardedFirstSession) return;
        rewardedFirstSession = true;
        if (PlayerPrefs.GetInt("NEXUS_FIRST_SESSION_DONE", 0) == 0)
        {
            PlayerPrefs.SetInt("NEXUS_FIRST_SESSION_DONE", 1);
            PlayerPrefs.Save();
            NexusAccountProgression.AddXP(100);
            NexusStandoffHUD.ShowBanner("BEM-VINDO! +100 XP - JOGUE O TREINO", 3f);
        }
    }

    // 359 prints 358: objetos EXATOS da cena (nome/caminho
    // conferidos no SampleScene.unity), sem scan por cor.
    // Causa raiz de "continua igual": BuildRouteCover retornava
    // cedo sem Site_A/Site_B na cena e o dress nunca rodava.
    private static bool exactObjectsFixed;
    private static void FixExactSceneObjects()
    {
        // Duplicado solto na raiz em (0,0.875,4): corpo verde
        // deitado atras do container. Fora de bot/alvo/lobby.
        GameObject loose = GameObject.Find("Nexus_Soldier_Visual_Check");
        if (loose != null)
        {
            Animator[] anims = loose.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
                if (anims[i] != null) anims[i].enabled = false;
            Renderer[] rs = loose.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
                if (rs[i] != null) rs[i].enabled = false;
            loose.SetActive(false);
        }
        // Container vermelho gigante = Kenney shipping-container-a
        // (Industrial_Container_A/B, escala 7,3) + containers do
        // perimetro e Container_Main/ribs do bloco de treino.
        Material rust = NexusBootstrap.GetLitMaterial(
            new Color(0.36f, 0.30f, 0.26f));
        Material olive = NexusBootstrap.GetLitMaterial(
            new Color(0.30f, 0.33f, 0.25f));
        string[] containers =
        {
            "Industrial_Container_A", "Industrial_Container_B",
            "NEXUS_Container_East_01", "NEXUS_Container_East_02",
            "NEXUS_Container_East_03", "NEXUS_Container_West_01",
            "NEXUS_Container_West_02", "NEXUS_Container_West_03"
        };
        for (int i = 0; i < containers.Length; i++)
        {
            GameObject go = GameObject.Find(containers[i]);
            if (go == null) continue;
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < rs.Length; j++)
            {
                if (rs[j] == null) continue;
                if (rust != null) rs[j].sharedMaterial = rust;
                rs[j].shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.On;
            }
            if (go.GetComponentInChildren<Collider>(true) == null &&
                rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int j = 1; j < rs.Length; j++) b.Encapsulate(rs[j].bounds);
                BoxCollider col = go.AddComponent<BoxCollider>();
                Vector3 s = go.transform.lossyScale;
                col.center = go.transform.InverseTransformPoint(b.center);
                col.size = new Vector3(
                    b.size.x / Mathf.Max(0.001f, Mathf.Abs(s.x)),
                    b.size.y / Mathf.Max(0.001f, Mathf.Abs(s.y)),
                    b.size.z / Mathf.Max(0.001f, Mathf.Abs(s.z)));
            }
        }
        GameObject main = GameObject.Find("Container_Main");
        if (main != null && olive != null)
        {
            Renderer r = main.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = olive;
        }
        // Arvore cone = Kenney_Street_Tree_00..05 (escala 6,5):
        // copa escura achatada, sem cone verde neon.
        Material leaf = NexusBootstrap.GetLitMaterial(
            new Color(0.16f, 0.22f, 0.13f));
        Material trunk = NexusBootstrap.GetLitMaterial(
            new Color(0.30f, 0.23f, 0.16f));
        for (int i = 0; i < 6; i++)
        {
            GameObject tree = GameObject.Find(
                "Kenney_Street_Tree_0" + i);
            if (tree == null) continue;
            Renderer[] rs = tree.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < rs.Length; j++)
            {
                if (rs[j] == null) continue;
                bool tall = rs[j].bounds.size.y >
                    Mathf.Max(rs[j].bounds.size.x, rs[j].bounds.size.z);
                Material m = tall ? trunk : leaf;
                if (m != null) rs[j].sharedMaterial = m;
                rs[j].shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (!exactObjectsFixed)
            {
                Vector3 sc = tree.transform.localScale;
                tree.transform.localScale =
                    new Vector3(sc.x * 1.5f, sc.y * 0.72f, sc.z * 1.5f);
            }
        }
        // 359 FPS estrutural: 681 renderers, todos projetando
        // sombra, nenhum static. Decor pequeno nao projeta;
        // bloco/distrito staticos combinam (draw calls caem
        // para ~n. de materiais). Uma vez so.
        if (!exactObjectsFixed)
        {
            exactObjectsFixed = true;
            Renderer[] all =
                FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Renderer r = all[i];
                if (r == null || r is SkinnedMeshRenderer) continue;
                if (r.GetComponentInParent<NexusBotAI>() != null) continue;
                if (r.GetComponentInParent<Camera>() != null) continue;
                Bounds b = r.bounds;
                float biggest = Mathf.Max(b.size.x,
                    Mathf.Max(b.size.y, b.size.z));
                if (biggest < 3f || b.size.y < 0.5f)
                    r.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            string[] roots =
            {
                "Urban_Training_Block", "NEXUS_Urban_District_Expansion"
            };
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = GameObject.Find(roots[i]);
                if (root != null)
                    StaticBatchingUtility.Combine(root);
            }
        }
    }

    // Three readable routes: cover grounded by raycast near each site and
    // mid, sober colors, colliders, static. Positions are site-relative so
    // nothing floats if the arena moves.
    private void BuildRouteCover()
    {
        Transform a = GameObject.Find("Site_A")?.transform;
        Transform b = GameObject.Find("Site_B")?.transform;
        if (a == null || b == null) return;
        Vector3 mid = (a.position + b.position) * 0.5f;
        Cover(a.position + new Vector3(2.5f, 0f, 0f), "RotaA_Cobertura");
        Cover(a.position + new Vector3(-2.5f, 0f, 1.5f), "RotaA_Caixa");
        Cover(b.position + new Vector3(-2.5f, 0f, 0f), "RotaB_Cobertura");
        Cover(b.position + new Vector3(2.5f, 0f, -1.5f), "RotaB_Caixa");
        Cover(mid + new Vector3(0f, 0f, 3f), "Meio_Cobertura");
        Cover(mid + new Vector3(0f, 0f, -3f), "Meio_Caixa");
        // 337 (absorvido de 295/322/329): cobertura legivel nas tres
        // rotas, com colisao e chao por raycast (Cover ja faz isso).
        Vector3 toA = a.position - mid; toA.y = 0f;
        Vector3 toB = b.position - mid; toB.y = 0f;
        Cover(mid + toA * 0.45f + new Vector3(1.6f, 0f, 0f), "RotaA_Meio");
        Cover(mid + toA * 0.45f + new Vector3(-1.6f, 0f, 0f), "RotaA_Meio2");
        Cover(mid + toB * 0.45f + new Vector3(1.6f, 0f, 0f), "RotaB_Meio");
        Cover(mid + toB * 0.45f + new Vector3(-1.6f, 0f, 0f), "RotaB_Meio2");
        // Level design (336): leitura de mapa de FPS tatico profissional.
        // Marcador A/B sobre cada site + faixa de rota no chao ligando o
        // meio aos sites. O jogador novo entende para onde ir sem tutorial;
        // cores sobrias, nada de neon, nada flutuando (chao por raycast).
        SiteMarker(a.position, "A", new Color(0.16f, 0.30f, 0.42f));
        SiteMarker(b.position, "B", new Color(0.45f, 0.26f, 0.14f));
        RouteLane(mid, a.position, new Color(0.30f, 0.42f, 0.52f), "Rota_Meio_A");
        RouteLane(mid, b.position, new Color(0.55f, 0.38f, 0.24f), "Rota_Meio_B");
        FixConeFoliage(); DressFlatSurfaces(); // 348 salto visual
        // 340: assets procedurais da 338 desligados (pedido do Gilson:
        // 3D ja feito, nao procedural). Props prontos/gratis entram via
        // NexusMeshyAssets.PlaceFree3DPropsAsync. Metodo mantido abaixo
        // congelado, sem deletar nada.
        // BuildOwnAssets(mid, a.position, b.position);
    }

    private void LateUpdate()
    {
        if (siteMarkers.Count == 0) return;
        Camera cam = NexusBootstrap.MainCamera;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        for (int i = 0; i < siteMarkers.Count; i++)
        {
            Transform marker = siteMarkers[i];
            if (marker == null) continue;
            Vector3 away = marker.position - cam.transform.position;
            if (away.sqrMagnitude > 0.01f)
                marker.rotation = Quaternion.LookRotation(away);
        }
    }


    // 338 assets proprios (procedural, sem custo/licenca) + props free ja
    // integrados via NexusAssetDressing (Resources). Arvore de verdade:
    // floreira com colisao, tronco e copa em 3 esferas achatadas escuras -
    // fim da arvore-cone verde neon dos prints. Estatico, material
    // compartilhado, sem luz nova: custo de draw call minimo.
    private void BuildOwnAssets(Vector3 mid, Vector3 siteA, Vector3 siteB)
    {
        FixConeFoliage();
        GameObject root = new GameObject("NEXUS_OwnAssets338");
        Vector3[] trees =
        {
            mid + new Vector3(-9f, 0f, 9f), mid + new Vector3(9f, 0f, -9f),
            mid + new Vector3(-9f, 0f, -9f), mid + new Vector3(9f, 0f, 9f),
            siteA + new Vector3(6f, 0f, 6f), siteB + new Vector3(-6f, 0f, -6f),
            siteA + new Vector3(-6f, 0f, -6f), siteB + new Vector3(6f, 0f, 6f)
        };
        for (int i = 0; i < trees.Length; i++)
            OwnTree(root.transform, trees[i], i);
        Sandbags(root.transform, mid + new Vector3(0f, 0f, 6f), 0f);
        Sandbags(root.transform, mid + new Vector3(0f, 0f, -6f), 90f);
        StaticBatchingUtility.Combine(root);
    }

    private static Vector3 Ground(Vector3 pos)
    {
        if (Physics.Raycast(pos + Vector3.up * 4f, Vector3.down,
                out RaycastHit hit, 10f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            pos.y = hit.point.y;
        return pos;
    }

    private static GameObject Part(Transform parent, string name,
        PrimitiveType type, Vector3 pos, Vector3 scale, Color color,
        bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.isStatic = true;
        Renderer r = go.GetComponent<Renderer>();
        Material m = NexusBootstrap.GetLitMaterial(color);
        if (r != null && m != null)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        if (!collider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }
        return go;
    }

    private static void OwnTree(Transform parent, Vector3 pos, int seed)
    {
        pos = Ground(pos);
        Color planter = new Color(0.36f, 0.34f, 0.30f);
        Color trunk = new Color(0.30f, 0.22f, 0.15f);
        Color leaf = new Color(0.16f, 0.30f, 0.14f);
        Color leaf2 = new Color(0.20f, 0.36f, 0.17f);
        Part(parent, "Arvore338_Floreira", PrimitiveType.Cube,
            pos + Vector3.up * 0.35f, new Vector3(1.7f, 0.7f, 1.7f),
            planter, true);
        Part(parent, "Arvore338_Tronco", PrimitiveType.Cylinder,
            pos + Vector3.up * 1.55f, new Vector3(0.26f, 1.7f, 0.26f),
            trunk, false);
        float sway = (seed % 3 - 1) * 0.35f;
        Part(parent, "Arvore338_Copa", PrimitiveType.Sphere,
            pos + new Vector3(sway, 3.35f, 0f),
            new Vector3(2.5f, 1.9f, 2.5f), leaf, false);
        Part(parent, "Arvore338_Copa", PrimitiveType.Sphere,
            pos + new Vector3(0.85f + sway, 2.8f, 0.45f),
            new Vector3(1.7f, 1.35f, 1.7f), leaf2, false);
        Part(parent, "Arvore338_Copa", PrimitiveType.Sphere,
            pos + new Vector3(-0.8f + sway, 2.9f, -0.4f),
            new Vector3(1.55f, 1.25f, 1.55f), leaf, false);
    }

    private static void Sandbags(Transform parent, Vector3 pos, float yaw)
    {
        pos = Ground(pos);
        Color bag = new Color(0.45f, 0.42f, 0.32f);
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        for (int row = 0; row < 3; row++)
        for (int i = 0; i < 5; i++)
        {
            Vector3 local = new Vector3((i - 2) * 0.62f,
                0.22f + row * 0.34f, (row % 2) * 0.08f);
            GameObject go = Part(parent, "Sacos338", PrimitiveType.Capsule,
                pos + rot * local, new Vector3(0.58f, 0.34f, 0.42f),
                bag, row == 0 && i == 2);
            go.transform.rotation = rot * Quaternion.Euler(0f, 0f, 90f);
        }
    }

    private static readonly Dictionary<string, Material> tintMats =
        new Dictionary<string, Material>();

    // Cone verde neon da cena: escurece e achata uma vez (scan unico na
    // entrada da partida, nunca por frame). Nao mexe em bot/viewmodel.
    private static void FixConeFoliage()
    {
        Renderer[] renderers =
            FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        Material darkLeaf =
            NexusBootstrap.GetLitMaterial(new Color(0.16f, 0.30f, 0.14f));
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || r is SkinnedMeshRenderer) continue;
            if (r.GetComponentInParent<NexusBotAI>() != null) continue;
            if (r.GetComponentInParent<Camera>() != null) continue;
            Material mat = r.sharedMaterial;
            if (mat == null) continue;
            // 358: material da cena pode ser Standard (_Color),
            // nao URP Lit (_BaseColor); sem isso cone/bloco
            // escapava do scan (print 357).
            string colorProp = mat.HasProperty("_BaseColor")
                ? "_BaseColor"
                : mat.HasProperty("_Color") ? "_Color" : null;
            if (colorProp == null) continue;
            Color c = mat.GetColor(colorProp);
            // 357 print 356: cone verde continuava (verde da cena
            // abaixo do limiar antigo de 0.55).
            bool neonGreen = c.g > 0.32f && c.g > c.r * 1.55f &&
                             c.g > c.b * 1.55f;
            Bounds b = r.bounds;
            // 347: predio bege chapado / vermelho saturado da cena
            // ganham tom sobrio variado (material renomeado = 1x so).
            if (b.size.y > 3f)
            {
                bool beige = c.r > 0.45f && c.r >= c.g && c.g > c.b &&
                             c.r - c.b < 0.35f;
                bool hotRed = c.r > 0.55f && c.r > c.g * 2f;
                if (beige || hotRed)
                {
                    int h = Mathf.Abs(Mathf.RoundToInt(
                        b.center.x * 3f + b.center.z * 7f)) % 3;
                    Color tint = hotRed
                        ? new Color(0.52f, 0.30f, 0.24f)
                        : h == 0 ? new Color(0.62f, 0.56f, 0.47f)
                        : h == 1 ? new Color(0.52f, 0.55f, 0.56f)
                                 : new Color(0.66f, 0.52f, 0.42f);
                    // 357 FPS: clone cacheado por material+tom, sem
                    // MPB por renderer (MPB quebra o SRP batcher =
                    // draw call a mais por predio a 37 FPS) e sem
                    // perder a textura da fachada.
                    string key = mat.name + "|" + tint;
                    Material shared;
                    if (!tintMats.TryGetValue(key, out shared) ||
                        shared == null)
                    {
                        shared = new Material(mat);
                        shared.name = mat.name + "_358";
                        if (shared.HasProperty(colorProp))
                            shared.SetColor(colorProp, tint);
                        tintMats[key] = shared;
                    }
                    r.sharedMaterial = shared;
                }
            }
            bool coneLike = b.size.y > 0.9f &&
                            b.size.y > Mathf.Max(b.size.x, b.size.z) * 1.15f;
            if (!neonGreen || !coneLike) continue;
            if (darkLeaf != null && mat == darkLeaf) continue;
            if (darkLeaf != null) r.sharedMaterial = darkLeaf;
            Vector3 scale = r.transform.localScale;
            r.transform.localScale = new Vector3(scale.x * 1.7f,
                scale.y * 0.72f, scale.z * 1.7f);
        }
    }

    // 348 SALTO REAL (print 347: caixas laranja/marrom chapadas
    // dominando o mapa = "mesma coisa"). Superficie grande sem
    // textura ganha textura gerada (concreto/madeira/metal
    // canelado) via MPB: material compartilhado intacto, 1 scan
    // na entrada da partida, zero custo por frame.
    private static Texture2D MakeTex(int kind)
    {
        const int n = 256;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        Color[] px = new Color[n * n];
        System.Random rng = new System.Random(348 + kind * 77);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float noise = (float)rng.NextDouble() * 0.16f - 0.08f;
            float v;
            if (kind == 0) // concreto com junta de painel
            {
                v = 0.62f + noise;
                if (x % 128 < 3 || y % 128 < 3) v *= 0.55f;
                if ((x * 7 + y * 13) % 997 < 6) v *= 0.7f;
                px[y * n + x] = new Color(v, v * 0.98f, v * 0.92f);
            }
            else if (kind == 1) // madeira: tabuas + veio
            {
                int plank = y / 42;
                float grain = Mathf.Sin((x + plank * 37) * 0.55f) * 0.05f;
                v = 0.52f + noise + grain + (plank % 2) * 0.05f;
                if (y % 42 < 3) v *= 0.45f;
                px[y * n + x] = new Color(v, v * 0.74f, v * 0.50f);
            }
            else // metal canelado de container
            {
                float rib = Mathf.Abs(Mathf.Sin(x * Mathf.PI / 32f));
                v = 0.42f + rib * 0.30f + noise;
                if (y % 128 < 4) v *= 0.6f;
                px[y * n + x] = new Color(v * 0.92f, v * 0.97f, v);
            }
        }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.Apply(true);
        return tex;
    }

    private static Material[] flatMats;

    private static void DressFlatSurfaces()
    {
        // 357 FPS: 3 materiais texturizados COMPARTILHADOS no lugar
        // de MaterialPropertyBlock por renderer (MPB quebra o SRP
        // batcher; mapa inteiro virava draw call por caixa).
        if (flatMats == null || flatMats[0] == null)
        {
            Texture2D[] texs = { MakeTex(0), MakeTex(1), MakeTex(2) };
            Color[] tints =
            {
                new Color(0.92f, 0.90f, 0.86f), Color.white,
                new Color(0.55f, 0.42f, 0.34f)
            };
            flatMats = new Material[3];
            for (int k = 0; k < 3; k++)
            {
                Material m = NexusBootstrap.GetLitMaterial(tints[k]);
                if (m == null) continue;
                // Clone 1x: nao suja o cache de cor do bootstrap.
                m = new Material(m);
                m.name = "NEXUS_Flat357_" + k;
                if (m.HasProperty("_BaseMap"))
                {
                    m.SetTexture("_BaseMap", texs[k]);
                    m.SetTextureScale("_BaseMap",
                        new Vector2(2f, 2f));
                }
                flatMats[k] = m;
            }
        }
        Renderer[] renderers =
            FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || r is SkinnedMeshRenderer) continue;
            if (r.GetComponentInParent<NexusBotAI>() != null) continue;
            if (r.GetComponentInParent<Camera>() != null) continue;
            if (r.name.StartsWith("NEXUS_Free3D") ||
                r.name.StartsWith("NEXUS_Meshy") ||
                r.name.StartsWith("Rota") ||
                r.name.StartsWith("SiteMarker")) continue;
            Material mat = r.sharedMaterial;
            if (mat == null) continue;
            string colorProp = mat.HasProperty("_BaseColor")
                ? "_BaseColor"
                : mat.HasProperty("_Color") ? "_Color" : null;
            if (colorProp == null) continue;
            Color c = mat.GetColor(colorProp);
            // 358 print 357: bloco laranja/vermelho chapado
            // escapava por ter textura ou nome NEXUS_. Textura
            // com cor saturada quente tambem veste o material
            // texturizado sobrio; textura neutra fica.
            bool hotFlat = c.r > 0.55f && c.r > c.g * 1.45f &&
                           c.r > c.b * 1.8f;
            if (mat.HasProperty("_BaseMap") &&
                mat.GetTexture("_BaseMap") != null && !hotFlat)
                continue;
            Bounds b = r.bounds;
            float biggest = Mathf.Max(b.size.x,
                Mathf.Max(b.size.y, b.size.z));
            if (biggest < 0.7f || b.size.y < 0.3f) continue;
            // Arvore/folhagem nao vira concreto.
            if (c.g > 0.32f && c.g > c.r * 1.55f &&
                c.g > c.b * 1.55f) continue;
            int kind = c.r > c.g * 1.35f && c.r > c.b * 1.6f ? 2
                : c.r > c.b * 1.5f && b.size.y < 2.2f ? 1 : 0;
            if (flatMats[kind] != null)
                r.sharedMaterial = flatMats[kind];
            // 357 FPS: decor pequeno nao projeta sombra (custo no
            // passe de sombra sem ganho visual no celular).
            if (biggest < 2.2f)
                r.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private void SiteMarker(Vector3 site, string letter, Color plate)
    {
        GameObject root = new GameObject("SiteMarker_" + letter);
        root.transform.position = site + Vector3.up * 3.4f;
        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Placa";
        board.transform.SetParent(root.transform, false);
        board.transform.localScale = new Vector3(1.15f, 1.15f, 0.06f);
        Collider boardCollider = board.GetComponent<Collider>();
        if (boardCollider != null) Destroy(boardCollider);
        Renderer boardRenderer = board.GetComponent<Renderer>();
        Material boardMaterial = NexusBootstrap.GetLitMaterial(plate);
        if (boardRenderer != null && boardMaterial != null)
            boardRenderer.sharedMaterial = boardMaterial;
        GameObject textGo = new GameObject("Letra");
        textGo.transform.SetParent(root.transform, false);
        textGo.transform.localPosition = new Vector3(0f, 0f, -0.06f);
        TextMesh text = textGo.AddComponent<TextMesh>();
        text.text = letter;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.characterSize = 0.5f;
        text.fontSize = 96;
        text.color = new Color(0.94f, 0.96f, 0.97f);
        siteMarkers.Add(root.transform);
    }

    private void RouteLane(Vector3 from, Vector3 to, Color color, string name)
    {
        Vector3 mid = (from + to) * 0.5f;
        if (Physics.Raycast(mid + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            mid.y = hit.point.y;
        Vector3 delta = to - from;
        delta.y = 0f;
        float length = delta.magnitude;
        if (length < 1f) return;
        GameObject lane = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lane.name = name;
        lane.transform.position = mid + Vector3.up * 0.03f;
        lane.transform.rotation = Quaternion.Euler(0f,
            Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg, 0f);
        lane.transform.localScale = new Vector3(0.4f, 0.02f, length);
        lane.isStatic = true;
        Collider laneCollider = lane.GetComponent<Collider>();
        if (laneCollider != null) Destroy(laneCollider);
        Renderer laneRenderer = lane.GetComponent<Renderer>();
        Material laneMaterial = NexusBootstrap.GetLitMaterial(color);
        if (laneRenderer != null && laneMaterial != null)
            laneRenderer.sharedMaterial = laneMaterial;
    }

    private void Cover(Vector3 pos, string name)
    {
        if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            pos.y = hit.point.y;
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos + Vector3.up * 0.55f;
        go.transform.localScale = new Vector3(1.8f, 1.1f, 0.7f);
        go.isStatic = true;
        Renderer r = go.GetComponent<Renderer>();
        Material m = NexusBootstrap.GetLitMaterial(new Color(0.42f, 0.44f, 0.40f));
        if (r != null && m != null) r.sharedMaterial = m;
    }
}
