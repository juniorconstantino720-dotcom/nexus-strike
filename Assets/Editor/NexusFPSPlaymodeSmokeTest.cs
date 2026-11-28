using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Controlled Play Mode test for the FPS loop. It validates enemy spawning,
/// damage/score, timed respawn, squad setup, HUD layout and cleanup.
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

            if (phase == 3 && elapsed >= 5.6d)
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

        player.enabled = true;
        weapon.enabled = true;
        weaponSystem.enabled = true;
        hud.enabled = true;
        spawner.enabled = true;
        deathmatch.enabled = true;
        squad.enabled = true;
        Time.timeScale = 1f;
    }

    private static void ValidateDeathmatch()
    {
        deathmatch.Restart();
        Require(deathmatch.IsRunning, "Deathmatch did not enter running state.");
        Require(spawner.matchActive, "Bot spawner did not mark the match active.");
        Require(spawner.ActiveEnemyCount == 4,
            "Expected 4 active enemy bots; got " + spawner.ActiveEnemyCount + ".");

        foreach (GameObject bot in spawner.SpawnedBots)
        {
            if (bot == null)
                continue;
            Require(bot.GetComponent<NexusBotAI>() != null, bot.name + " has no NexusBotAI.");
            Require(bot.GetComponent<FPSDamageable>() != null, bot.name + " has no FPSDamageable.");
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
        Debug.Log("[NEXUS SMOKE] Deathmatch started: four enemy bots active; HUD layout loaded.");
    }

    private static void ValidateDamageAndScore()
    {
        Require(spawner.ActiveEnemyCount == 4, "Enemy bots disappeared before the damage test.");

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
        Require(deathmatch.PlayerScore == 1,
            "Player score did not increment after a bot elimination.");
        Require(spawner.ActiveEnemyCount == 3,
            "Bot count did not decrease after an elimination.");
        Debug.Log("[NEXUS SMOKE] Lethal damage and kill score registered; waiting for enemy respawn.");
    }

    private static void ValidateRespawnAndSquad()
    {
        Require(spawner.ActiveEnemyCount == 4,
            "Enemy respawn did not restore the four-bot team; active=" + spawner.ActiveEnemyCount + ".");

        deathmatch.StopMatchToLobby();
        squad.StartMatch();
        Require(squad.IsActive, "Squad mode failed to start.");
        Require(squad.AliveEnemies == 4,
            "Squad mode expected four active enemies; got " + squad.AliveEnemies + ".");
        Require(squad.AliveAllies == 3,
            "Squad mode expected three allies; got " + squad.AliveAllies + ".");
        Debug.Log("[NEXUS SMOKE] Squad mode started with three allies and four enemies.");
    }

    private static void ValidateCleanup()
    {
        squad.EndMatch();
        deathmatch.StopMatchToLobby();
        Require(!squad.IsActive, "Squad remained active after cleanup.");
        Require(!spawner.matchActive && spawner.ActiveEnemyCount == 0,
            "Bot spawner did not clear all spawned actors.");
    }

    private static void CaptureGameView()
    {
        string path = Path.Combine(Directory.GetCurrentDirectory(), CapturePath);
        if (File.Exists(path))
            Debug.Log("[NEXUS SMOKE] Game view capture saved to " + path);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
