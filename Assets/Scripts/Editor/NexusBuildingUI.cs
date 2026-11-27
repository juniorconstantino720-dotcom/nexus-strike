#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// NEXUS STRIKE > Building UI
/// Janela do Editor para construir/editar o mapa: colocar casas, coberturas,
/// construções existentes e spawn points. Salva como prefab da cena.
/// Abra pelo menu: NEXUS STRIKE > Building UI
/// </summary>
public class NexusBuildingUI : EditorWindow
{
    private const string RootName = "NEXUS_City_Map";

    private GameObject root;
    private Material matWall;
    private Material matRoof;
    private Material matWindow;
    private Material matDoor;
    private Material matGround;
    private Material matCover;

    private string selectedType = "House";
    private Vector3 placePos = Vector3.zero;
    private float placeYaw = 0f;

    private readonly string[] buildingTypes =
    {
        "House",
        "Cover",
        "SpawnPoint",
        "BuildingA",
        "BuildingB",
        "BuildingC",
        "BuildingD",
        "BuildingE",
    };

    [MenuItem("NEXUS STRIKE/Building UI")]
    public static void ShowWindow()
    {
        GetWindow<NexusBuildingUI>("Building UI");
    }

    private void OnEnable()
    {
        LoadMaterials();
        FindRoot();
    }

    private void LoadMaterials()
    {
        matWall = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MAT_Urban_Concrete.mat")
                  ?? DefaultMat(new Color(0.72f, 0.70f, 0.66f));
        matRoof = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MAT_Building_Weathered_Concrete.mat")
                  ?? DefaultMat(new Color(0.45f, 0.45f, 0.47f));
        matWindow = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MAT_Building_Tinted_Glass.mat")
                    ?? DefaultMat(new Color(0.15f, 0.22f, 0.28f));
        matDoor = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MAT_Building_Door_Wood.mat")
                  ?? DefaultMat(new Color(0.30f, 0.20f, 0.12f));
        matGround = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MAT_PBR_asphalt_02_1K.mat")
                    ?? DefaultMat(new Color(0.12f, 0.12f, 0.13f));
        matCover = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MAT_Concrete_01.mat")
                   ?? DefaultMat(new Color(0.5f, 0.5f, 0.5f));
    }

    private Material DefaultMat(Color c)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        return m;
    }

    private void FindRoot()
    {
        var go = GameObject.Find(RootName);
        root = go;
    }

    private void OnGUI()
    {
        GUILayout.Label("NEXUS STRIKE — Building UI", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        if (GUILayout.Button("Encontrar/Criar Root do Mapa"))
        {
            FindRoot();
            if (root == null)
            {
                root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, "Criar Root do Mapa");
            }
            EditorUtility.SetDirty(root);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Adicionar Objeto", EditorStyles.boldLabel);

        selectedType = GUILayout.SelectionGrid(
            System.Array.IndexOf(buildingTypes, selectedType) < 0 ? 0 : System.Array.IndexOf(buildingTypes, selectedType),
            buildingTypes, 4) >= 0 && System.Array.IndexOf(buildingTypes, selectedType) >= 0
            ? buildingTypes[GUILayout.SelectionGrid(0, buildingTypes, 4)]
            : selectedType;

        // Simpler type selector
        int idx = System.Array.IndexOf(buildingTypes, selectedType);
        idx = GUILayout.SelectionGrid(idx < 0 ? 0 : idx, buildingTypes, 4);
        selectedType = buildingTypes[idx];

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Posição X", GUILayout.Width(60));
        placePos.x = EditorGUILayout.FloatField(placePos.x);
        EditorGUILayout.LabelField("Z", GUILayout.Width(30));
        placePos.z = EditorGUILayout.FloatField(placePos.z);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Rotação Y", GUILayout.Width(60));
        placeYaw = EditorGUILayout.FloatField(placeYaw);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        if (GUILayout.Button("Colocar " + selectedType, GUILayout.Height(30)))
        {
            if (root == null)
            {
                Debug.LogWarning("[NEXUS STRIKE] Crie o Root do mapa primeiro.");
                return;
            }
            PlaceObject(selectedType, placePos, placeYaw);
        }

        if (GUILayout.Button("Limpar Mapa", GUILayout.Height(25)))
        {
            if (root != null)
            {
                Undo.DestroyObjectImmediate(root);
                root = null;
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Ações", EditorStyles.boldLabel);

        if (GUILayout.Button("Salvar como Prefab do Mapa"))
        {
            if (root == null) return;
            string path = EditorUtility.SaveFilePanel("Salvar Mapa", "Assets/Prefabs/Environment", "NEXUS_City_Map.prefab", "prefab");
            if (!string.IsNullOrEmpty(path))
            {
                string relative = "Assets" + path.Replace(Application.dataPath, "");
                PrefabUtility.SaveAsPrefabAsset(root, relative);
                Debug.Log("[NEXUS STRIKE] Mapa salvo em " + relative);
            }
        }

        if (GUILayout.Button("Gerar Mapa Grande Automático"))
        {
            NexusMapBuilder.Build();
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Contagem: " + (root != null ? root.transform.childCount : 0) + " objetos", EditorStyles.miniLabel);
    }

    private void PlaceObject(string type, Vector3 pos, float yaw)
    {
        Undo.RegisterFullObjectHierarchyUndo(root, "Colocar " + type);

        switch (type)
        {
            case "House":
                MakeHouse(pos, yaw);
                break;
            case "Cover":
                MakeCover(pos);
                break;
            case "SpawnPoint":
                MakeSpawnPoint(pos);
                break;
            default:
                TryPlaceBuilding(type, pos, yaw);
                break;
        }

        EditorUtility.SetDirty(root);
    }

    private void MakeHouse(Vector3 center, float yaw)
    {
        float w = 7f, d = 7f, h = 4f;
        var house = new GameObject("House");
        Undo.RegisterCreatedObjectUndo(house, "Criar Casa");
        house.transform.SetParent(root.transform, false);
        house.transform.position = center;
        house.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        MakeCube(house.transform, "Floor", new Vector3(0f, 0.05f, 0f), new Vector3(w + 0.4f, 0.1f, d + 0.4f), matRoof);
        MakeCube(house.transform, "Wall_F", new Vector3(0f, h * 0.5f, d * 0.5f), new Vector3(w, h, 0.2f), matWall);
        MakeCube(house.transform, "Wall_B", new Vector3(0f, h * 0.5f, -d * 0.5f), new Vector3(w, h, 0.2f), matWall);
        MakeCube(house.transform, "Wall_L", new Vector3(-w * 0.5f, h * 0.5f, 0f), new Vector3(0.2f, h, d), matWall);
        MakeCube(house.transform, "Wall_R", new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(0.2f, h, d), matWall);
        MakeCube(house.transform, "Roof", new Vector3(0f, h + 0.15f, 0f), new Vector3(w + 0.4f, 0.3f, d + 0.4f), matRoof);
        MakeCube(house.transform, "Window_F", new Vector3(0f, h * 0.55f, d * 0.5f + 0.01f), new Vector3(w * 0.5f, h * 0.45f, 0.02f), matWindow);
        MakeCube(house.transform, "Window_B", new Vector3(0f, h * 0.55f, -d * 0.5f - 0.01f), new Vector3(w * 0.5f, h * 0.45f, 0.02f), matWindow);
        MakeCube(house.transform, "Door", new Vector3(0f, h * 0.25f, d * 0.5f + 0.01f), new Vector3(1.1f, h * 0.5f, 0.02f), matDoor);
    }

    private void MakeCover(Vector3 pos)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(c, "Criar Cobertura");
        c.name = "Cover";
        c.transform.SetParent(root.transform, false);
        c.transform.position = new Vector3(pos.x, 0.6f, pos.z);
        c.transform.localScale = new Vector3(2.5f, 1.2f, 2.5f);
        SetMat(c, matCover);
    }

    private void MakeSpawnPoint(Vector3 pos)
    {
        var g = new GameObject("SpawnPoint");
        Undo.RegisterCreatedObjectUndo(g, "Criar Spawn Point");
        g.transform.SetParent(root.transform, false);
        g.transform.position = pos;
    }

    private void TryPlaceBuilding(string type, Vector3 center, float yaw)
    {
        string path = $"Assets/ExternalAssets/Kenney/CityKitCommercial/Models/FBX format/{type}.fbx";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning("[NEXUS STRIKE] Não encontrado: " + path);
            MakeHouse(center, yaw);
            return;
        }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
        Undo.RegisterCreatedObjectUndo(inst, "Colocar " + type);
        inst.transform.position = center;
        inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private void MakeCube(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(c, "Criar " + name);
        c.name = name;
        c.transform.SetParent(parent, false);
        c.transform.localPosition = localPos;
        c.transform.localScale = scale;
        SetMat(c, mat);
    }

    private void SetMat(GameObject go, Material mat)
    {
        var r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
    }
}
#endif