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
                skybox.SetFloat("_AtmosphereThickness", 1.15f);
                skybox.SetFloat("_Exposure", 1.18f);
                skybox.SetColor("_SkyTint", new Color(0.30f, 0.48f, 0.72f));
                skybox.SetColor("_GroundColor", new Color(0.42f, 0.36f, 0.29f));
            }
            RenderSettings.skybox = skybox;
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.88f);
        RenderSettings.ambientEquatorColor = new Color(0.72f, 0.62f, 0.48f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.26f);
        RenderSettings.ambientIntensity = 0.95f;
        RenderSettings.reflectionIntensity = 1f;

        RenderSettings.fog = true;
        // 337: mesmos valores do NexusBootstrap (dono do ambiente);
        // nenhuma camada regrada por cima. Sombra curta e do Bootstrap.
        RenderSettings.fogMode = FogMode.Linear;
        // 347 salto visual (prints 346: lavado/sem profundidade):
        // fim de tarde quente, fog de horizonte puxa fundo e da
        // profundidade; valores identicos no NexusVisuals.
        RenderSettings.fogColor = new Color(0.84f, 0.76f, 0.66f);
        RenderSettings.fogStartDistance = 38f;
        RenderSettings.fogEndDistance = 145f;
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
                light.color = new Color(1f, 0.87f, 0.70f);
                light.intensity = 2.7f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.78f;
                if (light.transform.eulerAngles.y < 1f)
                    light.transform.rotation = Quaternion.Euler(38f, -42f, 0f);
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
            fill.intensity = 0.22f;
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
