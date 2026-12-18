using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Consolidacao 332, Fase 3 (primeira fatia segura): camada Canvas/uGUI com
/// safe-area que assume os overlays que antes eram OnGUI das rodadas
/// (vinheta do lobby 324/329 e aviso de vida baixa). Zero GUI. por frame
/// aqui; atualizacao por evento de estado + checagem leve de vida.
///
/// O lobby/HUD completos continuam IMGUI nesta build (migracao total sem
/// teste no aparelho seria redesenho cego); esta camada prova o caminho
/// Canvas no aparelho e tira dois overlays do OnGUI. Ver relatorio 332.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusCanvasUI : MonoBehaviour
{
    private Canvas canvas;
    private RectTransform safeRoot;
    private Image topBar;
    private Image bottomBar;
    private Text seasonText;
    private Image lowHealthFrame;
    private NexusPlayerHealth health;
    private float nextHealthCheckAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindAnyObjectByType<NexusCanvasUI>() != null)
            return;
        GameObject go = new GameObject("NexusCanvasUI");
        go.AddComponent<NexusCanvasUI>();
    }

    private void Awake()
    {
        BuildCanvas();
        NexusBootstrap.StateChanged += OnStateChanged;
        ApplyState(NexusBootstrap.Current);
    }

    private void OnDestroy()
    {
        NexusBootstrap.StateChanged -= OnStateChanged;
    }

    private void BuildCanvas()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        GameObject safeGo = new GameObject("SafeArea");
        safeGo.transform.SetParent(transform, false);
        safeRoot = safeGo.AddComponent<RectTransform>();
        safeRoot.anchorMin = Vector2.zero;
        safeRoot.anchorMax = Vector2.one;
        safeRoot.offsetMin = Vector2.zero;
        safeRoot.offsetMax = Vector2.zero;
        ApplySafeArea();

        Color barColor = new Color(0.02f, 0.05f, 0.07f, 0.55f);
        topBar = MakeBar("TopBar", barColor, true);
        bottomBar = MakeBar("BottomBar", barColor, false);

        GameObject textGo = new GameObject("SeasonText");
        textGo.transform.SetParent(safeRoot, false);
        seasonText = textGo.AddComponent<Text>();
        seasonText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        seasonText.text = "TEMPORADA 1  •  OPERACOES TATICAS  •  5V5";
        seasonText.fontSize = 30;
        seasonText.alignment = TextAnchor.MiddleCenter;
        seasonText.color = new Color(0.85f, 0.9f, 0.92f, 0.9f);
        seasonText.raycastTarget = false;
        RectTransform textRect = seasonText.rectTransform;
        textRect.anchorMin = new Vector2(0.25f, 0f);
        textRect.anchorMax = new Vector2(0.75f, 0f);
        textRect.pivot = new Vector2(0.5f, 0f);
        textRect.anchoredPosition = new Vector2(0f, 10f);
        textRect.sizeDelta = new Vector2(0f, 44f);

        // Moldura de vida baixa: 4 bordas vermelhas translucidas, sem textura.
        lowHealthFrame = MakeBar("LowHealthTop",
            new Color(0.65f, 0.05f, 0.05f, 0.35f), true);
        lowHealthFrame.gameObject.SetActive(false);
    }

    private Image MakeBar(string name, Color color, bool top)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(safeRoot, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
        rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
        rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, top ? 10f : 64f);
        return image;
    }

    private void ApplySafeArea()
    {
        Rect safe = Screen.safeArea;
        float w = Mathf.Max(1f, Screen.width);
        float h = Mathf.Max(1f, Screen.height);
        safeRoot.anchorMin = new Vector2(safe.x / w, safe.y / h);
        safeRoot.anchorMax = new Vector2(safe.xMax / w, safe.yMax / h);
        safeRoot.offsetMin = Vector2.zero;
        safeRoot.offsetMax = Vector2.zero;
    }

    private void OnStateChanged(NexusScreenState state)
    {
        ApplySafeArea();
        ApplyState(state);
        if (state == NexusScreenState.Match)
            NexusBootstrap.FixBrokenMaterials();
    }

    private void ApplyState(NexusScreenState state)
    {
        bool lobby = state == NexusScreenState.Lobby;
        if (topBar != null) topBar.gameObject.SetActive(lobby);
        if (bottomBar != null) bottomBar.gameObject.SetActive(lobby);
        if (seasonText != null) seasonText.gameObject.SetActive(lobby);
        if (!lobby && lowHealthFrame != null)
            lowHealthFrame.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (NexusBootstrap.Current != NexusScreenState.Match)
            return;
        if (Time.unscaledTime < nextHealthCheckAt)
            return;
        nextHealthCheckAt = Time.unscaledTime + 0.25f;
        if (health == null)
            health = FindAnyObjectByType<NexusPlayerHealth>();
        bool low = health != null && health.MaxHealth > 0 &&
            health.CurrentHealth > 0 &&
            health.CurrentHealth <= health.MaxHealth * 0.3f;
        if (lowHealthFrame != null &&
            lowHealthFrame.gameObject.activeSelf != low)
            lowHealthFrame.gameObject.SetActive(low);
    }
}
