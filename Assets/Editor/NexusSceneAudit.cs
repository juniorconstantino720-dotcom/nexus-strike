using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class NexusSceneAudit
{
    static NexusSceneAudit()
    {
        EditorApplication.delayCall += RunIfRequested;
    }

    private static string OutputDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../RecoveryArchive/GameplayAudit_20261128"));

    private static void RunIfRequested()
    {
        string marker = Path.Combine(OutputDir, "run-audit.flag");
        if (!File.Exists(marker)) return;
        File.Delete(marker);
        RunAudit();
    }

    [MenuItem("NEXUS STRIKE/Audit current gameplay scene")]
    public static void RunFromMenu()
    {
        // First invocation exits Play Mode. Invoke the same menu again after Unity returns to Edit Mode.
        if (EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = false;
            Debug.Log("NEXUS AUDIT: Play Mode stopped. Run Audit current gameplay scene again.");
            return;
        }
        RunAudit();
    }
    private static void RunAudit()
    {
        Directory.CreateDirectory(OutputDir);
        string reportPath = Path.Combine(OutputDir, "scene-audit.txt");
        StringBuilder report = new StringBuilder();
        try
        {
            Scene scene = SceneManager.GetSceneByPath("Assets/Scenes/SampleScene.unity");
            if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>()
                .Where(go => go != null && go.scene.IsValid() && go.scene == scene && !EditorUtility.IsPersistent(go))
                .ToArray();

            report.AppendLine("NEXUS STRIKE SCENE AUDIT");
            report.AppendLine("Scene: " + scene.path);
            report.AppendLine("Scene loaded: " + scene.isLoaded + " | Roots: " + scene.rootCount + " | GameObjects: " + all.Length);
            report.AppendLine("Build target: " + EditorUserBuildSettings.activeBuildTarget);
            report.AppendLine();

            var renderers = all.SelectMany(go => go.GetComponents<Renderer>()).Where(r => r != null).ToArray();
            var colliders = all.SelectMany(go => go.GetComponents<Collider>()).Where(c => c != null).ToArray();
            var lights = all.SelectMany(go => go.GetComponents<Light>()).Where(l => l != null).ToArray();
            report.AppendLine("Renderers: " + renderers.Length + " (MeshRenderer=" + renderers.OfType<MeshRenderer>().Count() + ", Skinned=" + renderers.OfType<SkinnedMeshRenderer>().Count() + ")");
            report.AppendLine("Colliders: " + colliders.Length + " | Lights: " + lights.Length);
            report.AppendLine("Distinct materials: " + renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().Count());
            report.AppendLine();

            foreach (string term in new[] { "FPS_Player", "PlayerCamera", "Main Camera", "Weapon_Prototype", "NEXUS_Realism_Pass", "NEXUS_Imported_Environment", "NEXUS_SafetyFloor" })
            {
                foreach (GameObject go in all.Where(x => x.name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0).Take(10))
                {
                    report.AppendLine("OBJECT " + go.name + " | active=" + go.activeInHierarchy + " | pos=" + go.transform.position.ToString("F2"));
                    report.AppendLine("  Components: " + string.Join(", ", go.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name)));
                }
            }

            FPSPlayerController player = all.SelectMany(go => go.GetComponents<FPSPlayerController>()).FirstOrDefault(x => x != null);
            report.AppendLine();
            report.AppendLine("PLAYER: " + (player != null ? player.name + " at " + player.transform.position.ToString("F2") : "MISSING"));
            Camera playerCamera = player != null && player.playerCamera != null ? player.playerCamera.GetComponent<Camera>() : null;
            if (playerCamera == null) playerCamera = Camera.main;
            if (playerCamera == null) playerCamera = all.SelectMany(go => go.GetComponents<Camera>()).FirstOrDefault(c => c != null && c.enabled);
            report.AppendLine("PLAYER CAMERA: " + (playerCamera != null ? playerCamera.name + " active=" + playerCamera.isActiveAndEnabled + " pos=" + playerCamera.transform.position.ToString("F2") + " rot=" + playerCamera.transform.eulerAngles.ToString("F1") + " FOV=" + playerCamera.fieldOfView : "MISSING"));

            FPSWeapon weapon = all.SelectMany(go => go.GetComponents<FPSWeapon>()).FirstOrDefault(x => x != null);
            report.AppendLine("WEAPON: " + (weapon != null ? weapon.name + " display=" + weapon.displayName + " ammo=" + weapon.ammo + "/" + weapon.magazineSize + " camera=" + (weapon.aimCamera != null ? weapon.aimCamera.name : "NULL") : "MISSING"));
            NexusWeaponSystem weaponSystem = all.SelectMany(go => go.GetComponents<NexusWeaponSystem>()).FirstOrDefault(x => x != null);
            report.AppendLine("WEAPON SYSTEM: " + (weaponSystem != null ? weaponSystem.name + " current=" + weaponSystem.CurrentName : "MISSING"));
            NexusPlayerHealth health = all.SelectMany(go => go.GetComponents<NexusPlayerHealth>()).FirstOrDefault(x => x != null);
            report.AppendLine("PLAYER HEALTH: " + (health != null ? health.name + " hp=" + health.CurrentHealth + "/" + health.MaxHealth : "MISSING"));

            NexusBotMatchSpawner spawner = all.SelectMany(go => go.GetComponents<NexusBotMatchSpawner>()).FirstOrDefault(x => x != null);
            report.AppendLine("BOT SPAWNER: " + (spawner != null ? spawner.name + " active=" + spawner.matchActive + " activeEnemies=" + spawner.ActiveEnemyCount + " prefab=" + (spawner.BotPrefab != null ? spawner.BotPrefab.name : "NULL") : "MISSING"));
            report.AppendLine("BOT AI scene instances: " + all.SelectMany(go => go.GetComponents<NexusBotAI>()).Count());
            report.AppendLine("DEATHMATCH MANAGERS: " + all.SelectMany(go => go.GetComponents<NexusDeathmatchManager>()).Count());
            report.AppendLine("SQUAD MANAGERS: " + all.SelectMany(go => go.GetComponents<NexusSquadMatchController>()).Count());

            Camera[] cameras = all.SelectMany(go => go.GetComponents<Camera>()).Where(c => c != null && c.enabled && c.gameObject.activeInHierarchy).ToArray();
            report.AppendLine("ACTIVE CAMERAS: " + cameras.Length);
            foreach (Camera cam in cameras)
                report.AppendLine("  " + cam.name + " | FOV=" + cam.fieldOfView + " | pos=" + cam.transform.position.ToString("F2") + " | depth=" + cam.depth);

            if (playerCamera != null)
            {
                const int width = 1280;
                const int height = 720;
                RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                RenderTexture previous = RenderTexture.active;
                RenderTexture oldTarget = playerCamera.targetTexture;
                bool oldEnabled = playerCamera.enabled;
                playerCamera.enabled = true;
                playerCamera.targetTexture = rt;
                playerCamera.Render();
                RenderTexture.active = rt;
                Texture2D image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(OutputDir, "player-camera.png"), image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
                playerCamera.targetTexture = oldTarget;
                playerCamera.enabled = oldEnabled;
                RenderTexture.active = previous;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                report.AppendLine("Player camera capture: player-camera.png");
            }

            report.AppendLine();
            report.AppendLine("ROOT OBJECTS:");
            foreach (GameObject root in scene.GetRootGameObjects())
                report.AppendLine("  " + root.name + " | children=" + root.transform.childCount + " | pos=" + root.transform.position.ToString("F1"));

            File.WriteAllText(reportPath, report.ToString(), Encoding.UTF8);
            Debug.Log("NEXUS SCENE AUDIT SAVED: " + reportPath);
        }
        catch (Exception ex)
        {
            report.AppendLine("AUDIT EXCEPTION: " + ex);
            File.WriteAllText(reportPath, report.ToString(), Encoding.UTF8);
            Debug.LogException(ex);
        }
    }
}