using UnityEngine;

/// <summary>
/// Rodada 324 - salto visual real (pedido do Gilson apos a 323 parecer
/// "o mesmo jogo"): lobby SEM personagem no meio, com backdrop
/// cinematografico novo (por-do-sol tatico, skyline em camadas, janelas
/// acesas, grade de hangar); mapa regraduado (ceu/fog/sol de fim de
/// tarde, predios com textura de fachada gerada, ruas com faixas,
/// praca central, sites A/B no chao, montanhas e skyline distante);
/// armas com material metalico + acento emissivo; HUD com moldura
/// tatica e vinheta; mecanica reajustada (velocidades, pulo, gravidade).
/// Base: awesome-gamedev-agent-skills (game-visuals, level-design,
/// game-ui-ux, fps-shooter, performance) + padroes das playlists de FPS
/// com IA adaptados ao mobile. Sem login/assinatura/vibracao alterados,
/// sem custo por frame (texturas geradas 1x, scans espacados).
/// </summary>
[DefaultExecutionOrder(33700)]
[DisallowMultipleComponent]
public sealed class NexusRound324 : MonoBehaviour
{
    private float nextCheckAt;
    private bool worldDone;
    private bool tuned;
    private Material backdropMat;
    private Material facadeMat;
    private Material asphaltMat;
    private Material accentCyan;
    private Material accentOrange;
    private Material darkMat;
    private Texture2D vignetteTex;
    private GUIStyle seasonStyle;
    private bool inLobbyCached;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindAnyObjectByType<NexusRound324>() == null)
        {
            GameObject go = new GameObject("NexusRound324");
            go.AddComponent<NexusRound324>();
        }
    }

    private void Start()
    {
        backdropMat = UnlitMat(MakeLobbyBackdropTexture());
        facadeMat = LitMat(MakeFacadeTexture(), 0.05f, 0.25f);
        asphaltMat = LitMat(MakeAsphaltTexture(), 0f, 0.15f);
        accentCyan = EmissiveMat(new Color(0.1f, 0.75f, 0.9f), 1.6f);
        accentOrange = EmissiveMat(new Color(1f, 0.45f, 0.08f), 1.6f);
        darkMat = LitMat(null, 0.1f, 0.3f);
        SetMatColor(darkMat, new Color(0.13f, 0.16f, 0.2f));
        vignetteTex = MakeVignetteTexture();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheckAt)
            return;
        nextCheckAt = Time.unscaledTime + 0.6f;

        NexusLobbyCharacter lobby = FindAnyObjectByType<NexusLobbyCharacter>();
        bool inLobby = lobby != null && lobby.IsShown;
        inLobbyCached = inLobby;
        if (inLobby)
            DressLobby();
        if (!worldDone && FindAnyObjectByType<FPSPlayerController>() != null)
        {
            worldDone = true;
            RegradeWorld();
            BuildMapDressing();
        }
        if (!tuned)
        {
            FPSPlayerController player = FindAnyObjectByType<FPSPlayerController>();
            if (player != null)
            {
                tuned = true;
                // Mecanica: resposta mais viva, padrao FPS mobile tatico.
                player.walkSpeed = 5.4f;
                player.sprintSpeed = 8.6f;
                player.silentWalkSpeed = 3.8f;
                player.crouchSpeed = 2.6f;
                player.jumpHeight = 1.35f;
                player.gravity = -22f;
            }
        }
        PolishViewmodel();
    }

    // ---------- Lobby: sem personagem, backdrop novo ----------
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
            cam.backgroundColor = new Color(0.03f, 0.05f, 0.11f, 1f);
    }

    // ---------- Mapa: regrade + dressing ----------
    private void RegradeWorld()
    {
        // Ceu procedural de fim de tarde + fog combinando com o horizonte.
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            Material sky = new Material(skyShader);
            sky.SetColor("_SkyTint", new Color(0.25f, 0.42f, 0.68f));
            sky.SetColor("_GroundColor", new Color(0.32f, 0.24f, 0.18f));
            sky.SetFloat("_AtmosphereThickness", 1.15f);
            sky.SetFloat("_Exposure", 1.15f);
            sky.SetFloat("_SunSize", 0.045f);
            RenderSettings.skybox = sky;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.62f, 0.52f, 0.44f);
        RenderSettings.fogStartDistance = 55f;
        RenderSettings.fogEndDistance = 165f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.78f);
        RenderSettings.ambientEquatorColor = new Color(0.58f, 0.5f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.3f, 0.26f, 0.22f);
        RenderSettings.ambientIntensity = 1.05f;

        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null || l.type != LightType.Directional)
                continue;
            if (l.name.Contains("Lobby") || l.name.Contains("Rim") ||
                l.name.Contains("Fill") || l.name.Contains("Viewmodel"))
                continue;
            l.color = new Color(1f, 0.82f, 0.62f);
            l.intensity = 2.7f;
            l.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            l.shadowStrength = 0.85f;
        }

        // Fachadas e chao com textura gerada (fim do bege chapado).
        MeshRenderer[] rs = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < rs.Length; i++)
        {
            MeshRenderer r = rs[i];
            if (r == null)
                continue;
            string n = r.gameObject.name;
            if (n.StartsWith("R317_Building"))
                r.sharedMaterial = facadeMat;
            else if (n.Contains("Ground") || n.Contains("Floor") ||
                     n == "Plane" || n.Contains("Asphalt"))
                r.sharedMaterial = asphaltMat;
        }
    }

    private void BuildMapDressing()
    {
        GameObject root = new GameObject("Nexus324Map");
        // Praca central: quad plano com anel emissivo (sem cilindro gigante).
        FlatQuad(root, "R324_Plaza", new Vector3(0f, 0.03f, 0f),
            new Vector2(14f, 14f), asphaltMat);
        RingStrips(root, 7f, accentOrange);
        // Sites A/B no chao.
        SitePad(root, new Vector3(-14f, 0.04f, 14f), accentCyan);
        SitePad(root, new Vector3(14f, 0.04f, -14f), accentOrange);
        // Faixas de rua em cruz.
        for (int i = -3; i <= 3; i++)
        {
            if (i == 0)
                continue;
            FlatQuad(root, "R324_LaneX", new Vector3(i * 6f, 0.035f, 0f),
                new Vector2(3.2f, 0.35f), accentOrange);
            FlatQuad(root, "R324_LaneZ", new Vector3(0f, 0.035f, i * 6f),
                new Vector2(0.35f, 3.2f), accentOrange);
        }
        // Skyline distante em 2 camadas + montanhas.
        System.Random rng = new System.Random(324);
        for (int i = 0; i < 36; i++)
        {
            float ang = i / 36f * Mathf.PI * 2f;
            float dist = 95f + (float)rng.NextDouble() * 25f;
            float h = 14f + (float)rng.NextDouble() * 26f;
            float w = 8f + (float)rng.NextDouble() * 10f;
            Box(root, "R324_Skyline",
                new Vector3(Mathf.Cos(ang) * dist, h * 0.5f - 1f, Mathf.Sin(ang) * dist),
                new Vector3(w, h, w), facadeMat, -ang * Mathf.Rad2Deg);
        }
        for (int i = 0; i < 10; i++)
        {
            float ang = i / 10f * Mathf.PI * 2f + 0.3f;
            GameObject m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            m.name = "R324_Mountain";
            m.transform.SetParent(root.transform, false);
            float dist = 150f;
            m.transform.position = new Vector3(
                Mathf.Cos(ang) * dist, 6f, Mathf.Sin(ang) * dist);
            m.transform.localScale = new Vector3(80f, 36f, 80f);
            StripCollider(m);
            MeshRenderer mr = m.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = darkMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }
        StaticBatchingUtility.Combine(root);
    }

    private void SitePad(GameObject root, Vector3 pos, Material accent)
    {
        FlatQuad(root, "R324_Site", pos, new Vector2(7f, 7f), darkMat);
        float e = 3.5f;
        FlatQuad(root, "R324_SiteEdge", pos + new Vector3(0f, 0.01f, e),
            new Vector2(7f, 0.3f), accent);
        FlatQuad(root, "R324_SiteEdge", pos + new Vector3(0f, 0.01f, -e),
            new Vector2(7f, 0.3f), accent);
        FlatQuad(root, "R324_SiteEdge", pos + new Vector3(e, 0.01f, 0f),
            new Vector2(0.3f, 7f), accent);
        FlatQuad(root, "R324_SiteEdge", pos + new Vector3(-e, 0.01f, 0f),
            new Vector2(0.3f, 7f), accent);
    }

    private void RingStrips(GameObject root, float radius, Material accent)
    {
        int seg = 24;
        for (int i = 0; i < seg; i++)
        {
            float ang = i / (float)seg * Mathf.PI * 2f;
            GameObject q = FlatQuad(root, "R324_Ring",
                new Vector3(Mathf.Cos(ang) * radius, 0.045f, Mathf.Sin(ang) * radius),
                new Vector2(1.7f, 0.28f), accent);
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
        }
    }

    private GameObject FlatQuad(GameObject root, string name, Vector3 pos,
        Vector2 size, Material mat)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        q.transform.SetParent(root.transform, false);
        q.transform.position = pos;
        q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        q.transform.localScale = new Vector3(size.x, size.y, 1f);
        StripCollider(q);
        MeshRenderer r = q.GetComponent<MeshRenderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        return q;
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
        StripCollider(b);
        MeshRenderer r = b.GetComponent<MeshRenderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    private static void StripCollider(GameObject go)
    {
        Collider c = go.GetComponent<Collider>();
        if (c != null)
            Destroy(c);
    }

    // ---------- Armas: material metalico + acento ----------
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
                m.SetFloat("_Metallic", 0.55f);
            if (m.HasProperty("_Smoothness"))
                m.SetFloat("_Smoothness", 0.45f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    // ---------- HUD/lobby: moldura tatica + vinheta ----------
    private void OnGUI()
    {
        bool inLobby = inLobbyCached;
        float w = Screen.width;
        float h = Screen.height;
        if (vignetteTex != null)
        {
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, inLobby ? 0.55f : 0.8f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), vignetteTex);
            GUI.color = old;
        }
        if (!inLobby)
            return;
        // Barras laterais + faixa inferior (sem cobrir botoes do centro).
        Color prev = GUI.color;
        GUI.color = new Color(1f, 0.45f, 0.08f, 0.9f);
        GUI.DrawTexture(new Rect(0f, 0f, 5f, h), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(w - 5f, 0f, 5f, h), Texture2D.whiteTexture);
        GUI.color = new Color(0.02f, 0.04f, 0.09f, 0.72f);
        GUI.DrawTexture(new Rect(0f, h - h * 0.055f, w, h * 0.055f),
            Texture2D.whiteTexture);
        GUI.color = prev;
        if (seasonStyle == null)
        {
            seasonStyle = new GUIStyle(GUI.skin.label);
            seasonStyle.alignment = TextAnchor.MiddleCenter;
            seasonStyle.fontStyle = FontStyle.Bold;
            seasonStyle.normal.textColor = new Color(1f, 0.72f, 0.35f);
        }
        seasonStyle.fontSize = Mathf.Max(12, (int)(h * 0.026f));
        GUI.Label(new Rect(0f, h - h * 0.055f, w, h * 0.055f),
            "TEMPORADA 1  •  OPERACOES TATICAS  •  5V5", seasonStyle);
    }

    // ---------- Texturas geradas ----------
    private static Texture2D MakeLobbyBackdropTexture()
    {
        int w = 1024;
        int h = 512;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        System.Random rng = new System.Random(77);
        // Predios: 3 camadas (x, largura, altura).
        float[][] layers = new float[3][];
        for (int layer = 0; layer < 3; layer++)
        {
            layers[layer] = new float[w];
            int x = 0;
            while (x < w)
            {
                int bw = 40 + rng.Next(90);
                float bh = (0.22f + layer * 0.13f) +
                    (float)rng.NextDouble() * 0.2f;
                for (int i = x; i < Mathf.Min(w, x + bw); i++)
                    layers[layer][i] = bh;
                x += bw + 4;
            }
        }
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)h;
            Color sky = Color.Lerp(new Color(0.98f, 0.45f, 0.16f),
                new Color(0.04f, 0.08f, 0.24f), Mathf.Pow(v, 0.75f));
            for (int x = 0; x < w; x++)
            {
                Color c = sky;
                float u = x / (float)w;
                // Sol baixo no centro-direita.
                float dx = u - 0.62f;
                float dy = v - 0.34f;
                float d = Mathf.Sqrt(dx * dx * 4f + dy * dy);
                if (d < 0.09f)
                    c = Color.Lerp(new Color(1f, 0.85f, 0.45f), c, d / 0.09f);
                else if (d < 0.3f)
                    c = Color.Lerp(new Color(1f, 0.55f, 0.2f), c,
                        0.35f + d / 0.3f * 0.65f);
                // Skyline em camadas.
                Color[] sil = {
                    new Color(0.16f, 0.18f, 0.3f),
                    new Color(0.09f, 0.11f, 0.2f),
                    new Color(0.04f, 0.05f, 0.1f) };
                for (int layer = 0; layer < 3; layer++)
                {
                    if (v < layers[layer][x])
                    {
                        c = sil[layer];
                        // Janelas acesas deterministicas.
                        int cellX = x / 9;
                        int cellY = y / 13;
                        int hash = (cellX * 73856093) ^ (cellY * 19349663) ^
                            (layer * 83492791);
                        if (x % 9 >= 3 && x % 9 <= 5 && y % 13 >= 4 &&
                            y % 13 <= 8 && (hash & 7) < 3)
                            c = new Color(1f, 0.78f, 0.4f);
                    }
                }
                // Chao do hangar com grade em perspectiva.
                if (v < 0.16f)
                {
                    c = Color.Lerp(new Color(0.05f, 0.06f, 0.1f),
                        new Color(0.12f, 0.1f, 0.12f), v / 0.16f);
                    float persp = 1f - v / 0.16f;
                    float line = Mathf.Abs(((u - 0.5f) * (2f + persp * 9f)) % 1f);
                    if (line < 0.03f || (y % 26) < 2)
                        c = new Color(0.1f, 0.55f, 0.7f);
                }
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
        System.Random rng = new System.Random(31);
        bool[,] lit = new bool[8, 10];
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 10; j++)
                lit[i, j] = rng.NextDouble() < 0.35;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float n = 0.92f + ((x * 31 + y * 17) % 13) / 13f * 0.14f;
                Color c = new Color(0.52f * n, 0.47f * n, 0.42f * n);
                int cx = x / 32;
                int cy = y / 25;
                int lx = x % 32;
                int ly = y % 25;
                if (lx >= 7 && lx <= 24 && ly >= 6 && ly <= 18)
                    c = lit[cx, Mathf.Min(9, cy)]
                        ? new Color(0.95f, 0.75f, 0.42f)
                        : new Color(0.16f, 0.28f, 0.42f);
                if (ly == 0)
                    c *= 0.75f;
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
        System.Random rng = new System.Random(9);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float n = 0.85f + (float)rng.NextDouble() * 0.3f;
                Color c = new Color(0.3f * n, 0.3f * n, 0.32f * n);
                if (x % 64 == 0 || y % 64 == 0)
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
                float a = Mathf.Clamp01((d - 0.55f) / 0.45f) * 0.5f;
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

    private static Material LitMat(Texture2D tex, float metallic, float smoothness)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (tex != null)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            m.mainTextureScale = new Vector2(3f, 3f);
        }
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        SetMatColor(m, Color.white);
        return m;
    }

    private static Material EmissiveMat(Color color, float intensity)
    {
        Material m = LitMat(null, 0f, 0.4f);
        SetMatColor(m, color * 0.35f);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor"))
            m.SetColor("_EmissionColor", color * intensity);
        return m;
    }

    private static void SetMatColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }
}
