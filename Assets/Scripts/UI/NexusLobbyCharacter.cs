using UnityEngine;

/// <summary>
/// Dedicated lobby operator presentation. It isolates the operator from the match
/// arena and restores the gameplay camera when the lobby closes.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusLobbyCharacter : MonoBehaviour
{
    private const int LobbyLayer = 5; // Built-in UI layer.
    private GameObject model;
    private GameObject backdrop;
    private GameObject pedestal;
    private GameObject pedestalAccent;
    private GameObject pedestalWarmAccent;
    private GameObject floorShadow;
    private GameObject keyLight;
    private GameObject rimLight;
    private GameObject fillLight;
    private Material pedestalWarmMaterial;
    private ParticleSystem ambientParticles;
    private Transform pivot;
    private Vector3 cameraBasePosition;
    private Quaternion cameraBaseRotation;
    private Camera lobbyCamera;
    private CameraClearFlags previousClearFlags;
    private Color previousBackgroundColor;
    private int previousCullingMask;
    private bool cameraStateCaptured;
    private Texture2D backdropTexture;
    private Material backdropMaterial;
    private Mesh pedestalRingMesh;
    private Material pedestalBaseMaterial;
    private Material pedestalRingMaterial;
    private Material pedestalShadowMaterial;
    private Material particleMaterial;
    private bool shown;
    private bool presentationActive = true;
    private float phase;
    private float operatorBaseScale = 1.45f;
    private float baseYaw; // 352: yaw mundial do operador (em pe)
    private float userYaw;
    private bool touchDragging;
    private Vector2 lastTouchPosition;

    public bool IsShown => shown;

    public void SetPresentationActive(bool active)
    {
        presentationActive = active;
        if (ambientParticles == null)
            return;
        if (active && shown) ambientParticles.Play();
        else ambientParticles.Pause();
    }

    public void Show()
    {
        if (shown)
            return;

        Camera camera = Camera.main;
        if (camera == null)
            return;

        NexusBotMatchSpawner spawner = FindAnyObjectByType<NexusBotMatchSpawner>();
        GameObject prefab = spawner != null ? spawner.BotPrefab : null;

        // Keep the lobby presentation alive even if the match bot prefab is
        // not assigned. The operator is optional; the backdrop and podium are not.
        shown = true;
        phase = 0f;
        userYaw = 0f; // Round 299: sempre abre de frente
        lobbyCamera = camera;
        previousClearFlags = camera.clearFlags;
        previousBackgroundColor = camera.backgroundColor;
        previousCullingMask = camera.cullingMask;
        cameraStateCaptured = true;
        cameraBasePosition = camera.transform.localPosition;
        cameraBaseRotation = camera.transform.localRotation;

        // Render only the lobby backdrop and operator. The match arena is no
        // longer visible behind menus, settings, or the HUD editor.
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.035f, 0.115f, 0.145f, 1f);
        camera.cullingMask = 1 << LobbyLayer;
        // 307: profundidade sem piscada. UM quad unico de backdrop
        // (textura assada: skyline, hangar, chao) bem atras do
        // operador, sem pecas sobrepostas/z-fighting. Nada de disco,
        // pedestal, aneis ou particulas (306). Nome novo para a
        // limpeza da 306 nao desligar este backdrop.
        CreateBackdrop(camera);
        CreateLobbyLighting(camera);

        if (prefab != null)
        {
            pivot = new GameObject("NEXUS_Lobby_Operator").transform;
            pivot.SetParent(transform, false);
            model = Instantiate(prefab, pivot);
            model.name = "NEXUS_Lobby_Operator_Model";
            model.transform.localPosition = Vector3.zero;
            // The pivot already faces the camera; applying another 180 degrees made the operator turn away.
            model.transform.localRotation = Quaternion.identity;
            // 337 (absorvido de 284/285): um operador so - residuo
            // procedural do prefab fora, modelo original visivel.
            Transform[] parts = model.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < parts.Length; i++)
            {
                string n = parts[i].name;
                if (n.StartsWith("NEXUS_R8_") || n.StartsWith("NEXUS_R282_") ||
                    n.StartsWith("NEXUS_R283_") || n == "NEXUS_R12_Detail" ||
                    n.StartsWith("NEXUS_R12_Part") ||
                    n.StartsWith("NEXUS_R12_Plate"))
                    parts[i].gameObject.SetActive(false);
            }
            NexusBotMatchSpawner.NormalizeSingleCharacter(model); // 338: um operador so
            SetLayerRecursively(model, LobbyLayer);

            // One shadowless cyan directional rim light keeps the operator readable
            // without introducing expensive real-time shadow maps on mobile.
            GameObject rimLightObject = new GameObject("NEXUS_Lobby_Rim_Light");
            rimLightObject.transform.SetParent(pivot, false);
            rimLightObject.transform.localRotation = Quaternion.Euler(18f, 145f, 0f);
            Light rimLight = rimLightObject.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = NexusVisualTheme.Cyan;
            rimLight.intensity = 0.72f;
            rimLight.shadows = LightShadows.None;
            rimLight.cullingMask = 1 << LobbyLayer;

            MonoBehaviour[] behaviours = model.GetComponentsInChildren<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is NexusBotAI || behaviours[i] is FPSPlayerController ||
                    behaviours[i] is FPSWeapon || behaviours[i] is NexusPlayerHealth ||
                    behaviours[i] is CharacterController)
                    behaviours[i].enabled = false;
            }

            Collider[] colliders = model.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;

            PositionInFrontOf(camera);
        }
        else
        {
            Debug.LogWarning("NEXUS Lobby: BotPrefab ausente; exibindo cenário do lobby sem operador.");
        }
    }
    private void CreateBackdrop(Camera camera)
    {
        backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.name = "R307_LobbyBackdrop";
        backdrop.layer = LobbyLayer;
        Collider collider = backdrop.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);

        backdrop.transform.SetParent(camera.transform, false);
        backdrop.transform.localPosition = new Vector3(0f, 0f, 11.5f);
        backdrop.transform.localRotation = Quaternion.identity;

        float height = 2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 11.5f;
        float width = height * Mathf.Max(0.5f, camera.aspect);
        backdrop.transform.localScale = new Vector3(width, height, 1f);

        // Brighter two-tone navy field with a cyan halo and diagonal hangar bands.
        // The texture is baked once, so it adds no real-time lighting cost.
        const int texWidth = 384;
        const int texHeight = 256;
        backdropTexture = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false);
        backdropTexture.name = "NEXUS_Lobby_Backdrop_Texture";
        backdropTexture.wrapMode = TextureWrapMode.Clamp;
        backdropTexture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[texWidth * texHeight];
        Color upper = new Color(0.075f, 0.175f, 0.215f, 1f);
        Color lower = new Color(0.020f, 0.060f, 0.085f, 1f);
        Vector2 haloCenter = new Vector2(0.52f, 0.48f);
        for (int y = 0; y < texHeight; y++)
        {
            float t = y / (float)(texHeight - 1);
            for (int x = 0; x < texWidth; x++)
            {
                float nx = x / (float)(texWidth - 1);
                Color c = Color.Lerp(lower, upper, t);

                float glow = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, t), haloCenter) * 2.35f);
                c += new Color(0.025f, 0.11f, 0.13f, 0f) * glow;

                float haloRadius = Vector2.Distance(new Vector2(nx, t), haloCenter);
                float haloRing = Mathf.Exp(-Mathf.Pow((haloRadius - 0.27f) * 13f, 2f));
                c += new Color(0.025f, 0.15f, 0.17f, 0f) * haloRing;

                float diagonalA = nx + t * 0.42f;
                float diagonalB = nx + t * 0.42f;
                float bandA = Mathf.Exp(-Mathf.Pow((diagonalA - 0.42f) * 8f, 2f));
                float bandB = Mathf.Exp(-Mathf.Pow((diagonalB - 1.04f) * 8f, 2f));
                c += new Color(0.035f, 0.075f, 0.105f, 0f) * bandA;
                c += new Color(0.045f, 0.095f, 0.12f, 0f) * bandB;

                float edgeDistance = Vector2.Distance(new Vector2(nx, t), new Vector2(0.5f, 0.52f));
                float vignette = Mathf.Clamp(1f - Mathf.Pow(edgeDistance * 1.25f, 2f) * 0.24f, 0.62f, 1f);
                c *= vignette;
                // Round 298: hangar legivel - faixas verticais de luz nas
                // laterais, linha de horizonte e chao mais escuro embaixo,
                // em vez do vazio preto atras do operador.
                float stripA = Mathf.Exp(-Mathf.Pow((nx - 0.16f) * 26f, 2f));
                float stripB = Mathf.Exp(-Mathf.Pow((nx - 0.84f) * 26f, 2f));
                c += new Color(0.05f, 0.16f, 0.18f, 0f) * (stripA + stripB) *
                     Mathf.Clamp01(1f - Mathf.Abs(t - 0.55f) * 1.6f);
                float horizon = Mathf.Exp(-Mathf.Pow((t - 0.20f) * 34f, 2f));
                c += new Color(0.10f, 0.20f, 0.22f, 0f) * horizon;
                if (t < 0.20f)
                    c *= Mathf.Lerp(0.45f, 1f, t / 0.20f);
                // 307: skyline de vielas ao fundo (silhuetas estaveis,
                // alturas deterministicas por predio) + janelas acesas.
                if (t > 0.20f && t < 0.62f)
                {
                    int building = Mathf.FloorToInt(nx * 14f);
                    float hash = Mathf.Abs(Mathf.Sin(building * 12.9898f) * 43758.5453f) % 1f;
                    float roof = 0.30f + hash * 0.26f;
                    if (t < roof)
                    {
                        float shade = 0.55f + hash * 0.35f;
                        c = Color.Lerp(c, new Color(0.030f, 0.085f, 0.105f, 1f), shade);
                        float winX = (nx * 14f - building) * 6f;
                        float winY = (t - 0.20f) * 26f;
                        float winHash = Mathf.Abs(Mathf.Sin(
                            (building * 31 + Mathf.FloorToInt(winX) * 7 +
                             Mathf.FloorToInt(winY) * 13) * 12.9898f) * 43758.5453f) % 1f;
                        if (winHash > 0.72f &&
                            winX - Mathf.Floor(winX) > 0.35f &&
                            winX - Mathf.Floor(winX) < 0.75f &&
                            winY - Mathf.Floor(winY) > 0.35f &&
                            winY - Mathf.Floor(winY) < 0.75f)
                            c += new Color(0.16f, 0.11f, 0.03f, 0f);
                    }
                }
                // 307: grade do chao em perspectiva (linhas assadas).
                if (t < 0.20f)
                {
                    float depth = 1f - t / 0.20f;
                    float gridX = Mathf.Abs(((nx - 0.5f) * (2f + depth * 9f)) % 1f);
                    float gridY = Mathf.Abs((depth * depth * 7f) % 1f);
                    if (gridX < 0.045f || gridY < 0.07f)
                        c += new Color(0.015f, 0.07f, 0.08f, 0f) * (1f - depth * 0.6f);
                }
                pixels[y * texWidth + x] = c;
            }
        }
        backdropTexture.SetPixels(pixels);
        backdropTexture.Apply(false, true);

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Unlit/Texture");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        if (shader != null)
        {
            backdropMaterial = new Material(shader);
            backdropMaterial.name = "NEXUS_Lobby_Backdrop_Material";
            backdropMaterial.mainTexture = backdropTexture;
            if (backdropMaterial.HasProperty("_BaseMap"))
                backdropMaterial.SetTexture("_BaseMap", backdropTexture);
            if (backdropMaterial.HasProperty("_BaseColor"))
                backdropMaterial.SetColor("_BaseColor", Color.white);
            MeshRenderer renderer = backdrop.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = backdropMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }


    private void CreateAmbientParticles(Camera camera)
    {
        GameObject particleObject = new GameObject("NEXUS_Lobby_Ambient_Particles");
        particleObject.layer = LobbyLayer;
        particleObject.transform.SetParent(camera.transform, false);
        particleObject.transform.localPosition = new Vector3(0f, 0f, 5.2f);
        ambientParticles = particleObject.AddComponent<ParticleSystem>();
        var main = ambientParticles.main;
        main.loop = true;
        main.playOnAwake = true;
        main.maxParticles = 24;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.015f, 0.055f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.025f);
        main.startColor = new Color(0.20f, 0.86f, 0.88f, 0.48f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = ambientParticles.emission;
        emission.rateOverTime = 3f;
        var shape = ambientParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(7f, 3.8f, 0.1f);
        Shader particleShader = Shader.Find("Sprites/Default");
        if (particleShader != null)
        {
            particleMaterial = new Material(particleShader);
            ambientParticles.GetComponent<ParticleSystemRenderer>().material = particleMaterial;
        }
    }
    private void CreatePedestal(Camera camera)
    {
        if (camera == null)
            return;

        pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedestal.name = "NEXUS_Lobby_Pedestal";
        pedestal.layer = LobbyLayer;
        Collider baseCollider = pedestal.GetComponent<Collider>();
        if (baseCollider != null)
            Destroy(baseCollider);
        pedestal.transform.SetParent(camera.transform, false);
        pedestal.transform.localPosition = new Vector3(0f, -1.30f, 3.15f);
        pedestal.transform.localRotation = Quaternion.identity;
        pedestal.transform.localScale = new Vector3(1.05f, 0.09f, 1.05f);

        // Real annular mesh: a slim cyan light ring instead of a flat neon disk.
        pedestalAccent = new GameObject("NEXUS_Lobby_Pedestal_Cyan_Ring");
        pedestalAccent.layer = LobbyLayer;
        pedestalAccent.transform.SetParent(camera.transform, false);
        pedestalAccent.transform.localPosition = new Vector3(0f, -1.198f, 3.15f); // 305: longe do anel quente, sem z-fight
        pedestalAccent.transform.localRotation = Quaternion.identity;
        pedestalAccent.transform.localScale = Vector3.one;
        MeshFilter ringFilter = pedestalAccent.AddComponent<MeshFilter>();
        MeshRenderer ringRenderer = pedestalAccent.AddComponent<MeshRenderer>();
        pedestalRingMesh = CreatePedestalRingMesh();
        ringFilter.sharedMesh = pedestalRingMesh;
        pedestalWarmAccent = new GameObject("NEXUS_Lobby_Pedestal_Orange_Ring");
        pedestalWarmAccent.layer = LobbyLayer;
        pedestalWarmAccent.transform.SetParent(camera.transform, false);
        pedestalWarmAccent.transform.localPosition = new Vector3(0f, -1.190f, 3.15f); // 305
        pedestalWarmAccent.transform.localRotation = Quaternion.identity;
        pedestalWarmAccent.transform.localScale = Vector3.one * 0.82f;
        MeshFilter warmFilter = pedestalWarmAccent.AddComponent<MeshFilter>();
        MeshRenderer warmRenderer = pedestalWarmAccent.AddComponent<MeshRenderer>();
        warmFilter.sharedMesh = pedestalRingMesh;

        floorShadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floorShadow.name = "NEXUS_Lobby_Floor_Shadow";
        floorShadow.layer = LobbyLayer;
        Collider shadowCollider = floorShadow.GetComponent<Collider>();
        if (shadowCollider != null) Destroy(shadowCollider);
        floorShadow.transform.SetParent(camera.transform, false);
        floorShadow.transform.localPosition = new Vector3(0f, -1.36f, 3.17f);
        floorShadow.transform.localScale = new Vector3(1.52f, 0.012f, 1.52f);

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
            lit = Shader.Find("Standard");
        if (lit != null)
        {
            pedestalBaseMaterial = new Material(lit);
            pedestalBaseMaterial.name = "NEXUS_Lobby_Pedestal_Material";
            if (pedestalBaseMaterial.HasProperty("_BaseColor"))
                pedestalBaseMaterial.SetColor("_BaseColor", new Color(0.025f, 0.045f, 0.065f, 1f));
            else if (pedestalBaseMaterial.HasProperty("_Color"))
                pedestalBaseMaterial.SetColor("_Color", new Color(0.025f, 0.045f, 0.065f, 1f));
            pedestal.GetComponent<MeshRenderer>().sharedMaterial = pedestalBaseMaterial;

            pedestalRingMaterial = new Material(lit);
            pedestalRingMaterial.name = "NEXUS_Lobby_Pedestal_Cyan_Ring_Material";
            if (pedestalRingMaterial.HasProperty("_BaseColor"))
                pedestalRingMaterial.SetColor("_BaseColor", NexusVisualTheme.Cyan);
            else if (pedestalRingMaterial.HasProperty("_Color"))
                pedestalRingMaterial.SetColor("_Color", NexusVisualTheme.Cyan);
            if (pedestalRingMaterial.HasProperty("_EmissionColor"))
            {
                pedestalRingMaterial.EnableKeyword("_EMISSION");
                pedestalRingMaterial.SetColor("_EmissionColor", NexusVisualTheme.Cyan * 1.8f);
            }
            ringRenderer.sharedMaterial = pedestalRingMaterial;
            pedestalWarmMaterial = new Material(lit);
            pedestalWarmMaterial.name = "NEXUS_Lobby_Pedestal_Orange_Ring_Material";
            Color warmColor = new Color(1f, 0.34f, 0.10f, 1f);
            if (pedestalWarmMaterial.HasProperty("_BaseColor")) pedestalWarmMaterial.SetColor("_BaseColor", warmColor);
            else if (pedestalWarmMaterial.HasProperty("_Color")) pedestalWarmMaterial.SetColor("_Color", warmColor);
            if (pedestalWarmMaterial.HasProperty("_EmissionColor")) { pedestalWarmMaterial.EnableKeyword("_EMISSION"); pedestalWarmMaterial.SetColor("_EmissionColor", warmColor * 1.2f); }
            warmRenderer.sharedMaterial = pedestalWarmMaterial;

            pedestalShadowMaterial = new Material(lit);
            pedestalShadowMaterial.name = "NEXUS_Lobby_Floor_Shadow_Material";
            Color shadow = new Color(0.005f, 0.025f, 0.04f, 0.48f);
            if (pedestalShadowMaterial.HasProperty("_BaseColor")) pedestalShadowMaterial.SetColor("_BaseColor", shadow);
            else if (pedestalShadowMaterial.HasProperty("_Color")) pedestalShadowMaterial.SetColor("_Color", shadow);
            floorShadow.GetComponent<MeshRenderer>().sharedMaterial = pedestalShadowMaterial;
        }
    }

    private void CreateLobbyLighting(Camera camera)
    {
        keyLight = CreateLobbyLight(camera, "NEXUS_Lobby_Key_Light", new Color(.88f,.95f,1f), 1.65f, new Vector3(0f,1.5f,.8f), new Vector3(24f,0f,0f));
        rimLight = CreateLobbyLight(camera, "NEXUS_Lobby_Cyan_Rim_Light", new Color(.12f,.82f,1f), 1.35f, new Vector3(0f,1.2f,5f), new Vector3(18f,180f,0f));
        fillLight = CreateLobbyLight(camera, "NEXUS_Lobby_Fill_Light", new Color(1f,.62f,.40f), .45f, new Vector3(-1.8f,.4f,1.2f), new Vector3(8f,28f,0f));
    }
    private GameObject CreateLobbyLight(Camera camera,string objectName,Color color,float intensity,Vector3 localPosition,Vector3 localEuler)
    {
        GameObject go=new GameObject(objectName);go.layer=LobbyLayer;go.transform.SetParent(camera.transform,false);go.transform.localPosition=localPosition;go.transform.localRotation=Quaternion.Euler(localEuler);
        Light light=go.AddComponent<Light>();light.type=LightType.Directional;light.color=color;light.intensity=intensity;light.shadows=LightShadows.None;light.cullingMask=1<<LobbyLayer;return go;
    }

    private static Mesh CreatePedestalRingMesh()
    {
        const int radialSegments = 64;
        const int tubeSegments = 8;
        const float majorRadius = 0.66f;
        const float tubeRadius = 0.025f;
        Vector3[] vertices = new Vector3[(radialSegments + 1) * (tubeSegments + 1)];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[radialSegments * tubeSegments * 6];
        int vertex = 0;
        int triangle = 0;

        for (int i = 0; i <= radialSegments; i++)
        {
            float u = i / (float)radialSegments * Mathf.PI * 2f;
            for (int j = 0; j <= tubeSegments; j++)
            {
                float v = j / (float)tubeSegments * Mathf.PI * 2f;
                float radius = majorRadius + tubeRadius * Mathf.Cos(v);
                vertices[vertex] = new Vector3(radius * Mathf.Cos(u),
                    tubeRadius * Mathf.Sin(v), radius * Mathf.Sin(u));
                uv[vertex] = new Vector2(i / (float)radialSegments, j / (float)tubeSegments);
                vertex++;
            }
        }

        for (int i = 0; i < radialSegments; i++)
        {
            for (int j = 0; j < tubeSegments; j++)
            {
                int a = i * (tubeSegments + 1) + j;
                int b = a + tubeSegments + 1;
                // Wind outward so the ring remains visible with back-face culling.
                triangles[triangle++] = a;
                triangles[triangle++] = a + 1;
                triangles[triangle++] = b;
                triangles[triangle++] = a + 1;
                triangles[triangle++] = b + 1;
                triangles[triangle++] = b;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "NEXUS_Lobby_Pedestal_Cyan_Ring_Mesh";
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }


    private static void SetLayerRecursively(GameObject target, int layer)
    {
        target.layer = layer;
        foreach (Transform child in target.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    public void Hide()
    {
        shown = false;
        if (pivot != null)
            Destroy(pivot.gameObject);
        if (backdrop != null)
            Destroy(backdrop);
        if (pedestal != null)
            Destroy(pedestal);
        if (pedestalAccent != null) Destroy(pedestalAccent);
        if (pedestalWarmAccent != null) Destroy(pedestalWarmAccent);
        if (keyLight != null) Destroy(keyLight);
        if (rimLight != null) Destroy(rimLight);
        if (fillLight != null) Destroy(fillLight);
        if (floorShadow != null)
            Destroy(floorShadow);
        if (ambientParticles != null)
            Destroy(ambientParticles.gameObject);
        if (backdropMaterial != null)
            Destroy(backdropMaterial);
        if (backdropTexture != null)
            Destroy(backdropTexture);
        if (pedestalRingMesh != null)
            Destroy(pedestalRingMesh);
        if (pedestalBaseMaterial != null)
            Destroy(pedestalBaseMaterial);
        if (pedestalRingMaterial != null)
            Destroy(pedestalRingMaterial);
        if (pedestalWarmMaterial != null)
            Destroy(pedestalWarmMaterial);
        if (pedestalShadowMaterial != null)
            Destroy(pedestalShadowMaterial);
        if (particleMaterial != null)
            Destroy(particleMaterial);

        pivot = null;
        model = null;
        backdrop = null;
        pedestal = null;
        pedestalAccent = null;
        pedestalWarmAccent = null;
        keyLight = null; rimLight = null; fillLight = null;
        floorShadow = null;
        ambientParticles = null;
        backdropMaterial = null;
        backdropTexture = null;
        pedestalRingMesh = null;
        pedestalBaseMaterial = null;
        pedestalRingMaterial = null;
        pedestalWarmMaterial = null;
        pedestalShadowMaterial = null;
        particleMaterial = null;

        if (cameraStateCaptured && lobbyCamera != null)
        {
            lobbyCamera.clearFlags = previousClearFlags;
            lobbyCamera.backgroundColor = previousBackgroundColor;
            lobbyCamera.cullingMask = previousCullingMask;
        }
        cameraStateCaptured = false;
        lobbyCamera = null;
    }
    private void PositionInFrontOf(Camera camera)
    {
        if (pivot == null || camera == null || model == null) return;
        pivot.position = camera.transform.position
            + camera.transform.forward * 3.05f + Vector3.down * .60f;
        // 352: rotacao MUNDIAL so em yaw. Antes o Update escrevia
        // localRotation e o operador herdava pitch/roll do pai/
        // camera pos-partida (cabeca baixa / fora do quadro).
        baseYaw = camera.transform.eulerAngles.y + 160f;
        pivot.rotation = Quaternion.Euler(0f, baseYaw, 0f);
        // Bounds so do que esta visivel: renderer desligado do
        // prefab nao pode empurrar o operador pra fora da tela.
        Bounds bounds = new Bounds(pivot.position, Vector3.zero);
        bool hasBounds = false;
        Renderer[] renderers =
            model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled ||
                !r.gameObject.activeInHierarchy)
                continue;
            if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
            else bounds.Encapsulate(r.bounds);
        }
        if (!hasBounds || bounds.size.y < .1f)
        {
            operatorBaseScale = 1.45f;
            pivot.localScale = Vector3.one * operatorBaseScale;
            return;
        }
        float visibleHeight = 2f * Mathf.Tan(
            camera.fieldOfView * .5f * Mathf.Deg2Rad) * 3.05f;
        float scale = Mathf.Clamp(
            visibleHeight * .88f / Mathf.Max(.1f, bounds.size.y),
            .8f, 2.2f);
        operatorBaseScale = scale;
        pivot.localScale = Vector3.one * scale;
        bounds = new Bounds(pivot.position, Vector3.zero);
        hasBounds = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled ||
                !r.gameObject.activeInHierarchy)
                continue;
            if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
            else bounds.Encapsulate(r.bounds);
        }
        if (!hasBounds) return;
        float pedestalTop =
            camera.transform.TransformPoint(
                new Vector3(0f, -1.20f, 3.15f)).y;
        pivot.position += Vector3.up * (pedestalTop - bounds.min.y);
    }


        private void Update()
    {
        if (!shown || !presentationActive || pivot == null)
            return;

        phase += Time.unscaledDeltaTime;
        if (lobbyCamera != null)
        {
            // 306: camera parada no lobby (sway lia como piscada).
            lobbyCamera.transform.localPosition = cameraBasePosition;
            lobbyCamera.transform.localRotation = cameraBaseRotation;
        }
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                touchDragging = IsOperatorTouch(touch.position);
                lastTouchPosition = touch.position;
            }
            else if (touchDragging && (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary))
            {
                userYaw += (touch.position.x - lastTouchPosition.x) * 0.35f;
                lastTouchPosition = touch.position;
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                touchDragging = false;
            }
        }
#if UNITY_EDITOR || UNITY_STANDALONE
        else
        {
            if (Input.GetMouseButtonDown(0))
            {
                touchDragging = IsOperatorTouch(Input.mousePosition);
                lastTouchPosition = Input.mousePosition;
            }
            else if (touchDragging && Input.GetMouseButton(0))
            {
                Vector2 pointer = Input.mousePosition;
                userYaw += (pointer.x - lastTouchPosition.x) * 0.35f;
                lastTouchPosition = pointer;
            }
            else if (Input.GetMouseButtonUp(0))
            {
                touchDragging = false;
            }
        }
#endif
        // 306: operador firme de frente, so gira com o arraste do
        // jogador. Sem respiracao/escala oscilando (piscada).
        pivot.localScale = Vector3.one * operatorBaseScale;
        // 352: mundial, so yaw - sempre em pe, de frente.
        pivot.rotation = Quaternion.Euler(0f, baseYaw + userYaw, 0f);
    }

    private static bool IsOperatorTouch(Vector2 position)
    {
        float x = position.x / Mathf.Max(1f, Screen.width);
        float y = position.y / Mathf.Max(1f, Screen.height);
        return x >= 0.20f && x <= 0.73f && y >= 0.12f && y <= 0.92f;
    }

    private void OnDestroy()
    {
        Hide();
    }
}
