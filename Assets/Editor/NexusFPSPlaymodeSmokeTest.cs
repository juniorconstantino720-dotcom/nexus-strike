using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Controlled Play Mode test for the FPS loop. It validates enemy spawning and extended combat systems,
/// damage/score, timed respawn, squad setup, HUD layout, grenade effects, respawn diagnostics and cleanup.
/// </summary>
[InitializeOnLoad]
public static class NexusFPSPlaymodeSmokeTest
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string CapturePath = "RecoveryArchive/20261128_FPSPlayablePass/NEXUS_Playmode_Smoke.png";
    private static string AutoRunFlag =>
        Path.Combine(Path.GetDirectoryName(Application.dataPath), "RecoveryArchive", "NEXUS_SMOKE_AUTORUN.flag");

    private static bool running;
    private static int phase;
    private static double phaseStarted;
    private static NexusBotMatchSpawner spawner;
    private static NexusDeathmatchManager deathmatch;
    private static NexusSquadMatchController squad;

    static NexusFPSPlaymodeSmokeTest()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (File.Exists(AutoRunFlag))
        {
            File.Delete(AutoRunFlag);
            EditorApplication.delayCall += StartTest;
        }
    }

    [MenuItem("NEXUS STRIKE/Diagnostics/Run FPS Play Mode Smoke Test")]
    public static void StartTest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[NEXUS SMOKE] Stop Play Mode before starting the smoke test.");
            return;
        }

        running = true;
        phase = 0;
        phaseStarted = 0d;
        spawner = null;
        deathmatch = null;
        squad = null;

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        Debug.Log("[NEXUS SMOKE] Play Mode test requested.");
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && running)
        {
            phase = 1;
            phaseStarted = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }
        else if (state == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update -= Tick;
        }
        else if (state == PlayModeStateChange.EnteredEditMode && running)
        {
            EditorApplication.update -= Tick;
            running = false;
            Debug.Log("[NEXUS SMOKE] Test returned to Edit Mode.");
        }
    }

    private static void Tick()
    {
        if (!running || !EditorApplication.isPlaying)
        {
            EditorApplication.update -= Tick;
            return;
        }

        double elapsed = EditorApplication.timeSinceStartup - phaseStarted;
        try
        {
            if (phase == 1 && elapsed >= 1.2d)
            {
                InitializeGameplayForTest();
                ValidateDeathmatch();
                phase = 2;
                phaseStarted = EditorApplication.timeSinceStartup;
                return;
            }

            if (phase == 2 && elapsed >= 1.2d)
            {
                ValidateDamageAndScore();
                phase = 3;
                phaseStarted = EditorApplication.timeSinceStartup;
                return;
            }

            if (phase == 3 && elapsed >= 8.0d)
            {
                ValidateRespawnAndSquad();
                phase = 4;
                phaseStarted = EditorApplication.timeSinceStartup;
                return;
            }

            if (phase == 4 && elapsed >= 0.9d)
            {
                ValidateCleanup();
                CaptureGameView();
                Debug.Log("[NEXUS SMOKE PASS] FPS runtime, Deathmatch, damage, score, bot respawn, Squad, HUD layout and cleanup passed.");
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("[NEXUS SMOKE FAIL] " + ex);
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
        }
    }

    private static void InitializeGameplayForTest()
    {
        NexusAccountUI gate = UnityEngine.Object.FindFirstObjectByType<NexusAccountUI>();
        if (gate != null)
            UnityEngine.Object.Destroy(gate.gameObject);

        FPSPlayerController player = UnityEngine.Object.FindFirstObjectByType<FPSPlayerController>();
        FPSWeapon weapon = UnityEngine.Object.FindFirstObjectByType<FPSWeapon>();
        NexusWeaponSystem weaponSystem = UnityEngine.Object.FindFirstObjectByType<NexusWeaponSystem>();
        NexusStandoffHUD hud = UnityEngine.Object.FindFirstObjectByType<NexusStandoffHUD>();
        spawner = UnityEngine.Object.FindFirstObjectByType<NexusBotMatchSpawner>();
        deathmatch = UnityEngine.Object.FindFirstObjectByType<NexusDeathmatchManager>();
        squad = UnityEngine.Object.FindFirstObjectByType<NexusSquadMatchController>();

        Require(player != null, "FPS_Player / FPSPlayerController missing.");
        Require(weapon != null && weapon.aimCamera != null, "FPSWeapon or aim camera missing.");
        Require(weaponSystem != null, "NexusWeaponSystem missing.");
        Require(hud != null, "NexusStandoffHUD missing.");
        Require(spawner != null && spawner.BotPrefab != null, "Bot spawner or soldier prefab missing.");
        Require(deathmatch != null, "NexusDeathmatchManager missing.");
        Require(squad != null, "NexusSquadMatchController missing.");
        ValidateAwarenessOverlay(player);
        ValidateFirstPersonBodyCulling(player);

        FPSDamageable playerDamageable = player.GetComponent<FPSDamageable>();
        Require(playerDamageable != null && IsRegisteredDamageable(playerDamageable),
            "FPS_Player damageable is missing from the shared bot perception registry.");

        player.enabled = true;
        weapon.enabled = true;
        weaponSystem.enabled = true;
        hud.enabled = true;
        spawner.enabled = true;
        deathmatch.enabled = true;
        squad.enabled = true;
        Time.timeScale = 1f;
        ValidateWeaponLoadout();
        ValidateArmorAndGrenades();
    }

    private static void ValidateArmorAndGrenades()
    {
        NexusPlayerHealth playerHealth = UnityEngine.Object.FindAnyObjectByType<NexusPlayerHealth>();
        NexusGrenadeSystem grenades = UnityEngine.Object.FindAnyObjectByType<NexusGrenadeSystem>();
        Require(playerHealth != null, "Player health/armor system is missing.");
        Require(grenades != null, "Mobile grenade system is missing.");
        Require(playerHealth.AddArmor(100), "Could not equip armor for the test.");
        playerHealth.TakeDamage(20);
        Require(playerHealth.CurrentArmor == 87 && playerHealth.CurrentHealth == 93,
            "Armor did not absorb the expected portion of incoming damage.");

        string[] types = { "FRAG", "FLASH", "SMOKE" };
        for (int i = 0; i < types.Length; i++)
        {
            Require(grenades.SelectedLabel == types[i], "Grenade cycle expected " + types[i] + ".");
            Require(grenades.SelectedCount == 1, types[i] + " grenade inventory is incorrect.");
            grenades.CycleType();
        }
        Require(grenades.SelectedType == NexusGrenadeType.Frag, "Grenade cycle did not return to FRAG.");

        NexusMatchEconomy economy = UnityEngine.Object.FindAnyObjectByType<NexusMatchEconomy>();
        Require(economy != null, "Match economy system is missing.");
        economy.ResetForMatch();
        Require(economy.PurchaseArmor() && playerHealth.CurrentArmor == playerHealth.MaxArmor,
            "Armor purchase did not equip the player.");
        economy.AddCredits(200);
        Require(economy.PurchaseGrenade(NexusGrenadeType.Flash) &&
            grenades.GetCount(NexusGrenadeType.Flash) == 2,
            "Flash grenade purchase did not update inventory.");
        Require(grenades.AddGrenade(NexusGrenadeType.Flash, 1) &&
            !grenades.AddGrenade(NexusGrenadeType.Flash, 1) &&
            grenades.GetCount(NexusGrenadeType.Flash) == 3,
            "Grenade inventory cap was not enforced.");
        economy.AddCredits(500);
        int creditsBeforeRejectedPurchase = economy.Credits;
        Require(!economy.PurchaseGrenade(NexusGrenadeType.Flash) &&
            economy.Credits == creditsBeforeRejectedPurchase,
            "Rejected grenade purchase incorrectly consumed credits.");
        ValidateGrenadeEffects(grenades);
        Debug.Log("[NEXUS SMOKE] Armor mitigation, grenade inventory, purchases and effects passed.");
    }

    private static void ValidateGrenadeEffects(NexusGrenadeSystem grenades)
    {
        int fragBefore = grenades.GetCount(NexusGrenadeType.Frag);
        Require(grenades.ThrowSelected(), "Frag grenade could not be thrown from the player camera.");
        Require(grenades.GetCount(NexusGrenadeType.Frag) == fragBefore - 1,
            "Throwing a frag grenade did not consume inventory.");
        NexusThrownGrenade thrown = UnityEngine.Object.FindAnyObjectByType<NexusThrownGrenade>();
        Require(thrown != null, "Thrown grenade object was not created.");
        UnityEngine.Object.DestroyImmediate(thrown.gameObject);
        grenades.AddGrenade(NexusGrenadeType.Frag, 1);

        GameObject fragTarget = new GameObject("NEXUS_SMOKE_FragTarget");
        fragTarget.transform.position = Vector3.zero;
        fragTarget.AddComponent<SphereCollider>();
        FPSDamageable damageable = fragTarget.AddComponent<FPSDamageable>();
        damageable.health = 100;
        fragTarget.AddComponent<NexusTeamMember>().SetTeam(1);
        GameObject fragObject = new GameObject("NEXUS_SMOKE_Frag");
        fragObject.transform.position = Vector3.zero;
        NexusThrownGrenade frag = fragObject.AddComponent<NexusThrownGrenade>();
        frag.Configure(NexusGrenadeType.Frag, 0);
        System.Reflection.MethodInfo detonate = typeof(NexusThrownGrenade).GetMethod(
            "Detonate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Require(detonate != null, "Grenade detonation method is missing.");
        detonate.Invoke(frag, null);
        Require(damageable.health == 0, "Frag grenade did not damage an enemy inside its blast radius.");
        UnityEngine.Object.DestroyImmediate(fragObject);
        UnityEngine.Object.DestroyImmediate(fragTarget);

        GameObject coveredTarget = new GameObject("NEXUS_SMOKE_CoveredFragTarget");
        coveredTarget.transform.position = new Vector3(0f, 0f, -2.2f);
        coveredTarget.AddComponent<SphereCollider>();
        FPSDamageable coveredDamageable = coveredTarget.AddComponent<FPSDamageable>();
        coveredDamageable.health = 100;
        coveredTarget.AddComponent<NexusTeamMember>().SetTeam(1);
        GameObject cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cover.name = "NEXUS_SMOKE_BlastCover";
        cover.transform.position = new Vector3(0f, 0f, -1f);
        cover.transform.localScale = new Vector3(2f, 2f, 0.25f);
        GameObject coveredFragObject = new GameObject("NEXUS_SMOKE_CoveredFrag");
        NexusThrownGrenade coveredFrag = coveredFragObject.AddComponent<NexusThrownGrenade>();
        coveredFrag.Configure(NexusGrenadeType.Frag, 0);
        detonate.Invoke(coveredFrag, null);
        Require(coveredDamageable.health == 100,
            "Frag grenade incorrectly damaged an enemy through solid cover.");
        UnityEngine.Object.DestroyImmediate(coveredFragObject);
        UnityEngine.Object.DestroyImmediate(cover);
        UnityEngine.Object.DestroyImmediate(coveredTarget);

        GameObject flashTarget = new GameObject("NEXUS_SMOKE_FlashTarget");
        flashTarget.transform.position = Vector3.zero;
        flashTarget.AddComponent<SphereCollider>();
        flashTarget.AddComponent<NexusTeamMember>().SetTeam(1);
        NexusBotAI bot = flashTarget.AddComponent<NexusBotAI>();
        GameObject flashObject = new GameObject("NEXUS_SMOKE_Flash");
        flashObject.transform.position = Vector3.zero;
        NexusThrownGrenade flash = flashObject.AddComponent<NexusThrownGrenade>();
        flash.Configure(NexusGrenadeType.Flash, 0);
        detonate.Invoke(flash, null);
        Require(bot.IsFlashed, "Flash grenade did not blind an enemy bot.");
        UnityEngine.Object.DestroyImmediate(flashObject);
        UnityEngine.Object.DestroyImmediate(flashTarget);

        GameObject smokeObject = new GameObject("NEXUS_SMOKE_Smoke");
        smokeObject.transform.position = Vector3.zero;
        NexusThrownGrenade smoke = smokeObject.AddComponent<NexusThrownGrenade>();
        smoke.Configure(NexusGrenadeType.Smoke, 0);
        detonate.Invoke(smoke, null);
        GameObject cloud = GameObject.Find("NEXUS_Smoke_Cloud");
        Require(cloud != null && cloud.GetComponent<Collider>() != null &&
            cloud.GetComponent<Collider>().isTrigger, "Smoke grenade did not create its visual cloud.");
        if (cloud != null) UnityEngine.Object.DestroyImmediate(cloud);
        UnityEngine.Object.DestroyImmediate(smokeObject);

        foreach (GameObject burst in GameObject.FindGameObjectsWithTag("Untagged"))
        {
            if (burst != null && burst.name == "NEXUS_Grenade_Burst")
                UnityEngine.Object.DestroyImmediate(burst);
        }
    }

    private static void ValidateWeaponLoadout()
    {
        NexusWeaponSystem system = UnityEngine.Object.FindFirstObjectByType<NexusWeaponSystem>();
        FPSWeapon weapon = UnityEngine.Object.FindFirstObjectByType<FPSWeapon>();
        NexusMeleeWeapon melee = UnityEngine.Object.FindFirstObjectByType<NexusMeleeWeapon>();
        Require(system != null && weapon != null && melee != null, "Weapon loadout components are incomplete.");

        System.Reflection.FieldInfo cooldown = typeof(NexusWeaponSystem).GetField(
            "nextSwitch", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Require(cooldown != null, "Weapon switch cooldown field is missing.");

        string[] names = { "AKM", "PISTOL", "AWP", "FACA" };
        int[] damage = { 34, 40, 100, 55 };
        int[] magazine = { 30, 15, 5, 1 };
        int[] reserve = { 90, 45, 15, 0 };

        for (int slot = 0; slot < names.Length; slot++)
        {
            cooldown.SetValue(system, 0f);
            system.SelectWeapon(slot);
            Require(system.CurrentName == names[slot], "Weapon slot " + slot + " did not select " + names[slot] + ".");
            if (slot == 3)
            {
                Require(!weapon.enabled && melee.enabled && melee.damage == damage[slot],
                    "Knife slot did not enable the melee weapon correctly.");
            }
            else
            {
                Require(weapon.enabled && !melee.enabled, names[slot] + " weapon state is incorrect.");
                Require(weapon.damage == damage[slot] && weapon.magazineSize == magazine[slot] &&
                    weapon.reserveAmmo == reserve[slot], names[slot] + " weapon stats are incorrect.");
            }
        }

        cooldown.SetValue(system, 0f);
        system.SelectWeapon(0);
        weapon.ammo = 10;
        weapon.reserveAmmo = 90;
        weapon.BeginReload();
        System.Reflection.FieldInfo reloadUntil = typeof(FPSWeapon).GetField(
            "reloadUntil", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        System.Reflection.MethodInfo updateWeapon = typeof(FPSWeapon).GetMethod(
            "Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Require(reloadUntil != null && updateWeapon != null, "Weapon reload test hooks are missing.");
        reloadUntil.SetValue(weapon, Time.time - 1f);
        updateWeapon.Invoke(weapon, null);
        Require(weapon.ammo == 30 && weapon.reserveAmmo == 70,
            "Reload did not transfer ammunition from reserve into the magazine.");
        Debug.Log("[NEXUS SMOKE] AKM, pistol, AWP, knife and per-weapon ammo/reload profiles passed.");
    }

    private static void ValidateDeathmatch()
    {
        deathmatch.Restart();
        Require(deathmatch.IsRunning, "Deathmatch did not enter running state.");
        Require(spawner.matchActive, "Bot spawner did not mark the match active.");
        Require(spawner.ActiveEnemyCount == 5,
            "Expected 5 active enemy bots; got " + spawner.ActiveEnemyCount + ".");

        foreach (GameObject bot in spawner.SpawnedBots)
        {
            if (bot == null)
                continue;
            Require(bot.GetComponent<NexusBotAI>() != null, bot.name + " has no NexusBotAI.");
            FPSDamageable damageable = bot.GetComponent<FPSDamageable>();
            Require(damageable != null, bot.name + " has no FPSDamageable.");
            Require(IsRegisteredDamageable(damageable),
                bot.name + " is missing from the shared bot perception registry.");
            NexusTeamMember team = bot.GetComponent<NexusTeamMember>();
            Require(team != null && team.TeamId == 1, bot.name + " has incorrect team assignment.");
        }

        Rect health = NexusHUDLayout.GetRect("health");
        Rect ammo = NexusHUDLayout.GetRect("ammo");
        Rect score = NexusHUDLayout.GetRect("score");
        Rect crosshair = NexusHUDLayout.GetRect("crosshair");
        Require(health.width > 0f && ammo.width > 0f && score.width > 0f && crosshair.width > 0f,
            "Saved HUD layout contains an invalid rectangle.");

        ScreenCapture.CaptureScreenshot(Path.Combine(Directory.GetCurrentDirectory(), CapturePath));
        Debug.Log("[NEXUS SMOKE] Deathmatch started: five enemy bots active; HUD layout loaded.");
    }

    private static void ValidateDamageAndScore()
    {
        Require(spawner.ActiveEnemyCount == 5, "Enemy bots disappeared before the damage test.");

        GameObject first = null;
        foreach (GameObject bot in spawner.SpawnedBots)
        {
            if (bot != null && bot.activeInHierarchy)
            {
                first = bot;
                break;
            }
        }
        Require(first != null, "No active bot available for damage test.");

        FPSDamageable damageable = first.GetComponent<FPSDamageable>();
        Require(damageable != null, "Bot damage component missing.");
        damageable.TakeDamage(100);
        NexusDeathmatchManager.ReportPlayerKill("SMOKE TEST", false);

        Require(!first.activeInHierarchy && damageable.health == 0,
            "Lethal damage did not disable the bot.");
        Require(!IsRegisteredDamageable(damageable),
            "An eliminated bot remained in the active damageable registry.");
        Require(deathmatch.PlayerScore == 1,
            "Player score did not increment after a bot elimination.");
        Require(spawner.ActiveEnemyCount == 4,
            "Bot count did not decrease after an elimination.");
        Debug.Log("[NEXUS SMOKE] Lethal damage and kill score registered; waiting for enemy respawn.");
    }

    private static void ValidateRespawnAndSquad()
    {
        Debug.Log("[NEXUS SMOKE] Respawn diagnostic: enabled=" + spawner.EnemyRespawnEnabled +
            " pending=" + spawner.PendingRespawnCount + " delay=" + spawner.RespawnDelay +
            " timeScale=" + Time.timeScale + " active=" + spawner.ActiveEnemyCount);
        Require(spawner.ActiveEnemyCount == 5,
            "Enemy respawn did not restore the five-bot team; active=" + spawner.ActiveEnemyCount + ".");

        deathmatch.StopMatchToLobby();
        squad.StartMatch();
        Require(squad.IsActive, "Squad mode failed to start.");
        Require(squad.AliveEnemies == 5,
            "Squad mode expected five active enemies; got " + squad.AliveEnemies + ".");
        Require(squad.AliveAllies == 4,
            "Squad mode expected four allies; got " + squad.AliveAllies + ".");
        Require(!spawner.EnemyRespawnEnabled,
            "Squad mode should not respawn eliminated enemies.");
        Debug.Log("[NEXUS SMOKE] Squad mode started with four allies and five enemies.");
    }

    private static void ValidateCleanup()
    {
        squad.EndMatch();
        deathmatch.StopMatchToLobby();
        Require(!squad.IsActive, "Squad remained active after cleanup.");
        Require(!spawner.matchActive && spawner.ActiveEnemyCount == 0,
            "Bot spawner did not clear all spawned actors.");
        Require(spawner.EnemyRespawnEnabled,
            "Enemy respawn setting was not restored after squad cleanup.");
    }

    private static void CaptureGameView()
    {
        string path = Path.Combine(Directory.GetCurrentDirectory(), CapturePath);
        if (File.Exists(path))
            Debug.Log("[NEXUS SMOKE] Game view capture saved to " + path);
    }

    private static void ValidateAwarenessOverlay(FPSPlayerController player)
    {
        NexusAwarenessGeometry geometry = player.GetComponent<NexusAwarenessGeometry>();
        Require(geometry != null, "Tactical awareness geometry component is missing.");

        LineRenderer[] lines = player.GetComponentsInChildren<LineRenderer>(true);
        for (int i = 0; i < lines.Length; i++)
        {
            LineRenderer line = lines[i];
            if (line == null || !line.gameObject.name.StartsWith("Awareness_"))
                continue;

            Require(!line.enabled || line.positionCount == 0,
                "A player-facing awareness/FOV debug line is still visible on the ground.");
        }
    }

    private static void ValidateFirstPersonBodyCulling(FPSPlayerController player)
    {
        Camera playerCamera = player.GetComponentInChildren<Camera>(true);
        Require(playerCamera != null, "Player camera is missing for first-person body culling.");

        const int firstPersonBodyLayer = 8;
        Require((playerCamera.cullingMask & (1 << firstPersonBodyLayer)) == 0,
            "Player camera must exclude the dedicated first-person body layer.");

        bool foundBodyRenderer = false;
        foreach (Transform child in player.transform)
        {
            if (child == playerCamera.transform || playerCamera.transform.IsChildOf(child))
                continue;

            Renderer[] renderers = child.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                    continue;

                foundBodyRenderer = true;
                Require(renderer.gameObject.layer == firstPersonBodyLayer,
                    "Player body mesh " + renderer.name + " is still visible to the first-person camera.");
            }
        }

        Require(foundBodyRenderer, "No player body renderer was found to validate first-person visibility.");
    }

    private static bool IsRegisteredDamageable(FPSDamageable target)
    {
        IReadOnlyList<FPSDamageable> active = FPSDamageable.ActiveInstances;
        for (int i = 0; i < active.Count; i++)
        {
            if (active[i] == target)
                return true;
        }
        return false;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
