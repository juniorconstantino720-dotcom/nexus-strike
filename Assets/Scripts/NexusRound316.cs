using UnityEngine;

/// <summary>
/// Rodada 316 (Gilson: "so isso? e a playlist?" - aplicar TUDO da
/// playlist "Criando um Jogo FPS do ZERO com IA" do comeco ao fim,
/// adaptado mobile, nao so uma coisa). Camada aditiva, sem reescrever:
/// movimento mais rapido/responsivo, sprint com streaks nas bordas,
/// ADS com vinheta e mira de sniper, dano com flash + HP baixo pulsante
/// + batimento, passos por distancia, banner de inicio de rodada,
/// dica de controles e ceu procedural. Sem warmup (tela preta 313),
/// sem login/assinatura/vibracao/IP copiada.
/// </summary>
[DefaultExecutionOrder(33100)]
[DisallowMultipleComponent]
public sealed class NexusRound316 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private FPSPlayerController player;
    private NexusPlayerHealth health;
    private NexusWeaponSystem system;
    private Texture2D tex;
    private GUIStyle bannerStyle;
    private GUIStyle hintStyle;
    private int lastHealth = -1;
    private float damageFlashUntil;
    private float nextHeartbeatAt;
    private float nextStepAt;
    private Vector3 lastPos;
    private bool wasLobby = true;
    private float bannerUntil;
    private float hintUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound316>() == null)
        {
            GameObject go = new GameObject("NexusRound316");
            go.AddComponent<NexusRound316>();
        }
    }

    private void Start()
    {
        TuneMovement();
        TuneSky();
    }

    private static void TuneMovement()
    {
        FPSPlayerController p = FindAnyObjectByType<FPSPlayerController>();
        if (p == null)
            return;
        // Ritmo tatico mobile: anda e corre um pouco mais rapido,
        // agachado nao arrasta (padrao playlist adaptado ao toque).
        p.walkSpeed = Mathf.Max(p.walkSpeed, 5.4f);
        p.sprintSpeed = Mathf.Max(p.sprintSpeed, 8.6f);
        p.crouchSpeed = Mathf.Max(p.crouchSpeed, 2.6f);
        p.silentWalkSpeed = Mathf.Max(p.silentWalkSpeed, 3.8f);
    }

    private static void TuneSky()
    {
        Shader sky = Shader.Find("Skybox/Procedural");
        if (sky == null)
            return;
        Material mat = new Material(sky);
        mat.SetFloat("_SunSize", 0.04f);
        mat.SetFloat("_AtmosphereThickness", 0.85f);
        mat.SetColor("_SkyTint", new Color(0.45f, 0.62f, 0.82f));
        mat.SetColor("_GroundColor", new Color(0.36f, 0.33f, 0.29f));
        mat.SetFloat("_Exposure", 1.15f);
        RenderSettings.skybox = mat;
    }

    private void Update()
    {
        if (player == null)
            player = FPSPlayerController.Instance;
        if (health == null)
            health = FindAnyObjectByType<NexusPlayerHealth>();
        if (system == null)
            system = FindAnyObjectByType<NexusWeaponSystem>();

        NexusLobbyCharacter lobby =
            FindAnyObjectByType<NexusLobbyCharacter>();
        bool inLobby = lobby != null && lobby.IsShown;
        if (wasLobby && !inLobby)
        {
            bannerUntil = Time.unscaledTime + 2.6f;
            hintUntil = Time.unscaledTime + 7f;
            if (player != null)
                lastPos = player.transform.position;
        }
        wasLobby = inLobby;
        if (inLobby || player == null)
            return;

        if (health != null)
        {
            if (lastHealth >= 0 && health.CurrentHealth < lastHealth)
            {
                damageFlashUntil = Time.unscaledTime + 0.35f;
                NexusGameAudio.PlayHurt();
            }
            lastHealth = health.CurrentHealth;
            if (health.CurrentHealth > 0 && health.CurrentHealth <= 30
                && Time.unscaledTime >= nextHeartbeatAt)
            {
                nextHeartbeatAt = Time.unscaledTime + 0.9f;
                NexusGameAudio.PlayFootstep(
                    player.transform.position, 0.7f);
            }
        }

        // Passos por distancia real (silencioso agachado/devagar).
        Vector3 pos = player.transform.position;
        float moved = Vector3.Distance(
            new Vector3(pos.x, 0f, pos.z),
            new Vector3(lastPos.x, 0f, lastPos.z));
        float stride = player.IsSprinting ? 3.4f : 2.6f;
        if (moved >= stride && Time.unscaledTime >= nextStepAt
            && !player.IsCrouching && !player.IsSilentWalking)
        {
            nextStepAt = Time.unscaledTime + 0.22f;
            lastPos = pos;
            NexusGameAudio.PlayFootstep(pos,
                player.IsSprinting ? 0.55f : 0.38f);
        }
        else if (moved >= stride)
        {
            lastPos = pos;
        }
    }

    private void OnGUI()
    {
        if (player == null || wasLobby)
            return;
        if (tex == null)
        {
            tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
        }
        float w = Screen.width;
        float h = Screen.height;
        Color prev = GUI.color;

        if (player.IsSprinting && !player.IsAiming)
            DrawSprintStreaks(w, h);
        if (player.IsAiming)
            DrawAdsVignette(w, h);
        if (health != null && health.CurrentHealth > 0
            && health.CurrentHealth <= 30)
        {
            float pulse = 0.16f + 0.12f
                * Mathf.Sin(Time.unscaledTime * 5f);
            DrawEdgeVignette(w, h, new Color(0.8f, 0.05f, 0.05f, pulse));
        }
        if (Time.unscaledTime < damageFlashUntil)
        {
            float a = (damageFlashUntil - Time.unscaledTime) / 0.35f;
            DrawEdgeVignette(w, h, new Color(0.9f, 0.1f, 0.1f, 0.4f * a));
        }
        if (Time.unscaledTime < bannerUntil)
            DrawBanner(w, h);
        else if (Time.unscaledTime < hintUntil)
            DrawHint(w, h);
        GUI.color = prev;
    }

    private void DrawEdgeVignette(float w, float h, Color c)
    {
        float t = h * 0.09f;
        GUI.color = c;
        GUI.DrawTexture(new Rect(0f, 0f, w, t), tex);
        GUI.DrawTexture(new Rect(0f, h - t, w, t), tex);
        GUI.DrawTexture(new Rect(0f, 0f, t, h), tex);
        GUI.DrawTexture(new Rect(w - t, 0f, t, h), tex);
    }

    private void DrawSprintStreaks(float w, float h)
    {
        GUI.color = new Color(1f, 1f, 1f, 0.20f);
        float len = w * 0.10f;
        float th = Mathf.Max(2f, h * 0.003f);
        for (int i = 0; i < 5; i++)
        {
            float y = h * (0.22f + i * 0.14f)
                + Mathf.Sin(Time.unscaledTime * 9f + i * 1.7f) * h * 0.012f;
            GUI.DrawTexture(new Rect(0f, y, len, th), tex);
            GUI.DrawTexture(new Rect(w - len, y, len, th), tex);
        }
    }

    private void DrawAdsVignette(float w, float h)
    {
        bool sniper = system != null && system.IsSniperEquipped;
        DrawEdgeVignette(w, h,
            new Color(0f, 0f, 0f, sniper ? 0.55f : 0.22f));
        if (!sniper)
            return;
        // Retículo de luneta: cruz fina + circulo aproximado.
        float cx = w * 0.5f;
        float cy = h * 0.5f;
        float r = h * 0.34f;
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.DrawTexture(new Rect(cx - r, cy - 1f, r * 2f, 2f), tex);
        GUI.DrawTexture(new Rect(cx - 1f, cy - r, 2f, r * 2f), tex);
        for (int i = 0; i < 40; i++)
        {
            float ang = i * Mathf.PI * 2f / 40f;
            float x = cx + Mathf.Cos(ang) * r;
            float y = cy + Mathf.Sin(ang) * r;
            GUI.DrawTexture(new Rect(x - 2f, y - 2f, 4f, 4f), tex);
        }
    }

    private void DrawBanner(float w, float h)
    {
        if (bannerStyle == null)
        {
            bannerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(h * 0.032f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }
        float left = bannerUntil - Time.unscaledTime;
        float a = Mathf.Clamp01(left / 0.6f);
        bannerStyle.normal.textColor = new Color(1f, 0.72f, 0.2f, a);
        GUI.Label(new Rect(w*0.25f, h * 0.11f, w*0.5f, h * 0.06f),
            "ELIMINE A EQUIPE INIMIGA", bannerStyle);
    }

    private void DrawHint(float w, float h)
    {
        if (hintStyle == null)
        {
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(h * 0.024f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }
        hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
        GUI.Label(new Rect(w*0.25f, h * 0.88f, w*0.5f, h * 0.04f),
            "Corra empurrando o joystick  •  Mire para precisao  •  Agache para silenciar",
            hintStyle);
    }
}
