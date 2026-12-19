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
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private NexusWeaponSystem system;
    private FPSWeapon weapon;
    private int lastIndex = -1;
    private float nextSlowAt;
    private GUIStyle warnStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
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
        // 314: SEM WarmupAllShaders - no iPhone travava a abertura
        // em tela preta apos o splash (video Gilson build 313).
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
        DrawCrosshair();
        if (weapon.ammo > 5 || weapon.IsReloading || weapon.reserveAmmo >= 900)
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
        GUI.Label(new Rect(Screen.width*0.35f, Screen.height * 0.13f, Screen.width*0.3f, 34f),
            text, warnStyle);
    }

    private Texture2D crossTex;
    private void DrawCrosshair()
    {
        // 314 game feel: crosshair abre com o bloom real e fecha ao
        // recuperar (leitura tatica tipo FPS mobile, sem copiar IP).
        if (crossTex == null)
        {
            crossTex = new Texture2D(1, 1);
            crossTex.SetPixel(0, 0, Color.white);
            crossTex.Apply();
        }
        float gap = Screen.height * 0.012f + weapon.SpreadBloom * Screen.height * 0.55f;
        float len = Screen.height * 0.016f;
        float th = Mathf.Max(2f, Screen.height * 0.0028f);
        float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(cx - gap - len - 1f, cy - th * 0.5f - 1f, len + 2f, th + 2f), crossTex);
        GUI.DrawTexture(new Rect(cx + gap - 1f, cy - th * 0.5f - 1f, len + 2f, th + 2f), crossTex);
        GUI.DrawTexture(new Rect(cx - th * 0.5f - 1f, cy - gap - len - 1f, th + 2f, len + 2f), crossTex);
        GUI.DrawTexture(new Rect(cx - th * 0.5f - 1f, cy + gap - 1f, th + 2f, len + 2f), crossTex);
        GUI.color = new Color(0.35f, 1f, 0.55f, 0.95f);
        GUI.DrawTexture(new Rect(cx - gap - len, cy - th * 0.5f, len, th), crossTex);
        GUI.DrawTexture(new Rect(cx + gap, cy - th * 0.5f, len, th), crossTex);
        GUI.DrawTexture(new Rect(cx - th * 0.5f, cy - gap - len, th, len), crossTex);
        GUI.DrawTexture(new Rect(cx - th * 0.5f, cy + gap, th, len), crossTex);
        GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), crossTex);
        GUI.color = prev;
    }
}
