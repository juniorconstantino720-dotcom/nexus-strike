using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Mobile frame pacing for iPhone FPS play.
///
/// Player feedback on mobile shooters is consistent: a stable frame rate
/// beats a sharper image that stutters, overheats the phone, or drops frames
/// mid-fight. This governor therefore keeps native resolution while the
/// target frame rate holds, and only steps the URP render scale down in
/// small increments under sustained load. It steps back up after sustained
/// headroom, with hysteresis so the image does not visibly pulse.
///
/// The target defaults to a stable 60 FPS. A higher target (90/120) can be
/// requested through the NEXUS_TARGET_FPS PlayerPrefs key and is only used
/// when the display actually refreshes that fast (e.g. ProMotion iPhones).
/// </summary>
public static class NexusMobilePerformance
{
    public const string TargetFpsKey = "NEXUS_TARGET_FPS";
    // 0 = Performance (cooler, lower render-scale floor), 1 = Balanced,
    // 2 = Quality (native scale floor higher, more MSAA).
    public const string QualityPresetKey = "NEXUS_QUALITY_PRESET";
    public const string MasterVolumeKey = "NEXUS_MASTER_VOLUME";
    private const int DefaultTargetFrameRate = 60;

    public static int QualityPreset =>
        Mathf.Clamp(NexusSave.GetInt(QualityPresetKey, 1), 0, 2);

    // 344 FPS baixo no print: preset Performance pode descer
    // mais; Balanced mantem o piso de 85% da especificacao.
    public static float MinRenderScale =>
        QualityPreset == 0 ? 0.70f : QualityPreset == 2 ? 0.90f : 0.85f;

    public static void SetQualityPreset(int preset)
    {
        NexusSave.SetInt(QualityPresetKey, Mathf.Clamp(preset, 0, 2));
        NexusSave.Save();
        ApplyQualityPreset();
    }

    public static void ApplyQualityPreset()
    {
        if (!Application.isMobilePlatform)
            return;
        // 358 prints 357: FPS travado em 30. Causa real: o URP
        // IGNORA QualitySettings.antiAliasing/shadowDistance (sao
        // do pipeline built-in); o asset Mobile estava com MSAA 4x
        // e sombra a 50 m, e toda emergencia anterior mexia no
        // lugar errado. Quem manda e o UniversalRenderPipelineAsset.
        QualitySettings.antiAliasing = QualityPreset == 0 ? 0 : 2;
        QualitySettings.shadowDistance =
            QualityPreset == 2 ? 24f : QualityPreset == 0 ? 12f : 18f;
        QualitySettings.shadowResolution =
            UnityEngine.ShadowResolution.Low;
        if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp)
        {
            urp.msaaSampleCount = QualityPreset == 0 ? 1 : 2;
            urp.shadowDistance =
                QualityPreset == 2 ? 24f : QualityPreset == 0 ? 12f : 18f;
            urp.shadowCascadeCount = 1;
            urp.maxAdditionalLightsCount = 2;
        }
        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
            if (cameras[i] != null)
            {
                cameras[i].allowHDR = false; // Round 285: 30 FPS a 68% no print
                // 359: far 1000 desenhava distrito/perimetro
                // inteiro; 240 cobre o perimetro de 200 m.
                if (cameras[i].farClipPlane > 240f)
                    cameras[i].farClipPlane = 240f;
            }
        // 359: 2 point lights (intensidade 35) cobravam por
        // objeto em tudo; lampada emissiva fica, luz extra sai.
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
            if (lights[i] != null &&
                lights[i].type != LightType.Directional)
                lights[i].enabled = false;
    }

    /// <summary>Apply a new FPS target immediately (Settings preset).</summary>
    public static void SetTargetFrameRate(int requested)
    {
        NexusSave.SetInt(TargetFpsKey, requested);
        NexusSave.Save();
        TargetFrameRate = ResolveTargetFrameRate();
        Application.targetFrameRate = TargetFrameRate;
    }

    public static void SetMasterVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        NexusSave.SetFloat(MasterVolumeKey, clamped);
        NexusSave.Save();
        AudioListener.volume = clamped;
    }

    public static int TargetFrameRate { get; private set; } = DefaultTargetFrameRate;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        QualitySettings.vSyncCount = 0;
        AudioListener.volume = Mathf.Clamp01(
            NexusSave.GetFloat(MasterVolumeKey, 1f));
        // Keep desktop quality unchanged while reducing mobile MSAA cost.
        if (Application.isMobilePlatform)
            ApplyQualityPreset();
        else
            QualitySettings.antiAliasing = 4;
        TargetFrameRate = ResolveTargetFrameRate();
        Application.targetFrameRate = TargetFrameRate;

        if (!Application.isMobilePlatform)
            return;

        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp)
urp.renderScale = 1f;

        if (Object.FindAnyObjectByType<NexusMobilePerformanceOverlay>() == null)
        {
            GameObject overlay = new GameObject("NexusMobilePerformanceOverlay");
            Object.DontDestroyOnLoad(overlay);
            overlay.AddComponent<NexusMobilePerformanceOverlay>();
        }
    }

    private static int ResolveTargetFrameRate()
    {
        // 358 prints 357: FPS exatamente 30 a 90%. Alem do MSAA 4x
        // do asset URP, alvo salvo de 30 fazia o governor mirar 30
        // e nunca baixar a escala. Piso do jogo e 60 (lobby e
        // partida); a opcao 30 das configuracoes vira 60.
        if (NexusSave.GetInt("NEXUS_FPS_MIGRATED_358", 0) != 1)
        {
            NexusSave.SetInt("NEXUS_FPS_MIGRATED_358", 1);
            if (NexusSave.GetInt(TargetFpsKey, DefaultTargetFrameRate) < 60)
                NexusSave.SetInt(TargetFpsKey, 60);
            NexusSave.Save();
        }
        int requested = NexusSave.GetInt(TargetFpsKey, DefaultTargetFrameRate);
        if (requested >= 120)
            requested = 120;
        else if (requested >= 90)
            requested = 90;
        else
            requested = 60;

        double refreshRate = Screen.currentResolution.refreshRateRatio.value;
        if (refreshRate > 0d && refreshRate >= 60d)
            requested = Mathf.Min(requested, Mathf.RoundToInt((float)refreshRate));

        return Mathf.Max(60, requested);
    }
}

public sealed class NexusMobilePerformanceOverlay : MonoBehaviour
{
    private const float MaxRenderScale = 1f;
    private const float RenderScaleStep = 0.05f; // 322: reage ao FPS 30
    private const float EvaluationInterval = 0.35f; // 359 reage antes do FPS afundar
    private const float WarmupSeconds = 2f;

    private float smoothedDeltaTime;
    private float nextEvaluationAt;
    private int goodEvaluations;
    private int badEvaluations;
    private GUIStyle style;
    private NexusLobbyCharacter cachedLobby;
    private float nextLobbyCheckAt;

    private void Update()
    {
        float delta = Time.unscaledDeltaTime;
        if (delta > 0f)
            smoothedDeltaTime = smoothedDeltaTime <= 0f ? delta
                : Mathf.Lerp(smoothedDeltaTime, delta, 0.12f);

        if (Application.isMobilePlatform)
            EvaluateRenderScale();
    }

    private void EvaluateRenderScale()
    {
        float now = Time.unscaledTime;
        if (now < WarmupSeconds || now < nextEvaluationAt || smoothedDeltaTime <= 0f)
            return;

        nextEvaluationAt = now + EvaluationInterval;

        // 305: no lobby a escala fica congelada; mudar renderScale
        // no menu le como piscada da tela inteira.
        // 338: sem FindAnyObjectByType a cada avaliacao (travadas).
        if (cachedLobby == null && Time.unscaledTime >= nextLobbyCheckAt)
        {
            nextLobbyCheckAt = Time.unscaledTime + 5f;
            cachedLobby = FindAnyObjectByType<NexusLobbyCharacter>();
        }
        if (cachedLobby != null && cachedLobby.IsShown)
        {
            goodEvaluations = 0;
            return;
        }

        if (QualitySettings.renderPipeline is not UniversalRenderPipelineAsset urp)
            return;

        float fps = 1f / smoothedDeltaTime;
        float target = Mathf.Max(60, NexusMobilePerformance.TargetFrameRate);

        // 358: emergencia corta no asset URP (MSAA/sombra de
        // verdade), nao em QualitySettings, que o URP ignora.
        // Entra abaixo de 45 e so devolve com folga real (57).
        if (fps < 45f)
        {
            if (urp.msaaSampleCount != 1)
                urp.msaaSampleCount = 1;
            if (urp.shadowDistance > 12f)
                urp.shadowDistance = 12f;
        }
        else if (fps > 57f && NexusMobilePerformance.QualityPreset > 0)
        {
            if (urp.msaaSampleCount != 2)
                urp.msaaSampleCount = 2;
            if (urp.shadowDistance < 18f)
                urp.shadowDistance = 18f;
        }
        if (fps < target * 0.88f && urp.renderScale > NexusMobilePerformance.MinRenderScale + 0.001f)
        {
            // 309: exige 2 janelas ruins seguidas antes de baixar a
            // escala; dip de troca de arma/facada nao muda a imagem.
            badEvaluations++;
            if (badEvaluations >= (fps < 50f ? 1 : 2))
            {
                // 359 print 358: 35-40 FPS ainda a 90%. Deficit
                // grande desce direto pro piso (85% Balanced).
                float step = fps < 45f ? 0.15f
                    : fps < 35f ? 0.10f : RenderScaleStep;
                urp.renderScale = Mathf.Max(NexusMobilePerformance.MinRenderScale, urp.renderScale - step);
                badEvaluations = 0;
            }
            goodEvaluations = 0;
        }
        else if (fps > target * 0.99f && urp.renderScale < MaxRenderScale - 0.001f)
        {
            // Require two good windows before sharpening again, so a brief
            // calm moment (menu, respawn) does not cause oscillation.
            goodEvaluations++;
            if (goodEvaluations >= 4)
            {
                urp.renderScale = Mathf.Min(MaxRenderScale, urp.renderScale + RenderScaleStep);
                goodEvaluations = 0;
            }
        }
        else
        {
            goodEvaluations = 0;
            badEvaluations = 0;
        }
    }

    private void OnGUI()
    {
        if (NexusSave.GetInt("NEXUS_SHOW_FPS", 0) != 1)
            return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(10, 10, 4, 4)
            };
            style.normal.textColor = Color.white;
        }

        Rect safe = Screen.safeArea;
        float top = Screen.height - safe.yMax;
        Rect panel = new Rect(safe.xMax - 164f, top + 8f, 156f, 32f);
        Color previous = GUI.color;
        GUI.color = new Color(0.015f, 0.035f, 0.045f, 0.78f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = previous;

        int fps = smoothedDeltaTime > 0f
            ? Mathf.RoundToInt(1f / smoothedDeltaTime)
            : 0;
        float renderScale = QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp
            ? urp.renderScale
            : 1f;
        GUI.Label(panel, fps + " FPS  " + Mathf.RoundToInt(renderScale * 100f) + "%", style);
    }
}
