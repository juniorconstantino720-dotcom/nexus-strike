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
                skybox.SetFloat("_AtmosphereThickness", 0.75f);
                skybox.SetFloat("_Exposure", 1.05f);
                skybox.SetColor("_SkyTint", new Color(0.45f, 0.55f, 0.68f));
                skybox.SetColor("_GroundColor", new Color(0.35f, 0.34f, 0.32f));
            }
            RenderSettings.skybox = skybox;
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.68f, 0.78f, 0.90f);
        RenderSettings.ambientEquatorColor = new Color(0.66f, 0.62f, 0.55f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.40f, 0.36f);
        RenderSettings.ambientIntensity = 1.12f;
        RenderSettings.reflectionIntensity = 1f;

        RenderSettings.fog = true;
        // 337: mesmos valores do NexusBootstrap (dono do ambiente);
        // nenhuma camada regrada por cima. Sombra curta e do Bootstrap.
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.86f);
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 180f;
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
                light.intensity = 2.0f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.55f;
                if (light.transform.eulerAngles.y < 1f)
                    light.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
            }
        }
        // 337 (absorvido da 300): fill direcional fraco, sem sombra, fora
        // da layer do lobby (5) - arma/bots legiveis contra o sol.
        if (GameObject.Find("NEXUS_FillLight") == null)
        {
            GameObject fillObject = new GameObject("NEXUS_FillLight");
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.85f, 0.90f, 0.98f);
            fill.intensity = 0.35f;
            fill.shadows = LightShadows.None;
            fill.cullingMask = ~(1 << 5);
            fillObject.transform.rotation = Quaternion.Euler(35f, 140f, 0f);
        }
    }

    private static void ApplyCameras()
    {
        Camera[] cameras = Object.FindObjectsOfType<Camera>();
        foreach (Camera camera in cameras)
        {
            if (camera == null) continue;
            camera.allowHDR = !Application.isMobilePlatform; // 337: sem HDR no celular
            camera.allowMSAA = true;
            // Rodada 11 (anti-tela-preta): camera em SolidColor quase
            // preto fora do lobby apaga o mundo. O lobby usa teal escuro
            // (g=0.075) e nao cai neste limiar.
            if (camera.clearFlags == CameraClearFlags.SolidColor)
            {
                Color bg = camera.backgroundColor;
                if (bg.r < 0.03f && bg.g < 0.03f && bg.b < 0.03f)
                    camera.clearFlags = CameraClearFlags.Skybox;
            }
        }
    }
}
