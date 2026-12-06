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
    private Transform pivot;
    private Camera lobbyCamera;
    private CameraClearFlags previousClearFlags;
    private Color previousBackgroundColor;
    private int previousCullingMask;
    private bool cameraStateCaptured;
    private Texture2D backdropTexture;
    private Material backdropMaterial;
    private bool shown;
    private float phase;
    private float userYaw;
    private bool touchDragging;
    private Vector2 lastTouchPosition;

    public bool IsShown => shown;

    public void Show()
    {
        if (shown)
            return;

        Camera camera = Camera.main;
        if (camera == null)
            return;

        NexusBotMatchSpawner spawner = FindObjectOfType<NexusBotMatchSpawner>();
        GameObject prefab = spawner != null ? spawner.BotPrefab : null;

        // Keep the lobby presentation alive even if the match bot prefab is
        // not assigned. The operator is optional; the backdrop and podium are not.
        shown = true;
        phase = 0f;
        lobbyCamera = camera;
        previousClearFlags = camera.clearFlags;
        previousBackgroundColor = camera.backgroundColor;
        previousCullingMask = camera.cullingMask;
        cameraStateCaptured = true;

        // Render only the lobby backdrop and operator. The match arena is no
        // longer visible behind menus, settings, or the HUD editor.
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.012f, 0.022f, 0.043f, 1f);
        camera.cullingMask = 1 << LobbyLayer;
        CreateBackdrop(camera);
        CreatePedestal(camera);

        if (prefab != null)
        {
            pivot = new GameObject("NEXUS_Lobby_Operator").transform;
            pivot.SetParent(transform, false);
            model = Instantiate(prefab, pivot);
            model.name = "NEXUS_Lobby_Operator_Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            SetLayerRecursively(model, LobbyLayer);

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
        backdrop.name = "NEXUS_Lobby_Backdrop";
        backdrop.layer = LobbyLayer;
        Collider collider = backdrop.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);

        backdrop.transform.SetParent(camera.transform, false);
        backdrop.transform.localPosition = new Vector3(0f, 0f, 12f);
        backdrop.transform.localRotation = Quaternion.identity;

        float height = 2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 12f;
        float width = height * Mathf.Max(0.5f, camera.aspect);
        backdrop.transform.localScale = new Vector3(width, height, 1f);

        const int texWidth = 256;
        const int texHeight = 256;
        backdropTexture = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false);
        backdropTexture.name = "NEXUS_Lobby_Backdrop_Texture";
        backdropTexture.wrapMode = TextureWrapMode.Clamp;
        backdropTexture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[texWidth * texHeight];
        Color upper = new Color(0.025f, 0.075f, 0.13f, 1f);
        Color lower = new Color(0.10f, 0.075f, 0.075f, 1f);
        for (int y = 0; y < texHeight; y++)
        {
            float t = y / (float)(texHeight - 1);
            for (int x = 0; x < texWidth; x++)
            {
                float nx = x / (float)(texWidth - 1);
                float glow = Mathf.Clamp01(1f - Mathf.Abs(nx - 0.73f) * 1.65f) *
                             Mathf.Clamp01(1f - Mathf.Abs(t - 0.34f) * 2.2f);
                float stripe = ((x + y * 2) % 48) < 2 ? 0.035f : 0f;
                Color c = Color.Lerp(lower, upper, t);
                c += new Color(0.015f, 0.08f, 0.11f, 0f) * glow;
                c += new Color(stripe, stripe * 1.3f, stripe * 1.5f, 0f);

                // Soft overhead hangar beams and a restrained edge vignette
                // keep the operator readable without exposing the match arena.
                float beamA = Mathf.Exp(-Mathf.Pow((nx - (0.31f + (1f - t) * 0.08f)) * 17f, 2f));
                float beamB = Mathf.Exp(-Mathf.Pow((nx - (0.69f - (1f - t) * 0.06f)) * 17f, 2f));
                float beamStrength = (beamA + beamB) * Mathf.Clamp01((1f - t) * 0.42f);
                c += new Color(0.13f, 0.25f, 0.31f, 0f) * beamStrength;
                float edgeDistance = Vector2.Distance(new Vector2(nx, t), new Vector2(0.5f, 0.52f));
                float vignette = Mathf.Clamp01(1f - Mathf.Pow(edgeDistance * 1.35f, 2f) * 0.62f);
                c *= vignette;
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
            MeshRenderer renderer = backdrop.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = backdropMaterial;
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
        pedestal.transform.localPosition = new Vector3(0f, -1.63f, 3.65f);
        pedestal.transform.localRotation = Quaternion.identity;
        pedestal.transform.localScale = new Vector3(1.22f, 0.10f, 1.22f);

        pedestalAccent = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedestalAccent.name = "NEXUS_Lobby_Pedestal_Accent";
        pedestalAccent.layer = LobbyLayer;
        Collider accentCollider = pedestalAccent.GetComponent<Collider>();
        if (accentCollider != null)
            Destroy(accentCollider);
        pedestalAccent.transform.SetParent(camera.transform, false);
        pedestalAccent.transform.localPosition = new Vector3(0f, -1.535f, 3.65f);
        pedestalAccent.transform.localRotation = Quaternion.identity;
        pedestalAccent.transform.localScale = new Vector3(1.28f, 0.025f, 1.28f);

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
            lit = Shader.Find("Standard");
        if (lit != null)
        {
            Material baseMaterial = new Material(lit);
            baseMaterial.name = "NEXUS_Lobby_Pedestal_Material";
            if (baseMaterial.HasProperty("_BaseColor"))
                baseMaterial.SetColor("_BaseColor", new Color(0.025f, 0.045f, 0.065f, 1f));
            else if (baseMaterial.HasProperty("_Color"))
                baseMaterial.SetColor("_Color", new Color(0.025f, 0.045f, 0.065f, 1f));
            pedestal.GetComponent<MeshRenderer>().sharedMaterial = baseMaterial;

            Material accentMaterial = new Material(lit);
            accentMaterial.name = "NEXUS_Lobby_Pedestal_Accent_Material";
            if (accentMaterial.HasProperty("_BaseColor"))
                accentMaterial.SetColor("_BaseColor", NexusVisualTheme.Yellow);
            else if (accentMaterial.HasProperty("_Color"))
                accentMaterial.SetColor("_Color", NexusVisualTheme.Yellow);
            pedestalAccent.GetComponent<MeshRenderer>().sharedMaterial = accentMaterial;
        }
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
        if (pedestalAccent != null)
            Destroy(pedestalAccent);
        if (backdropMaterial != null)
            Destroy(backdropMaterial);
        if (backdropTexture != null)
            Destroy(backdropTexture);

        pivot = null;
        model = null;
        backdrop = null;
        pedestal = null;
        pedestalAccent = null;
        backdropMaterial = null;
        backdropTexture = null;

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
        if (pivot == null || camera == null)
            return;

        Vector3 target = camera.transform.position + camera.transform.forward * 3.6f +
                         Vector3.down * 0.60f;
        pivot.position = target;
        pivot.rotation = Quaternion.Euler(0f, camera.transform.eulerAngles.y + 180f, 0f);
        float scale = Mathf.Clamp(camera.fieldOfView / 55f, 1.05f, 1.55f);
        pivot.localScale = Vector3.one * scale;
    }

    private void Update()
    {
        if (!shown || pivot == null)
            return;

        phase += Time.unscaledDeltaTime;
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
        pivot.localRotation = Quaternion.Euler(
            0f, 180f + Mathf.Sin(phase * 0.55f) * 5f + userYaw,
            Mathf.Sin(phase * 0.7f) * 0.6f);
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
