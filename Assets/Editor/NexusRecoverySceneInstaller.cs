#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class NexusRecoverySceneInstaller
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AppIconPath = "Assets/Art/AppIcon/NEXUS_STRIKE_AppIcon.png";
    private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
    private static string ImportMarkerPath => Path.Combine(ProjectRoot, "Library", "NexusAssetStoreImports.completed");
    private static string CompleteMarkerPath => Path.Combine(ProjectRoot, "Library", "NexusRecoveryScene.completed");

    private const string HangarV3Path = "Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3.prefab";
    private const string HangarV4Path = "Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v4/Hangar_v4.prefab";
    private const string ContainerClosePath = "Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1close.prefab";
    private const string ContainerOpenPath = "Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1open.prefab";
    private const string BarrelPath = "Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v1/Barrel_v1_LD1.prefab";
    private const string GeneratorPath = "Assets/RPG_FPS_game_assets_industrial/Other_props/Generators/Generator_v1/Generator_v1.prefab";
    private const string BoxPath = "Assets/RPG_FPS_game_assets_industrial/Boxes/Wooden_box_v1/Wooden_box_v1_LD1.prefab";
    private const string RoadBlockPath = "Assets/RPG_FPS_game_assets_industrial/Fences/Road_blocks/Road_block_v1/Road_block_v1.prefab";

    private const string AkmPath = "Assets/Weapons_ChamferZone/AKM/WPN_AKM.FBX";
    private const string PistolPath = "Assets/4K 3D Weapons Mega Pack/Pistol 2/Prefabs/Pistol 2.prefab";

    static NexusRecoverySceneInstaller()
    {
        EditorApplication.update += WaitForAssetsAndInstall;
    }

    private static void WaitForAssetsAndInstall()
    {
        if (File.Exists(CompleteMarkerPath))
        {
            EditorApplication.update -= WaitForAssetsAndInstall;
            return;
        }

        if (!File.Exists(ImportMarkerPath) || EditorApplication.isCompiling ||
            EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (AssetDatabase.LoadAssetAtPath<GameObject>(HangarV3Path) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(HangarV4Path) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(ContainerClosePath) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(AkmPath) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(PistolPath) == null)
            return;

        EditorApplication.update -= WaitForAssetsAndInstall;
        ApplyRecoveryScene();
    }

    [MenuItem("NEXUS STRIKE/Apply Recovery Scene")]
    public static void ApplyRecoveryScene()
    {
        try
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            InstallAppIcon();

            Scene active = EditorSceneManager.GetActiveScene();
            if (active.path != ScenePath)
            {
                EditorSceneManager.SaveOpenScenes();
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            ActivatePlayerAssetModel();
            BuildIndustrialExpansion();
            ReplacePrototypeWeaponModels();
            BuildSafetyGeometry();
            EnsureSceneCombatComponents();

            Scene scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            File.WriteAllText(CompleteMarkerPath, "Player soldier visual, Asset Store weapon models, industrial assets and world safety geometry installed.");
            AssetDatabase.SaveAssets();
            Debug.Log("[NEXUS STRIKE] Recovery scene installation completed.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private static void InstallAppIcon()
    {
        TextureImporter importer = AssetImporter.GetAtPath(AppIconPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
        if (icon == null)
        {
            Debug.LogWarning("[NEXUS STRIKE] App icon asset was not imported yet.");
            return;
        }

        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.iOS, new Texture2D[] { icon });
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new Texture2D[] { icon });
        Debug.Log("[NEXUS STRIKE] Application icon assigned for iOS and Android.");
    }

    private static void ActivatePlayerAssetModel()
    {
        GameObject player = GameObject.Find("FPS_Player");
        if (player == null)
        {
            Debug.LogWarning("[NEXUS STRIKE] FPS_Player was not found; player visual was not changed.");
            return;
        }

        Transform visual = FindDeepChild(player.transform, "NEXUS_Tactical_Soldier_01");
        if (visual != null)
        {
            visual.gameObject.SetActive(true);
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
                renderer.enabled = true;

            Animator animator = visual.GetComponentInChildren<Animator>(true);
            if (animator != null)
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Debug.Log("[NEXUS STRIKE] Player soldier asset activated; enemy prefab already uses the same soldier model.");
        }
        else
        {
            Debug.LogWarning("[NEXUS STRIKE] NEXUS_Tactical_Soldier_01 was not found under FPS_Player.");
        }

        if (player.GetComponent<NexusAnimatorDriver>() == null)
            Undo.AddComponent<NexusAnimatorDriver>(player);
        if (player.GetComponent<NexusWorldBoundsGuard>() == null)
            Undo.AddComponent<NexusWorldBoundsGuard>(player);
        if (player.GetComponent<NexusTeamMember>() == null)
        {
            NexusTeamMember team = Undo.AddComponent<NexusTeamMember>(player);
            team.SetTeam(0);
        }
        else
        {
            player.GetComponent<NexusTeamMember>().SetTeam(0);
        }

        if (player.GetComponent<FPSDamageable>() == null)
        {
            FPSDamageable damageable = Undo.AddComponent<FPSDamageable>(player);
            NexusPlayerHealth health = player.GetComponent<NexusPlayerHealth>();
            damageable.health = health != null ? health.MaxHealth : 100;
        }
    }

    private static void BuildIndustrialExpansion()
    {
        GameObject root = GameObject.Find("NEXUS_Industrial_Expansion");
        if (root == null)
        {
            root = new GameObject("NEXUS_Industrial_Expansion");
            Undo.RegisterCreatedObjectUndo(root, "Create NEXUS industrial expansion");
        }

        if (root.transform.childCount > 0)
            return;

        // East industrial yard.
        PlacePrefab(HangarV3Path, "NEXUS_Hangar_East", new Vector3(65f, 0f, 12f), Quaternion.Euler(0f, 90f, 0f), root.transform, false);
        PlacePrefab(ContainerClosePath, "NEXUS_Container_East_01", new Vector3(73f, 0f, 43f), Quaternion.identity, root.transform, true);
        PlacePrefab(ContainerOpenPath, "NEXUS_Container_East_02", new Vector3(73f, 0f, 56f), Quaternion.identity, root.transform, true);
        PlacePrefab(ContainerClosePath, "NEXUS_Container_East_03", new Vector3(86f, 0f, 43f), Quaternion.Euler(0f, 180f, 0f), root.transform, true);
        PlacePrefab(BoxPath, "NEXUS_Crate_East_01", new Vector3(82f, 0f, 58f), Quaternion.Euler(0f, 18f, 0f), root.transform, true);
        PlacePrefab(BoxPath, "NEXUS_Crate_East_02", new Vector3(85f, 0f, 59f), Quaternion.Euler(0f, -12f, 0f), root.transform, true);
        PlacePrefab(BarrelPath, "NEXUS_Barrel_East_01", new Vector3(59f, 0f, 34f), Quaternion.identity, root.transform, true);
        PlacePrefab(BarrelPath, "NEXUS_Barrel_East_02", new Vector3(62f, 0f, 34f), Quaternion.identity, root.transform, true);
        PlacePrefab(GeneratorPath, "NEXUS_Generator_East", new Vector3(60f, 0f, 43f), Quaternion.Euler(0f, 90f, 0f), root.transform, true);

        // West-side maintenance yard and hard cover.
        PlacePrefab(HangarV4Path, "NEXUS_Hangar_West", new Vector3(-65f, 0f, -12f), Quaternion.Euler(0f, -90f, 0f), root.transform, false);
        PlacePrefab(ContainerClosePath, "NEXUS_Container_West_01", new Vector3(-74f, 0f, -42f), Quaternion.Euler(0f, 90f, 0f), root.transform, true);
        PlacePrefab(ContainerClosePath, "NEXUS_Container_West_02", new Vector3(-74f, 0f, -55f), Quaternion.Euler(0f, 90f, 0f), root.transform, true);
        PlacePrefab(ContainerOpenPath, "NEXUS_Container_West_03", new Vector3(-87f, 0f, -42f), Quaternion.Euler(0f, -90f, 0f), root.transform, true);
        PlacePrefab(BoxPath, "NEXUS_Crate_West_01", new Vector3(-60f, 0f, -36f), Quaternion.Euler(0f, 22f, 0f), root.transform, true);
        PlacePrefab(BarrelPath, "NEXUS_Barrel_West_01", new Vector3(-59f, 0f, -29f), Quaternion.identity, root.transform, true);
        PlacePrefab(BarrelPath, "NEXUS_Barrel_West_02", new Vector3(-62f, 0f, -29f), Quaternion.identity, root.transform, true);
        PlacePrefab(GeneratorPath, "NEXUS_Generator_West", new Vector3(-60f, 0f, -43f), Quaternion.Euler(0f, -90f, 0f), root.transform, true);

        // Roadblocks create additional cover and readable entry points between sectors.
        PlacePrefab(RoadBlockPath, "NEXUS_RoadBlock_East", new Vector3(48f, 0f, 8f), Quaternion.Euler(0f, 90f, 0f), root.transform, true);
        PlacePrefab(RoadBlockPath, "NEXUS_RoadBlock_West", new Vector3(-48f, 0f, -8f), Quaternion.Euler(0f, -90f, 0f), root.transform, true);
        PlacePrefab(RoadBlockPath, "NEXUS_RoadBlock_North", new Vector3(8f, 0f, 48f), Quaternion.identity, root.transform, true);
        PlacePrefab(RoadBlockPath, "NEXUS_RoadBlock_South", new Vector3(-8f, 0f, -48f), Quaternion.Euler(0f, 180f, 0f), root.transform, true);
    }

    private static void ReplacePrototypeWeaponModels()
    {
        GameObject mount = GameObject.Find("Weapon_Prototype");
        if (mount == null)
        {
            Debug.LogWarning("[NEXUS STRIKE] Weapon_Prototype mount was not found.");
            return;
        }

        mount.transform.localScale = Vector3.one;
        Renderer[] mountRenderers = mount.GetComponents<Renderer>();
        foreach (Renderer renderer in mountRenderers)
            renderer.enabled = false;
        Collider[] mountColliders = mount.GetComponents<Collider>();
        foreach (Collider collider in mountColliders)
            collider.enabled = false;

        Transform existingAkm = mount.transform.Find("NEXUS_Weapon_AKM");
        if (existingAkm == null)
        {
            GameObject akmAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AkmPath);
            GameObject akm = akmAsset != null
                ? PrefabUtility.InstantiatePrefab(akmAsset, mount.transform) as GameObject
                : null;

            if (akm != null)
            {
                akm.name = "NEXUS_Weapon_AKM";
                FitWeaponModel(akm, 0.78f);
                akm.SetActive(true);
            }
        }

        Transform existingPistol = mount.transform.Find("NEXUS_Weapon_Pistol");
        if (existingPistol == null)
        {
            GameObject pistolAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PistolPath);
            GameObject pistol = pistolAsset != null
                ? PrefabUtility.InstantiatePrefab(pistolAsset, mount.transform) as GameObject
                : null;

            if (pistol != null)
            {
                pistol.name = "NEXUS_Weapon_Pistol";
                FitWeaponModel(pistol, 0.36f);
                pistol.SetActive(false);
            }
        }

        Debug.Log("[NEXUS STRIKE] AKM and Pistol 2 view models installed on the existing weapon mount.");
    }

    private static void FitWeaponModel(GameObject model, float targetLength)
    {
        if (model == null)
            return;

        model.transform.localPosition = Vector3.zero;
        Vector3 originalScale = model.transform.localScale;
        Quaternion originalRotation = model.transform.localRotation;

        Bounds bounds;
        if (!TryGetRendererBounds(model, out bounds))
        {
            Debug.LogWarning("[NEXUS STRIKE] Weapon model has no renderer: " + model.name);
            return;
        }

        Vector3 size = bounds.size;
        Quaternion correction = Quaternion.identity;
        if (size.x >= size.y && size.x >= size.z)
            correction = Quaternion.Euler(0f, -90f, 0f);
        else if (size.y >= size.x && size.y >= size.z)
            correction = Quaternion.Euler(90f, 0f, 0f);

        model.transform.localRotation = correction * originalRotation;
        if (!TryGetRendererBounds(model, out bounds))
            return;

        float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        if (longest < 0.001f)
            return;

        float scaleFactor = targetLength / longest;
        model.transform.localScale = originalScale * scaleFactor;
    }

    private static bool TryGetRendererBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = new Bounds(root.transform.position, Vector3.zero);
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    private static void BuildSafetyGeometry()
    {
        GameObject ground = GameObject.Find("District_Ground_140m");
        if (ground != null && ground.GetComponent<Collider>() == null)
            Undo.AddComponent<BoxCollider>(ground);

        CreateInvisibleWall("NEXUS_Boundary_North", new Vector3(0f, 4f, 100f), new Vector3(200f, 10f, 1.5f));
        CreateInvisibleWall("NEXUS_Boundary_South", new Vector3(0f, 4f, -100f), new Vector3(200f, 10f, 1.5f));
        CreateInvisibleWall("NEXUS_Boundary_East", new Vector3(100f, 4f, 0f), new Vector3(1.5f, 10f, 200f));
        CreateInvisibleWall("NEXUS_Boundary_West", new Vector3(-100f, 4f, 0f), new Vector3(1.5f, 10f, 200f));

        if (GameObject.Find("NEXUS_SafetyFloor") == null)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "NEXUS_SafetyFloor";
            floor.transform.position = new Vector3(0f, -9f, 0f);
            floor.transform.localScale = new Vector3(220f, 1f, 220f);
            Renderer renderer = floor.GetComponent<Renderer>();
            if (renderer != null) renderer.enabled = false;
            Undo.RegisterCreatedObjectUndo(floor, "Create NEXUS safety floor");
        }
    }

    private static void CreateInvisibleWall(string name, Vector3 position, Vector3 scale)
    {
        if (GameObject.Find(name) != null)
            return;

        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.position = position;
        wall.transform.localScale = scale;
        Renderer renderer = wall.GetComponent<Renderer>();
        if (renderer != null) renderer.enabled = false;
        Undo.RegisterCreatedObjectUndo(wall, "Create NEXUS world boundary");
    }

    private static GameObject PlacePrefab(string assetPath, string instanceName, Vector3 position, Quaternion rotation, Transform parent, bool ensureCollider)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning("[NEXUS STRIKE] Missing Asset Store prefab: " + assetPath);
            return null;
        }

        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        if (instance == null)
            return null;

        instance.name = instanceName;
        instance.transform.position = position;
        instance.transform.rotation = rotation;
        instance.isStatic = true;

        if (ensureCollider)
            EnsureBoundsCollider(instance);

        Undo.RegisterCreatedObjectUndo(instance, "Place NEXUS Asset Store environment prop");
        return instance;
    }

    private static void EnsureBoundsCollider(GameObject instance)
    {
        if (instance.GetComponentInChildren<Collider>(true) != null)
            return;

        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        BoxCollider box = instance.AddComponent<BoxCollider>();
        box.center = instance.transform.InverseTransformPoint(bounds.center);
        Vector3 localSize = instance.transform.InverseTransformVector(bounds.size);
        box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
    }

    private static void EnsureSceneCombatComponents()
    {
        GameObject spawnerObject = GameObject.Find("NEXUS_Bot_Spawn_System");
        if (spawnerObject == null)
        {
            NexusBotMatchSpawner foundSpawner = UnityEngine.Object.FindObjectOfType<NexusBotMatchSpawner>();
            spawnerObject = foundSpawner != null ? foundSpawner.gameObject : null;
        }

        if (spawnerObject == null)
            return;

        NexusBotMatchSpawner spawner = spawnerObject.GetComponent<NexusBotMatchSpawner>();
        NexusSquadMatchController squad = spawnerObject.GetComponent<NexusSquadMatchController>();
        if (squad == null)
            squad = Undo.AddComponent<NexusSquadMatchController>(spawnerObject);

        SerializedObject serialized = new SerializedObject(squad);
        serialized.FindProperty("botSpawner").objectReferenceValue = spawner;
        serialized.FindProperty("allyCount").intValue = 3;
        serialized.FindProperty("allySpawnPrefix").stringValue = "Round1_Alpha_Spawn_";
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform FindDeepChild(Transform root, string targetName)
    {
        if (root == null)
            return null;

        foreach (Transform child in root)
        {
            if (child.name == targetName)
                return child;

            Transform nested = FindDeepChild(child, targetName);
            if (nested != null)
                return nested;
        }

        return null;
    }
}
#endif
