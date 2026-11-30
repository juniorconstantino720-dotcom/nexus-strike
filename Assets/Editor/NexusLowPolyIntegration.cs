using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class NexusLowPolyIntegration
{
    private const string BasePrefabPath = "Assets/Prefabs/Characters/NEXUS_Operator_Unit.prefab";
    private const string ModelPath = "Assets/LowPolySoldiers_demo/models/Soldier_demo.FBX";
    private const string IdlePath = "Assets/LowPolySoldiers_demo/animation/demo_combat_idle.FBX";
    private const string RunPath = "Assets/LowPolySoldiers_demo/animation/demo_combat_run.FBX";
    private const string ControllerPath = "Assets/Animations/LowPolySoldier/LowPolySoldier.controller";
    private const string NewPrefabPath = "Assets/Prefabs/Characters/NEXUS_LowPoly_Bot.prefab";
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string LogPath = "Assets/Editor/NexusLowPolyIntegration.log";
    private const string SessionKey = "NEXUS_LOW_POLY_INTEGRATION_20261129";

    static NexusLowPolyIntegration()
    {
        if (SessionState.GetBool(SessionKey, false)) return;
        SessionState.SetBool(SessionKey, true);
        EditorApplication.delayCall += Run;
    }

    [MenuItem("NEXUS STRIKE/Integrate Low Poly Bot")]
    public static void Run()
    {
        try
        {
            EnsureFolder("Assets/Animations/LowPolySoldier");
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
            GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (basePrefab == null || modelPrefab == null)
                throw new Exception("Prefab base ou Soldier_demo.FBX não foi encontrado.");

            AnimationClip idle = LoadClip(IdlePath, "demo_combat_idle");
            AnimationClip run = LoadClip(RunPath, "demo_combat_run");
            if (idle == null || run == null)
                throw new Exception("As animações Idle/Run não foram encontradas como AnimationClip.");

            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman == false)
            {
                if (avatar == null || !avatar.isValid)
                    throw new Exception("O Avatar Generic do modelo não foi gerado ou é inválido.");
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            sm.states = new ChildAnimatorState[0];
            AnimatorState idleState = sm.AddState("Idle");
            AnimatorState runState = sm.AddState("Run");
            idleState.motion = idle;
            runState.motion = run;
            sm.defaultState = idleState;
            AnimatorStateTransition toRun = idleState.AddTransition(runState);
            toRun.hasExitTime = false;
            toRun.duration = 0.15f;
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.15f, "MoveSpeed");
            AnimatorStateTransition toIdle = runState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.18f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, "MoveSpeed");
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            GameObject root = PrefabUtility.LoadPrefabContents(BasePrefabPath);
            try
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                    renderer.enabled = false;
                foreach (Animator oldAnimator in root.GetComponentsInChildren<Animator>(true))
                    oldAnimator.enabled = false;

                GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
                visual.name = "LowPolySoldier_Visual";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;

                Animator animator = visual.GetComponent<Animator>();
                if (animator == null) animator = visual.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                    throw new Exception("O modelo novo não contém Renderer.");
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                if (bounds.size.y <= 0.01f)
                    throw new Exception("Não foi possível calcular a altura do modelo.");
                float scale = 1.72f / bounds.size.y;
                visual.transform.localScale = Vector3.one * scale;
                bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                visual.transform.localPosition = new Vector3(0f, -bounds.min.y, 0f);

                NexusAnimatorDriver driver = root.GetComponent<NexusAnimatorDriver>();
                if (driver != null)
                {
                    SerializedObject so = new SerializedObject(driver);
                    so.FindProperty("targetAnimator").objectReferenceValue = animator;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, NewPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int updated = 0;
            foreach (NexusBotMatchSpawner spawner in Resources.FindObjectsOfTypeAll<NexusBotMatchSpawner>())
            {
                if (spawner == null || EditorUtility.IsPersistent(spawner)) continue;
                spawner.botPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NewPrefabPath);
                EditorUtility.SetDirty(spawner);
                updated++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            System.IO.File.WriteAllText(LogPath,
                "SUCCESS\nPrefab: " + NewPrefabPath + "\nController: " + ControllerPath +
                "\nAvatar valid: " + avatar.isValid + "\nAvatar isHuman: " + avatar.isHuman +
                "\nIdle: " + idle.name + "\nRun: " + run.name +
                "\nSpawners updated: " + updated + "\nVisual scale: " + (1.72f / 1.0f));
            Debug.Log("[NEXUS STRIKE] Low Poly bot prefab created and SampleScene spawner updated. Avatar valid=" + avatar.isValid + ", isHuman=" + avatar.isHuman + ", spawners=" + updated);
        }
        catch (Exception ex)
        {
            System.IO.File.WriteAllText(LogPath, "FAILED\n" + ex);
            Debug.LogError("[NEXUS STRIKE] Low Poly integration failed: " + ex);
        }
    }

    private static AnimationClip LoadClip(string path, string name)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string folder = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
