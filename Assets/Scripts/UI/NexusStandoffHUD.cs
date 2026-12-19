using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Clean tactical FPS HUD. Its five primary groups use the saved lobby layout:
/// scoreboard, killfeed, health, weapon/ammo and crosshair.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusStandoffHUD : MonoBehaviour
{
    private struct FeedEntry
    {
        public string killer;
        public string victim;
        public string weapon;
        public bool headshot;
        public float created;
    }

    private enum CrosshairStyle { Cruz, Ponto, Circulo, Tatica }

    private static readonly string[] CrosshairNames = { "CRUZ", "PONTO", "CIRCULO", "TATICA" };
    private static readonly string[] CrosshairColorNames = { "CIANO", "VERDE", "AMARELO", "VERMELHO", "BRANCO" };
    private static readonly Color[] CrosshairColors =
    {
        new Color(0.42f, 1f, 0.90f, 0.94f),
        new Color(0.35f, 1f, 0.35f, 0.94f),
        new Color(1f, 0.87f, 0.25f, 0.94f),
        new Color(1f, 0.32f, 0.28f, 0.94f),
        new Color(1f, 1f, 1f, 0.94f)
    };

    private static readonly List<FeedEntry> Feed = new List<FeedEntry>();
    private static int crosshairStyle;
    private static int crosshairColorIndex;
    private static float hitMarkerUntil;
    private static string bannerText = "";
    private static float bannerUntil;
    private static float bannerStartedAt;
    private static float bannerDuration = 1f;
    private static int playerKillStreak;
    private static float lastPlayerKillAt;

    private NexusPlayerHealth health;
    private GUIStyle healthValueStyle; // Round 9: cached, was allocated per frame
    private FPSWeapon weapon;
    private NexusWeaponSystem weaponSystem;
    private NexusGrenadeSystem grenades;
    private NexusMatchEconomy economy;
    private NexusDeathmatchManager match;
    private NexusSquadMatchController squadMode;
    private NexusBotAI[] cachedBots = new NexusBotAI[0];
    private NexusSquadMatchController cachedSquadMode;
    private float botCacheAt;
    private Bounds[] coverCache = new Bounds[0];
    private float coverCacheAt = -100f; // Round 9: scan on first frame

    private GUIStyle themeTitle;
    private GUIStyle themeSmall;
    private GUIStyle themeTiny;

    private GUIStyle label;
    private GUIStyle small;
    private GUIStyle bold;
    private GUIStyle banner;
    private GUIStyle panelText;
    private GUIStyle actionButton;
    private float spread;
    private float damageFlashUntil;
    private bool showPause;
    private bool showBuyMenu;
    private string buyNotice = "";

    public static void AddKill(string killer, string victim, string weaponName, bool headshot)
    {
        Feed.Insert(0, new FeedEntry
        {
            killer = killer,
            victim = victim,
            weapon = weaponName,
            headshot = headshot,
            created = Time.unscaledTime
        });
        while (Feed.Count > 5)
            Feed.RemoveAt(Feed.Count - 1);

        if (killer == "VOCE" && victim != "VOCE")
        {
            playerKillStreak = Time.unscaledTime - lastPlayerKillAt <= 4.5f ? playerKillStreak + 1 : 1;
            lastPlayerKillAt = Time.unscaledTime;
            string callout = headshot && playerKillStreak < 2 ? "HEADSHOT" :
                playerKillStreak >= 5 ? "PENTA KILL" :
                (playerKillStreak == 4 ? "QUADRA KILL" :
                (playerKillStreak == 3 ? "TRIPLE KILL" :
                (playerKillStreak == 2 ? "DOUBLE KILL" : "FIRST KILL")));
            ShowBanner(callout, 1.65f);
            // Round 7: multi-kill sting, StatTrak counter, 5-kill finisher.
            NexusWeaponSystem.RegisterSkinKill();
            if (playerKillStreak >= 2)
                NexusGameAudio.PlayMultiKill(playerKillStreak);
            if (playerKillStreak == 5)
            {
                NexusRound7.Finisher();
                ShowBanner("FINISHER! PENTA KILL", 2f);
            }
        }
    }

    public static void AddKillMarker(bool headshot)
    {
        hitMarkerUntil = Time.unscaledTime + (headshot ? 0.24f : 0.14f);
    }

    public static void ClearFeed()
    {
        Feed.Clear();
        ResetKillStreak();
    }

    public static void ResetKillStreak()
    {
        playerKillStreak = 0;
        lastPlayerKillAt = 0f;
    }

    public static void ShowBanner(string text, float duration)
    {
        bannerText = text;
        bannerStartedAt = Time.unscaledTime;
        bannerDuration = Mathf.Max(0.1f, duration);
        bannerUntil = bannerStartedAt + bannerDuration;
    }

    private void Start()
    {
        crosshairStyle = Mathf.Clamp(PlayerPrefs.GetInt("NEXUS_CROSSHAIR_STYLE", 0), 0, CrosshairNames.Length - 1);
        crosshairColorIndex = Mathf.Clamp(PlayerPrefs.GetInt("NEXUS_CROSSHAIR_COLOR", 0), 0, CrosshairColors.Length - 1);
        health = FindObjectOfType<NexusPlayerHealth>();
        weapon = FindObjectOfType<FPSWeapon>();
        weaponSystem = FindObjectOfType<NexusWeaponSystem>();
        grenades = FindObjectOfType<NexusGrenadeSystem>();
        economy = NexusMatchEconomy.Instance;
        match = NexusDeathmatchManager.Instance;
        squadMode = FindObjectOfType<NexusSquadMatchController>();
        cachedSquadMode = squadMode;
        if (weapon != null)
            weapon.HitConfirmed += OnHitConfirmed;

        FPSDamageable playerDamageable = health != null ? health.GetComponent<FPSDamageable>() : null;
        if (playerDamageable != null)
            playerDamageable.Damaged += OnPlayerDamaged;
    }

    private void OnPlayerDamaged(int amount)
    {
        damageFlashUntil = Time.unscaledTime + 0.32f;
    }

    private void OnDestroy()
    {
        if (weapon != null)
            weapon.HitConfirmed -= OnHitConfirmed;
        FPSDamageable playerDamageable = health != null ? health.GetComponent<FPSDamageable>() : null;
        if (playerDamageable != null)
            playerDamageable.Damaged -= OnPlayerDamaged;
        Time.timeScale = 1f;
    }

    private void OnHitConfirmed()
    {
        spread = Mathf.Min(18f, spread + 6f);
    }

    private void Update()
    {
        spread = Mathf.MoveTowards(spread, 0f, 28f * Time.deltaTime);
    }

    private void EnsureStyles()
    {
        if (label != null)
            return;

        themeTitle = NexusVisualTheme.Label(Mathf.Clamp(Screen.height / 34, 18, 30), // 337: vida/municao grandes
            NexusVisualTheme.Yellow, TextAnchor.MiddleCenter);
        themeSmall = NexusVisualTheme.Label(Mathf.Clamp(Screen.height / 68, 10, 14),
            NexusVisualTheme.Text, TextAnchor.MiddleLeft, false);
        themeTiny = NexusVisualTheme.Label(Mathf.Clamp(Screen.height / 84, 9, 12),
            NexusVisualTheme.Muted, TextAnchor.MiddleLeft, false);

        label = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Clamp(Screen.height / 48, 13, 21),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        label.normal.textColor = Color.white;

        small = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Clamp(Screen.height / 72, 10, 14),
            alignment = TextAnchor.MiddleLeft
        };
        small.normal.textColor = new Color(0.84f, 0.91f, 0.92f);

        bold = new GUIStyle(label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.height / 46, 14, 22)
        };

        banner = new GUIStyle(bold)
        {
            fontSize = Mathf.Clamp(Screen.height / 22, 25, 44)
        };
        banner.normal.textColor = NexusVisualTheme.Yellow;

        panelText = new GUIStyle(bold)
        {
            fontSize = Mathf.Clamp(Screen.height / 34, 18, 30)
        };

        actionButton = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.Clamp(Screen.height / 54, 14, 20),
            fontStyle = FontStyle.Bold
        };
    }

    private void OnGUI()
    {
        // 332: HUD de partida so existe em Partida (estado unico).
        if (NexusBootstrap.Current != NexusScreenState.Match)
            return;
        EnsureStyles();

        bool mobile = Application.isMobilePlatform || Screen.width < 900;
        if (!mobile)
        {
            if (GUI.Button(new Rect(14f, 14f, 88f, 38f), "MENU", actionButton))
            {
                showPause = true;
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (GUI.Button(new Rect(110f, 14f, 88f, 38f), "LOJA", actionButton))
            {
                showBuyMenu = true;
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
        else
        {
            // Anchor the top-right actions inside the device safe area. The shop
            // button also exposes the current credits without opening the panel.
            Rect safe = Screen.safeArea;
            float top = Mathf.Max(8f, Screen.height - safe.yMax + 8f);
            float right = safe.xMax - 8f;
            Rect shopRect = new Rect(right - 118f, top, 68f, 34f);
            if (GUI.Button(shopRect, "$ " + (economy != null ? economy.Credits.ToString() : "0"), actionButton))
            {
                showBuyMenu = true;
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (GUI.Button(new Rect(right - 42f, top, 42f, 34f), "II", actionButton))
            {
                showPause = true;
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        if (showPause)
        {
            DrawPauseMenu();
            return;
        }
        if (showBuyMenu)
        {
            DrawBuyMenu();
            return;
        }

        // Mobile keeps only the essentials: timers, health, ammo, crosshair,
        // touch controls and transient feedback. PC still gets the full HUD.
        DrawScopeOverlay();
        if (mobile)
        {
            DrawMobileHud();
            NexusMobileControls.DrawControls();
            DrawDamageFlash();
            DrawLowHealthVignette();
            DrawLowAmmoWarning();
            DrawRespawnOverlay();
            return;
        }

        DrawScoreboard();
        DrawHealth();
        DrawAmmo();
        DrawCrosshair();
        DrawKillfeed();
        DrawMinimap();
        DrawCompass();
        DrawBanner();
        DrawDefuseScore();
        NexusMobileControls.DrawControls();
        DrawGrenadeStatus();
        DrawEconomyStatus();
        DrawDamageFlash();
        DrawLowHealthVignette();
        DrawLowAmmoWarning();
        DrawRespawnOverlay();
    }

    private void DrawMobileHud()
    {
        // Mobile and desktop now read the same saved layout. Health, ammo,
        // scoreboard, minimap, killfeed and crosshair can all be positioned
        // in the lobby HUD editor.
        DrawScoreboard();
        DrawHealth();
        DrawAmmo();
        DrawMinimap();
        DrawKillfeed();
        DrawCrosshair();
        DrawCompass();
        DrawBanner();
        DrawDefuseScore();
    }

    private NexusDefuseObjective defuseCache;
    private void DrawDefuseScore()
    {
        if (PlayerPrefs.GetString("NEXUS_MODE", "") != "defuse")
            return;
        if (defuseCache == null)
            defuseCache = FindObjectOfType<NexusDefuseObjective>();
        if (defuseCache == null)
            return;
        string line = "DEFUSE  ROUND " + defuseCache.RoundNumber +
            "   VOCE " + defuseCache.PlayerRounds + " x " + defuseCache.EnemyRounds +
            (defuseCache.IsPlanted
                ? "   DETONACAO EM " + Mathf.CeilToInt(defuseCache.BombRemaining) + "s"
                : (defuseCache.PlayerAttacking ? "   ATAQUE: PLANTE" : "   DEFENDA OS SITES"));
        GUIStyle style = small != null ? small : GUI.skin.label;
        GUI.Label(new Rect(Screen.width * 0.5f - 220f, 54f, 440f, 24f), line, style);
    }

    private void DrawScopeOverlay()
    {
        FPSPlayerController player = FPSPlayerController.Instance;
        if (player == null || !player.IsScoped)
            return;
        float w = Screen.width;
        float h = Screen.height;
        float radius = Mathf.Min(w, h) * 0.46f;
        Color previous = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.92f);
        // Black out everything outside a rough circular scope using bars.
        float cx = w * 0.5f;
        float cy = h * 0.5f;
        GUI.DrawTexture(new Rect(0f, 0f, cx - radius, h), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx + radius, 0f, w - cx - radius, h), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - radius, 0f, radius * 2f, cy - radius), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - radius, cy + radius, radius * 2f, h - cy - radius), Texture2D.whiteTexture);
        GUI.color = new Color(0.05f, 0.05f, 0.05f, 0.95f);
        GUI.DrawTexture(new Rect(cx - radius, cy - 1f, radius * 2f, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1f, cy - radius, 2f, radius * 2f), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void DrawLowHealthVignette()
    {
        if (health == null || health.IsDead || health.CurrentHealth <= 0)
            return;

        float ratio = health.CurrentHealth / (float)health.MaxHealth;
        if (ratio > 0.30f)
            return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
        float alpha = Mathf.Clamp01((0.30f - ratio) / 0.30f) * (0.18f + pulse * 0.22f);

        Color old = GUI.color;
        GUI.color = new Color(0.82f, 0.04f, 0.03f, alpha);
        float w = Screen.width;
        float h = Screen.height;
        float t = Mathf.Clamp(h * 0.09f, 24f, 64f);
        GUI.DrawTexture(new Rect(0f, 0f, w, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, h - t, w, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, 0f, t, h), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(w - t, 0f, t, h), Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void DrawLowAmmoWarning()
    {
        if (weapon == null || weapon.IsReloading || weaponSystem != null && weaponSystem.IsMelee)
            return;
        // 337: reserva infinita (treino) nao gera aviso de municao baixa.
        if (weapon.reserveAmmo >= 999)
            return;
        if (weapon.ammo > 5)
            return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
        Color old = GUI.color;
        GUI.color = new Color(1f, 0.55f, 0.08f, 0.55f + pulse * 0.45f);
        bool mobile = Application.isMobilePlatform || Screen.width < 900;
        Rect rect = mobile
            ? new Rect(Screen.width - Mathf.Clamp(Screen.width * 0.18f, 80f, 140f) - Mathf.Clamp(Screen.width * 0.025f, 10f, 20f),
                Screen.height - 44f, Mathf.Clamp(Screen.width * 0.18f, 80f, 140f), 26f)
            : NexusHUDLayout.GetRect("ammo");
        GUI.DrawTexture(new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, 3f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x - 3f, rect.yMax, rect.width + 6f, 3f), Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void DrawDamageFlash()
    {
        if (Time.unscaledTime >= damageFlashUntil)
            return;

        float alpha = Mathf.Clamp01((damageFlashUntil - Time.unscaledTime) / 0.32f) * 0.55f;
        Color old = GUI.color;
        GUI.color = new Color(0.85f, 0.06f, 0.05f, alpha);
        float w = Screen.width;
        float h = Screen.height;
        float t = Mathf.Clamp(h * 0.035f, 10f, 26f);
        GUI.DrawTexture(new Rect(0f, 0f, w, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, h - t, w, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, 0f, t, h), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(w - t, 0f, t, h), Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void DrawRespawnOverlay()
    {
        if (health == null || !health.IsDead)
            return;

        float w = Screen.width;
        float h = Screen.height;
        Color old = GUI.color;
        GUI.color = new Color(0.02f, 0.02f, 0.03f, 0.68f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(0f, h * 0.36f, w, 60f), "VOCE FOI ELIMINADO", banner);
        GUI.Label(new Rect(0f, h * 0.46f, w, 40f),
            "RESPAWN EM  " + health.RespawnRemaining.ToString("0.0") + "s", panelText);
    }

    private void DrawEconomyStatus()
    {
        if (economy == null) return;
        GUI.Label(new Rect(14f, 55f, 170f, 22f), "$ " + economy.Credits, themeSmall);
    }

    private void DrawGrenadeStatus()
    {
        if (grenades == null) return;
        Rect status = new Rect(8f, Screen.height * 0.52f, 170f, 24f);
        NexusVisualTheme.DrawAngularPanel(status, NexusVisualTheme.Ink, NexusVisualTheme.Yellow, 6f);
        GUI.Label(new Rect(status.x + 6f, status.y, status.width - 12f, status.height),
            grenades.SelectedLabel + "  x" + grenades.SelectedCount, themeSmall);
    }

    private void DrawScoreboard()
    {
        Rect rect = NexusHUDLayout.GetRect("score");
        bool mobile = Application.isMobilePlatform || Screen.width < 900;
        NexusNetClient net = NexusNetClient.Instance;

        if (mobile)
        {
            // Mobile HUD: floating information only, without a large opaque card.
            rect.width = Mathf.Max(rect.width, Screen.width * 0.30f);
            rect.x = Mathf.Clamp(rect.center.x - rect.width * 0.5f, 8f, Screen.width - rect.width - 8f);
            GUIStyle timeStyle = new GUIStyle(themeTitle)
            {
                fontSize = Mathf.Clamp(Screen.height / 22, 17, 26),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUIStyle scoreStyle = new GUIStyle(themeSmall)
            {
                fontSize = Mathf.Clamp(Screen.height / 31, 13, 19),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            string timer = "";
            string score = "";
            if (net != null && net.IsConnected)
            {
                int seconds = Mathf.CeilToInt(net.TimeLeft);
                timer = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
                score = net.Kills + " : " + net.Deaths;
            }
            else if (squadMode != null && squadMode.IsActive)
            {
                timer = "SQUAD";
                score = (squadMode.AliveAllies + 1) + "  :  " + squadMode.AliveEnemies;
            }
            else if (match != null && match.IsRunning)
            {
                int seconds = Mathf.CeilToInt(match.TimeLeft);
                timer = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
                score = match.PlayerScore + "  :  " + match.EnemyScore;
            }

            if (!string.IsNullOrEmpty(timer))
            {
                GUI.Label(new Rect(rect.x, Mathf.Max(4f, rect.y), rect.width, 27f), timer, timeStyle);
                GUI.Label(new Rect(rect.x, Mathf.Max(27f, rect.y + 23f), rect.width, 23f), score, scoreStyle);
            }
            return;
        }

        rect.height = Mathf.Max(rect.height, Screen.height * 0.11f);
        NexusVisualTheme.DrawAngularPanel(rect, NexusVisualTheme.Ink, NexusVisualTheme.Yellow, 14f);
        if (net != null && net.IsConnected)
        {
            int netSeconds = Mathf.CeilToInt(net.TimeLeft);
            string netTime = (netSeconds / 60).ToString("00") + ":" + (netSeconds % 60).ToString("00");
            GUI.Label(new Rect(rect.x, rect.y, rect.width, rect.height * 0.40f),
                "ONLINE  " + netTime, themeTitle);
            GUI.Label(new Rect(rect.x, rect.y + rect.height * 0.38f, rect.width, rect.height * 0.58f),
                net.Kills + " : " + net.Deaths + "   " + net.RemoteCount + " JOGADORES   " + net.Ping + "ms", themeSmall);
            return;
        }

        if (squadMode != null && squadMode.IsActive)
        {
            GUI.Label(new Rect(rect.x, rect.y + 1f, rect.width, rect.height * 0.42f),
                "SQUAD VS BOTS", themeTitle);
            GUI.Label(new Rect(rect.x, rect.y + rect.height * 0.43f, rect.width, rect.height * 0.52f),
                (squadMode.AliveAllies + 1) + " ALIADOS  /  " + squadMode.AliveEnemies + " INIMIGOS", themeSmall);
            return;
        }

        if (match == null || !match.IsRunning)
            return;

        int secondsLeft = Mathf.CeilToInt(match.TimeLeft);
        string time = (secondsLeft / 60).ToString("00") + ":" + (secondsLeft % 60).ToString("00");
        GUI.Label(new Rect(rect.x, rect.y, rect.width, rect.height * 0.48f), time, themeTitle);
        GUI.Label(new Rect(rect.x, rect.y + rect.height * 0.47f, rect.width, rect.height * 0.5f),
            match.PlayerScore + "  :  " + match.EnemyScore, themeTitle);
    }

    private Rect MobilePanel(Rect rect)
    {
        if (!Application.isMobilePlatform && Screen.width >= 900)
            return rect;
        float w = Mathf.Max(rect.width, Screen.width * 0.34f);
        float h = Mathf.Max(rect.height, Screen.height * 0.075f);
        return new Rect(rect.x, rect.y, w, h);
    }

    private void DrawHealth()
    {
        if (health == null)
            return;

        Rect rect = NexusHUDLayout.GetRect("health");
        bool mobile = Application.isMobilePlatform || Screen.width < 900;
        if (mobile)
        {
            // Round 9 (prints): Standoff-style segmented HP bar with big
            // number on a dark plate; armor as a thinner blue bar below.
            float x = Mathf.Clamp(rect.x, 8f, Screen.width - 140f);
            float y = Mathf.Clamp(rect.y, 8f, Screen.height - 76f);
            float width = Mathf.Clamp(rect.width * 1.35f, 170f, Screen.width * 0.24f);
            float plateH = 52f;
            Color oldColor = GUI.color;
            GUI.color = new Color(0.01f, 0.03f, 0.04f, 0.62f);
            GUI.DrawTexture(new Rect(x - 6f, y - 4f, width + 12f, plateH),
                Texture2D.whiteTexture);
            GUI.color = oldColor;

            if (healthValueStyle == null)
            {
                healthValueStyle = new GUIStyle(themeSmall)
                {
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
            }
            healthValueStyle.fontSize = Mathf.Clamp(Screen.height / 22, 22, 34);
            healthValueStyle.normal.textColor = Color.white;
            healthValueStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(x, y, width, 34f),
                "+ " + health.CurrentHealth + "  |  " + health.CurrentArmor, healthValueStyle);

            float hpRatio = health.MaxHealth > 0
                ? Mathf.Clamp01(health.CurrentHealth / (float)health.MaxHealth) : 0f;
            Rect hpBar = new Rect(x, y + 36f, width, 8f);
            int segments = 10;
            float segGap = 2f;
            float segW = (hpBar.width - segGap * (segments - 1)) / segments;
            for (int i = 0; i < segments; i++)
            {
                float segFill = Mathf.Clamp01(hpRatio * segments - i);
                GUI.color = new Color(0.08f, 0.12f, 0.13f, 0.85f);
                GUI.DrawTexture(new Rect(hpBar.x + i * (segW + segGap), hpBar.y,
                    segW, hpBar.height), Texture2D.whiteTexture);
                if (segFill > 0f)
                {
                    GUI.color = hpRatio > 0.35f
                        ? new Color(0.20f, 0.92f, 0.62f, 0.97f)
                        : new Color(1f, 0.30f, 0.22f, 0.98f);
                    GUI.DrawTexture(new Rect(hpBar.x + i * (segW + segGap), hpBar.y,
                        segW * segFill, hpBar.height), Texture2D.whiteTexture);
                }
            }

            float mArmorRatio = health.MaxArmor > 0
                ? Mathf.Clamp01(health.CurrentArmor / (float)health.MaxArmor) : 0f;
            Rect mArmorBar = new Rect(x, y + 46f, width, 5f);
            GUI.color = new Color(0.08f, 0.12f, 0.13f, 0.85f);
            GUI.DrawTexture(mArmorBar, Texture2D.whiteTexture);
            GUI.color = new Color(0.30f, 0.72f, 1f, 0.98f);
            GUI.DrawTexture(new Rect(mArmorBar.x, mArmorBar.y,
                mArmorBar.width * mArmorRatio, mArmorBar.height),
                Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.color = oldColor;
            return;
        }

        rect = MobilePanel(rect);
        NexusVisualTheme.DrawAngularPanel(rect, NexusVisualTheme.Ink, NexusVisualTheme.Yellow, 10f);
        GUI.Label(new Rect(rect.x + 8f, rect.y + 1f, rect.width - 16f, rect.height * 0.30f),
            "VIDA  " + health.CurrentHealth + " / " + health.MaxHealth, themeSmall);

        Rect healthBar = new Rect(rect.x + 7f, rect.y + rect.height * 0.34f,
            Mathf.Max(1f, rect.width - 14f), Mathf.Max(6f, rect.height * 0.18f));
        GUI.DrawTexture(healthBar, Texture2D.blackTexture);
        float healthRatio = Mathf.Clamp01(health.CurrentHealth / (float)health.MaxHealth);
        Color previous = GUI.color;
        GUI.color = healthRatio > 0.35f
            ? new Color(0.12f, 0.83f, 0.48f, 1f)
            : new Color(0.94f, 0.22f, 0.18f, 1f);
        GUI.DrawTexture(new Rect(healthBar.x, healthBar.y, healthBar.width * healthRatio, healthBar.height), Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUI.Label(new Rect(rect.x + 8f, rect.y + rect.height * 0.54f, rect.width - 16f, rect.height * 0.22f),
            "COLETE  " + health.CurrentArmor + " / " + health.MaxArmor, themeSmall);
        Rect armorBar = new Rect(rect.x + 7f, rect.y + rect.height * 0.79f,
            Mathf.Max(1f, rect.width - 14f), Mathf.Max(4f, rect.height * 0.13f));
        GUI.DrawTexture(armorBar, Texture2D.blackTexture);
        float armorRatio = health.MaxArmor > 0 ? Mathf.Clamp01(health.CurrentArmor / (float)health.MaxArmor) : 0f;
        GUI.color = new Color(0.25f, 0.66f, 0.92f, 1f);
        GUI.DrawTexture(new Rect(armorBar.x, armorBar.y, armorBar.width * armorRatio, armorBar.height), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void DrawAmmo()
    {
        if (weapon == null)
            return;

        Rect rect = NexusHUDLayout.GetRect("ammo");
        bool mobileAmmo = Application.isMobilePlatform || Screen.width < 900;
        if (!mobileAmmo)
        {
            rect = MobilePanel(rect);
            NexusVisualTheme.DrawAngularPanel(rect, NexusVisualTheme.Ink, NexusVisualTheme.Yellow, 10f);
        }
        if (weaponSystem != null && weaponSystem.IsMelee)
        {
            GUI.Label(new Rect(rect.x + 8f, rect.y + 1f, rect.width - 16f, rect.height * 0.40f), "FACA", themeSmall);
            GUI.Label(new Rect(rect.x + 6f, rect.y + rect.height * 0.36f,
                rect.width - 12f, rect.height * 0.55f), mobileAmmo ? "" : "ATAQUE CORPO A CORPO", label);
            return;
        }
        if (mobileAmmo)
        {
            // 338: placa pequena e limitada atras da municao (nunca o
            // retangulo preto gigante dos prints).
            Rect plate = new Rect(rect.x, rect.y,
                Mathf.Min(rect.width, Screen.width * 0.17f),
                Mathf.Min(rect.height, Screen.height * 0.09f));
            Color oldPlate = GUI.color;
            GUI.color = new Color(0.01f, 0.03f, 0.04f, 0.45f);
            GUI.DrawTexture(plate, Texture2D.whiteTexture);
            GUI.color = oldPlate;
        }
        string name = weaponSystem != null ? weaponSystem.CurrentName : weapon.displayName;
        GUI.Label(new Rect(rect.x + 8f, rect.y + 1f, rect.width - 16f, rect.height * 0.40f),
            name, themeSmall);
        string ammoText = weapon.ammo + "  /  " + weapon.reserveAmmo;
        if (weapon.IsReloading)
            ammoText += "   RECARREGANDO";
        GUI.Label(new Rect(rect.x + 8f, rect.y + rect.height * 0.36f,
            rect.width - 16f, rect.height * 0.55f), ammoText, themeTitle);
    }

    private void DrawCrosshair()
    {
        if (FPSPlayerController.Instance != null && FPSPlayerController.Instance.IsScoped)
            return; // scope overlay draws its own reticle
        Rect rect = NexusHUDLayout.GetRect("crosshair");
        float cx = rect.center.x;
        float cy = rect.center.y;
        float gap = Mathf.Clamp(5f + spread, 5f, 23f);
        float len = Mathf.Clamp(rect.width * 0.24f, 10f, 18f);
        Color old = GUI.color;
        GUI.color = CrosshairColors[crosshairColorIndex];

        switch ((CrosshairStyle)crosshairStyle)
        {
            case CrosshairStyle.Ponto:
                GUI.DrawTexture(new Rect(cx - 2f, cy - 2f, 4f, 4f), Texture2D.whiteTexture);
                break;
            case CrosshairStyle.Circulo:
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    float px = cx + Mathf.Cos(a) * gap;
                    float py = cy + Mathf.Sin(a) * gap;
                    GUI.DrawTexture(new Rect(px - 1.5f, py - 1.5f, 3f, 3f), Texture2D.whiteTexture);
                }
                GUI.DrawTexture(new Rect(cx - 1f, cy - 1f, 2f, 2f), Texture2D.whiteTexture);
                break;
            case CrosshairStyle.Tatica:
                GUI.DrawTexture(new Rect(cx - gap - len, cy - 1f, len, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + gap, cy - 1f, len, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 1f, cy - gap - len, 2f, len), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 1f, cy + gap, 2f, len), Texture2D.whiteTexture);
                GUI.color = new Color(0.2f, 0.2f, 0.2f, 0.85f);
                GUI.DrawTexture(new Rect(cx - 1f, cy - 1f, 2f, 2f), Texture2D.whiteTexture);
                break;
            default:
                GUI.DrawTexture(new Rect(cx - gap - len, cy - 1f, len, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + gap, cy - 1f, len, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 1f, cy - gap - len, 2f, len), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 1f, cy + gap, 2f, len), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), Texture2D.whiteTexture);
                break;
        }

        GUI.color = Color.white;
        if (Time.unscaledTime < hitMarkerUntil)
        {
            GUI.color = new Color(1f, 0.25f, 0.22f, 1f);
            for (int i = -1; i <= 1; i += 2)
            {
                GUI.DrawTexture(new Rect(cx + i * 7f - 4f, cy - 4f, 8f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + i * 7f - 4f, cy + 2f, 8f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 4f, cy + i * 7f - 4f, 2f, 8f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + 2f, cy + i * 7f - 4f, 2f, 8f), Texture2D.whiteTexture);
            }
        }
        GUI.color = old;
    }

    private void DrawMinimap()
    {
        Transform player = health != null ? health.transform : null;
        if (player == null)
            return;

        Rect rect = NexusHUDLayout.GetRect("minimap");
        float side = Mathf.Min(rect.width, rect.height);
        if (side < 60f)
            return;
        rect = new Rect(rect.x, rect.y, side, side);

        Color old = GUI.color;
        // Round 8: dark translucent map (was an empty grey box in video)
        // with street grid + cover blocks so position reads at a glance.
        GUI.color = new Color(0.015f, 0.03f, 0.04f, 0.62f);
        GUI.DrawTexture(rect, RadarDisc());
        GUI.color = new Color(1f, 1f, 1f, 0.55f);
        GUI.DrawTexture(rect, RadarRing());

        float radius = 38f; // Round 297: radar menos poluido, area maior
        Vector2 center = rect.center;
        Vector2 half = new Vector2(rect.width * 0.5f, rect.height * 0.5f);
        DrawMinimapCover(rect, center, half, radius, player);

        if (Time.unscaledTime - botCacheAt > 4f || cachedBots == null) // 338: scan raro, sem travada
        {
            cachedBots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
            botCacheAt = Time.unscaledTime;
        }

        if (cachedBots != null)
        {
            Vector3 origin = player.position;
            Quaternion inverse = Quaternion.Inverse(player.rotation);
            for (int i = 0; i < cachedBots.Length; i++)
            {
                NexusBotAI bot = cachedBots[i];
                if (bot == null)
                    continue;
                // Round 7: minimap shows allies (green), not enemies;
                // training shows targets in red so the range is readable.
                bool ally = NexusTeamMember.ResolveTeam(bot.gameObject) == 0;
                if (!ally && !NexusRound7.IsTraining)
                    continue;
                if (!bot.gameObject.activeInHierarchy)
                    continue;
                Vector3 local = inverse * (bot.transform.position - origin);
                if (new Vector2(local.x, local.z).sqrMagnitude > radius * radius)
                    continue;
                Vector2 point = center + new Vector2(local.x, -local.z) / radius * half * 0.88f;
                GUI.color = ally
                    ? new Color(0.35f, 1f, 0.45f, 0.95f)
                    : new Color(1f, 0.30f, 0.24f, 0.95f);
                GUI.DrawTexture(new Rect(point.x - 4f, point.y - 4f, 8f, 8f), Texture2D.whiteTexture);
            }
        }

        // Round 7: Defuse sites A/B and planted bomb marker (pulsing).
        if (defuseCache == null)
            defuseCache = FindObjectOfType<NexusDefuseObjective>();
        NexusDefuseObjective defuse = defuseCache;
        if (defuse != null && defuse.HasSites)
        {
            Quaternion inv = Quaternion.Inverse(player.rotation);
            DrawMinimapMarker(center, half, radius, inv, player.position,
                defuse.SiteAPosition, new Color(0.45f, 0.85f, 1f, 0.9f), "A");
            DrawMinimapMarker(center, half, radius, inv, player.position,
                defuse.SiteBPosition, new Color(0.45f, 0.85f, 1f, 0.9f), "B");
            if (defuse.IsPlanted)
            {
                float pulse = 7f + Mathf.Sin(Time.unscaledTime * 6f) * 2.5f;
                Vector3 local = inv * (defuse.PlantedPosition - player.position);
                Vector2 clamped = Vector2.ClampMagnitude(
                    new Vector2(local.x, -local.z), radius);
                Vector2 point = center + clamped / radius * half * 0.88f;
                GUI.color = new Color(1f, 0.55f, 0.10f, 1f);
                GUI.DrawTexture(new Rect(point.x - pulse * 0.5f,
                    point.y - pulse * 0.5f, pulse, pulse), Texture2D.whiteTexture);
            }
        }

        GUI.color = new Color(0.35f, 1f, 0.88f, 1f);
        GUI.DrawTexture(new Rect(center.x - 5f, center.y - 5f, 10f, 10f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(center.x - 2f, center.y - 17f, 4f, 13f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(center.x - 6f, center.y - 12f, 12f, 3f), Texture2D.whiteTexture);
        GUI.color = old;
    }

    private static Texture2D radarDisc;
    private static Texture2D radarRing;
    private static Texture2D RadarDisc() { return RadarTexture(false); }
    private static Texture2D RadarRing() { return RadarTexture(true); }
    private static Texture2D RadarTexture(bool ring)
    {
        Texture2D tex = ring ? radarRing : radarDisc;
        if (tex != null) return tex;
        const int size = 128;
        tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y),
                new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
            float a = ring
                ? Mathf.Clamp01(1f - Mathf.Abs(d - 0.97f) * 40f)
                : Mathf.Clamp01((1f - d) * 24f);
            px[y * size + x] = new Color(1f, 1f, 1f, a);
        }
        tex.SetPixels(px); tex.Apply(false, true);
        if (ring) radarRing = tex; else radarDisc = tex;
        return tex;
    }

    private void DrawMinimapCover(Rect rect, Vector2 center, Vector2 half,
        float radius, Transform player)
    {
        if (coverCache == null) // 338: mapa estatico, scan uma vez so
        {
            coverCacheAt = Time.unscaledTime;
            Collider[] cols = FindObjectsByType<Collider>(FindObjectsSortMode.None);
            System.Collections.Generic.List<Bounds> list =
                new System.Collections.Generic.List<Bounds>(160);
            for (int i = 0; i < cols.Length && list.Count < 160; i++)
            {
                Collider c = cols[i];
                if (c == null || c.isTrigger) continue;
                if (c.GetComponentInParent<NexusBotAI>() != null) continue;
                if (c.GetComponentInParent<FPSPlayerController>() != null) continue;
                Bounds b = c.bounds;
                if (b.size.y < 1.1f || b.size.x > 60f || b.size.z > 60f) continue;
                if (b.size.x < 0.8f && b.size.z < 0.8f) continue;
                list.Add(b);
            }
            coverCache = list.ToArray();
        }

        Quaternion inverse = Quaternion.Inverse(player.rotation);
        Vector3 origin = player.position;
        // street cross (main roads along world axes, rotated with player)
        GUI.color = new Color(0.45f, 0.55f, 0.60f, 0.35f);
        DrawMinimapRoad(center, half, radius, inverse, origin, true);
        DrawMinimapRoad(center, half, radius, inverse, origin, false);
        for (int i = 0; i < coverCache.Length; i++)
        {
            Bounds b = coverCache[i];
            Vector3 local = inverse * (b.center - origin);
            if (Mathf.Abs(local.x) > radius || Mathf.Abs(local.z) > radius)
                continue;
            Vector2 point = center +
                new Vector2(local.x, -local.z) / radius * half * 0.88f;
            if (Vector2.Distance(point, center) > half.x * 0.94f)
                continue;
            float w = Mathf.Clamp(b.size.x / radius * half.x * 0.88f, 3f, rect.width * 0.30f);
            float h = Mathf.Clamp(b.size.z / radius * half.y * 0.88f, 3f, rect.height * 0.30f);
            // Round 9: buildings read as solid blocks, low cover dimmer.
            GUI.color = b.size.y > 3f
                ? new Color(0.62f, 0.70f, 0.74f, 0.55f)
                : new Color(0.50f, 0.57f, 0.60f, 0.38f);
            GUI.DrawTexture(new Rect(point.x - w * 0.5f, point.y - h * 0.5f, w, h),
                Texture2D.whiteTexture);
            if (b.size.y > 3f)
            {
                GUI.color = new Color(0.20f, 0.85f, 0.90f, 0.35f);
                GUI.DrawTexture(new Rect(point.x - w * 0.5f, point.y - h * 0.5f, w, 1.5f),
                    Texture2D.whiteTexture);
            }
        }
    }

    private void DrawMinimapRoad(Vector2 center, Vector2 half, float radius,
        Quaternion inverse, Vector3 origin, bool alongX)
    {
        // Project two far points of the road centreline and draw segments.
        Vector3 a = alongX ? new Vector3(-90f, 0f, 0f) : new Vector3(0f, 0f, -90f);
        Vector3 b = alongX ? new Vector3(90f, 0f, 0f) : new Vector3(0f, 0f, 90f);
        for (int i = 0; i < 12; i++)
        {
            Vector3 w = Vector3.Lerp(a, b, i / 11f);
            Vector3 local = inverse * (w - origin);
            Vector2 clamped = Vector2.ClampMagnitude(
                new Vector2(local.x, -local.z), radius);
            Vector2 point = center + clamped / radius * half * 0.88f;
            GUI.DrawTexture(new Rect(point.x - 2.5f, point.y - 2.5f, 5f, 5f),
                Texture2D.whiteTexture);
        }
    }

    private void DrawMinimapMarker(Vector2 center, Vector2 half, float radius,
        Quaternion inverse, Vector3 origin, Vector3 world, Color color, string labelText)
    {
        Vector3 local = inverse * (world - origin);
        Vector2 clamped = Vector2.ClampMagnitude(new Vector2(local.x, -local.z), radius);
        Vector2 point = center + clamped / radius * half * 0.88f;
        GUI.color = color;
        GUI.Label(new Rect(point.x - 8f, point.y - 8f, 16f, 16f), labelText, small);
    }

    private void DrawKillfeed()
    {
        Rect rect = NexusHUDLayout.GetRect("killfeed");
        float rowHeight = Mathf.Clamp(rect.height / 5f, 17f, 25f);
        float y = rect.y;
        for (int i = 0; i < Feed.Count; i++)
        {
            FeedEntry entry = Feed[i];
            float age = Time.unscaledTime - entry.created;
            if (age > 5f)
                continue;

            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((5f - age) * 1.5f));
            string line = entry.killer + (entry.headshot ? "  [HS]  " : "  >  ") + entry.victim;
            if (!string.IsNullOrEmpty(entry.weapon))
                line += "  [" + entry.weapon + "]";
            GUI.color = new Color(0f, 0f, 0f, 0.28f * Mathf.Clamp01((5f - age) * 1.5f));
            GUI.DrawTexture(new Rect(rect.x, y, rect.width, rowHeight), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((5f - age) * 1.5f));
            GUI.Label(new Rect(rect.x + 4f, y, rect.width - 8f, rowHeight), line, small);
            GUI.color = old;
            y += rowHeight;
            if (y > rect.yMax - rowHeight)
                break;
        }
    }

    // 337: aviso pequeno no topo central, com fade, dentro da safe area -
    // nunca sobre a mira nem sobre os botoes (antes: banner gigante a 27%).
    private void DrawBanner()
    {
        float now = Time.unscaledTime;
        if (now >= bannerUntil || string.IsNullOrEmpty(bannerText))
            return;
        float age = now - bannerStartedAt;
        float alpha = Mathf.Clamp01(Mathf.Min(age / 0.15f,
            (bannerUntil - now) / 0.35f));
        Rect safe = Screen.safeArea;
        float top = Screen.height - safe.yMax;
        float width = Mathf.Min(Screen.width * 0.62f, 560f);
        Rect rect = new Rect((Screen.width - width) * 0.5f,
            top + Mathf.Clamp(Screen.height * 0.085f, 52f, 84f), width, 30f);
        Color old = GUI.color;
        GUI.color = new Color(0.01f, 0.03f, 0.04f, 0.55f * alpha);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(rect, bannerText, bold);
        GUI.color = old;
    }

    // 337 (absorvido da 317): bussola discreta no topo central, sem corte
    // nas bordas (so marcas dentro da faixa) e dentro da safe area.
    private void DrawCompass()
    {
        FPSPlayerController player = FPSPlayerController.Instance;
        if (player == null)
            return;
        Rect safe = Screen.safeArea;
        float top = Screen.height - safe.yMax + 6f;
        float width = Mathf.Min(Screen.width * 0.34f, 340f);
        float x0 = (Screen.width - width) * 0.5f;
        float heading = player.transform.eulerAngles.y;
        Color old = GUI.color;
        GUI.color = new Color(0.01f, 0.03f, 0.04f, 0.45f);
        GUI.DrawTexture(new Rect(x0, top, width, 24f), Texture2D.whiteTexture);
        string[] labels = { "N", "NE", "L", "SE", "S", "SO", "O", "NO" };
        for (int i = 0; i < labels.Length; i++)
        {
            float delta = Mathf.DeltaAngle(heading, i * 45f);
            if (Mathf.Abs(delta) > 55f)
                continue;
            float x = x0 + width * 0.5f + delta / 110f * width;
            GUI.color = i == 0
                ? new Color(1f, 0.45f, 0.30f, 0.95f)
                : new Color(0.90f, 0.94f, 0.96f, 0.9f);
            GUI.Label(new Rect(x - 9f, top, 36f, 24f), labels[i], small);
        }
        GUI.color = new Color(1f, 0.85f, 0.25f, 0.95f);
        GUI.DrawTexture(new Rect(x0 + width * 0.5f - 1f, top + 18f, 2f, 6f),
            Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void DrawBuyMenu()
    {
        if (economy == null) economy = NexusMatchEconomy.Instance;
        bool mobile = Application.isMobilePlatform || Screen.width < 900;
        float width = mobile ? Mathf.Min(Screen.width * 0.76f, 760f) : Mathf.Min(440f, Screen.width * 0.90f);
        float height = mobile ? Mathf.Min(Screen.height * 0.88f, 460f) : Mathf.Min(420f, Screen.height * 0.90f);
        width = Mathf.Max(width, mobile ? Mathf.Min(520f, Screen.width - 24f) : 0f);
        height = Mathf.Max(height, mobile ? Mathf.Min(300f, Screen.height - 20f) : 0f);
        Rect panel = new Rect((Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f, width, height);

        Color previous = GUI.color;
        if (mobile)
        {
            GUI.color = new Color(0.005f, 0.012f, 0.018f, 0.62f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
            NexusVisualTheme.DrawAngularPanel(panel, new Color(0.025f, 0.075f, 0.085f, 0.97f),
                new Color(0.22f, 0.82f, 0.82f, 0.95f), 12f);
        }
        else
        {
            GUI.Box(panel, GUIContent.none);
        }

        GUIStyle titleStyle = new GUIStyle(panelText)
        {
            fontSize = mobile ? Mathf.Clamp(Screen.height / 19, 18, 26) : panelText.fontSize
        };
        GUIStyle creditStyle = new GUIStyle(small)
        {
            fontSize = mobile ? Mathf.Clamp(Screen.height / 30, 13, 18) : small.fontSize,
            fontStyle = FontStyle.Bold
        };
        GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, panel.width - 28f, 36f),
            "ARSENAL / COMPRA", titleStyle);
        int credits = economy != null ? economy.Credits : 0;
        GUI.Label(new Rect(panel.x + 16f, panel.y + 43f, panel.width - 32f, 23f),
            "CREDITOS  $" + credits, creditStyle);

        float gap = mobile ? 10f : 8f;
        float x1 = panel.x + 14f;
        float x2 = panel.x + panel.width * 0.5f + 4f;
        float buttonW = (panel.width - 36f) * 0.5f;
        float buttonH = mobile ? Mathf.Clamp((panel.height - 126f) / 5.2f, 38f, 54f) : 40f;
        GUIStyle buyButtonStyle = new GUIStyle(actionButton)
        {
            fontSize = mobile ? Mathf.Clamp(Screen.height / 27, 14, 21) : actionButton.fontSize,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        float y = panel.y + 70f;

        if (GUI.Button(new Rect(x1, y, buttonW, buttonH), "RIFLE  $500", buyButtonStyle))
            buyNotice = Purchase(economy != null && economy.PurchaseWeapon(0), "RIFLE");
        if (GUI.Button(new Rect(x2, y, buttonW, buttonH), "SNIPER  $1200", buyButtonStyle))
            buyNotice = Purchase(economy != null && economy.PurchaseWeapon(2), "SNIPER");

        y += buttonH + gap;
        if (GUI.Button(new Rect(x1, y, buttonW, buttonH), "SMG  $700", buyButtonStyle))
            buyNotice = Purchase(economy != null && economy.PurchaseWeapon(4), "SMG");
        if (GUI.Button(new Rect(x2, y, buttonW, buttonH), "SHOTGUN  $900", buyButtonStyle))
            buyNotice = Purchase(economy != null && economy.PurchaseWeapon(5), "SHOTGUN");

        y += buttonH + gap;
        if (GUI.Button(new Rect(x1, y, buttonW, buttonH), "COLETE 100+50", buyButtonStyle))
            buyNotice = Purchase(economy != null && economy.PurchaseArmor(), "COLETE");
        if (GUI.Button(new Rect(x2, y, buttonW, buttonH), "MUNICAO  $250", buyButtonStyle))
            buyNotice = Purchase(economy != null && economy.PurchaseAmmo(), "MUNICAO");

        y += buttonH + gap;
        if (GUI.Button(new Rect(x1, y, buttonW, buttonH), "FRAG  $300", buyButtonStyle))
            buyNotice = Purchase(economy != null && economy.PurchaseGrenade(NexusGrenadeType.Frag), "FRAG");
        if (GUI.Button(new Rect(x2, y, buttonW, buttonH), "FLASH  $200", buyButtonStyle))
            buyNotice = Purchase(economy != null && economy.PurchaseGrenade(NexusGrenadeType.Flash), "FLASH");

        y += buttonH + gap;
        if (GUI.Button(new Rect(x1, y, buttonW, buttonH), "SMOKE  $300", buyButtonStyle))
            buyNotice = Purchase(economy != null && economy.PurchaseGrenade(NexusGrenadeType.Smoke), "SMOKE");
        if (GUI.Button(new Rect(x2, y, buttonW, buttonH), "FECHAR", buyButtonStyle))
        {
            showBuyMenu = false;
            buyNotice = "";
            Time.timeScale = 1f;
            Cursor.lockState = Application.isMobilePlatform ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = Application.isMobilePlatform;
        }

        if (!string.IsNullOrEmpty(buyNotice))
            GUI.Label(new Rect(panel.x + 14f, panel.yMax - 24f, panel.width - 28f, 20f), buyNotice, creditStyle);
        GUI.color = previous;
    }

    private static string Purchase(bool success, string item)
    {
        return success ? item + " COMPRADO" : "NAO FOI POSSIVEL COMPRAR " + item;
    }

    private void DrawPauseMenu()
    {
        float width = Mathf.Min(420f, Screen.width * 0.84f);
        float height = 470f;
        Rect panel = new Rect((Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f, width, height);
        GUI.Box(panel, GUIContent.none);
        GUI.Label(new Rect(panel.x + 12f, panel.y + 14f, panel.width - 24f, 40f),
            "PARTIDA PAUSADA", panelText);

        if (GUI.Button(new Rect(panel.x + 24f, panel.y + 70f, panel.width - 48f, 44f),
            "CONTINUAR", actionButton))
        {
            showPause = false;
            Time.timeScale = 1f;
            Cursor.lockState = Application.isMobilePlatform ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = Application.isMobilePlatform;
        }

        float halfButton = (panel.width - 60f) * 0.5f;
        if (GUI.Button(new Rect(panel.x + 24f, panel.y + 126f, halfButton, 42f),
            "MIRA: " + CrosshairNames[crosshairStyle], actionButton))
        {
            crosshairStyle = (crosshairStyle + 1) % CrosshairNames.Length;
            PlayerPrefs.SetInt("NEXUS_CROSSHAIR_STYLE", crosshairStyle);
            PlayerPrefs.Save();
        }
        if (GUI.Button(new Rect(panel.x + 36f + halfButton, panel.y + 126f, halfButton, 42f),
            "COR: " + CrosshairColorNames[crosshairColorIndex], actionButton))
        {
            crosshairColorIndex = (crosshairColorIndex + 1) % CrosshairColors.Length;
            PlayerPrefs.SetInt("NEXUS_CROSSHAIR_COLOR", crosshairColorIndex);
            PlayerPrefs.Save();
        }

        if (GUI.Button(new Rect(panel.x + 24f, panel.y + 178f, panel.width - 48f, 42f),
            "SKIN ARMA: " + (weaponSystem != null ? NexusWeaponSystem.CurrentSkinName : "PADRAO"), actionButton))
        {
            NexusWeaponSystem.CycleSkin();
        }

        GUI.Label(new Rect(panel.x + 24f, panel.y + 226f, panel.width - 48f, 22f),
            "BOTAO E HUD  /  AJUSTE RAPIDO", small);
        NexusMobileControls.DrawSizeControls(
            new Rect(panel.x + 24f, panel.y + 252f, panel.width - 48f, 40f));

        if (GUI.Button(new Rect(panel.x + 24f, panel.y + 306f, panel.width - 48f, 44f),
            "VOLTAR AO LOBBY", actionButton))
        {
            showPause = false;
            Time.timeScale = 1f;
            if (NexusLobbyUI.Instance != null)
                NexusLobbyUI.Instance.ReturnToLobby();
        }
    }
}

