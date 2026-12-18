using UnityEngine;

// Round 326: mudanca RADICAL visivel (pedido Gilson apos 325 "1%").
// Lobby: arte full-screen desenhada na GUI (atras da UI, na frente do 3D)
// + moldura/titulo por cima. Mapa: recoloracao total por categoria +
// containers coloridos grandes. HUD: cantos taticos + mira laranja.
// Armas: skin laranja/ciano no viewmodel. Sem login/assinatura/vibracao.
public sealed class NexusRound326 : MonoBehaviour
{
    private Texture2D lobbyArt;
    private Texture2D gradeArt;
    private GUIStyle bigTitle;
    private GUIStyle season;
    private bool inLobby;
    private float nextScan;
    private bool dressed;
    private Material orangeMat;
    private Material cyanMat;
    private Material darkMat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        GameObject go = new GameObject("NexusRound326");
        DontDestroyOnLoad(go);
        go.AddComponent<NexusRound326>();
    }

    private void Start()
    {
        lobbyArt = MakeLobbyArt();
        gradeArt = MakeGradeArt();
        orangeMat = Emissive(new Color(1f, 0.42f, 0.05f), 1.4f);
        cyanMat = Emissive(new Color(0.05f, 0.8f, 0.95f), 1.4f);
        darkMat = Emissive(new Color(0.08f, 0.1f, 0.14f), 0.2f);
    }

    private void Update()
    {
        NexusLobbyCharacter lobby = FindAnyObjectByType<NexusLobbyCharacter>();
        inLobby = lobby != null && lobby.IsShown;
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 2f;
        RecolorWorld();
        SkinViewmodel();
        if (!dressed) { dressed = true; BuildContainers(); }
        // Dia claro novo: ceu ciano, sol branco forte, fog clara.
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.55f, 0.78f, 0.92f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 150f;
        RenderSettings.ambientSkyColor = new Color(0.65f, 0.8f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.7f, 0.72f, 0.68f);
        RenderSettings.ambientGroundColor = new Color(0.35f, 0.34f, 0.3f);
        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i].type != LightType.Directional) continue;
            lights[i].color = new Color(1f, 0.96f, 0.88f);
            lights[i].intensity = 2.9f;
            lights[i].transform.rotation = Quaternion.Euler(52f, -38f, 0f);
        }
        Camera cam = Camera.main;
        if (cam != null) cam.backgroundColor = new Color(0.35f, 0.68f, 0.95f);
    }

    private void RecolorWorld()
    {
        Renderer[] rs = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || !r.enabled) continue;
            string n = r.gameObject.name;
            if (n.StartsWith("R326_")) continue;
            Vector3 p = r.transform.position;
            Color c = Color.white;
            bool tint = true;
            if (n.Contains("Ground") || n.Contains("Floor") || n.Contains("Asphalt") ||
                n.Contains("Street") || n.Contains("Road"))
                c = new Color(0.32f, 0.36f, 0.42f);
            else if (n.Contains("Tree") || n.Contains("Foliage") || n.Contains("Leaf"))
                c = new Color(0.25f, 0.85f, 0.35f);
            else if (n.Contains("Crate") || n.Contains("Box") || n.Contains("Container"))
                c = ((int)Mathf.Abs(p.x + p.z) % 2 == 0)
                    ? new Color(1f, 0.55f, 0.2f) : new Color(0.2f, 0.75f, 0.85f);
            else if (r.bounds.size.y > 6f && r.bounds.size.x > 3f)
            {
                // Predios: paleta nova branca/teal/areia por posicao.
                int k = Mathf.Abs((int)(p.x * 3f + p.z * 7f)) % 3;
                c = k == 0 ? new Color(1.15f, 1.12f, 1.05f)
                    : k == 1 ? new Color(0.55f, 0.95f, 1.05f)
                    : new Color(1.1f, 0.85f, 0.55f);
            }
            else tint = false;
            if (!tint) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }
    }

    private void SkinViewmodel()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Renderer[] rs = cam.GetComponentsInChildren<Renderer>(true);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        for (int i = 0; i < rs.Length; i++)
        {
            string n = rs[i].gameObject.name.ToLowerInvariant();
            if (n.Contains("hand") || n.Contains("glove") || n.Contains("arm")) continue;
            rs[i].GetPropertyBlock(block);
            block.SetColor("_BaseColor", new Color(1.2f, 0.62f, 0.28f));
            block.SetColor("_Color", new Color(1.2f, 0.62f, 0.28f));
            rs[i].SetPropertyBlock(block);
        }
    }

    private void BuildContainers()
    {
        GameObject root = new GameObject("R326_Containers");
        float[] xs = { -14f, -7f, 7f, 14f, -14f, 14f, -7f, 7f };
        float[] zs = { -10f, -14f, -14f, -10f, 10f, 14f, 14f, 10f };
        for (int i = 0; i < xs.Length; i++)
        {
            Material m = i % 2 == 0 ? orangeMat : cyanMat;
            Box(root, new Vector3(xs[i], 1.3f, zs[i]),
                new Vector3(6f, 2.6f, 2.4f), m, i * 22f);
            Box(root, new Vector3(xs[i], 3.9f, zs[i]),
                new Vector3(6f, 2.6f, 2.4f), i % 2 == 0 ? cyanMat : orangeMat, i * 22f);
            Box(root, new Vector3(xs[i], 5.35f, zs[i]),
                new Vector3(6.2f, 0.3f, 2.6f), darkMat, i * 22f);
        }
        // Torres de luz nos cantos.
        float[] cx = { -18f, 18f, -18f, 18f };
        float[] cz = { -18f, -18f, 18f, 18f };
        for (int i = 0; i < 4; i++)
        {
            Box(root, new Vector3(cx[i], 5f, cz[i]),
                new Vector3(0.35f, 10f, 0.35f), darkMat, 0f);
            Box(root, new Vector3(cx[i], 10.2f, cz[i]),
                new Vector3(1.6f, 0.5f, 0.5f), i % 2 == 0 ? orangeMat : cyanMat, 0f);
        }
    }

    private static void Box(GameObject root, Vector3 pos, Vector3 size,
        Material mat, float yaw)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "R326_Box";
        go.transform.SetParent(root.transform, false);
        go.transform.position = pos;
        go.transform.localScale = size;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) { r.sharedMaterial = mat; r.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off; }
    }

    private void OnGUI()
    {
        float w = Screen.width;
        float h = Screen.height;
        if (bigTitle == null)
        {
            bigTitle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(h * 0.075f), 28, 64),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            bigTitle.normal.textColor = Color.white;
            season = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(h * 0.032f), 13, 26),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            season.normal.textColor = new Color(1f, 0.75f, 0.3f);
        }
        Color prev = GUI.color;
        if (inLobby)
        {
            GUI.depth = 100; // atras da UI do lobby, na frente do 3D
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, 0f, w, h), lobbyArt,
                ScaleMode.StretchToFill);
            GUI.depth = -100; // moldura por cima de tudo
            GUI.color = new Color(1f, 0.42f, 0.05f, 1f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h * 0.018f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, h * 0.982f, w, h * 0.018f), Texture2D.whiteTexture);
            GUI.color = new Color(0.05f, 0.8f, 0.95f, 1f);
            GUI.DrawTexture(new Rect(0f, 0f, w * 0.008f, h), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w * 0.992f, 0f, w * 0.008f, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(w * 0.25f, h * 0.155f, w * 0.5f, h * 0.09f),
                "NEXUS STRIKE", bigTitle);
            GUI.Label(new Rect(w * 0.25f, h * 0.235f, w * 0.5f, h * 0.05f),
                "TEMPORADA 1  •  OPERAÇÕES TÁTICAS  •  5V5", season);
        }
        else
        {
            GUI.depth = 100;
            GUI.color = new Color(1f, 1f, 1f, 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), gradeArt,
                ScaleMode.StretchToFill);
            GUI.depth = -100;
            // Cantos taticos grandes.
            float len = w * 0.07f;
            float t = Mathf.Max(3f, h * 0.008f);
            GUI.color = new Color(1f, 0.42f, 0.05f, 0.95f);
            GUI.DrawTexture(new Rect(0f, 0f, len, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, 0f, t, len), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w - len, 0f, len, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w - t, 0f, t, len), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, h - t, len, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, h - len, t, len), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w - len, h - t, len, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w - t, h - len, t, len), Texture2D.whiteTexture);
            // Mira laranja grande.
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float gap = h * 0.022f;
            float arm = h * 0.045f;
            float mt = Mathf.Max(3f, h * 0.006f);
            GUI.DrawTexture(new Rect(cx - gap - arm, cy - mt * 0.5f, arm, mt),
                Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + gap, cy - mt * 0.5f, arm, mt),
                Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - mt * 0.5f, cy - gap - arm, mt, arm),
                Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - mt * 0.5f, cy + gap, mt, arm),
                Texture2D.whiteTexture);
            GUI.color = new Color(0.05f, 0.9f, 1f, 1f);
            GUI.DrawTexture(new Rect(cx - mt * 0.5f, cy - mt * 0.5f, mt, mt),
                Texture2D.whiteTexture);
        }
        GUI.color = prev;
        GUI.depth = 0;
    }

    private static Texture2D MakeLobbyArt()
    {
        const int W = 1024;
        const int H = 512;
        Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        System.Random rng = new System.Random(326);
        float[] heights = new float[48];
        for (int i = 0; i < heights.Length; i++)
            heights[i] = 0.25f + (float)rng.NextDouble() * 0.45f;
        for (int y = 0; y < H; y++)
        {
            float v = y / (float)H;
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W;
                Color c = Color.Lerp(new Color(0.02f, 0.05f, 0.18f),
                    new Color(0.05f, 0.55f, 0.85f), v);
                c = Color.Lerp(c, new Color(1f, 0.45f, 0.1f),
                    Mathf.Pow(1f - Mathf.Abs(v - 0.42f) * 2.2f, 3f) * 0.85f);
                float d = Vector2.Distance(new Vector2(u, v),
                    new Vector2(0.5f, 0.42f));
                if (d < 0.13f) c = new Color(1f, 0.85f, 0.45f);
                else if (d < 0.2f) c = Color.Lerp(new Color(1f, 0.6f, 0.2f), c, 0.5f);
                int b = Mathf.Clamp((int)(u * 48f), 0, 47);
                if (v < heights[b] * 0.62f)
                {
                    c = new Color(0.03f, 0.06f, 0.14f);
                    if ((x % 18) < 7 && (y % 22) < 9 && ((x * 7 + y * 13) % 5) < 2)
                        c = new Color(1f, 0.8f, 0.4f);
                }
                if (v < 0.14f)
                {
                    c = Color.Lerp(new Color(0.02f, 0.03f, 0.08f),
                        new Color(0.05f, 0.2f, 0.35f), v / 0.14f);
                    if (Mathf.Abs(u - 0.5f) < 0.004f + (0.14f - v) * 0.05f)
                        c = new Color(1f, 0.5f, 0.1f);
                }
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeGradeArt()
    {
        const int W = 64;
        const int H = 256;
        Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        for (int y = 0; y < H; y++)
        {
            float v = y / (float)H;
            Color c = Color.Lerp(new Color(1f, 0.45f, 0.1f, 0.16f),
                new Color(0.05f, 0.6f, 0.9f, 0.14f), v);
            if (v > 0.35f && v < 0.65f) c.a *= 0.25f;
            for (int x = 0; x < W; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return tex;
    }

    private static Material Emissive(Color color, float intensity)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
        }
        return m;
    }
}
