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
    private static int playerKillStreak;
    private static float lastPlayerKillAt;

    private NexusPlayerHealth health;
    private FPSWeapon weapon;
    private NexusWeaponSystem weaponSystem;
    private NexusGrenadeSystem grenades;
    private NexusMatchEconomy economy;
    private NexusDeathmatchManager match;
    private NexusSquadMatchController squadMode;
    private NexusBotAI[] cachedBots = new NexusBotAI[0];
    private NexusSquadMatchController cachedSquadMode;
    private float botCacheAt;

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
            string callout = playerKillStreak >= 5 ? "PENTA KILL" :
                (playerKillStreak == 4 ? "QUADRA KILL" :
                (playerKillStreak == 3 ? "TRIPLE KILL" :
                (playerKillStreak == 2 ? "DOUBLE KILL" : "FIRST KILL")));
            ShowBanner(callout, 1.65f);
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
        bannerUntil = Time.unscaledTime + duration;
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

        themeTitle = NexusVisualTheme.Label(Mathf.Clamp(Screen.height / 42, 14, 24),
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
            Rect shopRect = new Rect(Screen.width - 108f, 8f, 46f, 34f);
            if (GUI.Button(shopRect, "$", actionButton))
            {
                showBuyMenu = true;
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (GUI.Button(new Rect(Screen.width - 54f, 8f, 46f, 34f), "||", actionButton))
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
        DrawBanner();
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
        float w = Screen.width;
        float h = Screen.height;
        float pad = Mathf.Clamp(w * 0.025f, 10f, 20f);

        // Compact score/timer chip at the very top centre.
        NexusDeathmatchManager dm = NexusDeathmatchManager.Instance;
        NexusSquadMatchController squad = cachedSquadMode;
        string top = "";
        if (dm != null && dm.IsRunning)
        {
            int s = Mathf.CeilToInt(dm.TimeLeft);
            top = (s / 60).ToString("00") + ":" + (s % 60).ToString("00") +
                  "   " + dm.PlayerScore + ":" + dm.EnemyScore;
        }
        else if (squad != null && squad.IsActive)
        {
            top = "SQUAD  " + squad.AliveEnemies + " INIMIGOS";
        }
        if (!string.IsNullOrEmpty(top))
        {
            float chipW = Mathf.Clamp(w * 0.30f * NexusMobileControls.HudScale, 100f, 250f);
            Rect chip = new Rect((w - chipW) * 0.5f, 6f, chipW, 30f);
            Color old = GUI.color;
            GUI.color = new Color(0.02f, 0.03f, 0.04f, 0.62f);
            GUI.DrawTexture(chip, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(chip, top, themeTitle);
        }

        // Health: slim bar, bottom-left above the joystick.
        if (health != null && !health.IsDead)
        {
            float barW = Mathf.Clamp(w * 0.24f * NexusMobileControls.HudScale, 80f, 210f);
            float barH = 9f;
            Rect bar = new Rect(pad, h - 42f, barW, barH);
            GUI.DrawTexture(bar, Texture2D.blackTexture);
            float ratio = Mathf.Clamp01(health.CurrentHealth / (float)health.MaxHealth);
            Color old = GUI.color;
            GUI.color = ratio > 0.35f ? new Color(0.12f, 0.83f, 0.48f, 1f) : new Color(0.94f, 0.22f, 0.18f, 1f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * ratio, bar.height), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(bar.x, bar.y - 16f, bar.width, 16f),
                "VIDA " + health.CurrentHealth, themeTiny);
        }

        // Ammo: compact number, bottom-right above the fire button.
        if (weapon != null)
        {
            float ammoW = Mathf.Clamp(w * 0.18f * NexusMobileControls.HudScale, 70f, 180f);
            Rect ammo = new Rect(w - ammoW - pad, h - 44f, ammoW, 26f);
            string text = weapon.IsReloading ? "RECARREGANDO" : weapon.ammo + " / " + weapon.reserveAmmo;
            GUI.Label(ammo, text, themeSmall);
        }

        DrawCrosshair();
        DrawBanner();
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
        float w = Screen.width;
        float h = Screen.height;
        Rect rect = NexusHUDLayout.GetRect("score");
        float minScoreWidth = Screen.width * 0.30f;
        if (rect.width < minScoreWidth)
        {
            float center = rect.center.x;
            rect.width = minScoreWidth;
            rect.x = Mathf.Clamp(center - rect.width * 0.5f, 0f, Screen.width - rect.width);
        }
        rect.height = Mathf.Max(rect.height, Screen.height * 0.11f);

        NexusNetClient net = NexusNetClient.Instance;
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

        int seconds = Mathf.CeilToInt(match.TimeLeft);
        string time = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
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

        Rect rect = MobilePanel(NexusHUDLayout.GetRect("health"));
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

        Rect rect = MobilePanel(NexusHUDLayout.GetRect("ammo"));
        NexusVisualTheme.DrawAngularPanel(rect, NexusVisualTheme.Ink, NexusVisualTheme.Yellow, 10f);
        if (weaponSystem != null && weaponSystem.IsMelee)
        {
            GUI.Label(new Rect(rect.x + 8f, rect.y + 1f, rect.width - 16f, rect.height * 0.40f), "FACA", themeSmall);
            GUI.Label(new Rect(rect.x + 6f, rect.y + rect.height * 0.36f,
                rect.width - 12f, rect.height * 0.55f), "ATAQUE CORPO A CORPO", label);
            return;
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
        Rect rect = NexusHUDLayout.GetRect("crosshair");
        float cx = rect.center.x;
        float cy = rect.center.y;
        float gap = Mathf.Clamp(5f + spread, 5f, 23f);
        float len = Mathf.Clamp(rect.width * 0.18f, 7f, 14f);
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
        if (rect.width < 60f || rect.height < 60f)
            return;

        Color old = GUI.color;
        NexusVisualTheme.DrawAngularPanel(rect, new Color(0.02f, 0.06f, 0.08f, 0.80f),
            NexusVisualTheme.Yellow, 8f);

        float radius = 38f;
        Vector2 center = rect.center;
        Vector2 half = new Vector2(rect.width * 0.5f, rect.height * 0.5f);

        if (Time.unscaledTime - botCacheAt > 1f || cachedBots == null)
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
                Vector3 local = inverse * (bot.transform.position - origin);
                if (new Vector2(local.x, local.z).sqrMagnitude > radius * radius)
                    continue;
                Vector2 point = center + new Vector2(local.x, local.z) / radius * half * 0.88f;
                GUI.color = new Color(1f, 0.30f, 0.24f, 0.95f);
                GUI.DrawTexture(new Rect(point.x - 3f, point.y - 3f, 6f, 6f), Texture2D.whiteTexture);
            }
        }

        GUI.color = new Color(0.35f, 1f, 0.88f, 1f);
        GUI.DrawTexture(new Rect(center.x - 4f, center.y - 4f, 8f, 8f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(center.x - 1f, center.y - 12f, 2f, 9f), Texture2D.whiteTexture);
        GUI.color = old;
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
            GUI.Box(new Rect(rect.x, y, rect.width, rowHeight), GUIContent.none);
            GUI.Label(new Rect(rect.x + 4f, y, rect.width - 8f, rowHeight), line, small);
            GUI.color = old;
            y += rowHeight;
            if (y > rect.yMax - rowHeight)
                break;
        }
    }

    private void DrawBanner()
    {
        if (Time.unscaledTime < bannerUntil)
            GUI.Label(new Rect(0f, Screen.height * 0.27f, Screen.width, 64f), bannerText, banner);
    }

    private void DrawBuyMenu()
    {
        if (economy == null) economy = NexusMatchEconomy.Instance;
        float width = Mathf.Min(440f, Screen.width * 0.90f);
        float height = Mathf.Min(420f, Screen.height * 0.90f);
        Rect panel = new Rect((Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f, width, height);
        GUI.Box(panel, GUIContent.none);
        GUI.Label(new Rect(panel.x + 14f, panel.y + 12f, panel.width - 28f, 38f),
            "ARSENAL / COMPRA", panelText);
        int credits = economy != null ? economy.Credits : 0;
        GUI.Label(new Rect(panel.x + 16f, panel.y + 49f, panel.width - 32f, 24f),
            "CREDITOS  $" + credits, small);

        float gap = 8f;
        float x1 = panel.x + 14f;
        float x2 = panel.x + panel.width * 0.5f + 4f;
        float buttonW = (panel.width - 36f) * 0.5f;
        float buttonH = 44f;
        float y = panel.y + 82f;

        // Weapons first - the core CS/Standoff buy decision.
        if (GUI.Button(new Rect(x1, y, buttonW, buttonH), "RIFLE  $500", actionButton))
            buyNotice = Purchase(economy != null && economy.PurchaseWeapon(0), "RIFLE");
        if (GUI.Button(new Rect(x2, y, buttonW, buttonH), "SNIPER  $1200", actionButton))
            buyNotice = Purchase(economy != null && economy.PurchaseWeapon(2), "SNIPER");

        y += buttonH + gap;
        if (GUI.Button(new Rect(x1, y, buttonW, buttonH), "COLETE  $650", actionButton))
            buyNotice = Purchase(economy != null && economy.PurchaseArmor(), "COLETE");
        if (GUI.Button(new Rect(x2, y, buttonW, buttonH), "MUNICAO  $250", actionButton))
            buyNotice = Purchase(economy != null && economy.PurchaseAmmo(), "MUNICAO");

        y += buttonH + gap;
        if (GUI.Button(new Rect(x1, y, buttonW, buttonH), "FRAG  $300", actionButton))
            buyNotice = Purchase(economy != null && economy.PurchaseGrenade(NexusGrenadeType.Frag), "FRAG");
        if (GUI.Button(new Rect(x2, y, buttonW, buttonH), "FLASH  $200", actionButton))
            buyNotice = Purchase(economy != null && economy.PurchaseGrenade(NexusGrenadeType.Flash), "FLASH");

        y += buttonH + gap;
        if (GUI.Button(new Rect(x1, y, buttonW, buttonH), "SMOKE  $300", actionButton))
            buyNotice = Purchase(economy != null && economy.PurchaseGrenade(NexusGrenadeType.Smoke), "SMOKE");
        if (GUI.Button(new Rect(x2, y, buttonW, buttonH), "FECHAR", actionButton))
        {
            showBuyMenu = false;
            buyNotice = "";
            Time.timeScale = 1f;
            Cursor.lockState = Application.isMobilePlatform ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = Application.isMobilePlatform;
        }

        if (!string.IsNullOrEmpty(buyNotice))
            GUI.Label(new Rect(panel.x + 14f, panel.yMax - 24f, panel.width - 28f, 20f), buyNotice, small);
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

