using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    private float dayTime = 0.79f; // noite urbana: postes/farois acesos, referencia dos prints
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
    private Light headlightR, tailLight;
    private GameObject headlightGlowL, headlightGlowR, headlightCone;
    private AudioSource windAudio;
    private string popupText = ""; private float popupTimer, popupScale = 1f;
    private float nearMissCooldown, cameraShake, xpProgress;
    private Material tlRedOn, tlRedOff, tlGreenOn, tlGreenOff;
    private float analogSteer;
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
    private GUIStyle blueButtonStyle, darkButtonStyle, centerStyle, profileStyle;
    private Texture2D circleTex, dialTex, minimapTex;
    private float minimapTimer, currentFps = 60f, toastTimer;
    private string toastText = "";
    private bool menuOpen = true, pauseOpen, settingsOpen, mapOpen;
    private bool characterOpen, shopOpen, standOpen, dailyOpen;
    private int charGender, charHair, charClothes, charOutfit, playerLevel = 3;
    private bool headlightsOn = true;
    private Vector3 garageCenter = new Vector3(180f, 0f, -180f);
    private Vector3 returnPos; private Quaternion returnRot; private bool hasReturn;
    private Transform driverCap, driverVest;
    private Rect gasRect, brakeRect, leftRect, rightRect, handRect, nitroRect, clutchRect;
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
        QualitySettings.pixelLightCount = 4;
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
        charGender = PlayerPrefs.GetInt("MZ_CHAR_GENDER", 0);
        charHair = PlayerPrefs.GetInt("MZ_CHAR_HAIR", 0);
        charClothes = PlayerPrefs.GetInt("MZ_CHAR_CLOTHES", 0);
        charOutfit = PlayerPrefs.GetInt("MZ_CHAR_OUTFIT", 0);
        playerLevel = PlayerPrefs.GetInt("MZ_LEVEL", 3);
        xpProgress = PlayerPrefs.GetFloat("MZ_XP", 0f);
        ApplyQuality();
        EnsureCameraAndSun();
        try { BuildWorld(); } catch (Exception e) { Debug.LogException(e); }
        try { BuildCar(); } catch (Exception e) { Debug.LogException(e); }
        try { BuildDriver(); } catch (Exception e) { Debug.LogException(e); }
        try { BuildTraffic(); } catch (Exception e) { Debug.LogException(e); }
        try { BuildOpponents(); } catch (Exception e) { Debug.LogException(e); }
        try { BuildGarageSet(); } catch (Exception e) { Debug.LogException(e); }
        Time.timeScale = 0f; // lobby/menu inicial
        try { ApplyCarSpec(); } catch (Exception e) { Debug.LogException(e); }
        EnterGarage();
    }

    private void ApplyQuality()
    {
        if (qualityLevel <= 0) { QualitySettings.antiAliasing = 0; QualitySettings.shadowDistance = 26f; QualitySettings.shadowResolution = ShadowResolution.Low; }
        else if (qualityLevel == 1) { QualitySettings.antiAliasing = 2; QualitySettings.shadowDistance = 38f; QualitySettings.shadowResolution = ShadowResolution.Medium; }
        else { QualitySettings.antiAliasing = 4; QualitySettings.shadowDistance = 55f; QualitySettings.shadowResolution = ShadowResolution.High; }
        QualitySettings.pixelLightCount = qualityLevel <= 0 ? 2 : 4;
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

        // Pocinhas de luz dos postes + asfalto molhado: brilho barato que
        // vende noite urbana sem gastar luz pixel em cada poste.
        Material lightPool = Mat(new Color(1f,0.78f,0.42f,0.16f), 0f, 0.9f, 0.7f);
        Material puddle = Mat(new Color(0.10f,0.16f,0.28f,0.55f), 0.85f, 0.98f, 0.25f);
        for (int i = -7; i <= 7; i++)
        {
            float p = i * 55f;
            GameObject pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pool.name = "LuzPosteChao";
            pool.transform.SetParent(worldRoot, false);
            pool.transform.position = new Vector3(7.2f, 0.055f, p);
            pool.transform.localScale = new Vector3(7.5f, 0.012f, 7.5f);
            pool.GetComponent<Renderer>().sharedMaterial = lightPool;
            pool.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(pool.GetComponent<Collider>());
            if (i % 2 == 0)
            {
                GameObject wet = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wet.name = "PocaAsfalto";
                wet.transform.SetParent(worldRoot, false);
                wet.transform.position = new Vector3(-3.4f, 0.052f, p + 22f);
                wet.transform.localScale = new Vector3(4.6f, 0.010f, 7.5f);
                wet.GetComponent<Renderer>().sharedMaterial = puddle;
                wet.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Destroy(wet.GetComponent<Collider>());
            }
        }
        // Skyline distante + lua: profundidade no horizonte noturno.
        Material skyline = Mat(new Color(0.07f,0.09f,0.16f), 0f, 0.3f, 0.18f, true, 1);
        System.Random skyRng = new System.Random(99);
        for (int i = 0; i < 42; i++)
        {
            float ang = i / 42f * Mathf.PI * 2f;
            float dist = 560f + (float)skyRng.NextDouble() * 90f;
            float bh = 45f + (float)skyRng.NextDouble() * 95f;
            Box("Skyline", null, new Vector3(Mathf.Cos(ang) * dist, bh * 0.5f, Mathf.Sin(ang) * dist),
                new Vector3(34f, bh, 34f), skyline);
        }
        GameObject moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        moon.name = "LuaMZ";
        moon.transform.position = new Vector3(-330f, 210f, 470f);
        moon.transform.localScale = Vector3.one * 26f;
        moon.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.95f,0.96f,0.90f), 0f, 0.2f, 1.5f);
        moon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(moon.GetComponent<Collider>());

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
            Transform ped = BuildPerson(new Vector3(-52f + i * 8f, 0f, 10.5f),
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
        // Sem collider: NPC nunca vira parede no caminho do carro.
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
        DressPerson(driverRoot, charGender == 1 ? "People/kenney-mulher-a" : "People/piloto-mz", "parado", true);
        driverCap = Box("BoneMZ", driverRoot, new Vector3(0f, 1.98f, 0.02f),
            new Vector3(0.46f, 0.14f, 0.48f), Mat(new Color(0.08f,0.10f,0.16f), 0f, 0.5f)).transform;
        Box("AbaMZ", driverCap, new Vector3(0f, -0.03f, 0.36f),
            new Vector3(0.44f, 0.04f, 0.30f), Mat(new Color(0.20f,0.45f,1f), 0f, 0.5f));
        driverVest = Box("CamisetaMZ", driverRoot, new Vector3(0f, 1.24f, 0.20f),
            new Vector3(0.58f, 0.66f, 0.05f), Mat(Color.white, 0f, 0.55f)).transform;
        ApplyCharacterStyle();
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
        headlight.shadows = LightShadows.None;
        hl.transform.localPosition = new Vector3(-0.62f, 0.55f, 2.2f);
        GameObject hlR = new GameObject("FarolR");
        hlR.transform.SetParent(carRoot, false);
        hlR.transform.localPosition = new Vector3(0.62f, 0.55f, 2.2f);
        headlightR = hlR.AddComponent<Light>();
        headlightR.type = LightType.Spot;
        headlightR.spotAngle = 52f; headlightR.range = 55f; headlightR.intensity = 0f;
        headlightR.color = new Color(1f, 0.94f, 0.78f);
        headlightR.shadows = LightShadows.None;
        Material glowMat = Mat(new Color(1f,0.92f,0.66f,0.55f), 0f, 0.4f, 2.6f);
        headlightGlowL = Box("FarolBrilhoL", carRoot, new Vector3(-0.62f, 0.18f, 2.34f),
            new Vector3(0.52f, 0.20f, 0.05f), glowMat);
        headlightGlowR = Box("FarolBrilhoR", carRoot, new Vector3(0.62f, 0.18f, 2.34f),
            new Vector3(0.52f, 0.20f, 0.05f), glowMat);
        headlightCone = Box("ConeFarol", carRoot, new Vector3(0f, 0.10f, 8.2f),
            new Vector3(3.4f, 0.03f, 11.5f), Mat(new Color(1f,0.88f,0.58f,0.10f), 0f, 0.9f, 0.8f));
        headlightCone.GetComponent<Renderer>().shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObject tl = new GameObject("LanternaLuz");
        tl.transform.SetParent(carRoot, false);
        tl.transform.localPosition = new Vector3(0f, 0.35f, -2.35f);
        tailLight = tl.AddComponent<Light>();
        tailLight.type = LightType.Point;
        tailLight.color = new Color(1f, 0.10f, 0.12f);
        tailLight.range = 6f; tailLight.intensity = 0f;
        tailLight.shadows = LightShadows.None;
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
        windAudio = carRoot.gameObject.AddComponent<AudioSource>();
        windAudio.clip = noiseClip; windAudio.loop = true;
        windAudio.volume = 0f; windAudio.pitch = 0.55f; windAudio.spatialBlend = 0f;
        windAudio.Play();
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
        StartCity();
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
    private void FixGltfMaterials(GameObject holder, bool isCar, string resource = "")
    {
        Renderer[] allRends = holder.GetComponentsInChildren<Renderer>(true);
        for (int ri = 0; ri < allRends.Length; ri++)
        {
            Renderer r = allRends[ri];
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material src = mats[i];
                if (src == null) continue;
                Material fixedMat;
                bool useMaterialCache = !resource.StartsWith("People/");
                if (!useMaterialCache || !fixedMaterials.TryGetValue(src, out fixedMat) || fixedMat == null)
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
                    // Kenney/props usam vertex colors sem textura: Standard
                    // ignora e sai manequim branco. Usa a cor media real
                    // dos vertices; se ainda for branco, paleta por peca.
                    if (tex == null && col.r > 0.92f && col.g > 0.92f && col.b > 0.92f)
                    {
                        Mesh mesh = null;
                        MeshFilter mf = r.GetComponent<MeshFilter>();
                        SkinnedMeshRenderer smr = r as SkinnedMeshRenderer;
                        if (mf != null) mesh = mf.sharedMesh;
                        else if (smr != null) mesh = smr.sharedMesh;
                        if (mesh != null && mesh.colors != null && mesh.colors.Length > 0)
                        {
                            Color sum = Color.black; int n = 0;
                            int step = Mathf.Max(1, mesh.colors.Length / 256);
                            for (int vi = 0; vi < mesh.colors.Length; vi += step)
                            { sum += mesh.colors[vi]; n++; }
                            if (n > 0) col = sum / n;
                        }
                    }
                    if (tex == null && col.r > 0.90f && col.g > 0.90f && col.b > 0.90f)
                    {
                        Color[] palette =
                        {
                            new Color(0.72f,0.50f,0.36f), new Color(0.16f,0.38f,0.85f),
                            new Color(0.85f,0.22f,0.20f), new Color(0.12f,0.13f,0.20f),
                            new Color(0.15f,0.62f,0.34f), new Color(0.92f,0.62f,0.12f),
                            new Color(0.45f,0.25f,0.75f), new Color(0.25f,0.28f,0.34f),
                        };
                        string nm = (r.name + " " + src.name).ToLowerInvariant();
                        if (nm.Contains("skin") || nm.Contains("head") || nm.Contains("face")) col = palette[0];
                        else if (nm.Contains("hair")) col = new Color(0.24f,0.14f,0.08f);
                        else if (nm.Contains("pant") || nm.Contains("leg")) col = palette[3];
                        else if (nm.Contains("shoe")) col = new Color(0.90f,0.90f,0.92f);
                        else col = palette[Mathf.Abs(ri + resource.Length) % palette.Length];
                    }
                    fixedMat = Mat(Color.white, isCar ? 0.18f : 0.02f, isCar ? 0.72f : 0.38f);
                    fixedMat = new Material(fixedMat);
                    fixedMat.mainTexture = tex;
                    fixedMat.color = col;
                    if (useMaterialCache) fixedMaterials[src] = fixedMat;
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
        FixGltfMaterials(holder, resource.StartsWith("Cars/"), resource);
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
                string rn = r.transform.name;
                bool accessory = rn == "BoneMZ" || rn == "AbaMZ" || rn == "CamisetaMZ";
                if (!accessory && !r.transform.IsChildOf(holder.transform)) r.enabled = false;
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
        Box("PlacaMZ", wheelOverlayRoot, new Vector3(0f, -0.08f, -spec.Length*0.512f),
            new Vector3(0.52f, 0.16f, 0.02f), Mat(new Color(0.94f,0.95f,0.96f), 0.1f, 0.6f));
        Box("PlacaFaixaMZ", wheelOverlayRoot, new Vector3(0f, -0.08f, -spec.Length*0.518f),
            new Vector3(0.44f, 0.05f, 0.01f), Mat(new Color(0.10f,0.30f,0.85f), 0f, 0.5f));
        PlayerPrefs.SetInt("MZ_WHEELS", wheelStyle);
        PlayerPrefs.SetInt("MZ_RIDE", rideHeight);
        PlayerPrefs.Save();
    }

    public void RegisterImpact(float impact)
    {
        if (impact < 4f) return;
        damage = Mathf.Clamp01(damage + (impact - 4f) * 0.02f);
        cameraShake = Mathf.Min(0.35f, cameraShake + impact * 0.02f);
        if (impact > 9f) ShowPopup("BATIDA!");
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

    private void ComputeControlRects()
    {
        Rect safe = Screen.safeArea;
        float h = Screen.height;
        float left = safe.xMin, right = safe.xMax, bottom = h - safe.yMin;
        float u = Mathf.Clamp(h / 900f, 0.72f, 1.30f);
        float arrow = 132f * u;
        leftRect = new Rect(left + 24f * u, bottom - arrow - 24f * u, arrow, arrow);
        rightRect = new Rect(left + 36f * u + arrow, bottom - arrow - 24f * u, arrow, arrow);
        float pedalW = 118f * u, pedalH = 230f * u;
        gasRect = new Rect(right - 24f * u - pedalW, bottom - pedalH - 24f * u, pedalW, pedalH);
        brakeRect = new Rect(right - 36f * u - pedalW * 2f, bottom - pedalH * 0.78f - 24f * u, pedalW, pedalH * 0.78f);
        handRect = new Rect(right - 150f * u - pedalW * 2f, bottom - pedalH - 150f * u, 104f * u, 104f * u);
        nitroRect = new Rect(right - 24f * u - pedalW, bottom - pedalH - 132f * u, pedalW, 84f * u);
        clutchRect = new Rect(left + 24f * u, bottom - arrow - 132f * u, 150f * u, 84f * u);
    }

    private void ReadTouchControls()
    {
        ComputeControlRects();
        touchGas = touchBrake = touchLeft = touchRight = touchHand = touchNitro = false;
        analogSteer = 0f;
        if (menuOpen || garageOpen || characterOpen || shopOpen || standOpen ||
            pauseOpen || settingsOpen || mapOpen || dailyOpen) return;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            Vector2 p = new Vector2(t.position.x, Screen.height - t.position.y);
            if (gasRect.Contains(p)) touchGas = true;
            if (brakeRect.Contains(p)) touchBrake = true;
            if (leftRect.Contains(p)) { touchLeft = true; analogSteer = -Mathf.Clamp01((leftRect.center.x - p.x) / (leftRect.width * 0.5f) + 0.55f); }
            if (rightRect.Contains(p)) { touchRight = true; analogSteer = Mathf.Clamp01((p.x - rightRect.center.x) / (rightRect.width * 0.5f) + 0.55f); }
            if (handRect.Contains(p)) touchHand = true;
            if (nitroRect.Contains(p)) touchNitro = true;
            if (clutchRect.Contains(p) && t.phase == TouchPhase.Began) touchClutch = true;
        }
        if (Input.GetMouseButton(0))
        {
            Vector2 p = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            if (gasRect.Contains(p)) touchGas = true;
            if (brakeRect.Contains(p)) touchBrake = true;
            if (leftRect.Contains(p)) touchLeft = true;
            if (rightRect.Contains(p)) touchRight = true;
            if (handRect.Contains(p)) touchHand = true;
            if (nitroRect.Contains(p)) touchNitro = true;
        }
    }

    private void Update()
    {
        if (cam == null || sun == null || carRoot == null || rb == null) return;
        if (toastTimer > 0f) toastTimer -= Time.unscaledDeltaTime;
        ReadTouchControls();
        bool keyW = false, keyS = false, keyA = false, keyD = false;
        bool keySpace = false, keyShift = false;
        try
        {
            keyW = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            keyS = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            keyA = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            keyD = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            keySpace = Input.GetKey(KeyCode.Space);
            keyShift = Input.GetKey(KeyCode.LeftShift);
            if (Input.GetKeyDown(KeyCode.E)) touchClutch = true;
            if (Input.GetKeyDown(KeyCode.C)) cameraMode = 1 - cameraMode;
            if (Input.GetKeyDown(KeyCode.R) && !menuOpen && !garageOpen) ResetCar();
            if (Input.GetKeyDown(KeyCode.G) && !menuOpen) ToggleGarage();
        }
        catch (Exception) { /* touch continua valendo mesmo sem teclado */ }
        bool driving = !menuOpen && !garageOpen && !characterOpen && !shopOpen &&
            !standOpen && !pauseOpen && !settingsOpen && !mapOpen && !dailyOpen;
        throttle = driving && (keyW || touchGas) ? 1f : 0f;
        brake = driving && (keyS || touchBrake) ? 1f : 0f;
        steerInput = 0f;
        if (driving && keyA) steerInput -= 1f;
        if (driving && keyD) steerInput += 1f;
        if (driving && (touchLeft || touchRight))
            steerInput = Mathf.Clamp(analogSteer != 0f ? analogSteer : (touchLeft ? -1f : 1f), -1f, 1f);
        handbrake = driving && (keySpace || touchHand);
        nitroHeld = driving && (keyShift || touchNitro);
        if (touchClutch && driving) clutchTimer = 0.45f;
        touchClutch = false;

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
        if (popupTimer > 0f) { popupTimer -= Time.unscaledDeltaTime; popupScale = Mathf.Lerp(popupScale, 1f, Time.unscaledDeltaTime * 7f); }
        nearMissCooldown -= Time.deltaTime;
        if (nearMissCooldown <= 0f && rb.linearVelocity.magnitude > 16f && !menuOpen && !garageOpen)
        {
            for (int i = 0; i < traffic.Count; i++)
            {
                Vector3 to = traffic[i].position - carRoot.position; to.y = 0f;
                float lateral = Mathf.Abs(Vector3.Dot(to, carRoot.right));
                float along = Vector3.Dot(to, carRoot.forward);
                if (lateral > 1.7f && lateral < 3.4f && along > -1f && along < 3f)
                {
                    nearMissCooldown = 2.5f;
                    driftCombo = Mathf.Min(5f, driftCombo + 0.5f);
                    credits += 150; SaveProgress(); GainXp(18f);
                    ShowPopup("QUASE!  +$150");
                    break;
                }
            }
        }
        bool greenPhase = (Time.unscaledTime % 12f) < 7f;
        if (tlRedOn == null)
        {
            tlRedOn = Mat(new Color(1f,0.08f,0.05f), 0f, 0.4f, 2.2f);
            tlRedOff = Mat(new Color(0.30f,0.03f,0.03f), 0f, 0.4f, 0.15f);
            tlGreenOn = Mat(new Color(0.08f,1f,0.30f), 0f, 0.4f, 2.2f);
            tlGreenOff = Mat(new Color(0.03f,0.28f,0.09f), 0f, 0.4f, 0.15f);
        }
        Material redOn = tlRedOn, redOff = tlRedOff, greenOn = tlGreenOn, greenOff = tlGreenOff;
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
            ShowPopup("CHECKPOINT  +$800");
            GainXp(45f);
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
        if (menuOpen || garageOpen || characterOpen || shopOpen || standOpen ||
            pauseOpen || settingsOpen || mapOpen || dailyOpen ||
            rb == null || carRoot == null) return;
        if (rb.IsSleeping()) rb.WakeUp();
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
                int banked = Mathf.RoundToInt(driftChain * 0.45f);
                credits += banked;
                if (banked >= 120) { ShowPopup("DRIFT  +$" + banked); GainXp(driftChain * 0.02f); }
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
        if (windAudio != null)
        {
            windAudio.volume = Mathf.Clamp01(Mathf.Abs(fSpeed) / 70f) * 0.20f;
            windAudio.pitch = 0.5f + Mathf.Abs(fSpeed) * 0.012f;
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
            Vector3 target = (garageOpen || menuOpen || characterOpen || shopOpen || standOpen)
                ? carRoot.position + carRoot.right * 2.7f + carRoot.forward * 0.4f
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
                Quaternion.Euler((garageOpen || menuOpen || characterOpen) ? -125f + Mathf.Sin(t * 5f) * 18f
                    : Mathf.Cos(t * 1.7f) * 7f, 0f, -6f);
            if (driverAnim != null)
            {
                string want = (garageOpen || menuOpen || characterOpen) ? "acenar" : "parado";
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
        float headIntensity = headlightsOn ? (daylight < 0.65f ? 260f : 70f) : 0f;
        if (headlight != null) headlight.intensity = headIntensity;
        if (headlightR != null) headlightR.intensity = headIntensity;
        if (tailLight != null) tailLight.intensity = headlightsOn ? (brake > 0f ? 26f : 9f) : 0f;
        bool glowVisible = headlightsOn && daylight < 0.80f;
        if (headlightGlowL != null) headlightGlowL.SetActive(glowVisible);
        if (headlightGlowR != null) headlightGlowR.SetActive(glowVisible);
        if (headlightCone != null) headlightCone.SetActive(glowVisible);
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
        if (garageOpen || menuOpen || characterOpen || shopOpen || standOpen)
        {
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            float orbit = Mathf.Sin(Time.unscaledTime * 0.16f) * 0.55f;
            Vector3 center = carRoot.position + Vector3.up * 0.72f + carRoot.right * 0.65f;
            Vector3 desired = carRoot.position +
                Quaternion.Euler(0f, orbit * 28f, 0f) * (carRoot.forward * 6.4f + carRoot.right * 4.6f) +
                Vector3.up * (2.05f + Mathf.Sin(Time.unscaledTime * 0.23f) * 0.18f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, desired,
                1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation,
                Quaternion.LookRotation(center - cam.transform.position, Vector3.up),
                1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            cam.fieldOfView = characterOpen ? 42f : 48f;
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
            float nitroKick = (nitroHeld && nitro > 0f && throttle > 0f) ? 7f : 0f;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView,
                58f + Mathf.Clamp(speed * 0.20f, 0f, 13f) + nitroKick,
                1f - Mathf.Exp(-5f * Time.deltaTime));
            cameraShake = Mathf.Lerp(cameraShake,
                Mathf.Clamp01(driftAngleDeg / 60f) * 0.05f, Time.deltaTime * 4f);
            cam.transform.position += new Vector3(
                Mathf.Sin(Time.time * 47f), Mathf.Cos(Time.time * 53f), 0f) * cameraShake;
        }
    }

    private void AdaptResolution()
    {
        fpsTimer += Time.unscaledDeltaTime;
        fpsAccum += Time.unscaledDeltaTime;
        fpsFrames++;
        if (fpsTimer < 1.2f) return;
        float fps = fpsFrames / Mathf.Max(fpsAccum, 0.001f);
        currentFps = fps;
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

    private void EnterGarage()
    {
        if (carRoot == null || rb == null) return;
        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        carRoot.position = garageCenter + new Vector3(0f, 0.62f, 0f);
        carRoot.rotation = Quaternion.Euler(0f, -24f, 0f);
        if (driverRoot != null)
            driverRoot.position = carRoot.position + carRoot.right * 2.7f;
        rb.Sleep();
    }

    private void StartCity()
    {
        menuOpen = garageOpen = characterOpen = shopOpen = standOpen = false;
        pauseOpen = settingsOpen = mapOpen = dailyOpen = false;
        if (hasReturn)
        {
            carRoot.position = returnPos; carRoot.rotation = returnRot;
            hasReturn = false;
        }
        else
        {
            carRoot.position = new Vector3(3f, 0.8f, -20f);
            carRoot.rotation = Quaternion.identity;
        }
        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        rb.WakeUp();
        Time.timeScale = 1f;
    }

    private void ToggleGarage()
    {
        if (!garageOpen)
        {
            if (!menuOpen && !characterOpen && !shopOpen && !standOpen)
            { returnPos = carRoot.position; returnRot = carRoot.rotation; hasReturn = true; }
            menuOpen = characterOpen = shopOpen = standOpen = false;
            garageOpen = true;
            EnterGarage();
            Time.timeScale = 0f;
        }
        else
        {
            garageOpen = false;
            StartCity();
        }
        touchGas = touchBrake = touchLeft = touchRight = touchHand = touchNitro = false;
    }

    private void BuildGarageSet()
    {
        Transform root = new GameObject("GaragemInteriorMZ").transform;
        root.position = garageCenter;
        Material floor = Mat(new Color(0.34f,0.33f,0.32f), 0.05f, 0.65f);
        Material wall = Mat(new Color(0.62f,0.60f,0.56f), 0f, 0.45f);
        Material darkWall = Mat(new Color(0.16f,0.15f,0.17f), 0f, 0.5f);
        Material steel = Mat(new Color(0.22f,0.26f,0.34f), 0.7f, 0.7f);
        Material warm = Mat(new Color(1f,0.72f,0.34f), 0f, 0.4f, 2.0f);
        Material orange = Mat(new Color(1f,0.42f,0.06f), 0.2f, 0.55f, 0.35f);
        Box("PisoGaragem", root, new Vector3(0f,-0.06f,0f), new Vector3(30f,0.12f,24f), floor);
        Box("TapeteCarro", root, new Vector3(0f,0.015f,0f), new Vector3(7.5f,0.03f,5.2f),
            Mat(new Color(0.55f,0.34f,0.12f), 0f, 0.6f));
        Box("ParedeFundo", root, new Vector3(0f,4f,-9f), new Vector3(30f,8f,0.4f), wall);
        Box("ParedeEsq", root, new Vector3(-13f,4f,0f), new Vector3(0.4f,8f,24f), darkWall);
        Box("ParedeDir", root, new Vector3(13f,4f,0f), new Vector3(0.4f,8f,24f), wall);
        Box("Teto", root, new Vector3(0f,8.1f,0f), new Vector3(30f,0.3f,24f), darkWall);
        for (int i = 0; i < 4; i++)
            Box("Luminaria", root, new Vector3(-8f + i * 5.3f, 7.75f, 1f),
                new Vector3(3.6f,0.10f,0.35f), warm);
        // Elevador com segundo carro proprio elevado.
        Box("ElevadorL", root, new Vector3(-7.6f,2.4f,-5.5f), new Vector3(0.45f,4.8f,0.45f), steel);
        Box("ElevadorR", root, new Vector3(-3.4f,2.4f,-5.5f), new Vector3(0.45f,4.8f,0.45f), steel);
        Box("CarroElevado", root, new Vector3(-5.5f,3.15f,-5.5f), new Vector3(4.5f,0.62f,1.85f),
            Mat(new Color(0.08f,0.45f,0.30f), 0.55f, 0.85f));
        Box("CabineElevada", root, new Vector3(-5.7f,3.75f,-5.5f), new Vector3(2.1f,0.58f,1.65f),
            Mat(new Color(0.08f,0.12f,0.18f), 0.7f, 0.9f));
        Box("FaixaElevado", root, new Vector3(-5.5f,3.20f,-4.55f), new Vector3(4.52f,0.20f,0.04f),
            Mat(new Color(0.95f,0.18f,0.55f), 0.3f, 0.7f, 0.5f));
        // Prateleiras, armarios, bancada e pneus.
        for (int i = 0; i < 4; i++)
        {
            Box("Prateleira", root, new Vector3(7.5f,1.1f + i * 1.05f,-8.55f),
                new Vector3(6.5f,0.12f,0.65f), steel);
            for (int k = 0; k < 5; k++)
                Box("CaixaFerramenta", root, new Vector3(5.2f + k * 1.15f,1.42f + i * 1.05f,-8.55f),
                    new Vector3(0.62f,0.52f,0.45f),
                    Mat(new Color(0.25f + k * 0.13f,0.32f,0.62f - k * 0.08f),0.2f,0.55f));
        }
        Box("Bancada", root, new Vector3(9.8f,0.85f,-3.5f), new Vector3(4.6f,0.18f,1.1f), steel);
        Box("Armario", root, new Vector3(11.8f,1.7f,1.5f), new Vector3(1.2f,3.4f,3.2f), orange);
        for (int i = 0; i < 6; i++)
        {
            GameObject tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tire.name = "PneuGaragem";
            tire.transform.SetParent(root, false);
            tire.transform.localPosition = new Vector3(-11.4f, 0.36f + (i / 2) * 0.72f, -2f + (i % 2) * 1.0f);
            tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            tire.transform.localScale = new Vector3(0.72f,0.30f,0.72f);
            tire.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.05f,0.05f,0.06f),0f,0.35f);
            Destroy(tire.GetComponent<Collider>());
        }
        Box("PainelMZ", root, new Vector3(1.5f,5.8f,-8.72f), new Vector3(7f,1.25f,0.08f),
            Mat(new Color(0.06f,0.16f,0.42f),0.2f,0.6f,0.7f));
        Box("FaixaPainelMZ", root, new Vector3(1.5f,5.25f,-8.66f), new Vector3(7f,0.16f,0.08f), orange);
        GameObject warmGo = new GameObject("LuzGaragem");
        warmGo.transform.SetParent(root, false);
        warmGo.transform.localPosition = new Vector3(2f,6.8f,3f);
        Light warmLight = warmGo.AddComponent<Light>();
        warmLight.type = LightType.Point;
        warmLight.color = new Color(1f,0.72f,0.42f);
        warmLight.range = 24f; warmLight.intensity = 180f;
    }

    private void ApplyCharacterStyle()
    {
        Color[] hair = { new Color(0.24f,0.14f,0.08f), new Color(0.05f,0.05f,0.06f),
            new Color(0.78f,0.58f,0.28f), new Color(0.75f,0.18f,0.35f) };
        Color[] clothes = { Color.white, new Color(0.16f,0.38f,0.90f),
            new Color(0.90f,0.24f,0.18f), new Color(0.10f,0.62f,0.34f) };
        Color[] outfits = { new Color(0.08f,0.10f,0.16f), new Color(1f,0.45f,0.05f),
            new Color(0.45f,0.20f,0.78f), new Color(0.08f,0.55f,0.62f) };
        if (driverCap != null)
        {
            Renderer capR = driverCap.GetComponent<Renderer>();
            if (capR != null) capR.sharedMaterial = Mat(hair[Mathf.Clamp(charHair,0,3)],0f,0.5f);
        }
        if (driverVest != null)
        {
            Renderer vestR = driverVest.GetComponent<Renderer>();
            if (vestR != null) vestR.sharedMaterial =
                Mat(clothes[Mathf.Clamp(charClothes,0,3)],0f,0.55f);
            driverVest.localScale = new Vector3(0.58f, charOutfit == 0 ? 0.66f : 0.78f, 0.05f);
            if (charOutfit > 0 && vestR != null)
                vestR.sharedMaterial = Mat(outfits[Mathf.Clamp(charOutfit,0,3)],0f,0.55f);
        }
        PlayerPrefs.SetInt("MZ_CHAR_GENDER", charGender);
        PlayerPrefs.SetInt("MZ_CHAR_HAIR", charHair);
        PlayerPrefs.SetInt("MZ_CHAR_CLOTHES", charClothes);
        PlayerPrefs.SetInt("MZ_CHAR_OUTFIT", charOutfit);
        PlayerPrefs.Save();
    }

    private void SetDriverGender(int gender)
    {
        if (charGender == gender) { ApplyCharacterStyle(); return; }
        charGender = gender;
        if (driverRoot != null)
        {
            for (int i = driverRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = driverRoot.GetChild(i);
                if (child.name.StartsWith("Modelo_")) Destroy(child.gameObject);
                else
                    foreach (Renderer r in child.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            }
            DressPerson(driverRoot, gender == 1 ? "People/kenney-mulher-a" : "People/piloto-mz",
                characterOpen ? "acenar" : "parado", true);
        }
        ApplyCharacterStyle();
    }

    // Feedback imediato (psicologia do jogador sem dark pattern): toda
    // conquista aparece na hora, grande, com o valor ganho.
    private void ShowPopup(string text)
    {
        popupText = text; popupTimer = 1.6f; popupScale = 1.45f;
    }

    private void GainXp(float amount)
    {
        xpProgress += amount;
        float need = 300f + playerLevel * 120f;
        if (xpProgress >= need)
        {
            xpProgress -= need;
            playerLevel++;
            credits += 1500;
            ShowPopup("NIVEL " + playerLevel + "  +$1.500");
        }
        PlayerPrefs.SetInt("MZ_LEVEL", playerLevel);
        PlayerPrefs.SetFloat("MZ_XP", xpProgress);
        PlayerPrefs.Save();
    }

    private void ShowToast(string text)
    {
        toastText = text; toastTimer = 3.2f;
    }

    private static Texture2D UiTex(Color c)
    {
        Texture2D t = new Texture2D(4, 4);
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
        t.Apply();
        return t;
    }
private static Texture2D CircleTexture(bool dial)
    {
        const int size = 256;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), c) / (size * 0.5f);
            Color col = Color.clear;
            if (d <= 1f)
            {
                col = dial ? new Color(0.03f,0.10f,0.11f,0.92f)
                           : new Color(0.04f,0.06f,0.09f,0.58f);
                if (d > 0.94f) col = new Color(0.92f,0.78f,0.42f,0.95f);
                if (dial)
                {
                    float ang = Mathf.Atan2(y - c.y, x - c.x) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;
                    // Arco vermelho do giro alto (topo/direita do mostrador).
                    if (d > 0.80f && d < 0.93f && ang > 18f && ang < 112f)
                        col = new Color(0.92f,0.10f,0.10f,0.95f);
                    // Tiques do conta-giros.
                    float tick = Mathf.Abs(((ang + 225f) % 27f) - 13.5f);
                    if (d > 0.82f && d < 0.92f && tick > 12.4f)
                        col = new Color(0.95f,0.96f,0.97f,0.95f);
                }
            }
            t.SetPixel(x, y, col);
        }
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
        centerStyle = new GUIStyle(GUI.skin.label)
            { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
              normal = { textColor = Color.white } };
        profileStyle = new GUIStyle(GUI.skin.label)
            { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight,
              normal = { textColor = Color.white } };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 19, fontStyle = FontStyle.Bold };
        buttonStyle.normal.background = UiTex(new Color(0.04f,0.06f,0.10f,0.72f));
        buttonStyle.hover.background = UiTex(new Color(0.10f,0.14f,0.20f,0.85f));
        buttonStyle.active.background = UiTex(new Color(1f,0.45f,0.05f,0.92f));
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.active.textColor = Color.white;
        buttonStyle.alignment = TextAnchor.MiddleCenter;
        buttonStyle.border = new RectOffset(8,8,8,8);
        blueButtonStyle = new GUIStyle(buttonStyle);
        blueButtonStyle.normal.background = UiTex(new Color(0.30f,0.52f,1f,0.96f));
        blueButtonStyle.hover.background = UiTex(new Color(0.38f,0.60f,1f,0.98f));
        blueButtonStyle.active.background = UiTex(new Color(1f,0.45f,0.05f,0.96f));
        blueButtonStyle.alignment = TextAnchor.MiddleLeft;
        blueButtonStyle.padding = new RectOffset(28, 12, 8, 8);
        darkButtonStyle = new GUIStyle(buttonStyle);
        darkButtonStyle.normal.background = UiTex(new Color(0.05f,0.06f,0.09f,0.92f));
        darkButtonStyle.hover.background = UiTex(new Color(0.12f,0.14f,0.20f,0.95f));
        darkButtonStyle.active.background = UiTex(new Color(0.30f,0.52f,1f,0.96f));
        darkButtonStyle.alignment = TextAnchor.MiddleLeft;
        darkButtonStyle.padding = new RectOffset(24, 12, 8, 8);
        circleTex = CircleTexture(false);
        dialTex = CircleTexture(true);
    }

    private void DrawProfile(float right, float top, float u)
    {
        float pw = 520f * u, ph = 76f * u;
        Rect box = new Rect(right - pw - 16f * u, top + 14f * u, pw, ph);
        Color old = GUI.color;
        GUI.color = new Color(0.03f,0.04f,0.07f,0.88f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = new Color(0.30f,0.52f,1f,0.95f);
        GUI.DrawTexture(new Rect(box.x, box.yMax - 4f * u, box.width, 4f * u), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(box.x + 14f * u, box.y + 6f * u, 230f * u, 30f * u),
            charGender == 1 ? "Pilota MZ" : "Piloto MZ", hudStyle);
        GUI.Label(new Rect(box.xMax - 150f * u, box.y + 8f * u, 132f * u, 28f * u),
            "Nivel " + playerLevel, profileStyle);
        GUI.Label(new Rect(box.x + 14f * u, box.y + 40f * u, box.width - 28f * u, 28f * u),
            "$ " + credits.ToString("N0") + "    Drift " + Mathf.RoundToInt(driftScore) +
            "    @junior9yz", smallStyle);
        DrawBar(box.x + 14f * u, box.yMax - 12f * u, box.width - 28f * u, 6f * u,
            xpProgress / Mathf.Max(1f, 300f + playerLevel * 120f), new Color(0.30f,0.85f,0.45f));
    }

    private void DrawToast(float w, float h, float u)
    {
        if (toastTimer <= 0f || string.IsNullOrEmpty(toastText)) return;
        Rect box = new Rect(w * 0.5f - 300f * u, h * 0.12f, 600f * u, 58f * u);
        Color old = GUI.color;
        GUI.color = new Color(0.05f,0.35f,0.55f,0.94f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(box, toastText, centerStyle);
    }


    private void OnGUI()
    {
        EnsureStyles();
        float w = Screen.width, h = Screen.height;
        Rect safe = Screen.safeArea;
        float left = safe.xMin, right = safe.xMax;
        float top = h - safe.yMax, bottom = h - safe.yMin;
        float u = Mathf.Clamp(h / 900f, 0.72f, 1.30f);
        titleStyle.fontSize = Mathf.RoundToInt(34f * u);
        hudStyle.fontSize = Mathf.RoundToInt(26f * u);
        smallStyle.fontSize = Mathf.RoundToInt(17f * u);
        centerStyle.fontSize = Mathf.RoundToInt(22f * u);
        profileStyle.fontSize = Mathf.RoundToInt(18f * u);
        buttonStyle.fontSize = Mathf.RoundToInt(19f * u);
        blueButtonStyle.fontSize = Mathf.RoundToInt(22f * u);
        darkButtonStyle.fontSize = Mathf.RoundToInt(21f * u);
        if (rb == null || carRoot == null)
        {
            GUI.Label(new Rect(left + 26f * u, top + 16f * u, 420f * u, 40f * u), "MARGINAL ZERO", titleStyle);
            GUI.Label(new Rect(left + 26f * u, top + 58f * u, 420f * u, 26f * u), "Carregando...", smallStyle);
            return;
        }
        if (characterOpen) { DrawCharacter(w, h, left, right, top, bottom, u); DrawToast(w,h,u); return; }
        if (standOpen) { DrawStand(w, h, left, right, top, bottom, u); DrawToast(w,h,u); return; }
        if (shopOpen) { DrawShop(w, h, left, right, top, bottom, u); DrawToast(w,h,u); return; }
        if (garageOpen) { DrawGarage(w, h); DrawToast(w,h,u); return; }
        if (settingsOpen) { DrawSettings(w, h, u); DrawToast(w,h,u); return; }
        if (menuOpen) { DrawMenu(w, h, left, right, top, bottom, u); DrawToast(w,h,u); return; }
        if (mapOpen) { DrawMap(w, h, u); return; }
        if (pauseOpen) { DrawPause(w, h, u); return; }

        ComputeControlRects();
        float fSpeed = Vector3.Dot(rb.linearVelocity, carRoot.forward);
        int kmh = Mathf.RoundToInt(Mathf.Abs(fSpeed) * 3.6f);
        string gearText = fSpeed < -0.5f ? "R" :
            (Mathf.Abs(fSpeed) < 0.5f && throttle <= 0f ? "N" : gear.ToString());
        float rpm = Mathf.Clamp01(rpm01);

        // HUD na base dos prints: minimapa circular, conta-giros redondo,
        // pedais translucidos e setas circulares. Identidade Marginal Zero.
        DrawMinimap(left, top, u);
        if (GUI.Button(new Rect(left + 18f * u, top + 16f * u, 58f * u, 58f * u), "II", buttonStyle))
        { pauseOpen = true; Time.timeScale = 0f; }
        GUI.Label(new Rect(left + 250f * u, top + 22f * u, 150f * u, 34f * u),
            Mathf.RoundToInt(currentFps) + " FPS", hudStyle);
        GUI.Label(new Rect(right - 430f * u, top + 18f * u, 250f * u, 34f * u),
            "$ " + credits.ToString("N0") + "  +", hudStyle);

        float dial = 252f * u;
        Rect dialRect = new Rect(right - dial - 22f * u, top + 14f * u, dial, dial);
        GUI.DrawTexture(dialRect, dialTex);
        GUI.Label(new Rect(dialRect.x, dialRect.y + dial * 0.30f, dial, 28f * u), "RPM x1000", centerStyle);
        GUI.Label(new Rect(dialRect.x, dialRect.y + dial * 0.40f, dial, 30f * u), "MARGINAL", centerStyle);
        float needleAngle = -135f + rpm * 270f;
        Matrix4x4 oldMatrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(needleAngle, dialRect.center);
        Color oldColor = GUI.color;
        GUI.color = new Color(1f,0.16f,0.12f,1f);
        GUI.DrawTexture(new Rect(dialRect.center.x - 3f * u, dialRect.center.y - dial * 0.40f,
            6f * u, dial * 0.40f), Texture2D.whiteTexture);
        GUI.color = oldColor;
        GUI.matrix = oldMatrix;
        Rect speedBox = new Rect(dialRect.center.x - 78f * u, dialRect.y + dial * 0.62f, 156f * u, 48f * u);
        GUI.color = new Color(0.72f,0.92f,0.88f,0.94f);
        GUI.DrawTexture(speedBox, Texture2D.whiteTexture);
        GUI.color = Color.black;
        GUI.Label(speedBox, kmh.ToString("000") + " km/h", centerStyle);
        GUI.color = oldColor;
        GUI.Label(new Rect(dialRect.x, dialRect.y + dial * 0.82f, dial, 28f * u),
            "Marcha " + gearText, centerStyle);
        // Boost/nitro pequeno ao lado do conta-giros.
        Rect boost = new Rect(dialRect.x - 92f * u, top + 34f * u, 80f * u, 80f * u);
        GUI.DrawTexture(boost, dialTex);
        GUI.Label(new Rect(boost.x - 8f * u, boost.y + 54f * u, 96f * u, 24f * u), "BOOST", centerStyle);
        DrawBar(boost.x + 10f * u, boost.y + 34f * u, 60f * u, 10f * u, nitro,
            new Color(0.15f,0.85f,1f));

        if (driftChain > 1f)
            GUI.Label(new Rect(w * 0.5f - 230f * u, h * 0.18f, 500f * u, 42f * u),
                "DRIFT " + Mathf.RoundToInt(driftAngleDeg) + " graus  +" +
                Mathf.RoundToInt(driftChain) + "  x" + driftCombo.ToString("0.0"), hudStyle);
        if (driftEventTimer > 0f)
            GUI.Label(new Rect(w * 0.5f - 230f * u, h * 0.18f + 46f * u, 540f * u, 36f * u),
                "EVENTO DRIFT " + Mathf.CeilToInt(driftEventTimer) + "s  pontos " +
                Mathf.RoundToInt(driftEventScore), hudStyle);
        if (raceActive)
            GUI.Label(new Rect(w * 0.5f - 230f * u, top + 18f * u, 540f * u, 42f * u),
                "CORRIDA  " + RacePosition() + "/6   " + raceTimer.ToString("0.0") + "s   checkpoint " +
                (raceCheckpoint + 1) + "/" + checkpoints.Length, hudStyle);
        if (damage > 0.02f)
            GUI.Label(new Rect(w * 0.5f - 230f * u, bottom - 52f * u, 540f * u, 32f * u),
                "DANO " + Mathf.RoundToInt(damage * 100f) + "% - repare na garagem", centerStyle);

        // Botoes pequenos: camera, farol, foto, garagem/mapa/corrida.
        float sb = 62f * u;
        if (GUI.Button(new Rect(right - sb - 18f * u, top + dial + 28f * u, sb, sb), "CAM", buttonStyle))
            cameraMode = 1 - cameraMode;
        if (GUI.Button(new Rect(right - sb * 2f - 28f * u, top + dial + 28f * u, sb, sb),
            headlightsOn ? "FAROL" : "LUZ", buttonStyle))
            headlightsOn = !headlightsOn;
        if (GUI.Button(new Rect(left + 18f * u, top + 252f * u, 118f * u, 54f * u), "GARAGEM", buttonStyle))
            ToggleGarage();
        if (GUI.Button(new Rect(left + 146f * u, top + 252f * u, 96f * u, 54f * u), "MAPA", buttonStyle))
        { mapOpen = true; Time.timeScale = 0f; }
        if (GUI.Button(new Rect(left + 18f * u, top + 316f * u, 118f * u, 54f * u), "CORRIDA", buttonStyle))
            StartRace();
        if (GUI.Button(new Rect(left + 146f * u, top + 316f * u, 96f * u, 54f * u), "RESET", buttonStyle))
            ResetCar();

        // Controles desenhados; o toque real e lido em ReadTouchControls
        // (multi-touch: acelerar + virar + drift ao mesmo tempo).
        DrawTouchControl(leftRect, "<", touchLeft, true, u);
        DrawTouchControl(rightRect, ">", touchRight, true, u);
        DrawTouchControl(clutchRect, "EMBREAGEM", touchClutch, false, u);
        DrawTouchControl(handRect, "FREIO\nMAO", handbrake, true, u);
        DrawTouchControl(brakeRect, "v\nv", touchBrake, false, u);
        DrawTouchControl(gasRect, "^\n^", touchGas, false, u);
        DrawTouchControl(nitroRect, "NITRO", touchNitro, false, u);
        if (popupTimer > 0f && !string.IsNullOrEmpty(popupText))
        {
            GUIStyle pop = new GUIStyle(centerStyle);
            pop.fontSize = Mathf.RoundToInt(40f * u * popupScale);
            Color oldPop = GUI.color;
            GUI.color = new Color(1f, 0.82f, 0.25f, Mathf.Clamp01(popupTimer));
            GUI.Label(new Rect(w * 0.5f - 420f * u, h * 0.30f, 840f * u, 70f * u), popupText, pop);
            GUI.color = oldPop;
        }
        // Objetivo sempre visivel: o jogador sabe o proximo passo.
        GUI.Label(new Rect(w * 0.5f - 320f * u, top + 64f * u, 640f * u, 32f * u),
            raceActive ? "Passe os checkpoints e chegue em 1o"
                       : "Siga o arco azul: checkpoint + evento drift", centerStyle);
        DrawToast(w, h, u);
    }

    private void DrawTouchControl(Rect rect, string label, bool active, bool round, float u)
    {
        Color old = GUI.color;
        GUI.color = active ? new Color(1f,0.45f,0.05f,0.78f)
                           : new Color(0.08f,0.10f,0.14f,0.52f);
        if (round) GUI.DrawTexture(rect, circleTex);
        else GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(rect, label, centerStyle);
    }


    private void DrawMenu(float w, float h, float left, float right, float top, float bottom, float u)
    {
        // Base dos prints, identidade propria: painel esquerdo azul,
        // perfil no topo e card do carro em destaque a direita.
        float panelW = Mathf.Min(w * 0.36f, 620f * u);
        Color old = GUI.color;
        GUI.color = new Color(0.04f,0.05f,0.08f,0.88f);
        GUI.DrawTexture(new Rect(0f, 0f, panelW, h), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(left + 30f * u, top + 24f * u, panelW - 50f * u, 52f * u),
            "MARGINAL ZERO", titleStyle);
        GUI.Label(new Rect(left + 32f * u, top + 78f * u, panelW - 50f * u, 30f * u),
            "Drift de rua sem paywall", smallStyle);
        float bw = panelW - 28f * u, bh = 66f * u, x = 14f * u;
        float y = top + 150f * u;
        if (GUI.Button(new Rect(x, y, bw, bh + 22f * u), ">   CONTINUAR", blueButtonStyle))
            StartCity();
        y += bh + 46f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "GARAGEM", blueButtonStyle)) ToggleGarage();
        y += bh + 10f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "RECOMPENSA DIARIA", blueButtonStyle)) dailyOpen = true;
        y += bh + 10f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "CAPTURA DE TELA", blueButtonStyle))
        {
            StartCoroutine(CapturePhoto());
        }
        y += bh + 10f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "AJUSTES", blueButtonStyle)) settingsOpen = true;
        y += bh + 10f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "LOJA", blueButtonStyle)) shopOpen = true;
        y += bh + 10f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "MAPA", blueButtonStyle))
        { menuOpen = false; mapOpen = true; Time.timeScale = 0f; }
        y += bh + 10f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "STAND DE AUTOMOVEIS", blueButtonStyle)) standOpen = true;
        DrawProfile(right, top, u);
        // Card do carro atual (sem preco real: so creditos do jogo).
        float cardW = 430f * u, cardH = 190f * u;
        Rect card = new Rect(right - cardW - 28f * u, top + 126f * u, cardW, cardH);
        GUI.color = new Color(0.10f,0.05f,0.16f,0.90f);
        GUI.DrawTexture(card, Texture2D.whiteTexture);
        GUI.color = new Color(0.92f,0.18f,0.48f,0.92f);
        GUI.DrawTexture(new Rect(card.x, card.y, card.width, 7f * u), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(card.x + 20f * u, card.y + 18f * u, cardW - 36f * u, 42f * u),
            cars[selectedCar].Name.ToUpperInvariant(), hudStyle);
        GUI.Label(new Rect(card.x + 20f * u, card.y + 66f * u, cardW - 36f * u, 30f * u),
            Mathf.RoundToInt(cars[selectedCar].TopSpeed * 3.6f) + " km/h  |  Drift " +
            cars[selectedCar].Drift.ToString("0.00"), smallStyle);
        GUI.Label(new Rect(card.x + 20f * u, card.y + 104f * u, cardW - 36f * u, 30f * u),
            Owned(selectedCar) ? "Na sua garagem" : "$ " + cars[selectedCar].Cost + " creditos do jogo",
            smallStyle);
        if (GUI.Button(new Rect(card.x + 20f * u, card.yMax - 58f * u, 190f * u, 44f * u),
            "PERSONAGEM", blueButtonStyle))
        { menuOpen = false; characterOpen = true; }
        if (GUI.Button(new Rect(card.x + 222f * u, card.yMax - 58f * u, 188f * u, 44f * u),
            "CORRIDA", darkButtonStyle))
            StartRace();
        if (dailyOpen) DrawDaily(w, h, u);
    }

    private IEnumerator CapturePhoto()
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0f, 0f, Screen.width, Screen.height), 0, 0);
        shot.Apply();
        try
        {
            File.WriteAllBytes(Application.persistentDataPath + "/marginal-zero.png", shot.EncodeToPNG());
            ShowToast("Captura salva no aparelho");
        }
        catch (Exception e) { ShowToast("Nao foi possivel salvar a captura"); Debug.LogWarning(e.Message); }
        Destroy(shot);
    }

    private void DrawDaily(float w, float h, float u)
    {
        Color old = GUI.color;
        GUI.color = new Color(0.02f,0.03f,0.06f,0.82f);
        GUI.DrawTexture(new Rect(0f,0f,w,h), Texture2D.whiteTexture);
        GUI.color = old;
        Rect box = new Rect(w * 0.5f - 330f * u, h * 0.28f, 660f * u, 300f * u);
        GUI.color = new Color(0.07f,0.10f,0.18f,0.98f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(box.x + 28f * u, box.y + 24f * u, box.width - 56f * u, 48f * u),
            "RECOMPENSA DIARIA", titleStyle);
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        bool claimed = PlayerPrefs.GetString("MZ_DAILY", "") == today;
        GUI.Label(new Rect(box.x + 28f * u, box.y + 92f * u, box.width - 56f * u, 64f * u),
            claimed ? "Ja coletada hoje. Volte amanha para mais creditos."
                    : "+2.500 creditos do jogo, sem pagar nada.", hudStyle);
        if (GUI.Button(new Rect(box.x + 28f * u, box.yMax - 92f * u, 280f * u, 64f * u),
            claimed ? "COLETADO" : "COLETAR", blueButtonStyle) && !claimed)
        {
            credits += 2500;
            PlayerPrefs.SetString("MZ_DAILY", today);
            SaveProgress();
            ShowToast("+2.500 creditos");
            dailyOpen = false;
        }
        if (GUI.Button(new Rect(box.xMax - 308f * u, box.yMax - 92f * u, 280f * u, 64f * u),
            "FECHAR", darkButtonStyle))
            dailyOpen = false;
    }

    private void DrawShop(float w, float h, float left, float right, float top, float bottom, float u)
    {
        Color old = GUI.color;
        GUI.color = new Color(0.03f,0.04f,0.07f,0.90f);
        GUI.DrawTexture(new Rect(0f,0f,w,h), Texture2D.whiteTexture);
        GUI.color = old;
        DrawProfile(right, top, u);
        GUI.Label(new Rect(left + 34f * u, top + 26f * u, 700f * u, 54f * u), "LOJA MZ", titleStyle);
        GUI.Label(new Rect(left + 36f * u, top + 84f * u, 900f * u, 32f * u),
            "So creditos ganhos jogando. Nada de dinheiro real.", hudStyle);
        float bw = 430f * u, bh = 92f * u, x = left + 36f * u, y = top + 150f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "PINTURA ESPECIAL  $1.500", blueButtonStyle))
        {
            if (credits >= 1500) { credits -= 1500; paintIndex = (paintIndex + 1) % paintColors.Length; ApplyPaint(); SaveProgress(); ShowToast("Pintura aplicada"); }
            else ShowToast("Creditos insuficientes");
        }
        if (GUI.Button(new Rect(x + bw + 20f * u, y, bw, bh), "NEON / RODAS  $2.000", blueButtonStyle))
        {
            if (credits >= 2000) { credits -= 2000; neonOn = true; wheelStyle = (wheelStyle + 1) % 4; ApplyCustomization(); SaveProgress(); ShowToast("Neon e rodas aplicados"); }
            else ShowToast("Creditos insuficientes");
        }
        y += bh + 20f * u;
        int repair = Mathf.RoundToInt(damage * 3000f);
        if (GUI.Button(new Rect(x, y, bw, bh), "REPARO COMPLETO  $" + repair, darkButtonStyle))
        {
            if (damage > 0.02f && credits >= repair) { credits -= repair; damage = 0f; SaveProgress(); ShowToast("Carro reparado"); }
            else ShowToast(damage <= 0.02f ? "Sem dano" : "Creditos insuficientes");
        }
        if (GUI.Button(new Rect(x + bw + 20f * u, y, bw, bh), "STAND DE AUTOMOVEIS", darkButtonStyle))
        { shopOpen = false; standOpen = true; }
        if (GUI.Button(new Rect(left + 36f * u, bottom - 104f * u, 300f * u, 68f * u), "< VOLTAR", darkButtonStyle))
        { shopOpen = false; menuOpen = true; }
    }

    private void DrawStand(float w, float h, float left, float right, float top, float bottom, float u)
    {
        Color old = GUI.color;
        GUI.color = new Color(0.03f,0.04f,0.07f,0.90f);
        GUI.DrawTexture(new Rect(0f,0f,w,h), Texture2D.whiteTexture);
        GUI.color = old;
        DrawProfile(right, top, u);
        GUI.Label(new Rect(left + 34f * u, top + 26f * u, 800f * u, 54f * u),
            "STAND DE AUTOMOVEIS", titleStyle);
        float listY = top + 108f * u;
        float listH = bottom - listY - 112f * u;
        float rowH = 76f * u;
        Rect listRect = new Rect(left + 34f * u, listY, w * 0.62f, listH);
        Rect viewRect = new Rect(0f, 0f, listRect.width - 26f * u, cars.Length * rowH);
        garageScroll = GUI.BeginScrollView(listRect, garageScroll, viewRect);
        for (int i = 0; i < cars.Length; i++)
        {
            float y = i * rowH;
            GUI.color = i == selectedCar ? new Color(0.30f,0.52f,1f,0.42f)
                                         : new Color(0.08f,0.10f,0.16f,0.92f);
            GUI.DrawTexture(new Rect(0f, y, viewRect.width, rowH - 8f * u), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(18f * u, y + 8f * u, viewRect.width - 230f * u, 34f * u), cars[i].Name, hudStyle);
            GUI.Label(new Rect(18f * u, y + 42f * u, viewRect.width - 230f * u, 28f * u),
                Mathf.RoundToInt(cars[i].TopSpeed * 3.6f) + " km/h  |  Drift " + cars[i].Drift.ToString("0.00"), smallStyle);
            string action = i == selectedCar ? "USANDO" : (Owned(i) ? "USAR" : "$ " + cars[i].Cost);
            if (GUI.Button(new Rect(viewRect.width - 202f * u, y + 10f * u, 184f * u, 52f * u), action, blueButtonStyle))
            {
                if (Owned(i)) { selectedCar = i; ApplyCarSpec(); }
                else if (credits >= cars[i].Cost)
                {
                    credits -= cars[i].Cost;
                    PlayerPrefs.SetInt("MZ_OWNED_" + i, 1);
                    selectedCar = i; ApplyCarSpec(); SaveProgress();
                    ShowToast(cars[i].Name + " na garagem");
                }
                else ShowToast("Creditos insuficientes");
            }
        }
        GUI.EndScrollView();
        GUI.Label(new Rect(right - 430f * u, top + 150f * u, 400f * u, 42f * u), cars[selectedCar].Name, hudStyle);
        GUI.Label(new Rect(right - 430f * u, top + 198f * u, 400f * u, 64f * u),
            "Carro em destaque na garagem.\nTudo liberavel jogando.", smallStyle);
        if (GUI.Button(new Rect(left + 34f * u, bottom - 96f * u, 300f * u, 68f * u), "< VOLTAR", darkButtonStyle))
        { standOpen = false; menuOpen = true; }
        if (GUI.Button(new Rect(right - 360f * u, bottom - 96f * u, 326f * u, 68f * u), "PARA A CIDADE", blueButtonStyle))
            StartCity();
    }

    private void DrawCharacter(float w, float h, float left, float right, float top, float bottom, float u)
    {
        DrawProfile(right, top, u);
        float panelW = Mathf.Min(w * 0.40f, 680f * u);
        Color old = GUI.color;
        GUI.color = new Color(0.03f,0.04f,0.07f,0.78f);
        GUI.DrawTexture(new Rect(0f,0f,panelW,h), Texture2D.whiteTexture);
        GUI.color = old;
        if (GUI.Button(new Rect(left + 24f * u, top + 22f * u, 74f * u, 64f * u), "<", darkButtonStyle))
        { characterOpen = false; garageOpen = true; }
        GUI.Label(new Rect(left + 34f * u, top + 112f * u, panelW - 60f * u, 44f * u),
            "SEUS PERSONAGENS", hudStyle);
        Rect slot = new Rect(left + 34f * u, top + 168f * u, 190f * u, 150f * u);
        GUI.color = new Color(0.05f,0.10f,0.22f,0.96f);
        GUI.DrawTexture(slot, Texture2D.whiteTexture);
        GUI.color = new Color(0.95f,0.96f,0.98f,1f);
        GUI.DrawTexture(new Rect(slot.x, slot.y, slot.width, 4f * u), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(slot.x, slot.yMax - 4f * u, slot.width, 4f * u), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(slot.x + 12f * u, slot.y + 58f * u, slot.width - 24f * u, 42f * u),
            charGender == 1 ? "PILOTA MZ" : "PILOTO MZ", centerStyle);
        GUI.Label(new Rect(slot.x + 12f * u, slot.y + 106f * u, slot.width - 24f * u, 32f * u),
            "Nivel " + playerLevel, centerStyle);
        for (int i = 0; i < 3; i++)
        {
            Rect empty = new Rect(left + 244f * u + (i % 2) * 210f * u,
                top + 168f * u + (i / 2) * 162f * u, 190f * u, 150f * u);
            if (i == 2) empty.x = left + 34f * u;
            GUI.color = new Color(0.04f,0.07f,0.14f,0.92f);
            GUI.DrawTexture(empty, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(empty, "+", titleStyle);
        }
        float y = bottom - 330f * u;
        float bw = panelW - 68f * u, bh = 56f * u, x = left + 34f * u;
        GUI.Label(new Rect(x, y - 48f * u, bw, 40f * u), "GENERO", hudStyle);
        if (GUI.Button(new Rect(x, y, bw * 0.48f, bh), "MASC.", charGender == 0 ? blueButtonStyle : darkButtonStyle))
            SetDriverGender(0);
        if (GUI.Button(new Rect(x + bw * 0.52f, y, bw * 0.48f, bh), "FEM.", charGender == 1 ? blueButtonStyle : darkButtonStyle))
            SetDriverGender(1);
        y += bh + 18f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "CABELO  " + (charHair + 1) + "/4", darkButtonStyle))
        { charHair = (charHair + 1) % 4; ApplyCharacterStyle(); }
        y += bh + 12f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "ROUPAS  " + (charClothes + 1) + "/4", darkButtonStyle))
        { charClothes = (charClothes + 1) % 4; ApplyCharacterStyle(); }
        y += bh + 12f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "TRAJES  " + (charOutfit + 1) + "/4", darkButtonStyle))
        { charOutfit = (charOutfit + 1) % 4; ApplyCharacterStyle(); }
        if (GUI.Button(new Rect(right - 390f * u, bottom - 150f * u, 356f * u, 76f * u), "ALTERAR", blueButtonStyle))
        { ApplyCharacterStyle(); ShowToast("Personagem salvo"); characterOpen = false; garageOpen = true; }
        GUI.Label(new Rect(right - 520f * u, top + 126f * u, 490f * u, 40f * u),
            "Personagem ao lado do carro", hudStyle);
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
            if (!menuOpen && !pauseOpen && !garageOpen) Time.timeScale = 1f;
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

private void RefreshMinimapTexture()
    {
        const int size = 160;
        if (minimapTex == null) minimapTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        const float worldRange = 920f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = x / (float)size - 0.5f;
            float ny = y / (float)size - 0.5f;
            float d = Mathf.Sqrt(nx * nx + ny * ny) * 2f;
            Color col = Color.clear;
            if (d <= 1f)
            {
                col = new Color(0.05f,0.08f,0.10f,0.94f);
                float wx = nx * worldRange;
                float wz = ny * worldRange;
                float gx = Mathf.Abs(wx - Mathf.Round(wx / 60f) * 60f);
                float gz = Mathf.Abs(wz - Mathf.Round(wz / 60f) * 60f);
                if ((gx < 7f || gz < 7f) && Mathf.Abs(wx) < 370f && Mathf.Abs(wz) < 370f)
                    col = new Color(0.88f,0.90f,0.92f,0.96f);
                if (Mathf.Abs(Mathf.Abs(wx) - 420f) < 9f || Mathf.Abs(Mathf.Abs(wz) - 420f) < 9f)
                    col = new Color(1f,0.52f,0.10f,0.98f);
                if (d > 0.93f) col = new Color(0.92f,0.78f,0.42f,0.98f);
            }
            minimapTex.SetPixel(x, y, col);
        }
        System.Action<Vector3, Color, int> dot = (pos, col, rad) =>
        {
            int cx = Mathf.RoundToInt((pos.x / worldRange + 0.5f) * size);
            int cy = Mathf.RoundToInt((pos.z / worldRange + 0.5f) * size);
            for (int yy = cy - rad; yy <= cy + rad; yy++)
            for (int xx = cx - rad; xx <= cx + rad; xx++)
                if (xx >= 0 && xx < size && yy >= 0 && yy < size)
                    minimapTex.SetPixel(xx, yy, col);
        };
        for (int i = 0; i < traffic.Count; i++) dot(traffic[i].position, Color.white, 2);
        for (int i = 0; i < opponents.Count; i++)
            dot(opponents[i].position, new Color(1f,0.25f,0.20f), 3);
        dot(checkpoints[checkpointIndex % checkpoints.Length], new Color(0.35f,1f,0.35f), 4);
        dot(carRoot.position, new Color(1f,0.85f,0.10f), 4);
        minimapTex.Apply();
    }

    private void DrawMinimap(float left, float top, float u)
    {
        minimapTimer -= Time.unscaledDeltaTime;
        if (minimapTex == null || minimapTimer <= 0f)
        { RefreshMinimapTexture(); minimapTimer = 0.50f; }
        float mapSize = 218f * u;
        Rect map = new Rect(left + 22f * u, top + 14f * u, mapSize, mapSize);
        GUI.DrawTexture(map, minimapTex);
        GUI.Label(new Rect(map.x, map.yMax + 4f * u, mapSize, 28f * u), "Centro", centerStyle);
    }


    private void DrawGarage(float w, float h)
    {
        Rect safe = Screen.safeArea;
        float left = safe.xMin, right = safe.xMax;
        float top = h - safe.yMax, bottom = h - safe.yMin;
        float u = Mathf.Clamp(h / 900f, 0.72f, 1.30f);
        DrawProfile(right, top, u);
        // Icones a esquerda, carro + personagem no centro, cards a direita.
        float ib = 68f * u, ix = left + 24f * u, iy = top + 24f * u;
        if (GUI.Button(new Rect(ix, iy, ib, ib), "<", darkButtonStyle))
        { garageOpen = false; menuOpen = true; }
        if (GUI.Button(new Rect(ix + ib + 12f * u, iy, ib, ib), "AJUSTES", darkButtonStyle))
            settingsOpen = true;
        if (GUI.Button(new Rect(ix, iy + ib + 14f * u, ib, ib), "7", darkButtonStyle))
            dailyOpen = true;
        if (GUI.Button(new Rect(ix, iy + (ib + 14f * u) * 2f, ib, ib), "PESSOAS", darkButtonStyle))
        { garageOpen = false; characterOpen = true; }
        GUI.Label(new Rect(left + 34f * u, bottom - 190f * u, 520f * u, 46f * u),
            cars[selectedCar].Name, titleStyle);
        GUI.Label(new Rect(left + 36f * u, bottom - 142f * u, 620f * u, 32f * u),
            Mathf.RoundToInt(cars[selectedCar].TopSpeed * 3.6f) + " km/h  |  Drift " +
            cars[selectedCar].Drift.ToString("0.00") + "  |  Creditos " + credits, hudStyle);
        // Personalizacao/tuning compactos embaixo a esquerda.
        float bw = 150f * u, bh = 56f * u, x = left + 34f * u, y = bottom - 96f * u;
        if (GUI.Button(new Rect(x, y, bw, bh), "PINTURA", darkButtonStyle))
        { paintIndex = (paintIndex + 1) % paintColors.Length; ApplyPaint(); }
        if (GUI.Button(new Rect(x + bw + 10f * u, y, bw, bh), "RODAS", darkButtonStyle))
        { wheelStyle = (wheelStyle + 1) % 4; ApplyCustomization(); }
        if (GUI.Button(new Rect(x + (bw + 10f * u) * 2f, y, bw, bh), "ALTURA", darkButtonStyle))
        { rideHeight = (rideHeight + 1) % 3; ApplyCustomization(); }
        if (GUI.Button(new Rect(x + (bw + 10f * u) * 3f, y, bw, bh), neonOn ? "NEON ON" : "NEON OFF", darkButtonStyle))
        { neonOn = !neonOn; PlayerPrefs.SetInt("MZ_NEON", neonOn ? 1 : 0); PlayerPrefs.Save(); }
        float ty = y - 76f * u;
        string[] tuneNames = { "MOTOR", "PNEUS", "SUSP.", "FREIO", "PESO", "NITRO" };
        int[] tuneLevels = { tuneEngine, tuneTires, tuneSuspension, tuneBrakes, tuneWeight, tuneNitro };
        for (int i = 0; i < 6; i++)
        {
            float bx = x + i * (bw * 0.72f + 8f * u);
            if (GUI.Button(new Rect(bx, ty, bw * 0.72f, 52f * u),
                tuneNames[i] + " " + tuneLevels[i] + "/5", buttonStyle))
            {
                if (i == 0) BuyTune(ref tuneEngine);
                else if (i == 1) BuyTune(ref tuneTires);
                else if (i == 2) BuyTune(ref tuneSuspension);
                else if (i == 3) BuyTune(ref tuneBrakes);
                else if (i == 4) { BuyTune(ref tuneWeight); ApplyCarSpec(); }
                else BuyTune(ref tuneNitro);
            }
        }
        int repairCost = Mathf.RoundToInt(damage * 3000f);
        if (GUI.Button(new Rect(x, ty - 66f * u, 210f * u, 54f * u),
            damage > 0.02f ? "REPARAR $" + repairCost : "SEM DANO", darkButtonStyle))
        {
            if (damage > 0.02f && credits >= repairCost)
            { credits -= repairCost; damage = 0f; SaveProgress(); ShowToast("Carro reparado"); }
        }
        if (GUI.Button(new Rect(x + 222f * u, ty - 66f * u, 230f * u, 54f * u), "STAND", darkButtonStyle))
        { garageOpen = false; standOpen = true; }
        // Cards grandes a direita.
        float cardW = 430f * u, cardH = 112f * u;
        Rect personCard = new Rect(right - cardW - 28f * u, bottom - cardH * 2f - 42f * u, cardW, cardH);
        Rect cityCard = new Rect(right - cardW - 28f * u, bottom - cardH - 24f * u, cardW, cardH);
        if (GUI.Button(personCard, "PERSONAGEM", blueButtonStyle))
        { garageOpen = false; characterOpen = true; }
        if (GUI.Button(cityCard, "PARA A CIDADE", darkButtonStyle))
            StartCity();
        if (dailyOpen) DrawDaily(w, h, u);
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
