using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Mobile frame pacing and native-resolution rendering defaults.
/// Resolution is kept at the device's native render scale; quality tiers should
/// be tuned through the URP asset rather than silently lowering sharpness here.
/// </summary>
public static class NexusMobilePerformance
{
    private const int TargetFrameRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        QualitySettings.vSyncCount = 0;
        // Keep desktop quality unchanged while reducing mobile MSAA cost.
        QualitySettings.antiAliasing = Application.isMobilePlatform ? 2 : 4;
        Application.targetFrameRate = TargetFrameRate;

        if (!Application.isMobilePlatform)
            return;

        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp)
            urp.renderScale = 1f;

        if (Object.FindObjectOfType<NexusMobilePerformanceOverlay>() == null)
        {
            GameObject overlay = new GameObject("NexusMobilePerformanceOverlay");
            Object.DontDestroyOnLoad(overlay);
            overlay.AddComponent<NexusMobilePerformanceOverlay>();
        }
    }
}

public sealed class NexusMobilePerformanceOverlay : MonoBehaviour
{
    private float smoothedDeltaTime;
    private GUIStyle style;

    private void Update()
    {
        float delta = Time.unscaledDeltaTime;
        if (delta > 0f)
            smoothedDeltaTime = Mathf.Lerp(smoothedDeltaTime, delta, 0.08f);
    }

    private void OnGUI()
    {
        if (PlayerPrefs.GetInt("NEXUS_SHOW_FPS", 0) != 1)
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
        Rect panel = new Rect(safe.xMax - 104f, top + 8f, 96f, 32f);
        Color previous = GUI.color;
        GUI.color = new Color(0.015f, 0.035f, 0.045f, 0.78f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = previous;

        int fps = smoothedDeltaTime > 0f
            ? Mathf.RoundToInt(1f / smoothedDeltaTime)
            : 0;
        GUI.Label(panel, fps + " FPS", style);
    }
}
