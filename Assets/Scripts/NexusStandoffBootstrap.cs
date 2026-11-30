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

        NexusMatchTestHUD oldHud = Object.FindObjectOfType<NexusMatchTestHUD>();
        if (oldHud != null) oldHud.enabled = false;

        if (Object.FindObjectOfType<NexusAccountUI>() == null)
        {
            GameObject gate = new GameObject("NexusAccountGate");
            gate.AddComponent<NexusAccountUI>();
        }

        Debug.Log("NEXUS STRIKE: Standoff layer inicializada.");
    }
}
