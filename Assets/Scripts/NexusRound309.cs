using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Rodada 309 (Gilson no aparelho: tela pisca ao trocar de arma e ao
/// esfaquear; "jogo 0,1%, melhorar 90%, cara de FPS mobile de verdade").
/// Causas do flicker corrigidas nos donos: troca ligava/desligava na
/// ordem errada + ApplySkin varrendo 6 visuais + religar renderers a
/// cada troca; lunge da faca deixava viewmodel deslocado; governor de
/// resolucao reagia ao dip da troca; scan 306 alocando a cada 0,6s.
/// Esta camada: warmup de shaders (sem hitch na 1a troca), luz/mapa
/// legivel estilo FPS mobile, viewmodel sem sombra, teto de custo
/// (pixel lights/cascatas/LOD), clique de troca e aviso de municao
/// baixa. Sem login/assinatura/vibracao/IP copiada.
/// </summary>
[DefaultExecutionOrder(33000)]
[DisallowMultipleComponent]
public sealed class NexusRound309 : MonoBehaviour
{
    private NexusWeaponSystem system;
    private FPSWeapon weapon;
    private int lastIndex = -1;
    private float nextSlowAt;
    private bool warmed;
    private GUIStyle warnStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindAnyObjectByType<NexusRound309>() == null)
        {
            GameObject go = new GameObject("NexusRound309");
            go.AddComponent<NexusRound309>();
        }
    }

    private void Start()
    {
        TuneQuality();
        TuneLightAndMap();
    }

    private void LateUpdate()
    {
        if (!warmed && Time.unscaledTime > 0.6f)
        {
            warmed = true;
            // Compila variantes no lobby: 1a troca/facada sem hitch.
            Shader.WarmupAllShaders();
        }
        if (system == null)
            system = FindAnyObjectByType<NexusWeaponSystem>();
        if (weapon == null)
            weapon = FindAnyObjectByType<FPSWeapon>();
        if (system != null && system.CurrentIndex != lastIndex)
        {
            bool first = lastIndex < 0;
            lastIndex = system.CurrentIndex;
            if (!first && weapon != null)
                NexusGameAudio.PlayReloadEnd(weapon.transform.position);
        }
        if (Time.unscaledTime < nextSlowAt)
            return;
        nextSlowAt = Time.unscaledTime + 2.5f;
        TuneViewmodelRenderers();
    }

    private static void TuneQuality()
    {
        QualitySettings.pixelLightCount = 1;
        QualitySettings.shadowCascades = 1;
        QualitySettings.lodBias = 0.75f;
        QualitySettings.particleRaycastBudget = 64;
        QualitySettings.skinWeights = SkinWeights.TwoBones;
    }

    private static void TuneLightAndMap()
    {
        // Dia legivel: sol quente forte, ambiente sem lado preto,
        // nevoa curta combinando com o horizonte (padrao FPS mobile).
        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null || l.type != LightType.Directional)
                continue;
            if (l.cullingMask != -1)
                continue; // luz so do lobby fica intacta
            l.intensity = Mathf.Max(l.intensity, 2.6f);
            l.color = new Color(1f, 0.94f, 0.84f);
            l.shadowStrength = 0.75f;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.52f, 0.46f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.26f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.86f);
        RenderSettings.fogStartDistance = 55f;
        RenderSettings.fogEndDistance = 160f;
        RenderSettings.reflectionIntensity = 0.7f;
    }

    private void TuneViewmodelRenderers()
    {
        if (weapon == null)
            return;
        Renderer[] renderers =
            weapon.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null)
                continue;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.motionVectorGenerationMode =
                MotionVectorGenerationMode.ForceNoMotion;
            r.allowOcclusionWhenDynamic = false;
        }
    }

    private void OnGUI()
    {
        // Aviso de municao baixa discreto (some no lobby e na faca).
        if (system == null || weapon == null || system.CurrentIndex == 3)
            return;
        NexusLobbyCharacter lobby =
            FindAnyObjectByType<NexusLobbyCharacter>();
        if (lobby != null && lobby.IsShown)
            return;
        if (weapon.ammo > 5 || weapon.IsReloading)
            return;
        if (warnStyle == null)
        {
            warnStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(Screen.height * 0.026f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }
        float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
        warnStyle.normal.textColor = new Color(1f, 0.55f, 0.15f, pulse);
        string text = weapon.ammo <= 0 ? "SEM MUNICAO - RECARREGUE"
            : "MUNICAO BAIXA";
        GUI.Label(new Rect(0f, Screen.height * 0.60f, Screen.width, 40f),
            text, warnStyle);
    }
}
