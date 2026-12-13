using UnityEngine;

/// <summary>
/// Runtime wiring for the Standoff-style layer. Adds the new systems without requiring
/// manual scene editing, so the existing SampleScene keeps working as-is.
/// </summary>
public static class NexusStandoffBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        ConfigureMobilePerformance();
        NexusVisuals.Apply();
        NexusAssetDressing.Apply();

        if (Object.FindObjectOfType<NexusStandoffHUD>() == null)
        {
            GameObject hudObject = new GameObject("NexusStandoffHUD");
            hudObject.AddComponent<NexusStandoffHUD>();
        }

        if (Object.FindObjectOfType<NexusDeathmatchManager>() == null)
        {
            GameObject managerObject = new GameObject("NexusDeathmatchManager");
            managerObject.AddComponent<NexusDeathmatchManager>();
        }

        if (Object.FindObjectOfType<NexusNetClient>() == null)
        {
            GameObject netObject = new GameObject("NexusNetClient");
            netObject.AddComponent<NexusNetClient>();
        }

        NexusBotMatchSpawner botSpawner = Object.FindObjectOfType<NexusBotMatchSpawner>();
        if (botSpawner != null && botSpawner.GetComponent<NexusSquadMatchController>() == null)
            botSpawner.gameObject.AddComponent<NexusSquadMatchController>();

        FPSPlayerController player = Object.FindObjectOfType<FPSPlayerController>();
        if (player != null)
        {
            if (player.GetComponent<NexusWorldBoundsGuard>() == null)
                player.gameObject.AddComponent<NexusWorldBoundsGuard>();
            if (player.GetComponent<NexusAnimatorDriver>() == null)
                player.gameObject.AddComponent<NexusAnimatorDriver>();
            if (player.GetComponent<NexusGrenadeSystem>() == null)
                player.gameObject.AddComponent<NexusGrenadeSystem>();
            if (player.GetComponent<NexusMatchEconomy>() == null)
                player.gameObject.AddComponent<NexusMatchEconomy>();
        }

        FPSWeapon weapon = Object.FindObjectOfType<FPSWeapon>();
        if (weapon != null && weapon.GetComponent<NexusWeaponSystem>() == null)
            weapon.gameObject.AddComponent<NexusWeaponSystem>();

        if (Object.FindObjectOfType<NexusRound8>() == null)
        {
            GameObject round8Object = new GameObject("NexusRound8");
            round8Object.AddComponent<NexusRound8>();
        }

        if (Object.FindObjectOfType<NexusRound10>() == null)
        {
            GameObject round10Object = new GameObject("NexusRound10");
            round10Object.AddComponent<NexusRound10>();
        }

        if (Object.FindObjectOfType<NexusRound12>() == null)
        {
            GameObject round12Object = new GameObject("NexusRound12");
            round12Object.AddComponent<NexusRound12>();
        }

        if (Object.FindAnyObjectByType<NexusRound282>() == null)
        {
            GameObject round282Object = new GameObject("NexusRound282");
            round282Object.AddComponent<NexusRound282>();
        }

        if (Object.FindAnyObjectByType<NexusRound283>() == null)
        {
            GameObject round283Object = new GameObject("NexusRound283");
            round283Object.AddComponent<NexusRound283>();
        }

        if (Object.FindAnyObjectByType<NexusRound284>() == null)
        {
            GameObject round284Object = new GameObject("NexusRound284");
            round284Object.AddComponent<NexusRound284>();
        }

        if (Object.FindAnyObjectByType<NexusUpdater>() == null)
        {
            GameObject updaterObject = new GameObject("NexusUpdater");
            updaterObject.AddComponent<NexusUpdater>();
        }

        if (Object.FindObjectOfType<NexusRound7Overlay>() == null)
        {
            GameObject round7Object = new GameObject("NexusRound7Overlay");
            round7Object.AddComponent<NexusRound7Overlay>();
        }

        if (Object.FindObjectOfType<NexusDefuseObjective>() == null)
        {
            GameObject defuseObject = new GameObject("NexusDefuseObjective");
            defuseObject.AddComponent<NexusDefuseObjective>();
        }

        NexusMatchTestHUD oldHud = Object.FindObjectOfType<NexusMatchTestHUD>();
        if (oldHud != null) oldHud.enabled = false;

        if (Object.FindObjectOfType<NexusAccountUI>() == null)
        {
            GameObject gate = new GameObject("NexusAccountGate");
            gate.AddComponent<NexusAccountUI>();
        }

        Debug.Log("NEXUS STRIKE: Standoff layer inicializada.");
    }

    /// <summary>
    /// Conservative mobile defaults: prioritize stable frame pacing and reduce
    /// expensive per-pixel lighting/shadow work on phones without changing PC quality.
    /// </summary>
    private static void ConfigureMobilePerformance()
    {
        if (!Application.isMobilePlatform)
            return;

        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 0;
        QualitySettings.pixelLightCount = 1;
        QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Medium;
        QualitySettings.shadowDistance = 35f;
        QualitySettings.lodBias = 0.85f;
        Application.backgroundLoadingPriority = ThreadPriority.Low;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }
}
