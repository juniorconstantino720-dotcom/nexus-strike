#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// NEXUS STRIKE > Build Big City Map
/// Creates a larger city map: big ground, streets, procedural houses and scattered
/// existing building models, plus spawn points. Saves as Assets/Scenes/BigCityMap.unity.
/// </summary>
public static class NexusMapBuilder
{
    private const int Grid = 11;
    private const float Cell = 32f;
    private const float GroundSize = 400f;

    private static Material matWall;
    private static Material matRoof;
    private static Material matWindow;
    private static Material matDoor;
    private static Material matGround;

    private static readonly string[] BuildingAssets =
    {
        "Assets/ExternalAssets/Kenney/CityKitCommercial/Models/FBX format/building-a.fbx",
        "Assets/ExternalAssets/Kenney/CityKitCommercial/Models/FBX format/building-b.fbx",
        "Assets/ExternalAssets/Kenney/CityKitCommercial/Models/FBX format/building-c.fbx",
        "Assets/ExternalAssets/Kenney/CityKitCommercial/Models/FBX format/building-d.fbx",
        "Assets/ExternalAssets/Kenney/CityKitCommercial/Models/FBX format/building-e.fbx",
        "Assets/ExternalAssets/Kenney/CityKitSuburban/Models/FBX format/building-type-a.fbx",
        "Assets/ExternalAssets/Kenney/CityKitSuburban/Models/FBX format/building-type-f.fbx",
        "Assets/Prefabs/Environment/PH_ModularUrbanApartmentsFacade.prefab",
        "Assets/Prefabs/Environment/PH_ModularFactoryFacade.prefab"
    };

    // Assets novos importados pelo jogador: criam uma zona militar mais crível
    // e não dependem de serviços externos ou geração por IA.
    private const string MilitaryCamp =
        "Assets/ExternalAssets/Imported/Armoured_Column_Field_Camp_Starter.glb";
    private const string MilitaryTower =
        "Assets/ExternalAssets/Imported/Guard_Tower.glb";
    private const string MilitaryTank =
        "Assets/ExternalAssets/Imported/Main_Battle_Tank.glb";
    private const string MilitaryContainer =
        "Assets/ExternalAssets/Imported/Storage_Container.glb";
    private const string MilitarySandbags =
        "Assets/ExternalAssets/Imported/Sandbag_Wall_Straight.glb";
    private const string MilitaryHut =
        "Assets/ExternalAssets/Imported/Checkpoint_Hut.glb";

    [MenuItem("NEXUS STRIKE/Build Big City Map")]
    public static void Build()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        matWall = LoadOrDefault("Assets/Materials/MAT_Urban_Concrete.mat", new Color(0.72f, 0.70f, 0.66f));
        matRoof = LoadOrDefault("Assets/Materials/MAT_Building_Weathered_Concrete.mat", new Color(0.45f, 0.45f, 0.47f));
        matWindow = LoadOrDefault("Assets/Materials/MAT_Building_Tinted_Glass.mat", new Color(0.15f, 0.22f, 0.28f));
        matDoor = LoadOrDefault("Assets/Materials/MAT_Building_Door_Wood.mat", new Color(0.30f, 0.20f, 0.12f));
        matGround = LoadOrDefault("Assets/Materials/MAT_PBR_asphalt_02_1K.mat", new Color(0.12f, 0.12f, 0.13f));

        GameObject root = new GameObject("NEXUS_City_Map");

        // Ground
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.SetParent(root.transform, false);
        ground.transform.position = new Vector3(0f, -0.5f, 0f);
        ground.transform.localScale = new Vector3(GroundSize, 1f, GroundSize);
        SetMat(ground, matGround);

        float span = (Grid - 1) * Cell + 12f; // ruas mais largas
        var spawns = new List<Transform>();

        // Border wall
        MakeWall(root.transform, new Vector3(0f, 3f, span * 0.5f + Cell * 0.5f + 1f), new Vector3(span + Cell, 6f, 1f));
        MakeWall(root.transform, new Vector3(0f, 3f, -(span * 0.5f + Cell * 0.5f + 1f)), new Vector3(span + Cell, 6f, 1f));
        MakeWall(root.transform, new Vector3(span * 0.5f + Cell * 0.5f + 1f, 3f, 0f), new Vector3(1f, 6f, span + Cell));
        MakeWall(root.transform, new Vector3(-(span * 0.5f + Cell * 0.5f + 1f), 3f, 0f), new Vector3(1f, 6f, span + Cell));

        var rng = new System.Random(12345);

        for (int x = 0; x < Grid; x++)
        {
            for (int z = 0; z < Grid; z++)
            {
                float px = -span * 0.5f + x * Cell;
                float pz = -span * 0.5f + z * Cell;
                Vector3 center = new Vector3(px, 0f, pz);

                // keep central plus as plaza/roads
                bool centralRoad = (x == Grid / 2) || (z == Grid / 2);
                bool spawnCell = (x == Grid / 2 && z == Grid / 2) || (x == 0 && z == 0) || (x == Grid - 1 && z == Grid - 1);
                bool militaryCell = (x >= Grid - 3 && z >= Grid - 2) || (x <= 1 && z <= 1);

                if (spawnCell)
                {
                    spawns.Add(MakeSpawn(root.transform, center));
                    // clear cover crate
                    MakeCover(root.transform, center + new Vector3(3f, 0f, 0f));
                    continue;
                }

                if (militaryCell)
                // canto da base militar — sem casas automáticas
                continue;

                if (centralRoad)
                    continue; // open road

                int choice = rng.Next(100);
                float yaw = 90f * rng.Next(4);
                // Mais casas nas laterais externas do grid (para alongar ruas)
                bool edgeCell = x <= 2 || x >= Grid - 3 || z <= 2 || z >= Grid - 3;
                if (edgeCell && choice < 70)
                {
                    MakeHouse(root.transform, center, yaw, rng);
                }
                else if (choice < 85)
                {
                    TryPlaceBuilding(root.transform, center, yaw);
                }
                else
                {
                    MakeCover(root.transform, center);
                }
            }
        }

        MakeMilitaryZone(root.transform, span);

        // Spawn points container
        GameObject spawnRoot = new GameObject("SpawnPoints");
        spawnRoot.transform.SetParent(root.transform, false);
        foreach (Transform t in spawns)
        {
            t.SetParent(spawnRoot.transform, true);
        }

        // Main light + visuals
        var sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.93f, 0.82f);
        sun.intensity = 1.7f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48f, -38f, 0f);

        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.transform.position = new Vector3(0f, 30f, -span * 0.6f);
        cam.transform.LookAt(Vector3.zero);
        cam.gameObject.AddComponent<AudioListener>();

        string scenePath = "Assets/Scenes/BigCityMap.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();
        Debug.Log("[NEXUS STRIKE] Big city map saved to " + scenePath + " spawns=" + spawns.Count);
    }

    private static Transform MakeSpawn(Transform parent, Vector3 pos)
    {
        var g = new GameObject("SpawnPoint");
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        return g.transform;
    }

    private static void MakeWall(Transform parent, Vector3 pos, Vector3 size)
    {
        var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.name = "BorderWall";
        w.transform.SetParent(parent, false);
        w.transform.position = pos;
        w.transform.localScale = size;
        SetMat(w, matWall);
    }

    private static void MakeCover(Transform parent, Vector3 pos)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = "Cover";
        c.transform.SetParent(parent, false);
        c.transform.position = new Vector3(pos.x, 0.6f, pos.z);
        c.transform.localScale = new Vector3(2.5f, 1.2f, 2.5f);
        SetMat(c, matRoof);
    }

    private static void TryPlaceBuilding(Transform parent, Vector3 center, float yaw)
    {
        string path = BuildingAssets[new System.Random((int)(center.x * 13 + center.z * 7 + 5)).Next(BuildingAssets.Length)];
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) { MakeHouse(parent, center, yaw, new System.Random()); return; }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        inst.transform.position = center;
        inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private static void MakeMilitaryZone(Transform parent, float span)
    {
        // A base ocupa um bloco livre no canto nordeste; os props oferecem
        // linhas de visão, cobertura e pontos elevados para Deathmatch.
        // Usa o span ajustado para ficar alinhado ao grid maior.
        float adjustedSpan = span;
        Vector3 campCenter = new Vector3(-adjustedSpan * 0.45f, 0f, adjustedSpan * 0.45f);
        CreateMilitaryZone(parent, campCenter);
    }

    /// <summary>
    /// Acrescenta os novos assets militares à cena jogável atual, preservando
    /// player, bots, HUD e demais objetos já existentes no SampleScene.
    /// </summary>
    [MenuItem("NEXUS STRIKE/Add Military Zone To Active Scene")]
    public static void AddMilitaryZoneToActiveScene()
    {
        if (GameObject.Find("NEXUS_Military_Zone") != null)
        {
            Debug.Log("[NEXUS STRIKE] A zona militar já existe na cena.");
            return;
        }

        Vector3 campCenter = new Vector3(65f, 0f, 65f);
        GameObject district = GameObject.Find("NEXUS_Urban_District_Expansion");
        if (district != null)
        {
            Renderer[] renderers = district.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                // Posiciona a base depois da borda do distrito, sem tapar a arena existente.
                campCenter = bounds.center + new Vector3(bounds.extents.x + 34f, 0f, bounds.extents.z + 34f);
            }
        }

        CreateMilitaryZone(null, campCenter);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("[NEXUS STRIKE] Zona militar adicionada à cena jogável.");
    }

    private static GameObject CreateMilitaryZone(Transform parent, Vector3 campCenter)
    {
        var zone = new GameObject("NEXUS_Military_Zone");
        zone.transform.SetParent(parent, false);

        PlaceModel(zone.transform, MilitaryCamp, campCenter, 90f);
        PlaceModel(zone.transform, MilitaryTower, campCenter + new Vector3(-22f, 0f, 20f), 0f);
        PlaceModel(zone.transform, MilitaryTower, campCenter + new Vector3(22f, 0f, -20f), 180f);
        PlaceModel(zone.transform, MilitaryTank, campCenter + new Vector3(28f, 0f, 8f), -60f);
        PlaceModel(zone.transform, MilitaryHut, campCenter + new Vector3(-27f, 0f, -15f), 90f);

        PlaceModel(zone.transform, MilitaryContainer, campCenter + new Vector3(26f, 0f, -18f), 90f);
        PlaceModel(zone.transform, MilitaryContainer, campCenter + new Vector3(30f, 2.55f, -18f), 90f);

        for (int i = -2; i <= 2; i++)
        {
            PlaceModel(zone.transform, MilitarySandbags,
                campCenter + new Vector3(i * 3.05f, 0f, -27f), 0f);
        }

        return zone;
    }

    private static void PlaceModel(Transform parent, string path, Vector3 position, float yaw)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model == null)
        {
            Debug.LogWarning("[NEXUS STRIKE] Modelo não encontrado: " + path);
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        instance.name = model.name;
        instance.transform.position = position;
        instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        // Os GLB importados são cenários estáticos. MeshCollider torna paredes,
        // veículos e coberturas sólidos para FPS sem alterar os arquivos fonte.
        foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null || filter.GetComponent<Collider>() != null)
                continue;

            var collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
        }
    }

    private static void MakeHouse(Transform parent, Vector3 center, float yaw, System.Random rng)
    {
        float w = 7f + (float)rng.NextDouble() * 3f;
        float d = 7f + (float)rng.NextDouble() * 3f;
        float h = 4f + (float)rng.NextDouble() * 2f;

        var house = new GameObject("House");
        house.transform.SetParent(parent, false);
        house.transform.position = center;
        house.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        // floor + 4 walls
        MakeCube(house.transform, "Floor", new Vector3(0f, 0.05f, 0f), new Vector3(w + 0.4f, 0.1f, d + 0.4f), matRoof);
        MakeCube(house.transform, "Wall_F", new Vector3(0f, h * 0.5f, d * 0.5f), new Vector3(w, h, 0.2f), matWall);
        MakeCube(house.transform, "Wall_B", new Vector3(0f, h * 0.5f, -d * 0.5f), new Vector3(w, h, 0.2f), matWall);
        MakeCube(house.transform, "Wall_L", new Vector3(-w * 0.5f, h * 0.5f, 0f), new Vector3(0.2f, h, d), matWall);
        MakeCube(house.transform, "Wall_R", new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(0.2f, h, d), matWall);

        // roof
        MakeCube(house.transform, "Roof", new Vector3(0f, h + 0.15f, 0f), new Vector3(w + 0.4f, 0.3f, d + 0.4f), matRoof);

        // windows
        MakeCube(house.transform, "Window_F", new Vector3(0f, h * 0.55f, d * 0.5f + 0.01f), new Vector3(w * 0.5f, h * 0.45f, 0.02f), matWindow);
        MakeCube(house.transform, "Window_B", new Vector3(0f, h * 0.55f, -d * 0.5f - 0.01f), new Vector3(w * 0.5f, h * 0.45f, 0.02f), matWindow);

        // door
        MakeCube(house.transform, "Door", new Vector3(0f, h * 0.25f, d * 0.5f + 0.01f), new Vector3(1.1f, h * 0.5f, 0.02f), matDoor);
    }

    private static void MakeCube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name;
        c.transform.SetParent(parent, false);
        c.transform.localPosition = pos;
        c.transform.localScale = scale;
        SetMat(c, mat);
    }

    private static void SetMat(GameObject go, Material mat)
    {
        var r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
    }

    private static Material LoadOrDefault(string path, Color color)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var fallback = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        fallback.SetColor("_BaseColor", color);
        return fallback;
    }
}
#endif
