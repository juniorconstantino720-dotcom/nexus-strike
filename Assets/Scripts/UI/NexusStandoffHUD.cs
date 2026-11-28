using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Standoff-style in-game HUD: health, ammo, dynamic crosshair, hitmarker, killfeed,
/// round timer/score and banners. Draws with IMGUI so it works on desktop and touch.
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
    private float spread;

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
        while (Feed.Count > 5) Feed.RemoveAt(Feed.Count - 1);
    }

    public static void AddKillMarker(bool headshot)
    {
        hitMarkerUntil = Time.unscaledTime + (headshot ? 0.22f : 0.12f);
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
        if (weapon != null) weapon.HitConfirmed += () => spread = Mathf.Min(18f, spread + 6f);
    }

    private void Update()
    {
        spread = Mathf.MoveTowards(spread, 0f, 28f * Time.deltaTime);
    }

    private void EnsureStyles()
    {
        if (label != null) return;
        label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(15, Screen.height / 44), normal = { textColor = Color.white } };
        small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(11, Screen.height / 68), normal = { textColor = new Color(1f, 1f, 1f, 0.78f) } };
        bold = new GUIStyle(label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        banner = new GUIStyle(bold) { fontSize = Mathf.Max(30, Screen.height / 20), normal = { textColor = new Color(1f, 0.84f, 0.25f) } };
    }

    private void OnGUI()
    {
        EnsureStyles();
        float w = Screen.width;
        float h = Screen.height;
        float unit = Mathf.Min(w, h);

        if (squadMode != null)
        {
            float buttonWidth = Mathf.Clamp(w * 0.28f, 154f, 220f);
            Rect modeRect = new Rect(14f, 14f, buttonWidth, 42f);
            string modeLabel = squadMode.IsActive ? "ENCERRAR SQUAD" : "SQUAD VS BOTS";
            if (GUI.Button(modeRect, modeLabel))
            {
                if (squadMode.IsActive) squadMode.EndMatch();
                else squadMode.StartMatch();
            }
        }

        // Squad status takes priority while the cooperative mode is active.
        if (squadMode != null && squadMode.IsActive)
        {
            GUI.Label(new Rect(w * 0.5f - 180f, 12f, 360f, 30f), "SQUAD VS BOTS", bold);
            string squadStatus = "ALIADOS  " + squadMode.AliveAllies +
                                 "       |       INIMIGOS  " + squadMode.AliveEnemies;
            GUI.Label(new Rect(w * 0.5f - 190f, 42f, 380f, 24f), squadStatus, bold);
        }

        // Top-center deathmatch scoreboard is hidden while Squad vs Bots is active.
        if ((squadMode == null || !squadMode.IsActive) && match != null && match.IsRunning)
        {
            string score = match.PlayerScore + "   :   " + match.EnemyScore;
            int seconds = Mathf.CeilToInt(match.TimeLeft);
            string time = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            GUI.Label(new Rect(w * 0.5f - 140f, 12f, 280f, 30f), time, bold);
            GUI.Label(new Rect(w * 0.5f - 140f, 38f, 280f, 30f), score, bold);
            GUI.Label(new Rect(w * 0.5f - 140f, 64f, 140f, 22f), "VOCÊ", new GUIStyle(small) { alignment = TextAnchor.MiddleRight });
            GUI.Label(new Rect(w * 0.5f + 4f, 64f, 140f, 22f), "BOTS", small);
        }

        // Health (bottom-left)
        if (health != null)
        {
            float bw = Mathf.Min(260f, w * 0.34f);
            float bh = Mathf.Max(14f, unit * 0.035f);
            float x = 18f;
            float y = h - bh - 22f;
            GUI.Box(new Rect(x, y, bw, bh), GUIContent.none);
            float ratio = Mathf.Clamp01(health.CurrentHealth / (float)health.MaxHealth);
            Color previous = GUI.color;
            GUI.color = ratio > 0.35f ? new Color(0.15f, 0.82f, 0.32f) : new Color(0.92f, 0.22f, 0.16f);
            GUI.DrawTexture(new Rect(x + 2f, y + 2f, (bw - 4f) * ratio, bh - 4f), Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(x + 6f, y - 22f, bw, 22f), "VIDA  " + health.CurrentHealth, label);
        }

        // Ammo and weapon (bottom-right)
        if (weapon != null)
        {
            float bw = Mathf.Min(220f, w * 0.28f);
            float x = w - bw - 18f;
            float y = h - 30f;
            string name = weaponSystem != null ? weaponSystem.CurrentName : weapon.displayName;
            string ammoText = weapon.ammo + " / " + weapon.magazineSize;
            GUI.Label(new Rect(x, y - 26f, bw, 26f), name, new GUIStyle(small) { alignment = TextAnchor.MiddleRight });
            GUI.Label(new Rect(x, y, bw, 30f), ammoText, new GUIStyle(label) { alignment = TextAnchor.MiddleRight });
        }

        // Crosshair + hitmarker
        float cx = w * 0.5f;
        float cy = h * 0.5f;
        float gap = 6f + spread;
        float len = 7f;
        Color old = GUI.color;
        GUI.color = new Color(0.2f, 0.95f, 0.85f, 0.85f);
        GUI.DrawTexture(new Rect(cx - gap - len, cy - 1f, len, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx + gap, cy - 1f, len, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1f, cy - gap - len, 2f, len), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1f, cy + gap, 2f, len), Texture2D.whiteTexture);
        GUI.color = Color.white;
        DrawTexture(new Rect(cx, cy, 2f, 2f));
        if (Time.unscaledTime < hitMarkerUntil)
        {
            GUI.color = Color.white;
            for (int i = -1; i <= 1; i += 2)
            {
                DrawTexture(new Rect(cx + i * 6f - 4f, cy - 4f, 8f, 2f));
                DrawTexture(new Rect(cx + i * 6f - 4f, cy + 2f, 8f, 2f));
                DrawTexture(new Rect(cx - 4f, cy + i * 6f - 4f, 2f, 8f));
                DrawTexture(new Rect(cx + 2f, cy + i * 6f - 4f, 2f, 8f));
            }
        }
        GUI.color = old;

        // Killfeed
        float fy = 18f;
        for (int i = Feed.Count - 1; i >= 0; i--)
        {
            FeedEntry e = Feed[i];
            float age = Time.unscaledTime - e.created;
            if (age > 5f) continue;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((5f - age) * 1.5f));
            string line = e.headshot ? e.killer + "  ✦  " + e.victim : e.killer + "  ›  " + e.victim;
            if (!string.IsNullOrEmpty(e.weapon)) line += "  [" + e.weapon + "]";
            GUI.Label(new Rect(w - 330f, fy, 312f, 22f), line, new GUIStyle(small) { alignment = TextAnchor.MiddleRight });
            fy += 22f;
        }
        GUI.color = Color.white;

        // Banner
        if (Time.unscaledTime < bannerUntil)
            GUI.Label(new Rect(0f, h * 0.28f, w, 60f), bannerText, banner);

        // Match ended controls
        if (match != null && !match.IsRunning)
        {
            if (GUI.Button(new Rect(cx - 90f, h * 0.5f + 60f, 180f, 44f), "JOGAR DE NOVO"))
                match.Restart();
        }
    }

    private static void DrawTexture(Rect rect)
    {
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }
}
