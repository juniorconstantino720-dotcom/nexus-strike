using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Rodada 317 (Gilson: "jogo muito feio ainda em questao as
/// referencias" + pesquisar feedback FPS mobile lojas e aplicar).
/// Licoes do feedback pessoal (Standoff 2/COD Mobile): FPS estavel
/// vale mais que grafico pesado, silhueta inimiga legivel, centro da
/// tela limpo, mira/controle responsivos e leitura de mapa clara.
/// Camada visual aditiva, sem reescrever: golden hour (sol quente,
/// ceu/fog combinando), skyline de predios com janelas ao redor da
/// arena, ruas com faixas, props industriais extras, materiais mais
/// ricos, acento de time nos bots, bussola HUD discreta, vinheta
/// suave, luz quente no lobby e fill no viewmodel. Sem warmup
/// (tela preta 313), sem login/assinatura/vibracao/IP copiada.
/// </summary>
[DefaultExecutionOrder(33200)]
[DisallowMultipleComponent]
public sealed class NexusRound317 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private float nextScanAt;
    private Texture2D tex;
    private GUIStyle compassStyle;
    private Light lobbyLight;
    private bool dressed;
    private float baseFov = -1f;
    private int lastBotCount = -1;
    private float killMarkUntil;
    private Vector3 lastPlayerPos;
    private float strafeRoll;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound317>() == null)
        {
            GameObject go = new GameObject("NexusRound317");
            go.AddComponent<NexusRound317>();
        }
    }

    private void Start()
    {
        GoldenHour();
        BuildSkyline();
        BuildRoads();
        ExtraProps();
        CameraFill();
        dressed = true;
    }

    private void Update()
    {
        if (lobbyLight != null)
        {
            NexusLobbyCharacter lobby =
                FindAnyObjectByType<NexusLobbyCharacter>();
            bool shown = lobby != null && lobby.IsShown;
            lobbyLight.enabled = shown;
            if (shown)
                lobbyLight.intensity =
                    1.15f + 0.12f * Mathf.Sin(Time.unscaledTime * 1.7f);
        }
        GameplayFeel();
        if (!dressed || Time.unscaledTime < nextScanAt)
            return;
        nextScanAt = Time.unscaledTime + 3f;
        RichenMaterials();
        BotAccents();
    }

    // ---------- Luz / ceu / fog: fim de tarde legivel ----------
    private static void GoldenHour()
    {
        Shader sky = Shader.Find("Skybox/Procedural");
        if (sky != null)
        {
            Material mat = new Material(sky);
            mat.SetFloat("_SunSize", 0.055f);
            mat.SetFloat("_SunSizeConvergence", 5f);
            mat.SetFloat("_AtmosphereThickness", 1.05f);
            mat.SetFloat("_Exposure", 1.28f);
            mat.SetColor("_SkyTint", new Color(0.42f, 0.58f, 0.82f));
            mat.SetColor("_GroundColor", new Color(0.45f, 0.36f, 0.27f));
            RenderSettings.skybox = mat;
        }
        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null || l.type != LightType.Directional)
                continue;
            if (l.cullingMask != -1)
                continue;
            l.intensity = 2.85f;
            l.color = new Color(1f, 0.88f, 0.72f);
            l.shadowStrength = 0.68f;
            l.transform.rotation = Quaternion.Euler(42f, -52f, 0f);
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.60f, 0.70f, 0.86f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.56f, 0.47f);
        RenderSettings.ambientGroundColor = new Color(0.40f, 0.34f, 0.27f);
        RenderSettings.ambientIntensity = 1.12f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.82f, 0.76f, 0.68f);
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 175f;
        RenderSettings.reflectionIntensity = 0.85f;
        QualitySettings.pixelLightCount = 1; // 322 FPS
    }

    // ---------- Skyline: predios com janelas fora da arena ----------
    private static Material BuildingMaterial()
    {
        const int w = 128;
        const int h = 256;
        Texture2D facade = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float t = y / (float)(h - 1);
                Color c = Color.Lerp(
                    new Color(0.16f, 0.18f, 0.22f),
                    new Color(0.30f, 0.34f, 0.42f), t);
                int col = x / 16;
                int row = y / 20;
                bool inWin = x % 16 >= 4 && x % 16 <= 11
                    && y % 20 >= 6 && y % 20 <= 14;
                if (inWin)
                {
                    float hash = Mathf.Abs(Mathf.Sin(
                        (col * 37 + row * 91) * 12.9898f) * 43758.5453f) % 1f;
                    c = hash > 0.62f
                        ? new Color(0.95f, 0.72f, 0.38f)
                        : new Color(0.35f, 0.48f, 0.60f);
                }
                px[y * w + x] = c;
            }
        }
        facade.SetPixels(px);
        facade.Apply(false, true);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.mainTexture = facade;
        if (mat.HasProperty("_BaseMap"))
            mat.SetTexture("_BaseMap", facade);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.25f);
        return mat;
    }

    private static void BuildSkyline()
    {
        Material mat = BuildingMaterial();
        GameObject root = new GameObject("R317_Skyline");
        const int count = 40;
        for (int i = 0; i < count; i++)
        {
            float angle = i / (float)count * Mathf.PI * 2f;
            float hash = Mathf.Abs(Mathf.Sin(i * 78.233f) * 12543.2f) % 1f;
            float radius = 118f + hash * 26f;
            float height = 16f + hash * 30f;
            float width = 13f + (i % 5) * 2.4f;
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = "R317_Building";
            b.transform.SetParent(root.transform, false);
            b.transform.position = new Vector3(
                Mathf.Cos(angle) * radius, height * 0.5f - 1f,
                Mathf.Sin(angle) * radius);
            b.transform.rotation = Quaternion.Euler(
                0f, -angle * Mathf.Rad2Deg + 90f, 0f);
            b.transform.localScale = new Vector3(width, height, width);
            Collider col = b.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            MeshRenderer r = b.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    // ---------- Ruas: asfalto escuro + faixas amarelas ----------
    private static Material FlatMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        mat.color = color;
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.18f);
        return mat;
    }

    private static void Strip(Transform parent, Material mat,
        Vector3 pos, Vector3 scale, float yaw)
    {
        GameObject s = GameObject.CreatePrimitive(PrimitiveType.Cube);
        s.name = "R317_RoadStrip";
        s.transform.SetParent(parent, false);
        s.transform.position = pos;
        s.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        s.transform.localScale = scale;
        Collider col = s.GetComponent<Collider>();
        if (col != null)
            Destroy(col);
        MeshRenderer r = s.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = true;
    }

    private static void BuildRoads()
    {
        GameObject root = new GameObject("R317_Roads");
        Material asphalt = FlatMaterial(new Color(0.13f, 0.13f, 0.14f));
        Material paint = FlatMaterial(new Color(0.92f, 0.72f, 0.20f));
        Material white = FlatMaterial(new Color(0.85f, 0.86f, 0.84f));
        // Cruz de ruas principais + anel de leitura do mapa.
        Strip(root.transform, asphalt, new Vector3(0f, 0.02f, 0f),
            new Vector3(11f, 0.04f, 190f), 0f);
        Strip(root.transform, asphalt, new Vector3(0f, 0.021f, 0f),
            new Vector3(190f, 0.04f, 11f), 0f);
        for (int i = -8; i <= 8; i++)
        {
            if (i == 0)
                continue;
            Strip(root.transform, paint, new Vector3(0f, 0.045f, i * 11f),
                new Vector3(0.35f, 0.02f, 4.5f), 0f);
            Strip(root.transform, paint, new Vector3(i * 11f, 0.046f, 0f),
                new Vector3(4.5f, 0.02f, 0.35f), 0f);
        }
        // Bordas brancas das ruas.
        Strip(root.transform, white, new Vector3(-5.2f, 0.04f, 0f),
            new Vector3(0.3f, 0.02f, 190f), 0f);
        Strip(root.transform, white, new Vector3(5.2f, 0.04f, 0f),
            new Vector3(0.3f, 0.02f, 190f), 0f);
        Strip(root.transform, white, new Vector3(0f, 0.041f, -5.2f),
            new Vector3(190f, 0.02f, 0.3f), 0f);
        Strip(root.transform, white, new Vector3(0f, 0.042f, 5.2f),
            new Vector3(190f, 0.02f, 0.3f), 0f);
    }

    // ---------- Props extras (assets ja no repo) ----------
    private static void ExtraProps()
    {
        GameObject root = new GameObject("R317_Props");
        Place(root.transform, "Container", -44f, 58f, 15f, 2.6f);
        Place(root.transform, "Container", 46f, -56f, -10f, 2.6f);
        Place(root.transform, "Container", 58f, 44f, 80f, 2.6f);
        Place(root.transform, "Container", -58f, -42f, 95f, 2.6f);
        Place(root.transform, "OilTank", -64f, 64f, 0f, 5f);
        Place(root.transform, "OilTank", 66f, -64f, 0f, 5f);
        Place(root.transform, "Barrel", 24f, 24f, 0f, 0.95f);
        Place(root.transform, "Barrel", 25.2f, 23f, 40f, 0.95f);
        Place(root.transform, "Barrel", -24f, -24f, 0f, 0.95f);
        Place(root.transform, "WoodenBox", -20f, 38f, 20f, 1.2f);
        Place(root.transform, "WoodenBox", 20f, -38f, -15f, 1.2f);
        Place(root.transform, "RoadBlock", 12f, 52f, 0f, 1.1f);
        Place(root.transform, "RoadBlock", -12f, -52f, 0f, 1.1f);
        Place(root.transform, "Dumpster", 52f, 12f, 90f, 1.4f);
        Place(root.transform, "Generator", -52f, -12f, 90f, 1.6f);
    }

    private static void Place(Transform parent, string resource,
        float x, float z, float yaw, float targetHeight)
    {
        GameObject prefab =
            Resources.Load<GameObject>("NexusAssets/" + resource);
        if (prefab == null)
            return;
        GameObject wrapper = new GameObject("R317_" + resource);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.position = new Vector3(x, 0f, z);
        wrapper.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        GameObject model = Instantiate(prefab, wrapper.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Destroy(wrapper);
            return;
        }
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        float scale = targetHeight / Mathf.Max(0.01f, bounds.size.y);
        model.transform.localScale = Vector3.one * scale;
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        model.transform.position += wrapper.transform.position
            - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        BoxCollider collider = wrapper.AddComponent<BoxCollider>();
        collider.center = wrapper.transform.InverseTransformPoint(bounds.center);
        collider.size = bounds.size;
    }

    // ---------- Fill quente camera/viewmodel + luz lobby ----------
    private void CameraFill()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;
        GameObject fillObj = new GameObject("R317_ViewmodelFill");
        fillObj.transform.SetParent(cam.transform, false);
        fillObj.transform.localPosition = new Vector3(0.25f, 0.35f, 0.1f);
        Light fill = fillObj.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.color = new Color(1f, 0.90f, 0.78f);
        fill.intensity = 0.55f;
        fill.range = 3.2f;
        fill.shadows = LightShadows.None;

        GameObject lobbyObj = new GameObject("R317_LobbyWarm");
        lobbyObj.transform.SetParent(cam.transform, false);
        lobbyObj.transform.localPosition = new Vector3(-1.6f, 1.2f, 2.5f);
        lobbyLight = lobbyObj.AddComponent<Light>();
        lobbyLight.type = LightType.Point;
        lobbyLight.color = new Color(1f, 0.72f, 0.45f);
        lobbyLight.intensity = 1.15f;
        lobbyLight.range = 9f;
        lobbyLight.shadows = LightShadows.None;
        lobbyLight.cullingMask = 1 << 5;
        lobbyLight.enabled = false;
    }

    // ---------- Materiais mais ricos (sem trocar textura) ----------
    private static void RichenMaterials()
    {
        Renderer[] renderers =
            FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || r.gameObject.layer == 5)
                continue;
            if (r is ParticleSystemRenderer)
                continue;
            Material mat = r.sharedMaterial;
            if (mat == null || !mat.HasProperty("_Smoothness"))
                continue;
            r.GetPropertyBlock(block);
            block.SetFloat("_Smoothness", 0.38f);
            if (mat.HasProperty("_Metallic"))
                block.SetFloat("_Metallic", 0.08f);
            r.SetPropertyBlock(block);
        }
    }

    // ---------- Acento de time: silhueta legivel ----------
    private static void BotAccents()
    {
        NexusBotAI[] bots =
            FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            NexusBotAI bot = bots[i];
            if (bot == null)
                continue;
            if (bot.transform.Find("R317_TeamAccent") != null)
                continue;
            GameObject accent =
                GameObject.CreatePrimitive(PrimitiveType.Sphere);
            accent.name = "R317_TeamAccent";
            accent.transform.SetParent(bot.transform, false);
            accent.transform.localPosition = new Vector3(0.30f, 1.48f, 0f);
            accent.transform.localScale = Vector3.one * 0.11f;
            Collider col = accent.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            Color color = bot.TeamId == 0
                ? new Color(0.20f, 0.85f, 1f)
                : new Color(1f, 0.38f, 0.16f);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            if (shader != null)
            {
                Material mat = new Material(shader);
                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", color);
                mat.color = color;
                MeshRenderer r = accent.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }
    }

    // ---------- HUD: bussola discreta + vinheta suave ----------
    private void OnGUI()
    {
        NexusLobbyCharacter lobby =
            FindAnyObjectByType<NexusLobbyCharacter>();
        if ((lobby != null && lobby.IsShown) || FindAnyObjectByType<NexusAccountUI>() != null)
            return;
        Camera cam = Camera.main;
        if (cam == null)
            return;
        if (tex == null)
        {
            tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
        }
        DrawVignette();
        DrawCompass(cam.transform.eulerAngles.y);
        DrawKillMark();
    }

    private void DrawVignette()
    {
        Color prev = GUI.color;
        float w = Screen.width;
        float h = Screen.height;
        for (int i = 0; i < 6; i++)
        {
            float a = 0.055f * (1f - i / 6f);
            GUI.color = new Color(0.02f, 0.03f, 0.05f, a);
            float t = h * 0.018f;
            GUI.DrawTexture(new Rect(0f, i * t, w, t), tex);
            GUI.DrawTexture(new Rect(0f, h - (i + 1) * t, w, t), tex);
            GUI.DrawTexture(new Rect(i * t, 0f, t, h), tex);
            GUI.DrawTexture(new Rect(w - (i + 1) * t, 0f, t, h), tex);
        }
        GUI.color = prev;
    }

    private void DrawCompass(float yaw)
    {
        if (compassStyle == null)
        {
            compassStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(Screen.height * 0.024f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            compassStyle.normal.textColor = Color.white;
        }
        float w = Screen.width;
        float barW = w * 0.34f;
        float x0 = (w - barW) * 0.5f;
        float y = Screen.height * 0.012f;
        float barH = Screen.height * 0.042f;
        Color prev = GUI.color;
        GUI.color = new Color(0.03f, 0.05f, 0.08f, 0.42f);
        GUI.DrawTexture(new Rect(x0, y, barW, barH), tex);
        GUI.color = new Color(1f, 0.62f, 0.18f, 0.95f);
        GUI.DrawTexture(new Rect(w * 0.5f - 1.5f, y, 3f, barH), tex);
        string[] labels = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };
        for (int i = 0; i < 24; i++)
        {
            float heading = i * 15f;
            float delta = Mathf.DeltaAngle(yaw, heading);
            if (Mathf.Abs(delta) > 62f)
                continue;
            float x = w * 0.5f + delta / 62f * barW * 0.5f;
            if (i % 3 == 0)
            {
                GUI.color = Color.white;
                GUI.Label(new Rect(x - 22f, y, 44f, barH),
                    labels[i / 3], compassStyle);
            }
            else
            {
                GUI.color = new Color(1f, 1f, 1f, 0.55f);
                GUI.DrawTexture(
                    new Rect(x - 1f, y + barH * 0.62f, 2f, barH * 0.30f),
                    tex);
            }
        }
        GUI.color = prev;
    }

    // ---------- Gameplay: FOV sprint/ADS, tilt strafe, kill confirm ----------
    private void GameplayFeel()
    {
        FPSPlayerController player = FPSPlayerController.Instance;
        Camera cam = Camera.main;
        if (player == null || cam == null)
            return;
        NexusLobbyCharacter lobby =
            FindAnyObjectByType<NexusLobbyCharacter>();
        if (lobby != null && lobby.IsShown)
        {
            lastBotCount = -1;
            return;
        }
        if (baseFov < 0f)
        {
            baseFov = cam.fieldOfView;
            lastPlayerPos = player.transform.position;
        }
        float target = baseFov;
        if (player.IsSprinting && player.IsMoving)
            target = baseFov + 6f;
        else if (player.IsAiming && !player.IsScoped)
            target = baseFov - 9f;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, target,
            1f - Mathf.Exp(-8f * Time.deltaTime));
        Vector3 delta = player.transform.position - lastPlayerPos;
        lastPlayerPos = player.transform.position;
        float lateral = Time.deltaTime > 0f
            ? Vector3.Dot(delta, cam.transform.right) / Time.deltaTime
            : 0f;
        float targetRoll = Mathf.Clamp(-lateral * 0.55f, -2.4f, 2.4f);
        strafeRoll = Mathf.Lerp(strafeRoll, targetRoll,
            1f - Mathf.Exp(-10f * Time.deltaTime));
        Vector3 e = cam.transform.localEulerAngles;
        cam.transform.localRotation =
            Quaternion.Euler(e.x, e.y, strafeRoll);
        NexusBotAI[] bots =
            FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        int alive = 0;
        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] != null && bots[i].gameObject.activeInHierarchy)
                alive++;
        }
        if (lastBotCount >= 0 && alive < lastBotCount)
        {
            killMarkUntil = Time.unscaledTime + 0.45f;
            NexusGameAudio.PlayKill();
        }
        lastBotCount = alive;
    }

    private void DrawKillMark()
    {
        if (Time.unscaledTime > killMarkUntil || tex == null)
            return;
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;
        float r = Screen.height * 0.030f;
        float t = Mathf.Max(3f, Screen.height * 0.004f);
        Color prev = GUI.color;
        GUI.color = new Color(1f, 0.25f, 0.15f, 0.95f);
        for (int i = 0; i < 4; i++)
        {
            float sx = i % 2 == 0 ? -1f : 1f;
            float sy = i < 2 ? -1f : 1f;
            GUI.DrawTexture(new Rect(
                cx + sx * r - (sx < 0f ? r * 0.7f : 0f),
                cy + sy * r - t * 0.5f, r * 0.7f, t), tex);
            GUI.DrawTexture(new Rect(
                cx + sx * r - t * 0.5f,
                cy + sy * r - (sy < 0f ? r * 0.7f : 0f),
                t, r * 0.7f), tex);
        }
        GUI.color = prev;
    }
}
