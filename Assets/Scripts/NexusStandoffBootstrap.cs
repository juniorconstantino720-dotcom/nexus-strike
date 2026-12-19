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

        // 337 (base jogavel): NexusRound8/10/12/284/285/7Overlay NAO sao
        // mais instanciadas aqui. Essencial absorvido nos donos:
        // ambiente/mapa (NexusVisuals+AssetDressing+Competitive), um
        // personagem (BotSpawner/LobbyCharacter), viewmodel
        // (WeaponSystem+MeshyAssets+Round304 via NexusBootstrap),
        // dano/flash/treino (Round7Overlay via NexusBootstrap).
        if (Object.FindAnyObjectByType<NexusUpdater>() == null)
        {
            GameObject updaterObject = new GameObject("NexusUpdater");
            updaterObject.AddComponent<NexusUpdater>();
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
        QualitySettings.antiAliasing = 2; // 337: MSAA 2x (dono: Bootstrap)
        QualitySettings.pixelLightCount = 1;
        QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Low;
        QualitySettings.shadowDistance = 18f; // 337: sombra curta
        QualitySettings.lodBias = 0.8f;
        Application.backgroundLoadingPriority = ThreadPriority.Low;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }
}
