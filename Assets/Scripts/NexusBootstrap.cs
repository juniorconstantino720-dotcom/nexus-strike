using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Consolidacao 332 (auditoria build 331, P0): ponto unico de inicializacao
/// e dono unico dos sistemas que as camadas NexusRound* disputavam sem ordem
/// garantida (fog/ambiente, QualitySettings, shadowDistance, targetFrameRate).
///
/// Regras:
/// - Nenhuma camada nova de "rodada". Correcao entra aqui ou no sistema dono.
/// - As camadas antigas continuam existindo (props, bots, viewmodel), mas o
///   estado final de ambiente/qualidade/FPS e definido AQUI, reaplicado apos
///   a subida das camadas e a cada troca de tela. Quem roda por ultimo nao
///   ganha mais: o dono reaplica.
/// - Estado de tela unico: Login / Lobby / Partida. HUD de partida so em
///   Partida (quem desenha consulta NexusBootstrap.Current).
/// - Sem WarmupAllShaders, sem desativar jogador/camera, sem vibracao,
///   sem tocar login/assinatura.
/// </summary>
public enum NexusScreenState
{
    Login,
    Lobby,
    Match
}

[DisallowMultipleComponent]
public sealed class NexusBootstrap : MonoBehaviour
{
    public static NexusScreenState Current { get; private set; } = NexusScreenState.Login;
    public static event Action<NexusScreenState> StateChanged;

    // Registro central (Fase 4): referencias cacheadas, renovadas so quando
    // nulas ou em troca de tela. Substitui scans periodicos nos sistemas novos.
    public static FPSPlayerController Player { get; private set; }
    public static Camera MainCamera { get; private set; }
    public static NexusStandoffHUD Hud { get; private set; }
    public static NexusWeaponSystem Weapons { get; private set; }
    public static NexusLobbyUI Lobby { get; private set; }

    private static NexusBootstrap instance;
    private float nextStateCheckAt;
    private bool ownersAssertedLate;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null)
            return;
        GameObject go = new GameObject("NexusBootstrap");
        instance = go.AddComponent<NexusBootstrap>();
        go.AddComponent<NexusCompetitive>();
        // 337: donos nomeados, ordem deterministica (sem RuntimeInitialize
        // proprio): animacao do viewmodel + dano/flash/treino.
        NexusRound304.Boot();
        if (FindAnyObjectByType<NexusRound7Overlay>() == null)
        {
            GameObject feel = new GameObject("NexusGameFeel");
            feel.AddComponent<NexusRound7Overlay>();
        }
        NexusSave.Initialize();
        ApplyOwners(Current);
        RefreshRegistry();
        Debug.Log("NEXUS STRIKE: base jogavel 337 (rounds congeladas, donos unicos).");
    }

    private void Start()
    {
        StartCoroutine(ReassertOwnersRoutine());
        StartCoroutine(FixBrokenMaterialsRoutine());
    }

    private void Update()
    {
        if (Time.unscaledTime < nextStateCheckAt)
            return;
        nextStateCheckAt = Time.unscaledTime + 0.25f;
        NexusScreenState detected = DetectState();
        if (detected != Current)
        {
            Current = detected;
            RefreshRegistry();
            ApplyOwners(Current);
            Action<NexusScreenState> handler = StateChanged;
            if (handler != null)
                handler(Current);
        }
    }

    private static NexusScreenState DetectState()
    {
        if (FindAnyObjectByType<NexusAccountUI>() != null)
            return NexusScreenState.Login;
        NexusLobbyUI lobby = NexusLobbyUI.Instance;
        if (lobby == null)
            lobby = FindAnyObjectByType<NexusLobbyUI>();
        if (lobby != null && lobby.IsVisible)
            return NexusScreenState.Lobby;
        return NexusScreenState.Match;
    }

    public static void RefreshRegistry()
    {
        if (Player == null) Player = FindAnyObjectByType<FPSPlayerController>();
        if (MainCamera == null) MainCamera = Camera.main;
        if (Hud == null) Hud = FindAnyObjectByType<NexusStandoffHUD>();
        if (Weapons == null) Weapons = FindAnyObjectByType<NexusWeaponSystem>();
        Lobby = NexusLobbyUI.Instance;
        if (Lobby == null) Lobby = FindAnyObjectByType<NexusLobbyUI>();
    }

    // As camadas antigas sobem em AfterSceneLoad sem ordem; reaplicar os
    // donos alguns instantes depois torna o estado final deterministico
    // sem precisar editar 17 arquivos de rodada nesta build.
    private IEnumerator ReassertOwnersRoutine()
    {
        float[] delays = { 0.1f, 0.6f, 2f, 4f };
        for (int i = 0; i < delays.Length; i++)
        {
            yield return new WaitForSecondsRealtime(delays[i]);
            RefreshRegistry();
            ApplyOwners(Current);
        }
        ownersAssertedLate = true;
    }

    public static void ApplyOwners(NexusScreenState state)
    {
        ApplyQuality();
        ApplyEnvironment();
        ApplyFrameRate(state);
    }

    // Dono unico: qualidade/render. Governor (NexusMobilePerformance) so
    // mexe em render scale; preset do usuario continua valendo p/ MSAA.
    private static void ApplyQuality()
    {
        if (!Application.isMobilePlatform)
            return;
        QualitySettings.vSyncCount = 0;
        QualitySettings.pixelLightCount = 1;
        QualitySettings.shadowDistance = 18f;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Low;
        QualitySettings.shadowCascades = 1;
        QualitySettings.lodBias = 0.6f;
        QualitySettings.skinWeights = SkinWeights.TwoBones;
        QualitySettings.particleRaycastBudget = 64;
        QualitySettings.antiAliasing = 2;
        // 358 prints 357 (30 FPS travado): o URP ignora
        // QualitySettings.antiAliasing/shadowDistance; o asset
        // Mobile vinha MSAA 4x + sombra 50 m. Base do dono aqui:
        // MSAA 2x, sombra 18 m, 1 cascata, 2 luzes adicionais.
        // A emergencia do governor corta abaixo disso em partida.
        if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp)
        {
            if (urp.msaaSampleCount > 2)
                urp.msaaSampleCount = 2;
            if (urp.shadowDistance > 18f)
                urp.shadowDistance = 18f;
            urp.shadowCascadeCount = 1;
            urp.maxAdditionalLightsCount = 2;
        }
    }

    // Dono unico: ambiente. Valores sobrios da 329 (sem neon, sem lavado).
    // Skybox continua o que a camada 329 criou; so garantimos que existe.
    private static void ApplyEnvironment()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        // 347 salto visual (prints 346: lavado/sem profundidade):
        // fim de tarde quente, fog de horizonte puxa fundo e da
        // profundidade; valores identicos no NexusVisuals.
        RenderSettings.fogColor = new Color(0.84f, 0.76f, 0.66f);
        RenderSettings.fogStartDistance = 38f;
        RenderSettings.fogEndDistance = 145f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.88f);
        RenderSettings.ambientEquatorColor = new Color(0.72f, 0.62f, 0.48f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.26f);
        RenderSettings.ambientIntensity = 0.95f;
        if (RenderSettings.skybox == null)
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                Material sky = new Material(skyShader);
                sky.SetColor("_SkyTint", new Color(0.30f, 0.48f, 0.72f));
                sky.SetColor("_GroundColor", new Color(0.42f, 0.36f, 0.29f));
                sky.SetFloat("_AtmosphereThickness", 1.15f);
                sky.SetFloat("_Exposure", 1.18f);
                sky.SetFloat("_SunSize", 0.025f);
                RenderSettings.skybox = sky;
            }
        }
    }

    // Dono unico: FPS alvo por tela. Partida usa o alvo do usuario
    // (padrao 60); login/lobby a 30 p/ esfriar o aparelho.
    private static void ApplyFrameRate(NexusScreenState state)
    {
        if (!Application.isMobilePlatform)
            return;
Application.targetFrameRate = Mathf.Max(60, NexusMobilePerformance.TargetFrameRate);
    }

    // ---- Cache compartilhado de materiais (Fase 4) ----
    private static readonly Dictionary<Color, Material> LitCache =
        new Dictionary<Color, Material>();
    private static Material particleMaterial;

    public static Material GetLitMaterial(Color color)
    {
        Material mat;
        if (LitCache.TryGetValue(color, out mat) && mat != null)
            return mat;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            return null;
        mat = new Material(shader);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
        LitCache[color] = mat;
        return mat;
    }

    public static Material GetParticleMaterial()
    {
        if (particleMaterial != null)
            return particleMaterial;
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null)
            return null;
        particleMaterial = new Material(shader);
        if (particleMaterial.HasProperty("_BaseColor"))
            particleMaterial.SetColor("_BaseColor",
                new Color(1f, 0.9f, 0.75f, 0.35f));
        return particleMaterial;
    }

    private static bool IsBroken(Material mat)
    {
        return mat == null || mat.shader == null ||
            mat.shader.name.Contains("Error") ||
            mat.shader.name == "Hidden/InternalErrorShader";
    }

    // Rede de seguranca anti-magenta: duas passadas (subida das camadas e
    // entrada em partida via troca de tela), nunca scan por frame.
    private IEnumerator FixBrokenMaterialsRoutine()
    {
        yield return new WaitForSecondsRealtime(1f);
        FixBrokenMaterials();
        yield return new WaitForSecondsRealtime(3f);
        FixBrokenMaterials();
    }

    public static void FixBrokenMaterials()
    {
        Renderer[] renderers =
            FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        Material fallback = GetLitMaterial(new Color(0.45f, 0.46f, 0.42f));
        Material particles = GetParticleMaterial();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null)
                continue;
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int j = 0; j < mats.Length; j++)
            {
                if (!IsBroken(mats[j]))
                    continue;
                Material replacement =
                    r is ParticleSystemRenderer ? particles : fallback;
                if (replacement == null)
                {
                    r.enabled = false;
                    continue;
                }
                mats[j] = replacement;
                changed = true;
            }
            if (changed)
                r.sharedMaterials = mats;
        }
    }
}
