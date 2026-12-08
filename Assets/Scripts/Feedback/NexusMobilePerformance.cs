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
        QualitySettings.antiAliasing = 4;
        Application.targetFrameRate = TargetFrameRate;

        if (!Application.isMobilePlatform)
            return;

        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp)
            urp.renderScale = 1f;
    }
}
