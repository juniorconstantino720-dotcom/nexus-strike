using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Cinematic environment pass: realistic procedural sky, warm sun, tri-light ambient
/// and matching fog. Safe to call at runtime or from the Editor menu.
/// </summary>
public static class NexusVisuals
{
    private static Material skybox;

    public static void Apply()
    {
        ApplySky();
        ApplyLights();
        ApplyCameras();
    }

    private static void ApplySky()
    {
        Shader shader = Shader.Find("Skybox/Procedural");
        if (shader != null)
        {
            if (skybox == null)
            {
                skybox = new Material(shader) { name = "NEXUS_Procedural_Sky" };
                skybox.SetFloat("_SunSize", 0.045f);
                skybox.SetFloat("_SunSizeConvergence", 6f);
                skybox.SetFloat("_AtmosphereThickness", 0.85f);
                skybox.SetFloat("_Exposure", 1.28f);
                skybox.SetColor("_SkyTint", new Color(0.44f, 0.58f, 0.78f));
                skybox.SetColor("_GroundColor", new Color(0.42f, 0.36f, 0.28f));
            }
            RenderSettings.skybox = skybox;
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.50f, 0.51f, 0.53f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.32f, 0.30f);
        RenderSettings.ambientIntensity = 1.22f;
        RenderSettings.reflectionIntensity = 1f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.56f, 0.63f, 0.71f);
        RenderSettings.fogDensity = 0.0028f;
        QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, 45f);
        DynamicGI.UpdateEnvironment();
    }

    private static void ApplyLights()
    {
        Light[] lights = Object.FindObjectsOfType<Light>();
        foreach (Light light in lights)
        {
            if (light == null) continue;
            if (light.type == LightType.Directional)
            {
                light.color = new Color(1f, 0.93f, 0.82f);
                light.intensity = 1.75f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.68f;
                if (light.transform.eulerAngles.y < 1f)
                    light.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
            }
        }
    }

    private static void ApplyCameras()
    {
        Camera[] cameras = Object.FindObjectsOfType<Camera>();
        foreach (Camera camera in cameras)
        {
            if (camera == null) continue;
            camera.allowHDR = true;
            camera.allowMSAA = true;
        }
    }
}
