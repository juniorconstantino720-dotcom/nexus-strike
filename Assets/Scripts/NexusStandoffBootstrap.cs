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

        FPSWeapon weapon = Object.FindObjectOfType<FPSWeapon>();
        if (weapon != null && weapon.GetComponent<NexusWeaponSystem>() == null)
            weapon.gameObject.AddComponent<NexusWeaponSystem>();

        NexusMatchTestHUD oldHud = Object.FindObjectOfType<NexusMatchTestHUD>();
        if (oldHud != null) oldHud.enabled = false;

        NexusVisuals.Apply();

        if (Object.FindObjectOfType<NexusAccountUI>() == null)
        {
            GameObject gate = new GameObject("NexusAccountGate");
            gate.AddComponent<NexusAccountUI>();
        }

        // O primeiro teste precisa iniciar como Deathmatch de verdade, e não
        // como uma cena vazia. O spawner já referencia o operador riggado e
        // quatro pontos de spawn configurados na SampleScene.
        NexusBotMatchSpawner botSpawner = Object.FindObjectOfType<NexusBotMatchSpawner>();
        if (botSpawner != null && !botSpawner.matchActive)
            botSpawner.StartMatch();

        Debug.Log("NEXUS STRIKE: Standoff layer inicializada.");
    }
}
