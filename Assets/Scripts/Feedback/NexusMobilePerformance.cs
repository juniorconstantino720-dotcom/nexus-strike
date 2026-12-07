using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Mobile-first frame pacing. Unity defaults iOS to 30 FPS until a target is set,
/// which is the single biggest reason a phone build feels sluggish.
/// Also trims the render scale on low-memory devices so the game stays smooth.
/// </summary>
public static class NexusMobilePerformance
{
    private const int TargetFrameRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFrameRate;

        if (!Application.isMobilePlatform)
            return;

        // Keep the screen awake during a match; the lobby can still dim normally.
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        ApplyDeviceTuning();
    }

    private static void ApplyDeviceTuning()
    {
        int memoryMb = SystemInfo.systemMemorySize;
        int cores = SystemInfo.processorCount;

        float renderScale = 0.84f;
        if (memoryMb > 0 && memoryMb < 3000)
            renderScale = 0.74f;
        else if (cores > 0 && cores <= 4)
            renderScale = 0.77f;

        if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp)
            urp.renderScale = Mathf.Clamp(renderScale, 0.6f, 1f);
    }
}
