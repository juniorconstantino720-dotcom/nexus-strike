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

    private static readonly List<FeedEntry> Feed = new List<FeedEntry>();
    private static float hitMarkerUntil;
    private static string bannerText = "";
    private static float bannerUntil;

    private NexusPlayerHealth health;
    private FPSWeapon weapon;
    private NexusWeaponSystem weaponSystem;
    private NexusDeathmatchManager match;
    private NexusSquadMatchController squadMode;

    private GUIStyle label;
    private GUIStyle small;
    private GUIStyle bold;
    private GUIStyle banner;
    private GUIStyle panelText;
    private GUIStyle actionButton;
    private float spread;
    private bool showPause;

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
    }

    public static void AddKillMarker(bool headshot)
    {
        hitMarkerUntil = Time.unscaledTime + (headshot ? 0.24f : 0.14f);
    }

    public static void ClearFeed()
    {
        Feed.Clear();
    }

    public static void ShowBanner(string text, float duration)
    {
        bannerText = text;
        bannerUntil = Time.unscaledTime + duration;
    }

    private void Start()
    {
        health = FindObjectOfType<NexusPlayerHealth>();
        weapon = FindObjectOfType<FPSWeapon>();
        weaponSystem = FindObjectOfType<NexusWeaponSystem>();
        match = NexusDeathmatchManager.Instance;
        squadMode = FindObjectOfType<NexusSquadMatchController>();
        if (weapon != null)
            weapon.HitConfirmed += OnHitConfirmed;
    }

    private void OnDestroy()
    {
        if (weapon != null)
            weapon.HitConfirmed -= OnHitConfirmed;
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
        banner.normal.textColor = new Color(0.32f, 0.96f, 0.85f);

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

        if (GUI.Button(new Rect(14f, 14f, 88f, 38f), "MENU", actionButton))
        {
            showPause = true;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (showPause)
        {
            DrawPauseMenu();
            return;
        }

        DrawScoreboard();
        DrawHealth();
        DrawAmmo();
        DrawCrosshair();
        DrawKillfeed();
        DrawBanner();
        NexusMobileControls.DrawControls();
    }

    private void DrawScoreboard()
    {
        float w = Screen.width;
        float h = Screen.height;
        Rect rect = NexusHUDLayout.GetRect("score");

        if (squadMode != null && squadMode.IsActive)
        {
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x, rect.y + 1f, rect.width, rect.height * 0.42f),
                "SQUAD VS BOTS", bold);
            GUI.Label(new Rect(rect.x, rect.y + rect.height * 0.43f, rect.width, rect.height * 0.52f),
                squadMode.AliveAllies + " ALIADOS  /  " + squadMode.AliveEnemies + " INIMIGOS", small);
            return;
        }

        if (match == null || !match.IsRunning)
            return;

        int seconds = Mathf.CeilToInt(match.TimeLeft);
        string time = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        GUI.Box(rect, GUIContent.none);
        GUI.Label(new Rect(rect.x, rect.y, rect.width, rect.height * 0.48f), time, bold);
        GUI.Label(new Rect(rect.x, rect.y + rect.height * 0.47f, rect.width, rect.height * 0.5f),
            match.PlayerScore + "  :  " + match.EnemyScore, bold);
    }

    private void DrawHealth()
    {
        if (health == null)
            return;

        Rect rect = NexusHUDLayout.GetRect("health");
        GUI.Box(rect, GUIContent.none);
        GUI.Label(new Rect(rect.x + 6f, rect.y + 1f, rect.width - 12f, rect.height * 0.38f),
            "VIDA  " + health.CurrentHealth + " / " + health.MaxHealth, label);

        Rect bar = new Rect(rect.x + 7f, rect.y + rect.height * 0.52f,
            Mathf.Max(1f, rect.width - 14f), Mathf.Max(8f, rect.height * 0.22f));
        GUI.DrawTexture(bar, Texture2D.blackTexture);
        float ratio = Mathf.Clamp01(health.CurrentHealth / (float)health.MaxHealth);
        Color previous = GUI.color;
        GUI.color = ratio > 0.35f
            ? new Color(0.12f, 0.83f, 0.48f, 1f)
            : new Color(0.94f, 0.22f, 0.18f, 1f);
        GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * ratio, bar.height), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void DrawAmmo()
    {
        if (weapon == null)
            return;

        Rect rect = NexusHUDLayout.GetRect("ammo");
        GUI.Box(rect, GUIContent.none);
        string name = weaponSystem != null ? weaponSystem.CurrentName : weapon.displayName;
        GUI.Label(new Rect(rect.x + 6f, rect.y + 1f, rect.width - 12f, rect.height * 0.40f),
            name, small);
        string ammoText = weapon.ammo + "  /  " + weapon.magazineSize;
        if (weapon.IsReloading)
            ammoText += "   RECARREGANDO";
        GUI.Label(new Rect(rect.x + 6f, rect.y + rect.height * 0.36f,
            rect.width - 12f, rect.height * 0.55f), ammoText, label);
    }

    private void DrawCrosshair()
    {
        Rect rect = NexusHUDLayout.GetRect("crosshair");
        float cx = rect.center.x;
        float cy = rect.center.y;
        float gap = Mathf.Clamp(5f + spread, 5f, 23f);
        float len = Mathf.Clamp(rect.width * 0.18f, 7f, 14f);
        Color old = GUI.color;
        GUI.color = new Color(0.42f, 1f, 0.90f, 0.94f);
        GUI.DrawTexture(new Rect(cx - gap - len, cy - 1f, len, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx + gap, cy - 1f, len, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1f, cy - gap - len, 2f, len), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1f, cy + gap, 2f, len), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), Texture2D.whiteTexture);

        if (Time.unscaledTime < hitMarkerUntil)
        {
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

    private void DrawPauseMenu()
    {
        float width = Mathf.Min(420f, Screen.width * 0.84f);
        float height = 250f;
        Rect panel = new Rect((Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f, width, height);
        GUI.Box(panel, GUIContent.none);
        GUI.Label(new Rect(panel.x + 12f, panel.y + 18f, panel.width - 24f, 44f),
            "PARTIDA PAUSADA", panelText);

        if (GUI.Button(new Rect(panel.x + 24f, panel.y + 88f, panel.width - 48f, 48f),
            "CONTINUAR", actionButton))
        {
            showPause = false;
            Time.timeScale = 1f;
            Cursor.lockState = Application.isMobilePlatform ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = Application.isMobilePlatform;
        }

        if (GUI.Button(new Rect(panel.x + 24f, panel.y + 150f, panel.width - 48f, 48f),
            "VOLTAR AO LOBBY", actionButton))
        {
            showPause = false;
            Time.timeScale = 1f;
            if (NexusLobbyUI.Instance != null)
                NexusLobbyUI.Instance.ReturnToLobby();
        }
    }
}
