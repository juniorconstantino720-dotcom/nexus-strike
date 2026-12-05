using System.Collections;
using UnityEngine;

/// <summary>
/// Central "juice" service: camera trauma and short hit-stops.
/// Kept tiny and allocation-free on the hot path. Audio lives in <see cref="NexusGameAudio"/>.
/// </summary>
public static class NexusGameFeel
{
    private static MonoBehaviour runner;
    private static int hitStopVersion;

    /// <summary>Adds camera trauma (0..1). Shake is trauma squared, so light hits barely move.</summary>
    public static void Shake(float amount)
    {
        if (amount <= 0f)
            return;

        FPSPlayerController player = FPSPlayerController.Instance;
        if (player != null)
            player.AddTrauma(amount);
    }

    /// <summary>
    /// Briefly slows time for impact. Duration is real-time so overlapping hits and pauses stay safe.
    /// Only the newest call owns the restore, and a pause (timeScale 0) is never overridden.
    /// </summary>
    public static void HitStop(float duration, float slowMo = 0.1f)
    {
        if (duration <= 0f)
            return;

        EnsureRunner();
        runner.StartCoroutine(HitStopRoutine(++hitStopVersion, duration, Mathf.Clamp(slowMo, 0.02f, 1f)));
    }

    private static IEnumerator HitStopRoutine(int version, float duration, float slowMo)
    {
        Time.timeScale = slowMo;
        yield return new WaitForSecondsRealtime(duration);

        // A newer hit-stop or the pause menu now owns the time scale.
        if (version == hitStopVersion && Mathf.Approximately(Time.timeScale, slowMo))
            Time.timeScale = 1f;
    }

    private static void EnsureRunner()
    {
        if (runner != null)
            return;

        GameObject go = new GameObject("NexusGameFeel");
        Object.DontDestroyOnLoad(go);
        runner = go.AddComponent<NexusGameFeelRunner>();
    }
}

public sealed class NexusGameFeelRunner : MonoBehaviour
{
}
