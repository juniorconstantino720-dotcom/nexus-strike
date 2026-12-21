#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MarginalBuildScript
{
    private const string ScenePath = "Assets/Scenes/Main.unity";
    private const string Output = "build/iOS";
    public const string BundleId = "com.junior9yz.marginalzero";

    public static void BuildIos()
    {
        PlayerSettings.companyName = "Junior9yz";
        PlayerSettings.productName = "Marginal Zero";
        PlayerSettings.SetApplicationIdentifier(
            UnityEditor.Build.NamedBuildTarget.iOS, BundleId);
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;

        string runNumber = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
        int run;
        if (int.TryParse(runNumber, out run) && run > 0)
        {
            PlayerSettings.bundleVersion = "0.1." + run;
            PlayerSettings.iOS.buildNumber = run.ToString();
        }

        EnsureShaderMaterials();

        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Camera/light in the scene itself: the game can never open on a
            // black screen even if runtime bootstrap hits an error.
            GameObject camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.65f, 0.85f);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 650f;
            camGo.transform.position = new Vector3(3f, 3.7f, -30f);
            camGo.transform.rotation = Quaternion.LookRotation(
                new Vector3(0f, -0.18f, 1f), Vector3.up);
            camGo.AddComponent<AudioListener>();
            GameObject sunGo = new GameObject("Sol");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            GameObject boot = new GameObject("MarginalZero");
            boot.AddComponent<MarginalBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        if (Directory.Exists(Output)) Directory.Delete(Output, true);
        Directory.CreateDirectory(Output);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Output,
            target = BuildTarget.iOS,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Marginal Zero: iOS build failed: " + report.summary.result);
        if (!Directory.Exists(Path.Combine(Output, "Unity-iPhone.xcodeproj")))
            throw new Exception("Marginal Zero: Xcode project was not generated");
        Debug.Log("Build succeeded!");
    }

    // Everything visual is created at runtime via Shader.Find, and the scene
    // is generated empty: without a material referencing each shader, Unity
    // strips it from the player (black/pink screen on device, fine in the
    // editor). Materials under Resources ship unconditionally and keep the
    // shader + the keyword variants the game enables at runtime.
    private static void EnsureShaderMaterials()
    {
        const string dir = "Assets/Resources/MarginalShaders";
        Directory.CreateDirectory(dir);
        MakeMaterial(dir + "/Standard.mat", "Standard", false, false);
        MakeMaterial(dir + "/StandardEmission.mat", "Standard", true, false);
        MakeMaterial(dir + "/StandardTransparent.mat", "Standard", false, true);
        MakeMaterial(dir + "/StandardEmissionTransparent.mat", "Standard", true, true);
        MakeMaterial(dir + "/Particles.mat", "Particles/Standard Unlit", false, true);
        MakeMaterial(dir + "/GltfPbr.mat", "glTF/PbrMetallicRoughness", false, false);
        MakeMaterial(dir + "/GltfPbrSpec.mat", "glTF/PbrSpecularGlossiness", false, false);
        MakeMaterial(dir + "/GltfUnlit.mat", "glTF/Unlit", false, false);
        // Variantes com textura: sem material com mapa, o Unity tira a
        // variante do player e o GLB sai branco no aparelho.
        MakeTexturedMaterial(dir + "/StandardTextured.mat", "Standard");
        MakeTexturedMaterial(dir + "/GltfPbrTextured.mat", "glTF/PbrMetallicRoughness");
        EnsureAlwaysIncludedShaders();
        AssetDatabase.Refresh();
    }

    private static void MakeTexturedMaterial(string path, string shaderName)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null) return;
        const string texPath = "Assets/Resources/MarginalShaders/Checker.asset";
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null)
        {
            tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                tex.SetPixel(x, y, (x + y) % 2 == 0 ? Color.magenta : Color.cyan);
            tex.Apply();
            AssetDatabase.CreateAsset(tex, texPath);
        }
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);
        Material mat = new Material(shader);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        // glTFast: propriedades sem underscore.
        if (mat.HasProperty("baseColorTexture")) mat.SetTexture("baseColorTexture", tex);
        if (mat.HasProperty("metallicRoughnessTexture"))
        {
            mat.SetTexture("metallicRoughnessTexture", tex);
            mat.EnableKeyword("_METALLICGLOSSMAP");
        }
        if (mat.HasProperty("normalTexture"))
        {
            mat.SetTexture("normalTexture", tex);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (mat.HasProperty("occlusionTexture"))
        {
            mat.SetTexture("occlusionTexture", tex);
            mat.EnableKeyword("_OCCLUSION");
        }
        if (mat.HasProperty("emissiveTexture"))
        {
            mat.SetTexture("emissiveTexture", tex);
            mat.EnableKeyword("_EMISSION");
        }
        if (mat.HasProperty("_MetallicGlossMap"))
        {
            mat.SetTexture("_MetallicGlossMap", tex);
            mat.EnableKeyword("_METALLICGLOSSMAP");
        }
        if (mat.HasProperty("_BumpMap"))
        {
            mat.SetTexture("_BumpMap", tex);
            mat.EnableKeyword("_NORMALMAP");
        }
        AssetDatabase.CreateAsset(mat, path);
    }

    private static void EnsureAlwaysIncludedShaders()
    {
        string[] names =
        {
            "Standard", "glTF/PbrMetallicRoughness",
            "glTF/PbrSpecularGlossiness", "glTF/Unlit",
            "Particles/Standard Unlit",
        };
        UnityEngine.Object graphics = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(
            "ProjectSettings/GraphicsSettings.asset");
        if (graphics == null) return;
        SerializedObject so = new SerializedObject(graphics);
        SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");
        if (list == null) return;
        foreach (string name in names)
        {
            Shader shader = Shader.Find(name);
            if (shader == null) continue;
            bool present = false;
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    present = true;
            if (!present)
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
        }
        so.ApplyModifiedProperties();
    }

    private static void MakeMaterial(string path, string shaderName, bool emission, bool transparent)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogWarning("Marginal Zero: shader nao encontrado no editor: " + shaderName);
            return;
        }
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null && existing.shader == shader) return;
        Material mat = new Material(shader);
        if (emission)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", Color.white);
        }
        if (transparent)
        {
            if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
        }
        if (existing != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mat, path);
    }
}
#endif
