#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Applies the cinematic sky/lighting/fog setup directly to the open scene and saves it.
/// Menu: NEXUS STRIKE > Apply Realistic Visuals.
/// </summary>
public static class NexusVisualsApplier
{
    [MenuItem("NEXUS STRIKE/Apply Realistic Visuals")]
    public static void ApplyToScene()
    {
        NexusVisuals.Apply();

        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[NEXUS STRIKE] Visual settings applied and saved to " + scene.name);
    }
}
#endif
