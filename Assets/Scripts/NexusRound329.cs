using UnityEngine;

/// <summary>
/// Rodada 329 - salto realista sem neon (328 "precisa melhorar em tudo"):
/// lobby com backdrop fotografico azul-acinzentado e sem personagem no
/// meio; mapa em luz do dia neutra com fachada de concreto/vidro,
/// asfalto com desgaste, containers/caixas/barreiras em cores reais
/// (oliva, ferrugem, concreto) com colisao; bots com faixa de time
/// discreta no peito; viewmodel metalico fosco; teto de particulas e
/// sombras curtas para FPS estavel. Base: awesome-gamedev-agent-skills
/// (game-visuals, level-design, fps-shooter, performance) + playlists
/// de FPS com IA adaptadas ao mobile. Sem login/assinatura/vibracao.
/// </summary>
[DefaultExecutionOrder(33800)]
[DisallowMultipleComponent]
public sealed class NexusRound329 : MonoBehaviour
{
    private float nextCheckAt;
    private bool worldDone;
    private Material backdropMat;
    private Material facadeMat;
    private Material asphaltMat;
    private Material containerMat;
    private Material woodMat;
    private Material concreteMat;
    private Material foliageMat;
    private Material teamBlueMat;
    private Material teamRustMat;
    private Texture2D vignetteTex;
    private bool inLobbyCached;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindAnyObjectByType<NexusRound329>() == null)
        {
            GameObject go = new GameObject("NexusRound329");
            go.AddComponent<NexusRound329>();
        }
    }

    private void Start()
    {
        backdropMat = UnlitMat(MakeLobbyBackdropTexture());
        facadeMat = LitMat(MakeFacadeTexture(), 0.04f, 0.28f, 2.5f);
        asphaltMat = LitMat(MakeAsphaltTexture(), 0f, 0.12f, 9f);
        containerMat = LitMat(MakeContainerTexture(), 0.35f, 0.4f, 1f);
        woodMat = PlainMat(new Color(0.45f, 0.34f, 0.22f), 0f, 0.35f);
        concreteMat = PlainMat(new Color(0.52f, 0.52f, 0.5f), 0f, 0.3f);
        foliageMat = PlainMat(new Color(0.16f, 0.28f, 0.15f), 0f, 0.25f);
        teamBlueMat = PlainMat(new Color(0.2f, 0.38f, 0.55f), 0.1f, 0.5f);
        teamRustMat = PlainMat(new Color(0.62f, 0.34f, 0.18f), 0.1f, 0.5f);
        vignetteTex = MakeVignetteTexture();
        if (Application.isMobilePlatform)
        {
            Application.targetFrameRate = 60;
            QualitySettings.pixelLightCount = 1;
            QualitySettings.shadowDistance = 24f;
            QualitySettings.lodBias = 0.8f;
            QualitySettings.antiAliasing = 0;
        }
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheckAt)
            return;
        nextCheckAt = Time.unscaledTime + 0.75f;
        NexusLobbyCharacter lobby = FindAnyObjectByType<NexusLobbyCharacter>();
        inLobbyCached = lobby != null && lobby.IsShown;
        if (inLobbyCached)
            DressLobby();
        if (!worldDone && FindAnyObjectByType<FPSPlayerController>() != null)
        {
            worldDone = true;
            RegradeWorld();
            BuildCover();
            CapParticles();
        }
        PolishBots();
        PolishViewmodel();
    }

    private void DressLobby()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null)
                continue;
            string n = t.name;
            if (n == "NEXUS_Lobby_Operator" || n == "NEXUS_Lobby_Pedestal" ||
                n == "NEXUS_Lobby_Floor_Shadow" || n == "Nexus320LobbyStage" ||
                n.StartsWith("LobbyRingSeg") || n.StartsWith("LobbyPost"))
            {
                if (t.gameObject.activeSelf)
                    t.gameObject.SetActive(false);
            }
            else if (n == "R307_LobbyBackdrop")
            {
                MeshRenderer r = t.GetComponent<MeshRenderer>();
                if (r != null && r.sharedMaterial != backdropMat)
                    r.sharedMaterial = backdropMat;
            }
        }
        Camera cam = Camera.main;
        if (cam != null)
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.13f, 1f);
    }

    private void RegradeWorld()
    {
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            Material sky = new Material(skyShader);
            sky.SetColor("_SkyTint", new Color(0.42f, 0.58f, 0.78f));
            sky.SetColor("_GroundColor", new Color(0.4f, 0.38f, 0.34f));
            sky.SetFloat("_AtmosphereThickness", 0.75f);
            sky.SetFloat("_Exposure", 1.05f);
            sky.SetFloat("_SunSize", 0.025f);
            RenderSettings.skybox = sky;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.62f, 0.68f, 0.74f);
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 180f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.5f, 0.58f, 0.7f);
        RenderSettings.ambientEquatorColor = new Color(0.52f, 0.5f, 0.46f);
        RenderSettings.ambientGroundColor = new Color(0.3f, 0.29f, 0.27f);
        RenderSettings.ambientIntensity = 0.95f;

        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null || l.type != LightType.Directional)
                continue;
            if (l.name.Contains("Lobby") || l.name.Contains("Rim") ||
                l.name.Contains("Fill") || l.name.Contains("Viewmodel"))
                continue;
            l.color = new Color(1f, 0.96f, 0.9f);
            l.intensity = 2.6f;
            l.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            l.shadowStrength = 0.8f;
        }

        MeshRenderer[] rs = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < rs.Length; i++)
        {
            MeshRenderer r = rs[i];
            if (r == null)
                continue;
            string n = r.gameObject.name;
            if (n.StartsWith("R317_Building") || n.StartsWith("R324_Skyline"))
                r.sharedMaterial = facadeMat;
            else if (n.Contains("Ground") || n.Contains("Floor") ||
                     n == "Plane" || n.Contains("Asphalt"))
                r.sharedMaterial = asphaltMat;
            else if (n.Contains("Container"))
                r.sharedMaterial = containerMat;
            else if (n.Contains("Crate") || n.Contains("Box"))
                r.sharedMaterial = woodMat;
            else if (n.Contains("Barrier") || n.Contains("Concrete"))
                r.sharedMaterial = concreteMat;
            else if (n.Contains("Tree") || n.Contains("Foliage") ||
                     n.Contains("Leaf"))
                r.sharedMaterial = foliageMat;
        }
    }

    // Cobertura tatica em cores reais, com colisao, fora do centro.
    private void BuildCover()
    {
        GameObject root = new GameObject("Nexus329Cover");
        Vector3[] spots = {
            new Vector3(-10f, 0f, 6f), new Vector3(10f, 0f, -6f),
            new Vector3(-6f, 0f, -11f), new Vector3(6f, 0f, 11f),
            new Vector3(-13f, 0f, -4f), new Vector3(13f, 0f, 4f),
            new Vector3(-4f, 0f, 13f), new Vector3(4f, 0f, -13f) };
        for (int i = 0; i < spots.Length; i++)
        {
            float yaw = (i % 2 == 0) ? 0f : 90f;
            if (i % 3 == 0)
            {
                // Container baixo empilhavel (altura de cobertura).
                Box(root, "R329_Container", spots[i] + Vector3.up * 0.65f,
                    new Vector3(3.4f, 1.3f, 1.4f), containerMat, yaw);
                Box(root, "R329_Crate", spots[i] + new Vector3(1.4f, 0.45f, 0.9f),
                    new Vector3(0.9f, 0.9f, 0.9f), woodMat, yaw + 18f);
            }
            else if (i % 3 == 1)
            {
                // Barreira de concreto + sacos de areia.
                Box(root, "R329_Barrier", spots[i] + Vector3.up * 0.5f,
                    new Vector3(3f, 1f, 0.5f), concreteMat, yaw);
                for (int s = -1; s <= 1; s++)
                {
                    GameObject bag = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    bag.name = "R329_Sandbag";
                    bag.transform.SetParent(root.transform, false);
                    Vector3 off = (yaw == 0f)
                        ? new Vector3(s * 0.85f, 1.12f, 0f)
                        : new Vector3(0f, 1.12f, s * 0.85f);
                    bag.transform.position = spots[i] + off;
                    bag.transform.rotation = Quaternion.Euler(0f, yaw, 90f);
                    bag.transform.localScale = new Vector3(0.42f, 0.5f, 0.42f);
                    MeshRenderer br = bag.GetComponent<MeshRenderer>();
                    if (br != null)
                        br.sharedMaterial = PlainMat(
                            new Color(0.48f, 0.42f, 0.3f), 0f, 0.2f);
                }
            }
            else
            {
                // Pilha de caixas de madeira.
                Box(root, "R329_Crate", spots[i] + Vector3.up * 0.5f,
                    new Vector3(1.1f, 1f, 1.1f), woodMat, yaw + 10f);
                Box(root, "R329_Crate", spots[i] + new Vector3(0.15f, 1.45f, -0.1f),
                    new Vector3(0.85f, 0.85f, 0.85f), woodMat, yaw - 14f);
                GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barrel.name = "R329_Barrel";
                barrel.transform.SetParent(root.transform, false);
                barrel.transform.position = spots[i] + new Vector3(1.3f, 0.5f, 0.4f);
                barrel.transform.localScale = new Vector3(0.62f, 0.5f, 0.62f);
                MeshRenderer mr = barrel.GetComponent<MeshRenderer>();
                if (mr != null)
                    mr.sharedMaterial = PlainMat(
                        new Color(0.3f, 0.36f, 0.3f), 0.3f, 0.45f);
            }
        }
        StaticBatchingUtility.Combine(root);
    }

    private void Box(GameObject root, string name, Vector3 pos, Vector3 size,
        Material mat, float yaw)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = name;
        b.transform.SetParent(root.transform, false);
        b.transform.position = pos;
        b.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        b.transform.localScale = size;
        MeshRenderer r = b.GetComponent<MeshRenderer>();
        if (r != null)
            r.sharedMaterial = mat;
    }

    private void CapParticles()
    {
        ParticleSystem[] ps = FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        for (int i = 0; i < ps.Length; i++)
        {
            if (ps[i] == null)
                continue;
            ParticleSystem.MainModule main = ps[i].main;
            if (main.maxParticles > 120)
                main.maxParticles = 120;
        }
    }

    // Faixa de time discreta no peito de cada bot (leitura sem neon).
    private void PolishBots()
    {
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] == null)
                continue;
            Transform bot = bots[i].transform;
            if (bot.Find("R329_TeamStripe") != null)
                continue;
            int team = NexusTeamMember.ResolveTeam(bot.gameObject);
            GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stripe.name = "R329_TeamStripe";
            stripe.transform.SetParent(bot, false);
            stripe.transform.localPosition = new Vector3(0f, 1.32f, 0.24f);
            stripe.transform.localScale = new Vector3(0.36f, 0.08f, 0.04f);
            Collider c = stripe.GetComponent<Collider>();
            if (c != null)
                Destroy(c);
            MeshRenderer r = stripe.GetComponent<MeshRenderer>();
            if (r != null)
            {
                r.sharedMaterial = team == 0 ? teamBlueMat : teamRustMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }
    }

    private void PolishViewmodel()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;
        Renderer[] rs = cam.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || r is ParticleSystemRenderer)
                continue;
            Material m = r.sharedMaterial;
            if (m == null)
                continue;
            if (m.HasProperty("_Metallic"))
                m.SetFloat("_Metallic", 0.35f);
            if (m.HasProperty("_Smoothness"))
                m.SetFloat("_Smoothness", 0.5f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    private void OnGUI()
    {
        // 332: vinheta absorvida pelo NexusCanvasUI (Canvas/uGUI).
        return;
        if (!inLobbyCached || vignetteTex == null)
            return;
        Color old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.35f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), vignetteTex);
        GUI.color = old;
    }

    // ---------- Texturas geradas ----------
    private static Texture2D MakeLobbyBackdropTexture()
    {
        int w = 1024;
        int h = 512;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        System.Random rng = new System.Random(329);
        float[][] layers = new float[3][];
        for (int layer = 0; layer < 3; layer++)
        {
            layers[layer] = new float[w];
            int x = 0;
            while (x < w)
            {
                int bw = 50 + rng.Next(110);
                float bh = 0.2f + layer * 0.12f + (float)rng.NextDouble() * 0.18f;
                for (int i = x; i < Mathf.Min(w, x + bw); i++)
                    layers[layer][i] = bh;
                x += bw + 6;
            }
        }
        Color[] sil = {
            new Color(0.32f, 0.38f, 0.48f),
            new Color(0.16f, 0.2f, 0.3f),
            new Color(0.07f, 0.09f, 0.15f) };
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)h;
            Color sky = Color.Lerp(new Color(0.55f, 0.52f, 0.48f),
                new Color(0.1f, 0.16f, 0.28f), Mathf.Pow(v, 0.7f));
            for (int x = 0; x < w; x++)
            {
                Color c = sky;
                float u = x / (float)w;
                float dx = u - 0.66f;
                float dy = v - 0.36f;
                float d = Mathf.Sqrt(dx * dx * 4f + dy * dy);
                if (d < 0.16f)
                    c = Color.Lerp(new Color(0.78f, 0.72f, 0.62f), c,
                        0.35f + d / 0.16f * 0.65f);
                for (int layer = 0; layer < 3; layer++)
                {
                    if (v < layers[layer][x])
                    {
                        c = sil[layer];
                        int hash = ((x / 10) * 73856093) ^
                            ((y / 14) * 19349663) ^ (layer * 83492791);
                        if (x % 10 >= 3 && x % 10 <= 6 && y % 14 >= 4 &&
                            y % 14 <= 9 && (hash & 7) < 2)
                            c = new Color(0.75f, 0.66f, 0.48f);
                    }
                }
                if (v < 0.14f)
                    c = Color.Lerp(new Color(0.06f, 0.07f, 0.1f),
                        new Color(0.14f, 0.13f, 0.14f), v / 0.14f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private static Texture2D MakeFacadeTexture()
    {
        int s = 256;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        System.Random rng = new System.Random(41);
        bool[,] lit = new bool[8, 10];
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 10; j++)
                lit[i, j] = rng.NextDouble() < 0.08;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float n = 0.9f + ((x * 31 + y * 17) % 17) / 17f * 0.18f;
                Color c = new Color(0.56f * n, 0.53f * n, 0.48f * n);
                int cx = x / 32;
                int cy = Mathf.Min(9, y / 25);
                int lx = x % 32;
                int ly = y % 25;
                if (lx >= 7 && lx <= 24 && ly >= 6 && ly <= 18)
                    c = lit[cx, cy]
                        ? new Color(0.72f, 0.62f, 0.44f)
                        : new Color(0.16f, 0.24f, 0.34f);
                if (ly == 0 || lx == 0)
                    c *= 0.78f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    private static Texture2D MakeAsphaltTexture()
    {
        int s = 256;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        System.Random rng = new System.Random(19);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float n = 0.82f + (float)rng.NextDouble() * 0.36f;
                Color c = new Color(0.27f * n, 0.27f * n, 0.29f * n);
                if ((x + y * 3) % 97 == 0)
                    c *= 0.65f;
                if (x % 128 == 0 || y % 128 == 0)
                    c *= 0.8f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    private static Texture2D MakeContainerTexture()
    {
        int s = 256;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        System.Random rng = new System.Random(23);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float rib = 0.82f + Mathf.Abs(Mathf.Sin(x / 256f * Mathf.PI * 12f)) * 0.3f;
                float rust = (float)rng.NextDouble() < 0.04f ? 0.75f : 1f;
                Color c = new Color(0.36f * rib * rust, 0.4f * rib,
                    0.34f * rib);
                if (y < 10 || y > s - 11)
                    c *= 0.7f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    private static Texture2D MakeVignetteTexture()
    {
        int s = 256;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = x / (float)s - 0.5f;
                float dy = y / (float)s - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float a = Mathf.Clamp01((d - 0.6f) / 0.4f) * 0.45f;
                tex.SetPixel(x, y, new Color(0f, 0f, 0.02f, a));
            }
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    // ---------- Materiais ----------
    private static Material UnlitMat(Texture2D tex)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("Unlit/Texture");
        if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
        Material m = new Material(s);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        SetMatColor(m, Color.white);
        return m;
    }

    private static Material LitMat(Texture2D tex, float metallic,
        float smoothness, float tiling)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (tex != null)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            m.mainTextureScale = new Vector2(tiling, tiling);
        }
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        SetMatColor(m, Color.white);
        return m;
    }

    private static Material PlainMat(Color color, float metallic, float smoothness)
    {
        Material m = LitMat(null, metallic, smoothness, 1f);
        SetMatColor(m, color);
        return m;
    }

    private static void SetMatColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }
}
