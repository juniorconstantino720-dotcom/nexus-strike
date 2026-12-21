using System;
using System.Collections.Generic;
using GLTFast;
using UnityEngine;

// Marginal Zero - simulador de corrida de rua original, sem paywall.
// Mundo/HUD procedurais. Carros: modelos CC0 da Mint (1990s Tuner Coupe,
// Japanese Kei Car, 1970s Japanese Coupe, Green Sedan Car, 1960s British
// Roadster, GT Race Car) e Kenney Car Kit via Mint (Sport Hatchback),
// otimizados (textura difusa 1024, ORM 512, sem normal map) e carregados
// com glTFast a partir de Resources/Cars/*.txt (base64). Personagens
// rigados/animados CC0 do itch.io (kkyqr / Kayque Rotondo, pilotos de rally
// e pedestres) em Resources/People/*.txt. Creditos completos
// em docs/creditos-carros.md e na source. Nomes no jogo sao originais, sem
// logotipos/marcas licenciadas nem arte de filme/jogo.
public class MarginalBootstrap : MonoBehaviour
{
    private class CarSpec
    {
        public string Name; public int Cost; public float TopSpeed; public float Accel;
        public float Grip; public Color Paint; public float Length; public float Width;
        public float Height; public float Mass; public float FrontBias; public float Drift;
        public string Resource;
        public CarSpec(string n, int c, float top, float acc, float grip, Color p,
            float len, float wid, float hei, float mass, float frontBias, float drift, string res)
        { Name = n; Cost = c; TopSpeed = top; Accel = acc; Grip = grip; Paint = p;
          Length = len; Width = wid; Height = hei; Mass = mass;
          FrontBias = frontBias; Drift = drift; Resource = res; }
    }

    // Garagem japonesa: tudo liberavel com creditos do jogo, sem paywall.
    private readonly CarSpec[] cars =
    {
        // Inicial estilo cupe japones anos 90 (referencia R34), azul com faixas prata.
        new CarSpec("Kaze Coupe 34",    0,     58f, 20f, 8.6f, new Color(0.10f,0.35f,0.95f), 4.60f, 1.86f, 1.36f, 1560f, 0.54f, 1.15f, "Cars/kaze-coupe-34"),
        new CarSpec("Vetor Hatch S",    4000,  46f, 15f, 8.5f, new Color(0.15f,0.75f,0.35f), 4.00f, 1.78f, 1.42f, 1080f, 0.60f, 0.85f, "Cars/vetor-hatch"),
        new CarSpec("Kubo Sedan Turbo", 9000,  54f, 18f, 8.2f, new Color(0.08f,0.45f,0.28f), 4.85f, 1.86f, 1.45f, 1520f, 0.57f, 0.95f, "Cars/kubo-sedan"),
        new CarSpec("Brisa Roadster",   16000, 52f, 19f, 8.8f, new Color(0.12f,0.55f,0.30f), 4.10f, 1.70f, 1.25f, 1020f, 0.50f, 1.10f, "Cars/brisa-roadster"),
        new CarSpec("Kubo Kei Van",     6000,  38f, 12f, 7.6f, new Color(0.55f,0.95f,0.85f), 3.40f, 1.48f, 1.85f,  900f, 0.58f, 0.70f, "Cars/kubo-kei"),
        new CarSpec("Rampa Drift GT",   30000, 64f, 23f, 7.4f, new Color(0.95f,0.45f,0.08f), 4.55f, 1.95f, 1.22f, 1280f, 0.48f, 1.45f, "Cars/rampa-drift-gt"),
        new CarSpec("Zero Coupe 70",    12000, 50f, 17f, 7.9f, new Color(0.92f,0.92f,0.94f), 4.30f, 1.72f, 1.32f, 1120f, 0.52f, 1.05f, "Cars/zero-coupe-70"),
        // Realistas CC0 novos (Mint): pintura PBR, sem marca licenciada.
        new CarSpec("Azul GT Realista", 22000, 62f, 22f, 8.7f, new Color(0.08f,0.30f,0.95f), 4.62f, 1.92f, 1.28f, 1450f, 0.50f, 1.25f, "Cars/azul-gt"),
        new CarSpec("Preto GT Realista",26000, 63f, 22f, 8.7f, new Color(0.05f,0.05f,0.07f), 4.62f, 1.92f, 1.28f, 1460f, 0.50f, 1.25f, "Cars/preto-gt"),
        new CarSpec("Gran Turismo MZ",  34000, 66f, 24f, 8.9f, new Color(0.55f,0.58f,0.62f), 4.78f, 1.94f, 1.32f, 1580f, 0.52f, 1.15f, "Cars/gran-turismo"),
        new CarSpec("Super 90 Realista",42000, 70f, 26f, 8.4f, new Color(0.85f,0.10f,0.10f), 4.55f, 1.98f, 1.18f, 1320f, 0.44f, 1.35f, "Cars/super-90"),
        new CarSpec("Hiper Eletrico MZ",60000, 76f, 30f, 9.2f, new Color(0.75f,0.78f,0.82f), 4.70f, 2.00f, 1.15f, 1650f, 0.50f, 1.05f, "Cars/hiper-eletrico"),
        // Realistas CC0 novos (Mint Red/White/Orange Sports Car), sem marca.
        new CarSpec("Vermelho GT MZ",   24000, 63f, 22f, 8.8f, new Color(0.85f,0.08f,0.08f), 4.60f, 1.94f, 1.26f, 1420f, 0.50f, 1.30f, "Cars/vermelho-gt"),
        new CarSpec("Branco GT MZ",     24000, 63f, 22f, 8.8f, new Color(0.94f,0.94f,0.96f), 4.60f, 1.94f, 1.26f, 1420f, 0.50f, 1.30f, "Cars/branco-gt"),
        new CarSpec("Laranja GT MZ",    28000, 65f, 23f, 8.6f, new Color(0.98f,0.42f,0.04f), 4.58f, 1.96f, 1.28f, 1400f, 0.48f, 1.40f, "Cars/laranja-gt"),
    };

    private Rigidbody rb;
    private Transform carRoot;
    private Renderer bodyRenderer;
    private Transform visualRoot;
    private GameObject proceduralVisual;
    private GameObject modelVisual;
    private GameObject stripesVisual;
    private BoxCollider carCollider;
    private readonly List<GltfImport> carImports = new List<GltfImport>();
    private int visualLoadToken;
    private float damage; // 0..1, impacto reduz desempenho ate reparar na garagem
    private float bodyPitch, bodyRoll;
    private int gear = 1;
    private float rpm01 = 0.18f;
    private Transform[] wheelPivots = new Transform[4];
    private Transform[] wheelMeshes = new Transform[4];
    private Camera cam;
    private Light sun;
    private readonly List<Transform> traffic = new List<Transform>();
    private readonly List<float> trafficDist = new List<float>();
    private readonly List<float> trafficSpeed = new List<float>();

    private float throttle, brake, steerInput, steerSmooth;
    private bool handbrake, nitroHeld;
    private bool touchGas, touchBrake, touchLeft, touchRight, touchHand, touchNitro;
    private int cameraMode; // 0 chase, 1 interna
    private bool garageOpen;
    private int selectedCar;
    private int credits;
    private int tuneEngine, tuneTires, tuneSuspension, tuneBrakes, tuneWeight, tuneNitro; // 0..5, so com creditos do jogo
    private bool touchClutch;
    private float clutchTimer, driftAngleDeg, driftCombo = 1f, driftGrace, driftEventTimer, driftEventScore;
    private AudioSource engineAudio, driftAudio;
    private TrailRenderer[] skidTrails = new TrailRenderer[2];
    private Vector2 garageScroll;
    private float nitro = 0.5f;
    private float driftScore, driftChain, distanceEarned;
    private float dayTime = 0.42f; // fim de tarde: luz quente de jogo de corrida
    private int checkpointIndex;
    private readonly Vector3[] checkpoints =
    {
        new Vector3(0f, 0f, 300f), new Vector3(300f, 0f, 300f), new Vector3(300f, 0f, 0f),
        new Vector3(300f, 0f, -300f), new Vector3(0f, 0f, -300f), new Vector3(-300f, 0f, -300f),
        new Vector3(-300f, 0f, 0f), new Vector3(-300f, 0f, 300f),
    };
    private Transform checkpointMarker;
    private Transform driverRoot, driverArmL, driverArmR, driverHead;
    private Light headlight;
    private GameObject underglow;
    private Light neonLight;
    private Transform worldRoot;
    private readonly Dictionary<string, GltfImport> gltfCache = new Dictionary<string, GltfImport>();
    private readonly HashSet<string> gltfLoading = new HashSet<string>();
    private readonly Dictionary<Material, Color> originalPaint = new Dictionary<Material, Color>();
    private Animation driverAnim;
    private readonly List<Animation> pedestrianAnims = new List<Animation>();
    private ParticleSystem driftSmoke;
    private int paintIndex;
    private bool neonOn = true;
    private readonly List<Transform> pedestrians = new List<Transform>();
    private readonly Color[] paintColors =
    {
        Color.white, new Color(0.15f,0.45f,1f), new Color(0.9f,0.12f,0.12f),
        new Color(0.1f,0.8f,0.35f), new Color(1f,0.55f,0.05f),
        new Color(0.65f,0.2f,0.95f), new Color(0.08f,0.08f,0.1f),
    };
    private GUIStyle titleStyle, hudStyle, smallStyle, buttonStyle;
    private bool menuOpen = true, pauseOpen, settingsOpen, mapOpen;
    private float steerSensitivity = 1f, cameraDistance = 1f;
    private int qualityLevel = 1, wheelStyle, rideHeight;
    private readonly List<Transform> opponents = new List<Transform>();
    private readonly List<float> opponentSpeed = new List<float>();
    private readonly List<int> opponentCheckpoint = new List<int>();
    private bool raceActive; private float raceTimer; private int raceCheckpoint;
    private readonly List<Renderer> trafficLightRed = new List<Renderer>();
    private readonly List<Renderer> trafficLightGreen = new List<Renderer>();
    private Transform wheelOverlayRoot;
    private readonly Transform[] overlayWheelPivots = new Transform[4];
    private readonly Transform[] overlayWheelMeshes = new Transform[4];
    private float fpsTimer, fpsAccum; private int fpsFrames; private float renderScale = 1f;
    private int nativeW, nativeH;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindFirstObjectByType<MarginalBootstrap>() != null) return;
        new GameObject("MarginalZero").AddComponent<MarginalBootstrap>();
    }

    private void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 2;
        QualitySettings.shadowDistance = 48f;
        QualitySettings.shadowResolution = ShadowResolution.Medium;
        QualitySettings.pixelLightCount = 1;
        QualitySettings.lodBias = 0.7f;
        RenderSettings.ambientIntensity = 0.72f;
        RenderSettings.reflectionIntensity = 1f;
        nativeW = Screen.width; nativeH = Screen.height;
        credits = PlayerPrefs.GetInt("MZ_CREDITS", 5000);
        selectedCar = Mathf.Clamp(PlayerPrefs.GetInt("MZ_CAR", 0), 0, cars.Length - 1);
        tuneEngine = PlayerPrefs.GetInt("MZ_TUNE_ENGINE", 0);
        tuneTires = PlayerPrefs.GetInt("MZ_TUNE_TIRES", 0);
        tuneSuspension = PlayerPrefs.GetInt("MZ_TUNE_SUSP", 0);
        tuneBrakes = PlayerPrefs.GetInt("MZ_TUNE_BRAKES", 0);
        tuneWeight = PlayerPrefs.GetInt("MZ_TUNE_WEIGHT", 0);
        tuneNitro = PlayerPrefs.GetInt("MZ_TUNE_NITRO", 0);
        paintIndex = PlayerPrefs.GetInt("MZ_PAINT", 0);
        neonOn = PlayerPrefs.GetInt("MZ_NEON", 1) == 1;
        steerSensitivity = PlayerPrefs.GetFloat("MZ_SENS", 1f);
        cameraDistance = PlayerPrefs.GetFloat("MZ_CAM_DIST", 1f);
        qualityLevel = PlayerPrefs.GetInt("MZ_QUALITY", 1);
        wheelStyle = PlayerPrefs.GetInt("MZ_WHEELS", 0);
        rideHeight = PlayerPrefs.GetInt("MZ_RIDE", 1);
        ApplyQuality();
        EnsureCameraAndSun();
        try { BuildWorld(); } catch (Exception e) { Debug.LogException(e); }
        try { BuildCar(); } catch (Exception e) { Debug.LogException(e); }
        try { BuildDriver(); } catch (Exception e) { Debug.LogException(e); }
        try { BuildTraffic(); } catch (Exception e) { Debug.LogException(e); }
        try { BuildOpponents(); } catch (Exception e) { Debug.LogException(e); }
        Time.timeScale = 0f; // lobby/menu inicial
        try { ApplyCarSpec(); } catch (Exception e) { Debug.LogException(e); }
    }

    private void ApplyQuality()
    {
        if (qualityLevel <= 0) { QualitySettings.antiAliasing = 0; QualitySettings.shadowDistance = 26f; QualitySettings.shadowResolution = ShadowResolution.Low; }
        else if (qualityLevel == 1) { QualitySettings.antiAliasing = 2; QualitySettings.shadowDistance = 38f; QualitySettings.shadowResolution = ShadowResolution.Medium; }
        else { QualitySettings.antiAliasing = 4; QualitySettings.shadowDistance = 55f; QualitySettings.shadowResolution = ShadowResolution.High; }
        QualitySettings.pixelLightCount = 1;
        PlayerPrefs.SetInt("MZ_QUALITY", qualityLevel); PlayerPrefs.Save();
    }

    private void EnsureCameraAndSun()
    {
        if (cam == null)
        {
            Camera existing = Camera.main;
            if (existing != null) cam = existing;
            else
            {
                GameObject camGo = new GameObject("Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.65f, 0.85f);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 650f;
            cam.transform.position = new Vector3(3f, 3.7f, -30f);
            cam.transform.rotation = Quaternion.LookRotation(
                new Vector3(0f, -0.18f, 1f), Vector3.up);
        }
        if (sun == null)
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
                if (lights[i].type == LightType.Directional) { sun = lights[i]; break; }
        }
        if (sun == null)
        {
            GameObject sunGo = new GameObject("Sol");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.color = new Color(1f, 0.82f, 0.62f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        }
    }

    private static Material standardTemplate;
    private static Transform worldRootStatic;
    private static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();
    private static readonly Texture2D[] facadeTextures = new Texture2D[3];

    private static Texture2D FacadeTexture(int variant = 0)
    {
        variant = Mathf.Clamp(variant, 0, 2);
        if (facadeTextures[variant] != null) return facadeTextures[variant];
        Texture2D facadeTexture;
        const int size = 256;
        facadeTexture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        System.Random rng = new System.Random(777 + variant * 131);
        Color wall = variant == 0 ? new Color(0.78f,0.76f,0.74f) : (variant == 1 ? new Color(0.62f,0.68f,0.76f) : new Color(0.76f,0.64f,0.54f));
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int cell = variant == 2 ? 64 : 32;
            int col = x / cell, row = y / cell;
            int lx = x % cell, ly = y % cell;
            bool window = lx >= cell / 5 && lx <= cell * 4 / 5 && ly >= cell / 4 && ly <= cell * 3 / 4;
            Color c = wall;
            if (window)
            {
                bool lit = ((col * 31 + row * 17 + variant * 7) % 5) == 0;
                c = lit ? new Color(1f, 0.78f, 0.42f) : new Color(0.16f, 0.24f, 0.34f);
                if (lx == cell / 5 || lx == cell * 4 / 5 || ly == cell / 4 || ly == cell * 3 / 4) c = new Color(0.30f,0.33f,0.38f);
            }
            if (ly == 0) c = new Color(0.55f,0.56f,0.58f);
            facadeTexture.SetPixel(x, y, c);
        }
        facadeTextures[variant] = facadeTexture;
        facadeTexture.Apply(true, true);
        facadeTexture.wrapMode = TextureWrapMode.Repeat;
        facadeTexture.filterMode = FilterMode.Bilinear;
        return facadeTexture;
    }

    private static Material Mat(Color c, float metallic = 0f, float smooth = 0.25f, float emission = 0f, bool facade = false, int facadeVariant = 0)
    {
        string key = c.r.ToString("F3") + "," + c.g.ToString("F3") + "," + c.b.ToString("F3") + "," +
            c.a.ToString("F3") + "|" + metallic + "|" + smooth + "|" + emission + "|" + facade + "|" + facadeVariant;
        Material cached;
        if (materialCache.TryGetValue(key, out cached) && cached != null) return cached;
        // Shader.Find("Standard") alone is stripped from the player when no
        // material/scene references it (empty generated scene) -> black/pink.
        // The build script ships a Standard material under Resources, which
        // forces the shader (and its keyword variants) into the build.
        if (standardTemplate == null)
            standardTemplate = Resources.Load<Material>("MarginalShaders/Standard");
        Material m;
        if (standardTemplate != null) m = new Material(standardTemplate);
        else
        {
            Shader sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Mobile/Diffuse");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Hidden/InternalErrorShader");
            m = new Material(sh);
        }
        m.color = c;
        if (c.a < 0.99f)
        {
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3000;
        }
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (emission > 0f && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
        }
        if (facade)
        {
            m.mainTexture = FacadeTexture(facadeVariant);
            m.mainTextureScale = new Vector2(2f, 3f);
        }
        materialCache[key] = m;
        return m;
    }

    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = false)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        if (parent != null) g.transform.SetParent(parent, false);
        else if (worldRootStatic != null) g.transform.SetParent(worldRootStatic, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Destroy(g.GetComponent<Collider>());
        return g;
    }

    private void BuildWorld()
    {
        worldRoot = new GameObject("Cidade").transform;
        worldRootStatic = worldRoot;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 520f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.48f, 0.58f);
        RenderSettings.ambientEquatorColor = new Color(0.48f, 0.40f, 0.34f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.20f, 0.18f);

        EnsureCameraAndSun();

        Material ground = Mat(new Color(0.16f, 0.28f, 0.16f));
        Material asphalt = Mat(new Color(0.09f, 0.09f, 0.11f), 0.05f, 0.55f);
        Material line = Mat(new Color(0.92f, 0.92f, 0.88f), 0f, 0.2f, 0.15f);
        Material sidewalk = Mat(new Color(0.58f, 0.56f, 0.54f), 0f, 0.4f);

        Box("Chao", null, new Vector3(0f, -0.55f, 0f), new Vector3(1100f, 1f, 1100f), ground, true);

        // Grade de ruas da cidade + marginal (anel externo largo).
        for (int i = -6; i <= 6; i++)
        {
            float p = i * 60f;
            Box("RuaX", null, new Vector3(p, 0.01f, 0f), new Vector3(18f, 0.04f, 840f), asphalt);
            Box("RuaZ", null, new Vector3(0f, 0.012f, p), new Vector3(840f, 0.04f, 18f), asphalt);
            Material edge = Mat(new Color(0.95f,0.78f,0.20f), 0f, 0.3f, 0.25f);
            Box("Borda", null, new Vector3(p - 8.2f, 0.045f, 0f), new Vector3(0.28f, 0.02f, 840f), edge);
            Box("Borda", null, new Vector3(p + 8.2f, 0.045f, 0f), new Vector3(0.28f, 0.02f, 840f), edge);
            Box("Borda", null, new Vector3(0f, 0.047f, p - 8.2f), new Vector3(840f, 0.02f, 0.28f), edge);
            Box("Borda", null, new Vector3(0f, 0.047f, p + 8.2f), new Vector3(840f, 0.02f, 0.28f), edge);
            Box("CalcadaRua", null, new Vector3(p - 10.6f, 0.06f, 0f), new Vector3(3.4f, 0.12f, 840f), sidewalk);
            Box("CalcadaRua", null, new Vector3(p + 10.6f, 0.06f, 0f), new Vector3(3.4f, 0.12f, 840f), sidewalk);
            Box("CalcadaRua", null, new Vector3(0f, 0.06f, p - 10.6f), new Vector3(840f, 0.12f, 3.4f), sidewalk);
            Box("CalcadaRua", null, new Vector3(0f, 0.06f, p + 10.6f), new Vector3(840f, 0.12f, 3.4f), sidewalk);
            // Linha continua por rua (antes eram centenas de faixas = draw calls).
            Box("Faixa", null, new Vector3(p, 0.05f, 0f), new Vector3(0.32f, 0.02f, 840f), line);
            Box("Faixa", null, new Vector3(0f, 0.052f, p), new Vector3(840f, 0.02f, 0.32f), line);
        }
        // Marginal: anel de alta velocidade em volta da cidade.
        Box("MarginalN", null, new Vector3(0f, 0.02f, 420f), new Vector3(880f, 0.05f, 22f), asphalt);
        Box("MarginalS", null, new Vector3(0f, 0.02f, -420f), new Vector3(880f, 0.05f, 22f), asphalt);
        Box("MarginalL", null, new Vector3(420f, 0.02f, 0f), new Vector3(22f, 0.05f, 880f), asphalt);
        Box("MarginalO", null, new Vector3(-420f, 0.02f, 0f), new Vector3(22f, 0.05f, 880f), asphalt);
        Material barrier = Mat(new Color(0.75f, 0.75f, 0.78f), 0.4f, 0.5f);
        Box("Mureta", null, new Vector3(0f, 0.5f, 432f), new Vector3(880f, 1f, 0.6f), barrier, true);
        Box("Mureta", null, new Vector3(0f, 0.5f, -432f), new Vector3(880f, 1f, 0.6f), barrier, true);
        Box("Mureta", null, new Vector3(432f, 0.5f, 0f), new Vector3(0.6f, 1f, 880f), barrier, true);
        Box("Mureta", null, new Vector3(-432f, 0.5f, 0f), new Vector3(0.6f, 1f, 880f), barrier, true);

        // Predios nos quarteiroes, com janelas emissivas simples.
        System.Random rng = new System.Random(12345);
        Color[] palette =
        {
            new Color(0.72f,0.66f,0.58f), new Color(0.48f,0.58f,0.72f),
            new Color(0.78f,0.62f,0.50f), new Color(0.42f,0.46f,0.54f),
            new Color(0.66f,0.52f,0.44f), new Color(0.52f,0.66f,0.60f),
            new Color(0.74f,0.70f,0.62f), new Color(0.56f,0.50f,0.66f),
        };
        Material[] buildingMats = new Material[palette.Length];
        for (int i = 0; i < palette.Length; i++)
            buildingMats[i] = Mat(palette[i], 0.05f, 0.35f, 0f, true, i % 3);
        Material[] awningMats =
        {
            Mat(new Color(0.85f,0.22f,0.16f), 0f, 0.5f, 0.25f),
            Mat(new Color(0.10f,0.55f,0.85f), 0f, 0.5f, 0.25f),
            Mat(new Color(0.12f,0.70f,0.38f), 0f, 0.5f, 0.25f),
            Mat(new Color(0.95f,0.62f,0.08f), 0f, 0.5f, 0.25f),
        };
        Material storeGlass = Mat(new Color(0.12f,0.22f,0.32f), 0.7f, 0.9f, 0.35f);
        Material roofMat = Mat(new Color(0.22f,0.23f,0.26f), 0.1f, 0.4f);
        for (int bx = -6; bx < 6; bx++)
        for (int bz = -6; bz < 6; bz++)
        {
            float cx = bx * 60f + 30f, cz = bz * 60f + 30f;
            Box("Calcada", null, new Vector3(cx, 0.03f, cz), new Vector3(44f, 0.06f, 44f), sidewalk);
            int count = 1 + rng.Next(2);
            for (int k = 0; k < count; k++)
            {
                float w = 10f + (float)rng.NextDouble() * 10f;
                float centerDist = Mathf.Sqrt(cx * cx + cz * cz);
                float h = (centerDist < 150f ? 26f : 12f) + (float)rng.NextDouble() * (centerDist < 150f ? 46f : 26f);
                float x = cx + (float)(rng.NextDouble() - 0.5) * 24f;
                float z = cz + (float)(rng.NextDouble() - 0.5) * 24f;
                Material bm = buildingMats[rng.Next(buildingMats.Length)];
                Box("Predio", null, new Vector3(x, h * 0.5f, z), new Vector3(w, h, w), bm, true);
                Box("Telhado", null, new Vector3(x, h + 0.25f, z),
                    new Vector3(w + 0.7f, 0.5f, w + 0.7f), roofMat);
                if (h > 20f)
                    Box("Anexo", null, new Vector3(x + w * 0.42f, h * 0.30f, z),
                        new Vector3(w * 0.55f, h * 0.60f, w * 0.8f), bm, true);
                if (rng.NextDouble() < 0.55)
                {
                    Box("Loja", null, new Vector3(x, 1.7f, z - w * 0.51f),
                        new Vector3(w * 0.82f, 3.4f, 0.25f), storeGlass);
                    Box("Toldo", null, new Vector3(x, 3.7f, z - w * 0.58f),
                        new Vector3(w * 0.88f, 0.28f, 1.5f), awningMats[rng.Next(awningMats.Length)]);
                    Box("LetreiroLoja", null, new Vector3(x, 4.6f, z - w * 0.53f),
                        new Vector3(w * 0.62f, 0.85f, 0.18f), awningMats[rng.Next(awningMats.Length)]);
                }
            }
        }

        // Faixas de pedestre nos cruzamentos centrais.
        for (int i = -2; i <= 2; i++)
        for (int k = 0; k < 5; k++)
        {
            Box("Travessia", null, new Vector3(i * 60f - 4f + k * 2f, 0.06f, 9f), new Vector3(1.1f, 0.02f, 3.6f), line);
            Box("Travessia", null, new Vector3(9f, 0.06f, i * 60f - 4f + k * 2f), new Vector3(3.6f, 0.02f, 1.1f), line);
        }
        // Postes e arvores ao longo das ruas principais.
        Material pole = Mat(new Color(0.25f, 0.25f, 0.28f), 0.6f, 0.5f);
        Material lamp = Mat(new Color(1f, 0.9f, 0.6f), 0f, 0.4f, 1.6f);
        Material trunk = Mat(new Color(0.32f, 0.22f, 0.14f));
        Material leaves = Mat(new Color(0.16f, 0.38f, 0.18f));
        for (int i = -7; i <= 7; i++)
        {
            float p = i * 55f;
            Box("Poste", null, new Vector3(8.5f, 3f, p), new Vector3(0.25f, 6f, 0.25f), pole, true);
            Box("Luz", null, new Vector3(8.5f, 6.1f, p), new Vector3(0.7f, 0.25f, 0.7f), lamp);
            Box("Poste", null, new Vector3(p, 3f, -8.5f), new Vector3(0.25f, 6f, 0.25f), pole, true);
            Box("Luz", null, new Vector3(p, 6.1f, -8.5f), new Vector3(0.7f, 0.25f, 0.7f), lamp);
            if (i % 2 == 0)
            {
                Box("Tronco", null, new Vector3(-9.5f, 1f, p + 12f), new Vector3(0.4f, 2f, 0.4f), trunk, true);
                GameObject copa = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                copa.name = "Copa";
                copa.transform.position = new Vector3(-9.5f, 3.4f, p + 12f);
                copa.transform.localScale = new Vector3(3.2f, 2.6f, 3.2f);
                copa.GetComponent<Renderer>().sharedMaterial = leaves;
                // Copa mantem SphereCollider: colisao em todos os objetos.
            }
        }

        // Posto/garagem de rua, outdoors e cones: cidade viva estilo CarX.
        Material shopWall = Mat(new Color(0.16f,0.18f,0.24f), 0.2f, 0.5f);
        Material shopGlow = Mat(new Color(1f,0.45f,0.05f), 0f, 0.4f, 1.8f);
        Box("GaragemMZ", null, new Vector3(24f, 3f, -38f), new Vector3(22f, 6f, 14f), shopWall, true);
        Box("LetreiroGaragem", null, new Vector3(24f, 6.6f, -38f), new Vector3(20f, 1.2f, 0.4f), shopGlow);
        Box("PostoCobertura", null, new Vector3(-28f, 5.2f, 42f), new Vector3(20f, 0.5f, 14f), shopGlow, true);
        for (int i = 0; i < 4; i++)
            Box("BombaPosto", null, new Vector3(-34f + i * 4f, 0.8f, 42f), new Vector3(0.8f, 1.6f, 0.6f), shopWall, true);
        Material coneMat = Mat(new Color(1f,0.35f,0.05f), 0f, 0.4f, 0.3f);
        for (int i = 0; i < 18; i++)
        {
            GameObject cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cone.name = "Cone";
            cone.transform.position = new Vector3(-45f + i * 5f, 0.45f, 95f + (i % 2) * 3f);
            cone.transform.localScale = new Vector3(0.55f, 0.9f, 0.55f);
            cone.GetComponent<Renderer>().sharedMaterial = coneMat;
        }
        // Pedestres procedurais nas calcadas.
        for (int i = 0; i < 14; i++)
        {
            Transform ped = BuildPerson(new Vector3(-52f + i * 8f, 0f, 10.5f + (i % 3) * 22f),
                new Color(0.2f + (i % 5) * 0.15f, 0.25f, 0.7f - (i % 4) * 0.12f), 0.92f);
            pedestrians.Add(ped);
            string[] pedModels =
            {
                "People/kenney-homem-a", "People/kenney-mulher-a",
                "People/kenney-homem-c", "People/kenney-mulher-c",
            };
            DressPerson(ped, pedModels[i % pedModels.Length], "walk", false);
        }

        BuildCityProps();
        // Marcador do proximo checkpoint da corrida de rua.
        checkpointMarker = new GameObject("Checkpoint").transform;
        Material ring = Mat(new Color(0.1f, 0.9f, 1f), 0f, 0.4f, 1.8f);
        Box("ArcoL", checkpointMarker, new Vector3(-6f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f), ring);
        Box("ArcoR", checkpointMarker, new Vector3(6f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f), ring);
        Box("ArcoTopo", checkpointMarker, new Vector3(0f, 6.2f, 0f), new Vector3(12.5f, 0.5f, 0.5f), ring);
        MoveCheckpoint();
        worldRootStatic = null;
        try { StaticBatchingUtility.Combine(worldRoot.gameObject); }
        catch (Exception e) { Debug.LogWarning("Marginal Zero: static batching " + e.Message); }
        EnsureCameraAndSun();
    }


    // Props/buildings Kenney CC0 (City/Roads/Racing Kit): cidade com cara
    // de jogo, nao so caixas. Carregamento assincrono com cache de import.
    private void PlaceProp(string resource, Vector3 pos, float yaw, float height, float length)
    {
        Transform root = new GameObject("Prop_" + resource).transform;
        root.SetParent(worldRoot, false);
        root.position = pos;
        root.rotation = Quaternion.Euler(0f, yaw, 0f);
        LoadModelInto(root, resource, height, length, null, holder =>
        {
            foreach (Renderer r in holder.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        });
        BoxCollider col = root.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, Mathf.Max(0.5f, height * 0.5f), 0f);
        col.size = new Vector3(Mathf.Max(1f, length * 0.55f), Mathf.Max(1f, height),
            Mathf.Max(1f, length * 0.55f));
    }

    private void BuildCityProps()
    {
        string[] buildings = { "Props/predio-a", "Props/predio-e", "Props/arranha-ceu" };
        for (int i = 0; i < 18; i++)
        {
            float x = -330f + (i % 6) * 132f + (i % 3) * 17f;
            float z = i < 6 ? 382f : (i < 12 ? -382f : (i % 2 == 0 ? 322f : -322f));
            if (i >= 12) { x = i % 2 == 0 ? 382f : -382f; z = -300f + (i - 12) * 120f; }
            PlaceProp(buildings[i % 3], new Vector3(x, 0f, z), (i * 37) % 360,
                i % 3 == 2 ? 58f : 30f + (i % 4) * 6f, 26f);
        }
        for (int i = 0; i < 16; i++)
        {
            float p = -315f + i * 42f;
            // Arvore Kenney saia cinza/gigante no video: fora. Verde procedural fica.
            PlaceProp("Props/poste-curvo", new Vector3(-8.8f, 0f, p + 18f), 90f, 7f, 0f);
            if (i % 2 == 0) PlaceProp("Props/floreira", new Vector3(9.5f, 0f, p + 8f), 0f, 1.1f, 0f);
            if (i % 3 == 0) PlaceProp("Props/placa-rua", new Vector3(-9.5f, 0f, p), 90f, 3.4f, 0f);
            if (i % 4 == 0) PlaceProp("Props/container-lixo", new Vector3(12f, 0f, p + 24f), i * 15f, 1.5f, 0f);
        }
        for (int i = 0; i < 12; i++)
        {
            PlaceProp("Props/cone", new Vector3(-30f + i * 5.5f, 0f, 88f + (i % 2) * 4f), 0f, 0.85f, 0f);
            if (i % 2 == 0) PlaceProp("Props/barreira", new Vector3(-36f + i * 7f, 0f, -88f), 0f, 1.05f, 0f);
        }
        PlaceProp("Props/box-garagem", new Vector3(38f, 0f, 58f), -35f, 7f, 0f);
        PlaceProp("Props/arquibancada", new Vector3(-52f, 0f, -64f), 145f, 9f, 0f);
        PlaceProp("Props/box-garagem", new Vector3(30f, 0f, -52f), 180f, 7f, 0f);
        PlaceProp("Props/arquibancada", new Vector3(0f, 0f, 338f), 180f, 10f, 0f);
        PlaceProp("Props/bandeira", new Vector3(-8f, 0f, 292f), 0f, 8f, 0f);
        PlaceProp("Props/bandeira", new Vector3(8f, 0f, 292f), 0f, 8f, 0f);
        // Semaforos nos cruzamentos centrais, alternando de verdade.
        Material poleMat = Mat(new Color(0.16f,0.17f,0.20f), 0.6f, 0.5f);
        for (int ix = -1; ix <= 1; ix++)
        for (int iz = -1; iz <= 1; iz++)
        {
            Vector3 basePos = new Vector3(ix * 120f + 8.5f, 0f, iz * 120f + 8.5f);
            Box("SemaforoPoste", null, basePos + Vector3.up * 2.6f,
                new Vector3(0.28f, 5.2f, 0.28f), poleMat, true);
            Box("SemaforoCaixa", null, basePos + Vector3.up * 5.5f,
                new Vector3(0.62f, 1.55f, 0.5f), poleMat);
            GameObject red = Box("SemaforoVermelho", null, basePos + new Vector3(0f, 5.95f, -0.28f),
                new Vector3(0.36f, 0.36f, 0.08f), Mat(new Color(0.35f,0.03f,0.03f), 0f, 0.4f, 0.2f));
            GameObject green = Box("SemaforoVerde", null, basePos + new Vector3(0f, 5.05f, -0.28f),
                new Vector3(0.36f, 0.36f, 0.08f), Mat(new Color(0.03f,0.35f,0.10f), 0f, 0.4f, 0.2f));
            trafficLightRed.Add(red.GetComponent<Renderer>());
            trafficLightGreen.Add(green.GetComponent<Renderer>());
        }
    }

    private void MoveCheckpoint()
    {
        Vector3 p = checkpoints[checkpointIndex % checkpoints.Length];
        checkpointMarker.position = p;
        Vector3 next = checkpoints[(checkpointIndex + 1) % checkpoints.Length];
        checkpointMarker.rotation = Quaternion.LookRotation(next - p, Vector3.up);
    }

    private void BuildCar()
    {
        carRoot = new GameObject("CarroJogador").transform;
        carRoot.position = new Vector3(3f, 0.6f, -20f);
        rb = carRoot.gameObject.AddComponent<Rigidbody>();
        carRoot.gameObject.AddComponent<DamageRelay>().Owner = this;
        rb.mass = 1200f;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 2.5f;
        rb.centerOfMass = new Vector3(0f, -0.25f, 0f);
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        carCollider = carRoot.gameObject.AddComponent<BoxCollider>();
        carCollider.size = new Vector3(1.85f, 0.75f, 4.4f);
        carCollider.center = new Vector3(0f, 0.15f, 0f);
        visualRoot = new GameObject("Visual").transform;
        visualRoot.SetParent(carRoot, false);
        proceduralVisual = new GameObject("ProceduralFallback");
        proceduralVisual.transform.SetParent(visualRoot, false);

        Material paint = Mat(cars[selectedCar].Paint, 0.55f, 0.85f);
        Material dark = Mat(new Color(0.06f, 0.06f, 0.08f), 0.3f, 0.6f);
        Material glass = Mat(new Color(0.10f, 0.16f, 0.22f), 0.8f, 0.95f);
        Material lightF = Mat(new Color(1f, 0.95f, 0.8f), 0f, 0.4f, 2f);
        Material lightR = Mat(new Color(0.9f, 0.08f, 0.08f), 0f, 0.4f, 1.6f);

        GameObject body = Box("Carroceria", proceduralVisual.transform, new Vector3(0f, 0.05f, 0f),
            new Vector3(1.82f, 0.55f, 4.35f), paint);
        bodyRenderer = body.GetComponent<Renderer>();
        Box("Capo", proceduralVisual.transform, new Vector3(0f, 0.30f, 1.45f), new Vector3(1.70f, 0.16f, 1.5f), paint);
        Box("Cabine", proceduralVisual.transform, new Vector3(0f, 0.55f, -0.25f), new Vector3(1.60f, 0.55f, 2.0f), glass);
        Box("Aerofolio", proceduralVisual.transform, new Vector3(0f, 0.62f, -2.05f), new Vector3(1.75f, 0.08f, 0.42f), dark);
        Box("SuporteAeroL", proceduralVisual.transform, new Vector3(-0.7f, 0.42f, -2.05f), new Vector3(0.08f, 0.35f, 0.3f), dark);
        Box("SuporteAeroR", proceduralVisual.transform, new Vector3(0.7f, 0.42f, -2.05f), new Vector3(0.08f, 0.35f, 0.3f), dark);
        Box("FarolL", proceduralVisual.transform, new Vector3(-0.62f, 0.18f, 2.19f), new Vector3(0.45f, 0.16f, 0.05f), lightF);
        Box("FarolR", proceduralVisual.transform, new Vector3(0.62f, 0.18f, 2.19f), new Vector3(0.45f, 0.16f, 0.05f), lightF);
        Box("Lanterna", proceduralVisual.transform, new Vector3(0f, 0.22f, -2.19f), new Vector3(1.5f, 0.14f, 0.05f), lightR);
        Box("Grade", proceduralVisual.transform, new Vector3(0f, -0.05f, 2.19f), new Vector3(1.1f, 0.28f, 0.05f), dark);

        Material tire = Mat(new Color(0.05f, 0.05f, 0.05f), 0f, 0.3f);
        Material rim = Mat(new Color(0.75f, 0.75f, 0.78f), 0.9f, 0.9f);
        Vector3[] wheelPos =
        {
            new Vector3(-0.88f, 0.02f, 1.45f), new Vector3(0.88f, 0.02f, 1.45f),
            new Vector3(-0.88f, 0.02f, -1.45f), new Vector3(0.88f, 0.02f, -1.45f),
        };
        for (int i = 0; i < 4; i++)
        {
            Transform pivot = new GameObject("RodaPivot" + i).transform;
            pivot.SetParent(proceduralVisual.transform, false);
            pivot.localPosition = wheelPos[i];
            GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "Roda" + i;
            wheel.transform.SetParent(pivot, false);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.transform.localScale = new Vector3(0.66f, 0.16f, 0.66f);
            wheel.GetComponent<Renderer>().sharedMaterial = tire;
            Destroy(wheel.GetComponent<Collider>());
            GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "Calota" + i;
            hub.transform.SetParent(pivot, false);
            hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            hub.transform.localScale = new Vector3(0.38f, 0.18f, 0.38f);
            hub.GetComponent<Renderer>().sharedMaterial = rim;
            Destroy(hub.GetComponent<Collider>());
            wheelPivots[i] = pivot;
            wheelMeshes[i] = wheel.transform;
        }
    }

    // Personagem procedural detalhado: piloto de rua com bone, jaqueta,
    // calca, tenis e animacao idle (respiracao + bracos). Sem copiar
    // personagem de outro jogo.
    private Transform BuildPerson(Vector3 pos, Color shirt, float scale)
    {
        Transform root = new GameObject("Pessoa").transform;
        root.position = pos;
        root.localScale = Vector3.one * scale;
        Material skin = Mat(new Color(0.72f,0.50f,0.36f), 0f, 0.45f);
        Material cloth = Mat(shirt, 0.05f, 0.55f);
        Material pants = Mat(new Color(0.08f,0.09f,0.14f), 0f, 0.6f);
        Material shoe = Mat(new Color(0.92f,0.92f,0.94f), 0f, 0.5f);
        Material dark = Mat(new Color(0.05f,0.05f,0.07f), 0f, 0.5f);
        Box("PernaL", root, new Vector3(-0.16f,0.45f,0f), new Vector3(0.22f,0.9f,0.26f), pants);
        Box("PernaR", root, new Vector3(0.16f,0.45f,0f), new Vector3(0.22f,0.9f,0.26f), pants);
        Box("TenisL", root, new Vector3(-0.16f,0.06f,0.08f), new Vector3(0.24f,0.12f,0.42f), shoe);
        Box("TenisR", root, new Vector3(0.16f,0.06f,0.08f), new Vector3(0.24f,0.12f,0.42f), shoe);
        Box("Jaqueta", root, new Vector3(0f,1.22f,0f), new Vector3(0.62f,0.72f,0.36f), cloth);
        Box("FaixaJaqueta", root, new Vector3(0f,1.05f,0.19f), new Vector3(0.64f,0.12f,0.03f),
            Mat(new Color(1f,0.45f,0.05f),0f,0.4f,0.5f));
        Transform armL = new GameObject("BracoL").transform; armL.SetParent(root,false);
        armL.localPosition = new Vector3(-0.40f,1.50f,0f);
        Box("BracoLMesh", armL, new Vector3(0f,-0.34f,0f), new Vector3(0.18f,0.68f,0.22f), cloth);
        Box("MaoL", armL, new Vector3(0f,-0.74f,0f), new Vector3(0.16f,0.16f,0.18f), skin);
        Transform armR = new GameObject("BracoR").transform; armR.SetParent(root,false);
        armR.localPosition = new Vector3(0.40f,1.50f,0f);
        Box("BracoRMesh", armR, new Vector3(0f,-0.34f,0f), new Vector3(0.18f,0.68f,0.22f), cloth);
        Box("MaoR", armR, new Vector3(0f,-0.74f,0f), new Vector3(0.16f,0.16f,0.18f), skin);
        Transform head = new GameObject("Cabeca").transform; head.SetParent(root,false);
        head.localPosition = new Vector3(0f,1.78f,0f);
        GameObject skull = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        skull.name = "Rosto"; skull.transform.SetParent(head,false);
        skull.transform.localScale = new Vector3(0.42f,0.50f,0.44f);
        skull.GetComponent<Renderer>().sharedMaterial = skin;
        Destroy(skull.GetComponent<Collider>());
        Box("Barba", head, new Vector3(0f,-0.16f,0.17f), new Vector3(0.34f,0.20f,0.12f), dark);
        Box("Bone", head, new Vector3(0f,0.22f,-0.02f), new Vector3(0.46f,0.16f,0.48f), dark);
        Box("AbaBone", head, new Vector3(0f,0.16f,0.34f), new Vector3(0.44f,0.05f,0.34f),
            Mat(new Color(1f,0.45f,0.05f),0f,0.45f));
        root.gameObject.AddComponent<CapsuleCollider>().height = 1.8f;
        root.GetComponent<CapsuleCollider>().center = new Vector3(0f,0.9f,0f);
        root.GetComponent<CapsuleCollider>().radius = 0.34f;
        return root;
    }

    private void BuildDriver()
    {
        driverRoot = BuildPerson(new Vector3(6.2f, 0f, -20f), new Color(0.07f,0.08f,0.12f), 1f);
        driverRoot.name = "PilotoMZ";
        driverRoot.rotation = Quaternion.Euler(0f, -55f, 0f);
        driverArmL = driverRoot.Find("BracoL");
        driverArmR = driverRoot.Find("BracoR");
        driverHead = driverRoot.Find("Cabeca");
        DressPerson(driverRoot, "People/piloto-mz", "parado", true);
        // Farol + neon sob o carro + fumaca de drift.
        GameObject hl = new GameObject("Farol");
        hl.transform.SetParent(carRoot, false);
        hl.transform.localPosition = new Vector3(0f, 0.55f, 2.2f);
        headlight = hl.AddComponent<Light>();
        headlight.type = LightType.Spot;
        headlight.spotAngle = 52f;
        headlight.range = 55f;
        headlight.intensity = 0f;
        headlight.color = new Color(1f, 0.94f, 0.78f);
        underglow = Box("Neon", carRoot, new Vector3(0f, -0.30f, 0f),
            new Vector3(1.9f, 0.02f, 4.4f),
            Mat(new Color(0.1f,0.75f,1f,0.26f), 0f, 0.3f, 1.4f));
        underglow.GetComponent<Renderer>().shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObject neonGo = new GameObject("NeonLuz");
        neonGo.transform.SetParent(carRoot, false);
        neonGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        neonLight = neonGo.AddComponent<Light>();
        neonLight.type = LightType.Point;
        neonLight.color = new Color(0.15f, 0.75f, 1f);
        neonLight.range = 5.5f;
        neonLight.intensity = 0f;
        underglow.SetActive(false);
        GameObject smokeGo = new GameObject("FumacaDrift");
        smokeGo.transform.SetParent(carRoot, false);
        smokeGo.transform.localPosition = new Vector3(0f, -0.15f, -1.6f);
        driftSmoke = smokeGo.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = driftSmoke.main;
        main.startLifetime = 0.9f; main.startSpeed = 1.6f;
        main.startSize = 0.85f; main.maxParticles = 90;
        main.startColor = new Color(0.85f,0.85f,0.88f,0.42f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule em = driftSmoke.emission;
        em.rateOverTime = 0f;
        ParticleSystem.ShapeModule shape = driftSmoke.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(1.5f, 0.2f, 0.5f);
        ParticleSystemRenderer psr = smokeGo.GetComponent<ParticleSystemRenderer>();
        psr.material = Mat(new Color(0.85f,0.85f,0.88f,0.42f));
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        BuildAudioAndSkids();
    }

    // Som gerado por codigo: motor (dente de serra + harmonico) e ruido de
    // pneu no drift. Sem arquivo de audio, sem licenca.
    private void BuildAudioAndSkids()
    {
        const int rate = 22050;
        float[] engineData = new float[rate];
        for (int i = 0; i < rate; i++)
        {
            float t = i / (float)rate;
            float saw = 2f * (t * 55f - Mathf.Floor(0.5f + t * 55f));
            engineData[i] = saw * 0.32f + Mathf.Sin(t * 55f * Mathf.PI * 4f) * 0.16f;
        }
        AudioClip engineClip = AudioClip.Create("MotorMZ", rate, 1, rate, false);
        engineClip.SetData(engineData, 0);
        engineAudio = carRoot.gameObject.AddComponent<AudioSource>();
        engineAudio.clip = engineClip; engineAudio.loop = true;
        engineAudio.volume = 0.0f; engineAudio.spatialBlend = 0f;
        engineAudio.Play();
        float[] noiseData = new float[rate];
        System.Random rng = new System.Random(42);
        float last = 0f;
        for (int i = 0; i < rate; i++)
        {
            float white = (float)rng.NextDouble() * 2f - 1f;
            last = last * 0.72f + white * 0.28f;
            noiseData[i] = last * 0.8f;
        }
        AudioClip noiseClip = AudioClip.Create("PneuMZ", rate, 1, rate, false);
        noiseClip.SetData(noiseData, 0);
        driftAudio = carRoot.gameObject.AddComponent<AudioSource>();
        driftAudio.clip = noiseClip; driftAudio.loop = true;
        driftAudio.volume = 0f; driftAudio.spatialBlend = 0f;
        driftAudio.Play();
        // Marcas de pneu: dois rastros nas rodas traseiras.
        Material skidMat = Mat(new Color(0.04f, 0.04f, 0.045f, 0.55f));
        for (int i = 0; i < 2; i++)
        {
            GameObject skidGo = new GameObject("MarcaPneu" + i);
            skidGo.transform.SetParent(carRoot, false);
            skidGo.transform.localPosition = new Vector3(i == 0 ? -0.82f : 0.82f, -0.27f, -1.45f);
            TrailRenderer trail = skidGo.AddComponent<TrailRenderer>();
            trail.time = 14f;
            trail.startWidth = 0.30f; trail.endWidth = 0.30f;
            trail.material = skidMat;
            trail.emitting = false;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skidTrails[i] = trail;
        }
    }

    private void BuildTraffic()
    {
        Color[] colors =
        {
            new Color(0.8f,0.8f,0.82f), new Color(0.2f,0.3f,0.7f),
            new Color(0.7f,0.15f,0.15f), new Color(0.15f,0.5f,0.3f),
            new Color(0.9f,0.7f,0.15f),
        };
        Material dark = Mat(new Color(0.08f, 0.08f, 0.10f), 0.3f, 0.6f);
        for (int i = 0; i < 10; i++)
        {
            Transform t = new GameObject("Trafego" + i).transform;
            Material paint = Mat(colors[i % colors.Length], 0.4f, 0.7f);
            GameObject trafBody = Box("Corpo", t, new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.6f, 4.3f), paint, true);
            trafBody.GetComponent<Collider>().isTrigger = true;
            Box("Cabine", t, new Vector3(0f, 0.95f, -0.2f), new Vector3(1.6f, 0.55f, 2f), dark);
            traffic.Add(t);
            string[] trafficModels = { "Cars/vermelho-gt", "Cars/taxi-mz", "Cars/patrulha-mz", "Cars/van-mz", "Cars/entrega-mz", "Cars/azul-gt" };
            Transform trafficRoot = t;
            LoadModelInto(trafficRoot, trafficModels[i % trafficModels.Length], 0f, 4.6f, null, holder =>
            {
                if (trafficRoot == null) return;
                foreach (Renderer r in trafficRoot.GetComponentsInChildren<Renderer>(true))
                    if (!r.transform.IsChildOf(holder.transform)) r.enabled = false;
            });
            trafficDist.Add(i * 140f);
            trafficSpeed.Add(11f + (i % 4) * 2.5f);
        }
    }



    private void BuildOpponents()
    {
        string[] models = { "Cars/vermelho-gt", "Cars/azul-gt", "Cars/laranja-gt", "Cars/branco-gt", "Cars/preto-gt" };
        for (int i = 0; i < 5; i++)
        {
            Transform t = new GameObject("Oponente" + i).transform;
            t.position = new Vector3(-6f + i * 3f, 0f, -34f - (i % 2) * 6f);
            GameObject body = Box("CorpoOponente", t, new Vector3(0f, 0.45f, 0f),
                new Vector3(1.85f, 0.62f, 4.5f),
                Mat(new Color(0.15f + i * 0.16f, 0.25f, 0.85f - i * 0.13f), 0.5f, 0.8f), true);
            body.GetComponent<Collider>().isTrigger = true;
            Transform root = t;
            LoadModelInto(root, models[i], 0f, 4.6f, null, holder =>
            {
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                    if (!r.transform.IsChildOf(holder.transform)) r.enabled = false;
            });
            opponents.Add(t);
            opponentSpeed.Add(21f + i * 1.7f);
            opponentCheckpoint.Add(0);
        }
    }

    private void StartRace()
    {
        raceActive = true; raceTimer = 0f; raceCheckpoint = 0;
        checkpointIndex = 0; MoveCheckpoint();
        ResetCar();
        for (int i = 0; i < opponents.Count; i++)
        {
            opponents[i].position = new Vector3(-6f + i * 3f, 0f, -6f - (i % 2) * 7f);
            opponents[i].rotation = Quaternion.identity;
            opponentCheckpoint[i] = 0;
        }
        menuOpen = false; pauseOpen = false; Time.timeScale = 1f;
    }

    private float RaceProgress(Vector3 pos, int cp)
    {
        Vector3 target = checkpoints[cp % checkpoints.Length];
        return cp * 1000f - Vector3.Distance(pos, target);
    }

    private int RacePosition()
    {
        float mine = RaceProgress(carRoot.position, raceCheckpoint);
        int pos = 1;
        for (int i = 0; i < opponents.Count; i++)
            if (RaceProgress(opponents[i].position, opponentCheckpoint[i]) > mine) pos++;
        return pos;
    }

    private void UpdateOpponents()
    {
        if (!raceActive) return;
        raceTimer += Time.deltaTime;
        for (int i = 0; i < opponents.Count; i++)
        {
            Transform t = opponents[i];
            Vector3 target = checkpoints[opponentCheckpoint[i] % checkpoints.Length];
            Vector3 to = target - t.position; to.y = 0f;
            if (to.magnitude < 16f)
            {
                opponentCheckpoint[i]++;
                if (opponentCheckpoint[i] >= checkpoints.Length)
                {
                    raceActive = false;
                    credits += 2500; SaveProgress();
                    return;
                }
                target = checkpoints[opponentCheckpoint[i] % checkpoints.Length];
                to = target - t.position; to.y = 0f;
            }
            Quaternion want = Quaternion.LookRotation(to.normalized, Vector3.up);
            t.rotation = Quaternion.Slerp(t.rotation, want, 1f - Mathf.Exp(-1.6f * Time.deltaTime));
            float rubber = Mathf.Clamp(Vector3.Distance(t.position, carRoot.position) * 0.012f, 0.82f, 1.18f);
            t.position += t.forward * opponentSpeed[i] * rubber * Time.deltaTime;
            t.position = new Vector3(t.position.x, 0f, t.position.z);
        }
    }

    // O shader glTF do glTFast perde as variantes com textura no player
    // (carro/personagem brancos no aparelho, textura colorida no arquivo).
    // Troca cada material do GLB por Standard com a MESMA textura/cor
    // originais: Standard ja vai forcado no build e mostra a textura.
    private readonly Dictionary<Material, Material> fixedMaterials = new Dictionary<Material, Material>();
    private void FixGltfMaterials(GameObject holder, bool isCar)
    {
        foreach (Renderer r in holder.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material src = mats[i];
                if (src == null) continue;
                Material fixedMat;
                if (!fixedMaterials.TryGetValue(src, out fixedMat) || fixedMat == null)
                {
                    // glTFast usa baseColorTexture/baseColorFactor (sem
                    // underscore). Procurar _BaseMap/_MainTex perdia a
                    // textura e o modelo saia branco no aparelho.
                    Texture tex = null;
                    string[] texProps = { "baseColorTexture", "diffuseTexture", "_BaseMap", "_MainTex" };
                    for (int tp = 0; tp < texProps.Length && tex == null; tp++)
                        if (src.HasProperty(texProps[tp])) tex = src.GetTexture(texProps[tp]);
                    Color col = Color.white;
                    string[] colProps = { "baseColorFactor", "diffuseFactor", "_BaseColor", "_Color" };
                    for (int cp = 0; cp < colProps.Length; cp++)
                        if (src.HasProperty(colProps[cp])) { col = src.GetColor(colProps[cp]); break; }
                    fixedMat = Mat(Color.white, isCar ? 0.18f : 0.02f, isCar ? 0.72f : 0.38f);
                    fixedMat = new Material(fixedMat);
                    fixedMat.mainTexture = tex;
                    fixedMat.color = col;
                    fixedMaterials[src] = fixedMat;
                }
                mats[i] = fixedMat;
            }
            r.sharedMaterials = mats;
        }
    }

    // GLB generico com cache de import: pessoas rigadas e carros do trafego
    // reaproveitam o mesmo import para varias instancias.
    private async void LoadModelInto(Transform parent, string resource, float targetHeight,
        float targetLength, string clip, Action<GameObject> onLoaded)
    {
        TextAsset asset = Resources.Load<TextAsset>(resource);
        if (asset == null || string.IsNullOrEmpty(asset.text)) return;
        GltfImport gltf;
        while (gltfLoading.Contains(resource) && !gltfCache.ContainsKey(resource))
            await System.Threading.Tasks.Task.Delay(60);
        if (!gltfCache.TryGetValue(resource, out gltf))
        {
            gltfLoading.Add(resource);
            byte[] bytes;
            try { bytes = Convert.FromBase64String(asset.text); }
            catch (Exception e) { gltfLoading.Remove(resource); Debug.LogWarning("MZ base64 " + resource + " " + e.Message); return; }
            gltf = new GltfImport();
            bool ok;
            try { ok = await gltf.Load(bytes, new Uri("https://marginalzero.local/" + resource + ".glb")); }
            catch (Exception e) { gltfLoading.Remove(resource); Debug.LogWarning("MZ GLB " + resource + " " + e.Message); return; }
            gltfLoading.Remove(resource);
            if (!ok) return;
            gltfCache[resource] = gltf;
        }
        if (parent == null) return;
        GameObject holder = new GameObject("Modelo_" + resource);
        holder.transform.SetParent(parent, false);
        bool inst;
        try { inst = await gltf.InstantiateMainSceneAsync(holder.transform); }
        catch (Exception e) { Debug.LogWarning("MZ instanciar " + resource + " " + e.Message); Destroy(holder); return; }
        if (!inst || parent == null) { Destroy(holder); return; }
        FixGltfMaterials(holder, resource.StartsWith("Cars/"));
        Renderer[] rends = holder.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) { Destroy(holder); return; }
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        float scale = 1f;
        if (targetHeight > 0f && b.size.y > 0.01f) scale = targetHeight / b.size.y;
        else if (targetLength > 0f && b.size.z > 0.01f) scale = targetLength / b.size.z;
        holder.transform.localScale = Vector3.one * scale;
        rends = holder.GetComponentsInChildren<Renderer>(true);
        b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        Vector3 localCenter = parent.InverseTransformPoint(b.center);
        holder.transform.localPosition = new Vector3(-localCenter.x,
            -(localCenter.y - b.size.y * 0.5f), -localCenter.z);
        foreach (Renderer r in rends)
        {
            SkinnedMeshRenderer smr = r as SkinnedMeshRenderer;
            if (smr != null)
            {
                smr.updateWhenOffscreen = true;
                smr.localBounds = new Bounds(Vector3.zero, new Vector3(3f, 3f, 3f));
            }
        }
        Animation anim = holder.GetComponentInChildren<Animation>(true);
        if (anim != null && !string.IsNullOrEmpty(clip))
        {
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            if (anim.GetClip(clip) != null)
            {
                anim.wrapMode = WrapMode.Loop;
                anim.Play(clip);
            }
        }
        if (onLoaded != null) onLoaded(holder);
    }

    private void DressPerson(Transform root, string resource, string clip, bool isDriver)
    {
        LoadModelInto(root, resource, 1.78f, 0f, clip, holder =>
        {
            if (root == null) return;
            // Esconde o procedural, mantem so o modelo rigado.
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.transform.IsChildOf(holder.transform)) r.enabled = false;
            }
            Animation anim = holder.GetComponentInChildren<Animation>(true);
            if (isDriver) driverAnim = anim;
            else if (anim != null) pedestrianAnims.Add(anim);
        });
    }

    private void ApplyCarSpec()
    {
        CarSpec s = cars[selectedCar];
        if (bodyRenderer != null)
            bodyRenderer.sharedMaterial = Mat(s.Paint, 0.55f, 0.85f);
        carRoot.localScale = Vector3.one;
        if (rb != null) rb.mass = s.Mass * (1f - tuneWeight * 0.045f);
        if (carCollider != null)
        {
            carCollider.size = new Vector3(s.Width, Mathf.Max(0.7f, s.Height * 0.62f), s.Length);
            carCollider.center = new Vector3(0f, s.Height * 0.31f - 0.31f, 0f);
        }
        PlayerPrefs.SetInt("MZ_CAR", selectedCar);
        PlayerPrefs.Save();
        ApplyCustomization();
        LoadCarVisual(selectedCar);
    }

    // Carrega o GLB CC0 do carro (base64 em Resources/Cars) com glTFast,
    // mesmo padrao do Nexus Strike. Fallback procedural se falhar.
    private async void LoadCarVisual(int index)
    {
        int token = ++visualLoadToken;
        if (modelVisual != null) { Destroy(modelVisual); modelVisual = null; }
        if (stripesVisual != null) { Destroy(stripesVisual); stripesVisual = null; }
        if (proceduralVisual != null) proceduralVisual.SetActive(true);
        CarSpec spec = cars[index];
        TextAsset asset = Resources.Load<TextAsset>(spec.Resource);
        if (asset == null || string.IsNullOrEmpty(asset.text)) return;
        byte[] bytes;
        try { bytes = Convert.FromBase64String(asset.text); }
        catch (Exception e)
        {
            Debug.LogWarning("Marginal Zero: base64 invalido " + spec.Resource + " " + e.Message);
            return;
        }
        GltfImport gltf = new GltfImport();
        bool ok;
        try { ok = await gltf.Load(bytes, new Uri("https://marginalzero.local/" + spec.Resource + ".glb")); }
        catch (Exception e)
        {
            Debug.LogWarning("Marginal Zero: GLB falhou " + spec.Resource + " " + e.Message);
            return;
        }
        if (!ok || token != visualLoadToken) return;
        carImports.Add(gltf);
        GameObject holder = new GameObject("Modelo_" + spec.Name);
        holder.transform.SetParent(visualRoot, false);
        try { ok = await gltf.InstantiateMainSceneAsync(holder.transform); }
        catch (Exception e)
        {
            Debug.LogWarning("Marginal Zero: GLB instanciar falhou " + spec.Resource + " " + e.Message);
            Destroy(holder);
            return;
        }
        if (!ok || token != visualLoadToken)
        {
            Destroy(holder);
            return;
        }
        FixGltfMaterials(holder, true);
        Renderer[] rends = holder.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) { Destroy(holder); return; }
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        Vector3 size = b.size;
        if (size.x < 0.01f || size.y < 0.01f || size.z < 0.01f) { Destroy(holder); return; }
        // Frente do modelo em +Z (conferido pela geometria: cabine/aerofolio em -Z).
        holder.transform.localScale = new Vector3(
            spec.Width / size.x, spec.Height / size.y, spec.Length / size.z);
        // Recalcula bounds ja escalado e assenta no chao (base em y=-0.31 local).
        rends = holder.GetComponentsInChildren<Renderer>(true);
        b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        Vector3 localCenter = visualRoot.InverseTransformPoint(b.center);
        holder.transform.localPosition = new Vector3(
            -localCenter.x, -0.31f - (localCenter.y - b.size.y * 0.5f), -localCenter.z);
        modelVisual = holder;
        ApplyPaint();
        ApplyCustomization();
        if (proceduralVisual != null) proceduralVisual.SetActive(false);
        // Sem faixas solidas sobre a textura: o GLB ja traz o detalhe.
    }

    // Faixas prata sobre o azul do inicial, inspiradas no estilo tuner anos 90
    // sem copiar logotipo nem a arte exata de filme nenhum.
    private void AddSilverStripes(CarSpec spec)
    {
        stripesVisual = new GameObject("FaixasPrata");
        stripesVisual.transform.SetParent(visualRoot, false);
        Material silver = Mat(new Color(0.82f, 0.85f, 0.90f), 0.85f, 0.9f);
        Material blue = Mat(new Color(0.05f, 0.25f, 0.85f), 0.7f, 0.9f);
        float top = spec.Height - 0.31f;
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 0.34f;
            Box("FaixaCapo", stripesVisual.transform, new Vector3(x, top * 0.62f, spec.Length * 0.30f),
                new Vector3(0.30f, 0.02f, spec.Length * 0.34f), silver);
            Box("FaixaTeto", stripesVisual.transform, new Vector3(x, top + 0.012f, -spec.Length * 0.05f),
                new Vector3(0.30f, 0.02f, spec.Length * 0.30f), silver);
            Box("FaixaTraseira", stripesVisual.transform, new Vector3(x, top * 0.78f, -spec.Length * 0.38f),
                new Vector3(0.30f, 0.02f, spec.Length * 0.18f), silver);
            Box("FaixaLateral", stripesVisual.transform, new Vector3(side * (spec.Width * 0.5f + 0.006f), 0.02f, 0f),
                new Vector3(0.015f, 0.16f, spec.Length * 0.72f), blue);
        }
    }

    private void ApplyPaint()
    {
        if (modelVisual == null) return;
        // paintIndex 0 = cor/textura original do modelo (nada de tingir tudo
        // de branco/cinza). Cores seguintes tingem suave sobre a textura.
        foreach (Renderer r in modelVisual.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material m in r.materials)
            {
                string prop = m.HasProperty("_Color") ? "_Color" :
                    (m.HasProperty("baseColorFactor") ? "baseColorFactor" : null);
                if (prop == null) continue;
                if (!originalPaint.ContainsKey(m)) originalPaint[m] = m.GetColor(prop);
                Color original = originalPaint[m];
                if (paintIndex <= 0) m.SetColor(prop, original);
                else
                {
                    Color tint = paintColors[Mathf.Clamp(paintIndex, 0, paintColors.Length - 1)];
                    m.SetColor(prop, Color.Lerp(original, tint, 0.82f));
                }
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.42f);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.78f);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.92f);
            }
        }
        PlayerPrefs.SetInt("MZ_PAINT", paintIndex);
        PlayerPrefs.Save();
    }


    private void ApplyCustomization()
    {
        if (visualRoot == null) return;
        float ride = (rideHeight - 1) * 0.09f;
        visualRoot.localPosition = new Vector3(0f, ride, 0f);
        if (wheelOverlayRoot != null) Destroy(wheelOverlayRoot.gameObject);
        wheelOverlayRoot = new GameObject("RodasCustom").transform;
        wheelOverlayRoot.SetParent(visualRoot, false);
        Color[] rimColors =
        {
            new Color(0.78f,0.80f,0.84f), new Color(0.06f,0.06f,0.08f),
            new Color(0.95f,0.62f,0.10f), new Color(0.90f,0.12f,0.18f),
        };
        Material rim = Mat(rimColors[Mathf.Clamp(wheelStyle, 0, 3)], 0.85f, 0.9f);
        Material tire = Mat(new Color(0.04f,0.04f,0.045f), 0f, 0.35f);
        CarSpec spec = cars[selectedCar];
        float wheelR = 0.34f + wheelStyle * 0.018f;
        Vector3[] pos =
        {
            new Vector3(-spec.Width * 0.50f, -0.31f + wheelR, spec.Length * 0.33f),
            new Vector3(spec.Width * 0.50f, -0.31f + wheelR, spec.Length * 0.33f),
            new Vector3(-spec.Width * 0.50f, -0.31f + wheelR, -spec.Length * 0.33f),
            new Vector3(spec.Width * 0.50f, -0.31f + wheelR, -spec.Length * 0.33f),
        };
        for (int i = 0; i < 4; i++)
        {
            Transform pivot = new GameObject("RodaCustomPivot" + i).transform;
            pivot.SetParent(wheelOverlayRoot, false);
            pivot.localPosition = pos[i];
            overlayWheelPivots[i] = pivot;
            GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "RodaCustom" + i;
            wheel.transform.SetParent(pivot, false);
            wheel.transform.localPosition = Vector3.zero;
            overlayWheelMeshes[i] = wheel.transform;
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.transform.localScale = new Vector3(wheelR * 2f, 0.13f, wheelR * 2f);
            wheel.GetComponent<Renderer>().sharedMaterial = tire;
            Destroy(wheel.GetComponent<Collider>());
            GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "AroCustom" + i;
            hub.transform.SetParent(pivot, false);
            hub.transform.localPosition = new Vector3(i % 2 == 0 ? -0.035f : 0.035f, 0f, 0f);
            hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            hub.transform.localScale = new Vector3(wheelR * 1.25f, 0.145f, wheelR * 1.25f);
            hub.GetComponent<Renderer>().sharedMaterial = rim;
            Destroy(hub.GetComponent<Collider>());
            Box("RaioRoda", pivot, new Vector3(i % 2 == 0 ? -0.10f : 0.10f, 0f, 0f),
                new Vector3(0.03f, wheelR * 1.55f, 0.09f), rim);
            Box("RaioRoda2", pivot, new Vector3(i % 2 == 0 ? -0.10f : 0.10f, 0f, 0f),
                new Vector3(0.03f, 0.09f, wheelR * 1.55f), rim);
        }
        // Sombra de contato + farois/lanternas visiveis sobre o GLB.
        GameObject blob = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        blob.name = "SombraContato";
        blob.transform.SetParent(wheelOverlayRoot, false);
        blob.transform.localPosition = new Vector3(0f, -0.295f, 0f);
        blob.transform.localScale = new Vector3(spec.Width * 1.12f, 0.012f, spec.Length * 1.04f);
        blob.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0f,0f,0f,0.42f));
        blob.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(blob.GetComponent<Collider>());
        Material hlMat = Mat(new Color(1f,0.94f,0.72f), 0.1f, 0.5f, 2.4f);
        Material tlMat = Mat(new Color(0.95f,0.05f,0.08f), 0.1f, 0.5f, 2.0f);
        Box("FarolGlowL", wheelOverlayRoot, new Vector3(-spec.Width*0.32f, 0.12f, spec.Length*0.505f), new Vector3(0.42f,0.13f,0.04f), hlMat);
        Box("FarolGlowR", wheelOverlayRoot, new Vector3(spec.Width*0.32f, 0.12f, spec.Length*0.505f), new Vector3(0.42f,0.13f,0.04f), hlMat);
        Box("LanternaGlow", wheelOverlayRoot, new Vector3(0f, 0.16f, -spec.Length*0.505f), new Vector3(spec.Width*0.72f,0.12f,0.04f), tlMat);
        PlayerPrefs.SetInt("MZ_WHEELS", wheelStyle);
        PlayerPrefs.SetInt("MZ_RIDE", rideHeight);
        PlayerPrefs.Save();
    }

    public void RegisterImpact(float impact)
    {
        if (impact < 4f) return;
        damage = Mathf.Clamp01(damage + (impact - 4f) * 0.02f);
    }

    private bool Owned(int i)
    {
        return i == 0 || PlayerPrefs.GetInt("MZ_OWNED_" + i, 0) == 1;
    }

    private void SaveProgress()
    {
        PlayerPrefs.SetInt("MZ_CREDITS", credits);
        PlayerPrefs.SetInt("MZ_TUNE_ENGINE", tuneEngine);
        PlayerPrefs.SetInt("MZ_TUNE_TIRES", tuneTires);
        PlayerPrefs.SetInt("MZ_TUNE_SUSP", tuneSuspension);
        PlayerPrefs.SetInt("MZ_TUNE_BRAKES", tuneBrakes);
        PlayerPrefs.SetInt("MZ_TUNE_WEIGHT", tuneWeight);
        PlayerPrefs.SetInt("MZ_TUNE_NITRO", tuneNitro);
        PlayerPrefs.Save();
    }

    private void Update()
    {
        if (cam == null || sun == null || carRoot == null || rb == null) return;
        throttle = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || touchGas) ? 1f : 0f;
        brake = (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || touchBrake) ? 1f : 0f;
        steerInput = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || touchLeft) steerInput -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) || touchRight) steerInput += 1f;
        handbrake = Input.GetKey(KeyCode.Space) || touchHand;
        nitroHeld = Input.GetKey(KeyCode.LeftShift) || touchNitro;
        if (Input.GetKeyDown(KeyCode.E) || touchClutch) clutchTimer = 0.45f;
        touchClutch = false;
        if (Input.GetKeyDown(KeyCode.C)) cameraMode = 1 - cameraMode;
        if (Input.GetKeyDown(KeyCode.R)) ResetCar();
        if (Input.GetKeyDown(KeyCode.G)) ToggleGarage();

        // Ciclo dia/noite lento.
        dayTime = (dayTime + Time.deltaTime / 600f) % 1f;
        float sunAngle = dayTime * 360f - 90f;
        sun.transform.rotation = Quaternion.Euler(sunAngle, -35f, 0f);
        float daylight = Mathf.Clamp01(Mathf.Sin(dayTime * Mathf.PI * 2f) * 1.4f + 0.25f);
        sun.intensity = 0.12f + daylight * 0.88f;
        cam.backgroundColor = Color.Lerp(new Color(0.05f, 0.07f, 0.16f),
            new Color(0.98f, 0.62f, 0.38f), Mathf.Clamp01(daylight * 0.85f));
        sun.color = Color.Lerp(new Color(0.55f,0.65f,0.95f), new Color(1f,0.80f,0.58f), daylight);
        RenderSettings.fogColor = cam.backgroundColor;

        UpdateTraffic();
        UpdateOpponents();
        bool greenPhase = (Time.unscaledTime % 12f) < 7f;
        Material redOn = Mat(new Color(1f,0.08f,0.05f), 0f, 0.4f, 2.2f);
        Material redOff = Mat(new Color(0.30f,0.03f,0.03f), 0f, 0.4f, 0.15f);
        Material greenOn = Mat(new Color(0.08f,1f,0.30f), 0f, 0.4f, 2.2f);
        Material greenOff = Mat(new Color(0.03f,0.28f,0.09f), 0f, 0.4f, 0.15f);
        for (int i = 0; i < trafficLightRed.Count; i++)
        {
            trafficLightRed[i].sharedMaterial = greenPhase ? redOff : redOn;
            trafficLightGreen[i].sharedMaterial = greenPhase ? greenOn : greenOff;
        }
        UpdatePeople(daylight);
        UpdateCamera();
        AdaptResolution();

        if (driftEventTimer > 0f)
        {
            driftEventTimer -= Time.deltaTime;
            if (driftEventTimer <= 0f && driftEventScore > 300f)
            {
                credits += Mathf.RoundToInt(driftEventScore * 0.5f);
                SaveProgress();
            }
        }
        if (carRoot.position.y < -5f) ResetCar();
        Vector3 target = checkpoints[checkpointIndex % checkpoints.Length];
        if (Vector3.Distance(carRoot.position, target) < 14f)
        {
            checkpointIndex++;
            credits += 800;
            driftEventTimer = 60f; driftEventScore = 0f;
            if (raceActive)
            {
                raceCheckpoint++;
                if (raceCheckpoint >= checkpoints.Length)
                {
                    raceActive = false;
                    int pos = RacePosition();
                    credits += pos == 1 ? 12000 : (pos <= 3 ? 7000 : 4000);
                }
            }
            MoveCheckpoint();
            SaveProgress();
        }
    }

    private void FixedUpdate()
    {
        if (garageOpen || rb == null || carRoot == null) return;
        CarSpec s = cars[selectedCar];
        float health = 1f - damage * 0.45f;
        float topSpeed = s.TopSpeed * (1f + tuneEngine * 0.04f) * health;
        float accel = s.Accel * (1f + tuneEngine * 0.07f) * (1f + tuneWeight * 0.03f) * health;
        // Superficie: asfalto da rua/marginal gruda; calcada/grama escorrega.
        Vector3 pos = carRoot.position;
        float gx = Mathf.Abs(pos.x - Mathf.Round(pos.x / 60f) * 60f);
        float gz = Mathf.Abs(pos.z - Mathf.Round(pos.z / 60f) * 60f);
        bool onRoad = gx < 7.5f || gz < 7.5f ||
            Mathf.Abs(Mathf.Abs(pos.x) - 420f) < 12f || Mathf.Abs(Mathf.Abs(pos.z) - 420f) < 12f;
        float surface = onRoad ? 1f : 0.62f;
        float grip = s.Grip * (1f + tuneTires * 0.06f) * (1f - damage * 0.25f) * surface;

        Vector3 vel = rb.linearVelocity;
        Vector3 fwd = carRoot.forward;
        Vector3 right = carRoot.right;
        float fSpeed = Vector3.Dot(vel, fwd);
        float rSpeed = Vector3.Dot(vel, right);

        steerSmooth = Mathf.MoveTowards(steerSmooth, steerInput, Time.fixedDeltaTime * 3.2f * steerSensitivity);
        float speedFactor = Mathf.Clamp01(Mathf.Abs(fSpeed) / 9f) *
                            (1f - Mathf.Clamp01(Mathf.Abs(fSpeed) / topSpeed) * 0.45f);
        // Aderencia por eixo: frente puxa a curva, traseira segura ou solta no drift.
        float frontGrip = grip * (0.75f + s.FrontBias * 0.5f);
        float rearGrip = grip * (1.25f - s.FrontBias * 0.5f);
        float yawRate = steerSmooth * (0.85f + tuneSuspension * 0.05f) * speedFactor *
                        Mathf.Sign(fSpeed == 0f ? 1f : fSpeed) *
                        Mathf.Clamp(frontGrip / 8.5f, 0.8f, 1.2f);
        clutchTimer = Mathf.Max(0f, clutchTimer - Time.fixedDeltaTime);
        bool clutchKick = clutchTimer > 0f && throttle > 0f && Mathf.Abs(fSpeed) > 5f;
        if (handbrake && Mathf.Abs(fSpeed) > 6f) yawRate *= 1.35f + s.Drift * 0.25f;
        if (clutchKick) yawRate *= 1.55f + s.Drift * 0.30f;
        // Contra-esterco estabiliza o drift (controlavel, estilo CarX).
        float slipAngle = Mathf.Atan2(rSpeed, Mathf.Abs(fSpeed) + 0.1f);
        if (Mathf.Abs(slipAngle) > 0.18f)
            yawRate -= slipAngle * (handbrake ? 0.55f : 1.1f) * s.Drift;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, yawRate * Mathf.Rad2Deg * Time.fixedDeltaTime, 0f));

        // Cambio automatico 6 marchas com curva de torque por RPM.
        float speedRatio = Mathf.Clamp01(Mathf.Abs(fSpeed) / Mathf.Max(topSpeed, 1f));
        gear = fSpeed < -0.5f ? 0 : Mathf.Clamp(1 + Mathf.FloorToInt(speedRatio * 5.99f), 1, 6);
        float gearSpan = 1f / 6f;
        float inGear = Mathf.Clamp01((speedRatio - (gear - 1) * gearSpan) / gearSpan);
        rpm01 = 0.16f + inGear * 0.80f + throttle * 0.04f;
        float torqueCurve = 0.55f + Mathf.Sin(Mathf.Clamp01(rpm01) * Mathf.PI * 0.85f) * 0.65f;
        float gearPull = 1.35f - gear * 0.11f;
        float engine = 0f;
        if (throttle > 0f && fSpeed < topSpeed)
            engine = accel * torqueCurve * gearPull *
                     (1f - Mathf.Clamp01(fSpeed / topSpeed) * 0.72f);
        else if (throttle <= 0f && fSpeed > 2f)
            engine = -2.2f - gear * 0.25f; // freio-motor
        if (brake > 0f)
        {
            if (fSpeed > 1f) engine = -(26f + tuneBrakes * 3.2f); // freio (tuning muda)
            else if (fSpeed > -12f) engine = -accel * 0.55f; // re
        }
        if (nitroHeld && nitro > 0f && throttle > 0f)
        {
            engine += 13f + tuneNitro * 2.4f;
            nitro = Mathf.Max(0f, nitro - Time.fixedDeltaTime * (0.30f - tuneNitro * 0.03f));
        }
        float drag = 0.0035f * fSpeed * Mathf.Abs(fSpeed);
        rb.AddForce(fwd * (engine - drag), ForceMode.Acceleration);
        // Downforce cresce com a velocidade e cola o carro no chao.
        rb.AddForce(Vector3.down * (4f + fSpeed * fSpeed * 0.012f), ForceMode.Acceleration);

        // Transferencia de peso visual: mergulha freando, levanta acelerando,
        // rola para fora da curva; suspensao melhor reduz o movimento.
        float susp = 1f - tuneSuspension * 0.09f;
        float targetPitch = Mathf.Clamp(-engine * 0.16f, -2.6f, 3.2f) * susp;
        float targetRoll = Mathf.Clamp(rSpeed * 0.55f + steerSmooth * Mathf.Abs(fSpeed) * 0.06f,
            -4.5f, 4.5f) * susp;
        bodyPitch = Mathf.Lerp(bodyPitch, targetPitch, Time.fixedDeltaTime * 5f);
        bodyRoll = Mathf.Lerp(bodyRoll, targetRoll, Time.fixedDeltaTime * 5f);
        if (visualRoot != null)
            visualRoot.localRotation = Quaternion.Euler(bodyPitch, 0f, bodyRoll);

        // Atrito lateral por eixo: freio de mao derruba a aderencia traseira
        // (drift), a frente mantem direcao para contra-estercar.
        // Transferencia de peso longitudinal: acelerar alivia a frente e
        // carrega a traseira (mais tracao, mais angulo); frear faz o oposto.
        float loadShift = Mathf.Clamp(engine * 0.012f, -0.22f, 0.22f);
        float frontLoaded = frontGrip * (1f - loadShift);
        float rearLoaded = rearGrip * (1f + loadShift);
        float lateralGrip = (handbrake || clutchKick)
            ? Mathf.Lerp(rearLoaded * 0.12f, frontLoaded, 0.35f) * s.Drift
            : (frontLoaded + rearLoaded) * 0.5f;
        Vector3 newVel = rb.linearVelocity;
        float newRight = Vector3.Dot(newVel, right);
        newVel -= right * newRight * Mathf.Clamp01(lateralGrip * Time.fixedDeltaTime);
        if (handbrake) newVel -= fwd * Vector3.Dot(newVel, fwd) * 0.35f * Time.fixedDeltaTime;
        rb.linearVelocity = newVel;

        // Pontuacao de drift de verdade: angulo x velocidade x combo.
        float drift = Mathf.Abs(rSpeed);
        driftAngleDeg = Mathf.Abs(Mathf.Atan2(rSpeed, Mathf.Abs(fSpeed) + 0.1f)) * Mathf.Rad2Deg;
        bool drifting = driftAngleDeg > 14f && Mathf.Abs(fSpeed) > 9f && drift > 3.2f;
        if (drifting)
        {
            driftGrace = 1.2f;
            driftCombo = Mathf.Min(5f, driftCombo + Time.fixedDeltaTime * 0.35f);
            float points = driftAngleDeg * Mathf.Abs(fSpeed) * 0.055f * driftCombo *
                Time.fixedDeltaTime * 10f;
            driftChain += points;
            driftScore += points;
            if (driftEventTimer > 0f) driftEventScore += points;
            nitro = Mathf.Min(1f, nitro + Time.fixedDeltaTime * (0.08f + tuneNitro * 0.015f));
        }
        else if (driftChain > 0f)
        {
            driftGrace -= Time.fixedDeltaTime;
            if (driftGrace <= 0f)
            {
                credits += Mathf.RoundToInt(driftChain * 0.45f);
                driftChain = 0f;
                driftCombo = 1f;
                SaveProgress();
            }
        }
        else driftCombo = 1f;
        for (int i = 0; i < skidTrails.Length; i++)
            if (skidTrails[i] != null) skidTrails[i].emitting = drifting;
        if (engineAudio != null)
        {
            engineAudio.pitch = 0.75f + rpm01 * 1.55f + (clutchKick ? 0.25f : 0f);
            engineAudio.volume = garageOpen ? 0.05f : 0.10f + throttle * 0.16f;
        }
        if (driftAudio != null)
        {
            driftAudio.volume = drifting ? Mathf.Clamp01(driftAngleDeg / 55f) * 0.34f : 0f;
            driftAudio.pitch = 0.9f + Mathf.Abs(fSpeed) * 0.008f;
        }
        distanceEarned += Mathf.Abs(fSpeed) * Time.fixedDeltaTime;
        if (distanceEarned > 500f)
        {
            distanceEarned = 0f;
            credits += 120;
            SaveProgress();
        }

        // Rodas visuais girando/estercando (overlay sobre o GLB).
        float spin = fSpeed / 0.34f * Time.fixedDeltaTime * Mathf.Rad2Deg;
        for (int i = 0; i < 4; i++)
        {
            if (wheelMeshes[i] != null) wheelMeshes[i].Rotate(spin, 0f, 0f, Space.Self);
            if (overlayWheelPivots[i] != null)
            {
                overlayWheelPivots[i].Rotate(spin, 0f, 0f, Space.Self);
                if (i < 2)
                {
                    Vector3 e = overlayWheelPivots[i].localEulerAngles;
                    overlayWheelPivots[i].localRotation = Quaternion.Euler(e.x, steerSmooth * 30f, e.z);
                }
            }
            if (i < 2 && wheelPivots[i] != null)
                wheelPivots[i].localRotation = Quaternion.Euler(0f, steerSmooth * 28f, 0f);
        }
    }

    private void UpdatePeople(float daylight)
    {
        float t = Time.unscaledTime;
        if (driverRoot != null)
        {
            // Piloto acompanha o carro na garagem e fica no posto na rua.
            Vector3 target = garageOpen
                ? carRoot.position + carRoot.right * 2.6f + carRoot.forward * 0.6f
                : new Vector3(6.2f, 0f, -20f);
            target.y = 0f;
            driverRoot.position = Vector3.Lerp(driverRoot.position, target,
                1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            Vector3 look = carRoot.position - driverRoot.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                driverRoot.rotation = Quaternion.Slerp(driverRoot.rotation,
                    Quaternion.LookRotation(look, Vector3.up),
                    1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            driverRoot.localScale = Vector3.one * (1f + Mathf.Sin(t * 2.1f) * 0.008f);
            if (driverArmL != null) driverArmL.localRotation =
                Quaternion.Euler(Mathf.Sin(t * 1.7f) * 7f, 0f, 6f);
            if (driverArmR != null) driverArmR.localRotation =
                Quaternion.Euler(garageOpen ? -125f + Mathf.Sin(t * 5f) * 18f
                    : Mathf.Cos(t * 1.7f) * 7f, 0f, -6f);
            if (driverAnim != null)
            {
                string want = garageOpen ? "acenar" : "parado";
                if (driverAnim.GetClip(want) != null && !driverAnim.IsPlaying(want))
                    driverAnim.CrossFade(want, 0.25f);
            }
            if (driverHead != null) driverHead.localRotation =
                Quaternion.Euler(0f, Mathf.Sin(t * 0.7f) * 14f, 0f);
        }
        for (int i = 0; i < pedestrians.Count; i++)
        {
            Transform ped = pedestrians[i];
            float dir = i % 2 == 0 ? 1f : -1f;
            ped.position += Vector3.right * dir * Time.deltaTime * 1.25f;
            if (ped.position.x > 70f) ped.position = new Vector3(-70f, 0f, ped.position.z);
            if (ped.position.x < -70f) ped.position = new Vector3(70f, 0f, ped.position.z);
            ped.rotation = Quaternion.Euler(0f, dir > 0f ? 90f : -90f, 0f);
            ped.position = new Vector3(ped.position.x,
                Mathf.Abs(Mathf.Sin(t * 5f + i)) * 0.05f, ped.position.z);
        }
        if (headlight != null) headlight.intensity = daylight < 0.45f ? 260f : 0f;
        bool neonVisible = neonOn && daylight < 0.55f;
        if (underglow != null) underglow.SetActive(neonVisible);
        if (neonLight != null) neonLight.intensity = neonVisible ? 14f : 0f;
        if (driftSmoke != null)
        {
            float rSpeed = Mathf.Abs(Vector3.Dot(rb.linearVelocity, carRoot.right));
            ParticleSystem.EmissionModule em = driftSmoke.emission;
            em.rateOverTime = (!garageOpen && rSpeed > 3.2f) ? 40f + driftAngleDeg * 1.6f : 0f;
        }
    }

    private void UpdateTraffic()
    {
        // Loop retangular pelas ruas principais (x/z = +/-120).
        const float half = 120f;
        float perimeter = half * 8f;
        for (int i = 0; i < traffic.Count; i++)
        {
            trafficDist[i] = (trafficDist[i] + trafficSpeed[i] * Time.deltaTime) % perimeter;
            float d = trafficDist[i];
            float side = half * 2f;
            Vector3 pos; Vector3 dir;
            if (d < side) { pos = new Vector3(-half + d, 0f, half); dir = Vector3.right; }
            else if (d < side * 2f) { pos = new Vector3(half, 0f, half - (d - side)); dir = Vector3.back; }
            else if (d < side * 3f) { pos = new Vector3(half - (d - side * 2f), 0f, -half); dir = Vector3.left; }
            else { pos = new Vector3(-half, 0f, -half + (d - side * 3f)); dir = Vector3.forward; }
            Vector3 lane = new Vector3(dir.z, 0f, -dir.x) * 3.2f;
            traffic[i].position = pos + lane;
            traffic[i].rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }

    private void UpdateCamera()
    {
        if (garageOpen || menuOpen)
        {
            cam.rect = garageOpen ? new Rect(0.40f, 0f, 0.60f, 1f) : new Rect(0f, 0f, 1f, 1f);
            float a = Time.unscaledTime * 0.30f;
            Vector3 center = carRoot.position + Vector3.up * 0.75f;
            cam.transform.position = center + new Vector3(Mathf.Sin(a) * 6.1f, 1.55f, Mathf.Cos(a) * 6.1f);
            cam.transform.rotation = Quaternion.LookRotation(center - cam.transform.position, Vector3.up);
            cam.fieldOfView = 50f;
        }
        else if (cameraMode == 1)
        {
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            Vector3 pos = carRoot.TransformPoint(new Vector3(-0.42f, 0.78f, -0.15f));
            cam.transform.position = pos;
            cam.transform.rotation = carRoot.rotation;
            cam.fieldOfView = 68f;
        }
        else
        {
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            float speed = rb.linearVelocity.magnitude;
            // Camera de drift: abre para o lado do angulo e olha para onde o
            // carro realmente vai (velocidade), nao so para a frente dele.
            float slip = Vector3.Dot(rb.linearVelocity, carRoot.right);
            Vector3 desired = carRoot.TransformPoint(new Vector3(
                Mathf.Clamp(-slip * 0.13f, -2.6f, 2.6f), 2.05f * cameraDistance,
                (-7.4f - speed * 0.035f) * cameraDistance));
            cam.transform.position = Vector3.Lerp(cam.transform.position, desired,
                1f - Mathf.Exp(-6f * Time.deltaTime));
            Vector3 velDir = rb.linearVelocity.sqrMagnitude > 9f
                ? rb.linearVelocity.normalized : carRoot.forward;
            Vector3 lookDir = Vector3.Slerp(carRoot.forward, velDir, 0.45f);
            Vector3 look = carRoot.position + lookDir * 5.2f + Vector3.up * 0.85f;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation,
                Quaternion.LookRotation(look - cam.transform.position, Vector3.up),
                1f - Mathf.Exp(-8f * Time.deltaTime));
            cam.fieldOfView = 58f + Mathf.Clamp(speed * 0.20f, 0f, 13f);
        }
    }

    private void AdaptResolution()
    {
        fpsTimer += Time.unscaledDeltaTime;
        fpsAccum += Time.unscaledDeltaTime;
        fpsFrames++;
        if (fpsTimer < 1.2f) return;
        float fps = fpsFrames / Mathf.Max(fpsAccum, 0.001f);
        fpsTimer = 0f; fpsAccum = 0f; fpsFrames = 0;
        float next = renderScale;
        if (fps < 45f) next = Mathf.Max(0.72f, renderScale - 0.08f);
        else if (fps > 57f) next = Mathf.Min(1f, renderScale + 0.05f);
        if (Mathf.Abs(next - renderScale) > 0.01f && nativeW > 0)
        {
            renderScale = next;
            Screen.SetResolution(Mathf.RoundToInt(nativeW * renderScale),
                Mathf.RoundToInt(nativeH * renderScale), true);
        }
    }

    private void ResetCar()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        carRoot.position = new Vector3(3f, 0.8f, -20f);
        carRoot.rotation = Quaternion.identity;
        for (int i = 0; i < skidTrails.Length; i++)
            if (skidTrails[i] != null) { skidTrails[i].Clear(); skidTrails[i].emitting = false; }
    }

    private void ToggleGarage()
    {
        garageOpen = !garageOpen;
        Time.timeScale = garageOpen ? 0f : 1f;
        touchGas = touchBrake = touchLeft = touchRight = touchHand = touchNitro = false;
    }

    private static Texture2D UiTex(Color c)
    {
        Texture2D t = new Texture2D(4, 4);
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
        t.Apply();
        return t;
    }
    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label)
            { fontSize = 34, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        hudStyle = new GUIStyle(GUI.skin.label)
            { fontSize = 26, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        smallStyle = new GUIStyle(GUI.skin.label)
            { fontSize = 17, normal = { textColor = Color.white } };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 19, fontStyle = FontStyle.Bold };
        buttonStyle.normal.background = UiTex(new Color(0.04f,0.06f,0.10f,0.72f));
        buttonStyle.hover.background = UiTex(new Color(0.10f,0.14f,0.20f,0.85f));
        buttonStyle.active.background = UiTex(new Color(1f,0.45f,0.05f,0.92f));
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.active.textColor = Color.white;
        buttonStyle.alignment = TextAnchor.MiddleCenter;
        buttonStyle.border = new RectOffset(8,8,8,8);
    }

    private void OnGUI()
    {
        EnsureStyles();
        float w = Screen.width, h = Screen.height;
        // Safe area do iPhone (notch/Dynamic Island) + escala pela altura:
        // nada cortado na direita como no print da 0.1.4.
        Rect safe = Screen.safeArea;
        float left = safe.xMin, right = safe.xMax;
        float top = h - safe.yMax, bottom = h - safe.yMin;
        float u = Mathf.Clamp(h / 900f, 0.72f, 1.30f);
        titleStyle.fontSize = Mathf.RoundToInt(34f * u);
        hudStyle.fontSize = Mathf.RoundToInt(26f * u);
        smallStyle.fontSize = Mathf.RoundToInt(17f * u);
        buttonStyle.fontSize = Mathf.RoundToInt(19f * u);
        if (rb == null || carRoot == null)
        {
            GUI.Label(new Rect(left + 26f * u, top + 16f * u, 420f * u, 40f * u), "MARGINAL ZERO", titleStyle);
            GUI.Label(new Rect(left + 26f * u, top + 58f * u, 420f * u, 26f * u), "Carregando...", smallStyle);
            return;
        }
        if (garageOpen) { DrawGarage(w, h); return; }
        if (settingsOpen) { DrawSettings(w, h, u); return; }
        if (menuOpen) { DrawMenu(w, h, left, right, top, bottom, u); return; }
        if (mapOpen) { DrawMap(w, h, u); return; }
        if (pauseOpen) { DrawPause(w, h, u); return; }
        float fSpeed = Vector3.Dot(rb.linearVelocity, carRoot.forward);
        int kmh = Mathf.RoundToInt(Mathf.Abs(fSpeed) * 3.6f);
        string gearText = fSpeed < -0.5f ? "R" : (Mathf.Abs(fSpeed) < 0.5f && throttle <= 0f ? "N" : gear.ToString());
        float rpm = Mathf.Clamp01(rpm01);

        GUI.Box(new Rect(left + 14f * u, top + 12f * u, 340f * u, 94f * u), "");
        GUI.Label(new Rect(left + 26f * u, top + 16f * u, 330f * u, 40f * u), "MARGINAL ZERO", titleStyle);
        GUI.Label(new Rect(left + 26f * u, top + 58f * u, 330f * u, 26f * u),
            "Creditos: " + credits + "  |  Sem paywall", smallStyle);
        GUI.Label(new Rect(left + 26f * u, top + 80f * u, 330f * u, 26f * u),
            "Checkpoint: siga o arco azul  (+800)", smallStyle);

        // Velocimetro no centro-inferior, sem brigar com os pedais.
        float speedW = 250f * u, speedH = 118f * u;
        float speedX = (left + right) * 0.5f - speedW * 0.5f;
        float speedY = bottom - speedH - 14f * u;
        GUI.Box(new Rect(speedX, speedY, speedW, speedH), "");
        GUI.Label(new Rect(speedX + 16f * u, speedY + 6f * u, speedW - 24f * u, 40f * u),
            kmh + " km/h   " + gearText, hudStyle);
        DrawBar(speedX + 16f * u, speedY + 52f * u, speedW - 32f * u, 12f * u, rpm,
            new Color(1f, 0.45f, 0.05f));
        GUI.Label(new Rect(speedX + 16f * u, speedY + 64f * u, 90f * u, 22f * u), "RPM", smallStyle);
        DrawBar(speedX + 16f * u, speedY + 88f * u, speedW - 32f * u, 12f * u, nitro,
            new Color(0.15f, 0.75f, 1f));
        GUI.Label(new Rect(speedX + 16f * u, speedY + 100f * u, 190f * u, 22f * u), "NITRO (drift enche)", smallStyle);
        if (damage > 0.02f)
            GUI.Label(new Rect(speedX, speedY - 30f * u, speedW + 80f * u, 26f * u),
                "DANO " + Mathf.RoundToInt(damage * 100f) + "% - repare na garagem", smallStyle);
        if (driftChain > 1f)
            GUI.Label(new Rect(w * 0.5f - 190f * u, h * 0.20f, 420f * u, 40f * u),
                "DRIFT " + Mathf.RoundToInt(driftAngleDeg) + " graus  +" +
                Mathf.RoundToInt(driftChain) + "  x" + driftCombo.ToString("0.0"), hudStyle);
        if (driftEventTimer > 0f)
            GUI.Label(new Rect(w * 0.5f - 190f * u, h * 0.20f + 44f * u, 460f * u, 34f * u),
                "EVENTO DRIFT " + Mathf.CeilToInt(driftEventTimer) + "s  pontos " +
                Mathf.RoundToInt(driftEventScore), hudStyle);

        if (raceActive)
            GUI.Label(new Rect(w * 0.5f - 190f * u, top + 16f * u, 460f * u, 40f * u),
                "CORRIDA  " + RacePosition() + "/6   " + raceTimer.ToString("0.0") + "s   checkpoint " +
                (raceCheckpoint + 1) + "/" + checkpoints.Length, hudStyle);
        DrawMinimap(right, top, u);

        if (GUI.Button(new Rect(left + 14f * u, top + 116f * u, 150f * u, 52f * u), "GARAGEM", buttonStyle)) ToggleGarage();
        if (GUI.Button(new Rect(left + 174f * u, top + 116f * u, 150f * u, 52f * u), "CAMERA", buttonStyle))
            cameraMode = 1 - cameraMode;
        if (GUI.Button(new Rect(left + 14f * u, top + 178f * u, 150f * u, 52f * u), "RESET", buttonStyle)) ResetCar();
        if (GUI.Button(new Rect(left + 174f * u, top + 178f * u, 150f * u, 52f * u), "PAUSA", buttonStyle))
        { pauseOpen = true; Time.timeScale = 0f; }
        if (GUI.Button(new Rect(left + 14f * u, top + 240f * u, 150f * u, 52f * u), "MAPA", buttonStyle))
        { mapOpen = true; Time.timeScale = 0f; }
        if (GUI.Button(new Rect(left + 174f * u, top + 240f * u, 150f * u, 52f * u), "CORRIDA", buttonStyle))
            StartRace();

        // Controles touch dentro da safe area.
        float bw = 118f * u, bh = 118f * u;
        touchLeft = GUI.RepeatButton(new Rect(left + 18f * u, bottom - bh - 18f * u, bw, bh), "<", buttonStyle);
        touchRight = GUI.RepeatButton(new Rect(left + 18f * u + bw + 14f * u, bottom - bh - 18f * u, bw, bh), ">", buttonStyle);
        touchHand = GUI.RepeatButton(new Rect(left + 18f * u, bottom - bh * 2f - 32f * u, bw, 84f * u), "DRIFT", buttonStyle);
        touchBrake = GUI.RepeatButton(new Rect(right - 18f * u - bw * 2f - 14f * u, bottom - bh - 18f * u, bw, bh), "FREIO", buttonStyle);
        touchGas = GUI.RepeatButton(new Rect(right - 18f * u - bw, bottom - bh - 18f * u, bw, bh), "ACELERA", buttonStyle);
        touchNitro = GUI.RepeatButton(new Rect(right - 18f * u - bw, bottom - bh * 2f - 32f * u, bw, 84f * u), "NITRO", buttonStyle);
        if (GUI.Button(new Rect(right - 18f * u - bw * 2f - 46f * u, bottom - bh * 2f - 32f * u, bw + 32f * u, 84f * u), "EMBREAGEM", buttonStyle))
            touchClutch = true;
    }


    private void DrawMenu(float w, float h, float left, float right, float top, float bottom, float u)
    {
        Color old = GUI.color;
        GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.58f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(left + 34f * u, top + 30f * u, 700f * u, 58f * u), "MARGINAL ZERO", titleStyle);
        GUI.Label(new Rect(left + 36f * u, top + 92f * u, 700f * u, 32f * u),
            "Drift de rua sem paywall  |  Creditos: " + credits + "  |  " + cars[selectedCar].Name, hudStyle);
        float bw = 300f * u, bh = 72f * u, x = left + 36f * u;
        float y = bottom - bh * 4f - 70f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "JOGAR", buttonStyle))
        { menuOpen = false; Time.timeScale = 1f; }
        if (GUI.Button(new Rect(x, y + bh + 14f * u, bw, bh), "CORRIDA", buttonStyle)) StartRace();
        if (GUI.Button(new Rect(x, y + (bh + 14f * u) * 2f, bw, bh), "GARAGEM", buttonStyle))
        { menuOpen = false; ToggleGarage(); }
        if (GUI.Button(new Rect(x, y + (bh + 14f * u) * 3f, bw, bh), "CONFIGURACOES", buttonStyle))
            settingsOpen = true;
        GUI.Label(new Rect(right - 430f * u, bottom - 54f * u, 400f * u, 30f * u),
            "Instagram @junior9yz", smallStyle);
    }

    private void DrawPause(float w, float h, float u)
    {
        Color old = GUI.color;
        GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.78f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = old;
        float bw = 340f * u, bh = 70f * u, x = w * 0.5f - bw * 0.5f, y = h * 0.28f;
        GUI.Label(new Rect(x, y - 64f * u, bw, 48f * u), "PAUSA", titleStyle);
        if (GUI.Button(new Rect(x, y, bw, bh), "CONTINUAR", buttonStyle))
        { pauseOpen = false; Time.timeScale = 1f; }
        if (GUI.Button(new Rect(x, y + bh + 14f * u, bw, bh), "GARAGEM", buttonStyle))
        { pauseOpen = false; ToggleGarage(); }
        if (GUI.Button(new Rect(x, y + (bh + 14f * u) * 2f, bw, bh), "CONFIGURACOES", buttonStyle))
            settingsOpen = true;
        if (GUI.Button(new Rect(x, y + (bh + 14f * u) * 3f, bw, bh), "MENU", buttonStyle))
        { pauseOpen = false; menuOpen = true; Time.timeScale = 0f; }
    }

    private void DrawSettings(float w, float h, float u)
    {
        Color old = GUI.color;
        GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.86f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = old;
        float bw = 520f * u, bh = 66f * u, x = w * 0.5f - bw * 0.5f, y = h * 0.18f;
        GUI.Label(new Rect(x, y - 58f * u, bw, 48f * u), "CONFIGURACOES", titleStyle);
        if (GUI.Button(new Rect(x, y, bw, bh), "SENSIBILIDADE " + steerSensitivity.ToString("0.0"), buttonStyle))
        {
            steerSensitivity += 0.25f; if (steerSensitivity > 1.75f) steerSensitivity = 0.5f;
            PlayerPrefs.SetFloat("MZ_SENS", steerSensitivity); PlayerPrefs.Save();
        }
        if (GUI.Button(new Rect(x, y + bh + 14f * u, bw, bh), "CAMERA " + cameraDistance.ToString("0.00"), buttonStyle))
        {
            cameraDistance += 0.15f; if (cameraDistance > 1.45f) cameraDistance = 0.75f;
            PlayerPrefs.SetFloat("MZ_CAM_DIST", cameraDistance); PlayerPrefs.Save();
        }
        string[] qualityNames = { "PERFORMANCE", "EQUILIBRADO", "QUALIDADE" };
        if (GUI.Button(new Rect(x, y + (bh + 14f * u) * 2f, bw, bh), qualityNames[Mathf.Clamp(qualityLevel, 0, 2)], buttonStyle))
        {
            qualityLevel = (qualityLevel + 1) % 3;
            ApplyQuality();
        }
        if (GUI.Button(new Rect(x, y + (bh + 14f * u) * 3f, bw, bh), "VOLTAR", buttonStyle))
        {
            settingsOpen = false;
            if (!menuOpen && !pauseOpen) Time.timeScale = 1f;
        }
    }

    private void DrawMap(float w, float h, float u)
    {
        Color old = GUI.color;
        GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.88f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(40f * u, 28f * u, 600f * u, 48f * u), "MAPA - VIAGEM RAPIDA", titleStyle);
        string[] names = { "CENTRO", "GARAGEM MZ", "POSTO", "MARGINAL NORTE", "MARGINAL SUL", "ARQUIBANCADA" };
        Vector3[] spots =
        {
            new Vector3(3f, 0.8f, -20f), new Vector3(18f, 0.8f, -28f),
            new Vector3(-22f, 0.8f, 34f), new Vector3(3f, 0.8f, 414f),
            new Vector3(3f, 0.8f, -414f), new Vector3(3f, 0.8f, 318f),
        };
        float bw = 360f * u, bh = 68f * u;
        for (int i = 0; i < names.Length; i++)
        {
            float x = 40f * u + (i % 2) * (bw + 18f * u);
            float y = 100f * u + (i / 2) * (bh + 16f * u);
            if (GUI.Button(new Rect(x, y, bw, bh), names[i], buttonStyle))
            {
                rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
                carRoot.position = spots[i]; carRoot.rotation = Quaternion.identity;
                mapOpen = false; Time.timeScale = 1f;
            }
        }
        if (GUI.Button(new Rect(40f * u, h - 100f * u, bw, bh), "VOLTAR", buttonStyle))
        { mapOpen = false; Time.timeScale = 1f; }
    }

    private void DrawBar(float x, float y, float width, float height, float value, Color color)
    {
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(x, y, width * Mathf.Clamp01(value), height), Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void DrawMinimap(float right, float top, float u)
    {
        float mapSize = 168f * u;
        Rect map = new Rect(right - mapSize - 16f * u, top + 14f * u, mapSize, mapSize);
        Color old = GUI.color;
        GUI.color = new Color(0.10f, 0.14f, 0.12f, 0.88f);
        GUI.DrawTexture(map, Texture2D.whiteTexture);
        const float worldRange = 920f; // marginal em +/-420, cidade em +/-360
        System.Func<float, float> mx = wx => map.x + (wx / worldRange + 0.5f) * mapSize;
        System.Func<float, float> mz = wz => map.y + (0.5f - wz / worldRange) * mapSize;
        // Ruas da grade.
        GUI.color = new Color(0.45f, 0.48f, 0.50f, 0.9f);
        for (int i = -6; i <= 6; i++)
        {
            float p = i * 60f;
            GUI.DrawTexture(new Rect(mx(p) - 1f, mz(360f), 2f, mz(-360f) - mz(360f)), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(mx(-360f), mz(p) - 1f, mx(360f) - mx(-360f), 2f), Texture2D.whiteTexture);
        }
        // Marginal (anel externo) em laranja.
        GUI.color = new Color(1f, 0.50f, 0.08f, 0.95f);
        float ring = mx(420f) - mx(-420f);
        GUI.DrawTexture(new Rect(mx(-420f), mz(420f), ring, 3f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(mx(-420f), mz(-420f) - 3f, ring, 3f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(mx(-420f), mz(420f), 3f, ring), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(mx(420f) - 3f, mz(420f), 3f, ring), Texture2D.whiteTexture);
        // Trafego.
        GUI.color = new Color(0.85f, 0.85f, 0.90f, 0.9f);
        for (int i = 0; i < traffic.Count; i++)
            GUI.DrawTexture(new Rect(mx(traffic[i].position.x) - 2f, mz(traffic[i].position.z) - 2f, 4f, 4f),
                Texture2D.whiteTexture);
        // Checkpoint ciano pulsante.
        Vector3 cp = checkpoints[checkpointIndex % checkpoints.Length];
        float pulse = 7f + Mathf.Sin(Time.unscaledTime * 5f) * 2f;
        GUI.color = new Color(0.10f, 0.90f, 1f, 1f);
        GUI.DrawTexture(new Rect(mx(cp.x) - pulse * 0.5f, mz(cp.z) - pulse * 0.5f, pulse, pulse),
            Texture2D.whiteTexture);
        // Jogador amarelo com direcao.
        GUI.color = new Color(1f, 0.85f, 0.10f, 1f);
        float px = mx(carRoot.position.x), pz = mz(carRoot.position.z);
        GUI.DrawTexture(new Rect(px - 4f, pz - 4f, 8f, 8f), Texture2D.whiteTexture);
        Vector3 fwd = carRoot.forward;
        GUI.DrawTexture(new Rect(px + fwd.x * 9f - 2f, pz - fwd.z * 9f - 2f, 4f, 4f),
            Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Box(map, "");
    }

    private void DrawGarage(float w, float h)
    {
        Rect safe = Screen.safeArea;
        float u = Mathf.Clamp(h / 900f, 0.72f, 1.30f);
        Color old = GUI.color;
        // Fundo escurecido: a rua some, o carro/piloto ficam a direita.
        GUI.color = new Color(0.03f, 0.04f, 0.07f, 0.82f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = old;
        float panelW = Mathf.Min(safe.width * 0.40f, 760f * u);
        Rect panel = new Rect(safe.xMin + 10f * u, h - safe.yMax + 10f * u,
            panelW, safe.height - 20f * u);
        GUI.color = new Color(0.07f, 0.09f, 0.14f, 0.97f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.45f, 0.05f, 1f);
        GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 5f * u), Texture2D.whiteTexture);
        GUI.color = old;
        float x = panel.x + 22f * u;
        float innerW = panel.width - 44f * u;
        GUI.Label(new Rect(x, panel.y + 14f * u, innerW, 42f * u), "GARAGEM", titleStyle);
        GUI.Label(new Rect(x, panel.y + 58f * u, innerW, 28f * u),
            "Creditos: " + credits + "  |  tudo gratis jogando", smallStyle);
        // Lista de carros com rolagem, uma linha por carro, sem sobreposicao.
        float listY = panel.y + 94f * u;
        float listH = panel.height * 0.46f;
        float rowH = 54f * u;
        Rect listRect = new Rect(x, listY, innerW, listH);
        Rect viewRect = new Rect(0f, 0f, innerW - 24f * u, cars.Length * rowH);
        garageScroll = GUI.BeginScrollView(listRect, garageScroll, viewRect);
        for (int i = 0; i < cars.Length; i++)
        {
            float y = i * rowH;
            if (i == selectedCar)
            {
                GUI.color = new Color(1f, 0.45f, 0.05f, 0.28f);
                GUI.DrawTexture(new Rect(0f, y, viewRect.width, rowH - 6f * u), Texture2D.whiteTexture);
                GUI.color = old;
            }
            GUI.Label(new Rect(10f * u, y + 4f * u, viewRect.width - 150f * u, 26f * u),
                cars[i].Name, hudStyle);
            GUI.Label(new Rect(10f * u, y + 30f * u, viewRect.width - 150f * u, 22f * u),
                Mathf.RoundToInt(cars[i].TopSpeed * 3.6f) + " km/h  drift " +
                cars[i].Drift.ToString("0.00"), smallStyle);
            string action = i == selectedCar ? "USANDO" :
                (Owned(i) ? "USAR" : "" + cars[i].Cost);
            if (GUI.Button(new Rect(viewRect.width - 138f * u, y + 4f * u, 130f * u, 42f * u), action, buttonStyle))
            {
                if (Owned(i)) { selectedCar = i; ApplyCarSpec(); }
                else if (credits >= cars[i].Cost)
                {
                    credits -= cars[i].Cost;
                    PlayerPrefs.SetInt("MZ_OWNED_" + i, 1);
                    selectedCar = i;
                    ApplyCarSpec();
                    SaveProgress();
                }
            }
        }
        GUI.EndScrollView();
        // Tuning que muda o comportamento: 6 itens, botoes grandes.
        float ty = listY + listH + 14f * u;
        GUI.Label(new Rect(x, ty, innerW, 30f * u), "TUNING (creditos do jogo)", hudStyle);
        string[] tuneNames = { "MOTOR", "PNEUS", "SUSPENSAO", "FREIO", "PESO", "NITRO" };
        int[] tuneLevels = { tuneEngine, tuneTires, tuneSuspension, tuneBrakes, tuneWeight, tuneNitro };
        float tuneW = (innerW - 16f * u) / 3f;
        for (int i = 0; i < 6; i++)
        {
            float bx = x + (i % 3) * (tuneW + 8f * u);
            float by = ty + 38f * u + (i / 3) * 62f * u;
            string label = tuneNames[i] + " " + tuneLevels[i] + "/5";
            if (GUI.Button(new Rect(bx, by, tuneW, 54f * u), label, buttonStyle))
            {
                if (i == 0) BuyTune(ref tuneEngine);
                else if (i == 1) BuyTune(ref tuneTires);
                else if (i == 2) BuyTune(ref tuneSuspension);
                else if (i == 3) BuyTune(ref tuneBrakes);
                else if (i == 4) { BuyTune(ref tuneWeight); ApplyCarSpec(); }
                else BuyTune(ref tuneNitro);
            }
        }
        float by2 = ty + 38f * u + 2f * 62f * u + 8f * u;
        float halfW = (innerW - 10f * u) / 2f;
        float quarterW = (innerW - 18f * u) / 4f;
        if (GUI.Button(new Rect(x, by2, quarterW, 54f * u), "PINTURA", buttonStyle))
        {
            paintIndex = (paintIndex + 1) % paintColors.Length;
            ApplyPaint();
        }
        if (GUI.Button(new Rect(x + (quarterW + 6f * u), by2, quarterW, 54f * u), "RODAS", buttonStyle))
        {
            wheelStyle = (wheelStyle + 1) % 4;
            ApplyCustomization();
        }
        if (GUI.Button(new Rect(x + (quarterW + 6f * u) * 2f, by2, quarterW, 54f * u), "ALTURA", buttonStyle))
        {
            rideHeight = (rideHeight + 1) % 3;
            ApplyCustomization();
        }
        if (GUI.Button(new Rect(x + (quarterW + 6f * u) * 3f, by2, quarterW, 54f * u),
            neonOn ? "NEON ON" : "NEON OFF", buttonStyle))
        {
            neonOn = !neonOn;
            PlayerPrefs.SetInt("MZ_NEON", neonOn ? 1 : 0);
            PlayerPrefs.Save();
        }
        int repairCost = Mathf.RoundToInt(damage * 3000f);
        string repairLabel = damage > 0.02f ? "REPARAR " + repairCost : "SEM DANO";
        if (GUI.Button(new Rect(x, panel.yMax - 68f * u, halfW, 56f * u), repairLabel, buttonStyle))
        {
            if (damage > 0.02f && credits >= repairCost)
            {
                credits -= repairCost;
                damage = 0f;
                SaveProgress();
            }
        }
        if (GUI.Button(new Rect(x + halfW + 10f * u, panel.yMax - 68f * u, halfW, 56f * u), "VOLTAR", buttonStyle))
            ToggleGarage();
        // Nome do carro atual sobre a vitrine (direita, sem painel por cima).
        GUI.Label(new Rect(safe.xMin + safe.width * 0.44f, h - safe.yMax + 18f * u,
            safe.width * 0.52f, 44f * u), cars[selectedCar].Name, titleStyle);
        GUI.Label(new Rect(safe.xMin + safe.width * 0.44f, h - safe.yMax + 64f * u,
            safe.width * 0.52f, 28f * u),
            "Piloto MZ ao lado  |  pintura/neon/tuning no painel", smallStyle);
    }

    private void BuyTune(ref int level)
    {
        int cost = 1500 * (level + 1);
        if (level >= 5 || credits < cost) return;
        credits -= cost;
        level++;
        SaveProgress();
    }
}


// Repassa impacto do carro (Rigidbody em outro GameObject) para o bootstrap.
public class DamageRelay : MonoBehaviour
{
    public MarginalBootstrap Owner;
    private void OnCollisionEnter(Collision collision)
    {
        if (Owner != null) Owner.RegisterImpact(collision.relativeVelocity.magnitude);
    }
}
