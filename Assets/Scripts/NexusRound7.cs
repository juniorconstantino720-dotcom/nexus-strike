using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Round 7 (playlist "Criando um Jogo FPS do ZERO com IA" / Mira Bamba):
/// lightweight procedural layer on top of the existing systems —
/// floating damage numbers with body region, player flash blindness with
/// eye icon, 5-kill finisher glow and the training range controller.
/// No render textures, no per-frame scene scans (cached at low frequency),
/// so it stays cheap on iPhone/Android.
/// </summary>
public static class NexusRound7
{
    public static bool IsTraining =>
        PlayerPrefs.GetString("NEXUS_MODE", "") == "training";

    internal struct DamagePopup
    {
        public Vector3 world;
        public int amount;
        public string region;
        public bool headshot;
        public bool wallbang;
        public float born;
    }

    internal static readonly List<DamagePopup> Popups = new List<DamagePopup>(24);
    internal static float FlashUntil;
    internal static float FlashStarted;
    internal static float FlashDuration = 1f;
    internal static float FinisherUntil;

    public static void DamageNumber(Vector3 world, int amount, string region,
        bool headshot, bool wallbang = false)
    {
        if (amount <= 0) return;
        if (Popups.Count >= 24) Popups.RemoveAt(0);
        Popups.Add(new DamagePopup
        {
            world = world + Vector3.up * 0.15f,
            amount = amount,
            region = region,
            headshot = headshot,
            wallbang = wallbang,
            born = Time.unscaledTime
        });
    }

    /// <summary>Blinds the local player (own flash included, CS-style).</summary>
    public static void FlashPlayer(float duration)
    {
        duration = Mathf.Clamp(duration, 0.2f, 4f);
        float until = Time.unscaledTime + duration;
        if (until <= FlashUntil) return;
        FlashStarted = Time.unscaledTime;
        FlashDuration = duration;
        FlashUntil = until;
    }

    public static bool IsPlayerFlashed => Time.unscaledTime < FlashUntil;

    public static void Finisher()
    {
        FinisherUntil = Time.unscaledTime + 1.4f;
    }
}

[DisallowMultipleComponent]
public sealed class NexusRound7Overlay : MonoBehaviour
{
    private GUIStyle popupStyle;
    private GUIStyle smallStyle;
    private GUIStyle buttonStyle;
    private Camera cachedCamera;
    private float cameraCacheAt;

    // Training range state.
    private bool botsShoot;
    private bool botsMove = true;
    private float nextTrainingTick;
    private Transform[] spawnMarkers;
    private readonly List<NexusBotAI> trainingBots = new List<NexusBotAI>();
    private readonly Dictionary<NexusBotAI, float> reviveAt =
        new Dictionary<NexusBotAI, float>();

    private void Update()
    {
        if (NexusRound7.IsTraining)
            UpdateTraining();
        else if (NexusBotAI.HoldFire || NexusBotAI.FreezeMovement)
        {
            NexusBotAI.HoldFire = false;
            NexusBotAI.FreezeMovement = false;
        }
    }

    private void UpdateTraining()
    {
        NexusBotAI.HoldFire = !botsShoot;
        NexusBotAI.FreezeMovement = !botsMove;
        if (Time.unscaledTime < nextTrainingTick) return;
        nextTrainingTick = Time.unscaledTime + 0.5f;

        NexusDeathmatchManager match = NexusDeathmatchManager.Instance;
        if (match == null || !match.IsRunning) return;

        // Infinite ammo + grenades in training.
        FPSWeapon weapon = FindObjectOfType<FPSWeapon>();
        if (weapon != null && weapon.enabled)
        {
            weapon.reserveAmmo = 999;
            if (weapon.ammo <= 0) weapon.ammo = weapon.magazineSize;
        }
        NexusGrenadeSystem grenades = NexusGrenadeSystem.Instance;
        if (grenades != null)
        {
            grenades.AddGrenade(NexusGrenadeType.Frag, 1);
            grenades.AddGrenade(NexusGrenadeType.Flash, 1);
            grenades.AddGrenade(NexusGrenadeType.Smoke, 1);
        }

        // Respawn training targets ~2s after they drop.
        trainingBots.Clear();
        trainingBots.AddRange(FindObjectsByType<NexusBotAI>(
            FindObjectsInactive.Include, FindObjectsSortMode.None));
        for (int i = 0; i < trainingBots.Count; i++)
        {
            NexusBotAI bot = trainingBots[i];
            if (bot == null) continue;
            FPSDamageable damageable = bot.GetComponent<FPSDamageable>();
            bool down = !bot.gameObject.activeInHierarchy ||
                        (damageable != null && damageable.health <= 0);
            if (!down)
            {
                reviveAt.Remove(bot);
                continue;
            }
            float at;
            if (!reviveAt.TryGetValue(bot, out at))
            {
                reviveAt[bot] = Time.unscaledTime + 2f;
                continue;
            }
            if (Time.unscaledTime < at) continue;
            reviveAt.Remove(bot);
            Vector3 spot = TrainingSpawnSpot(i);
            bot.transform.position = spot;
            // 358: revive sempre em pe (yaw apenas), sem herdar
            // pitch/roll de morte/animacao (verde deitado 357).
            bot.transform.rotation = Quaternion.Euler(
                0f, bot.transform.eulerAngles.y, 0f);
            if (damageable != null) damageable.health = 100;
            bot.gameObject.SetActive(true);
        }
    }

    private Vector3 TrainingSpawnSpot(int index)
    {
        if (spawnMarkers == null)
        {
            List<Transform> found = new List<Transform>();
            Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                if (all[i].name.StartsWith("Bot_Spawn_")) found.Add(all[i]);
            spawnMarkers = found.ToArray();
        }
        if (spawnMarkers.Length > 0)
            return spawnMarkers[index % spawnMarkers.Length].position + Vector3.up * 0.2f;
        FPSPlayerController player = FindObjectOfType<FPSPlayerController>();
        return player != null
            ? player.transform.position + player.transform.forward * 12f + Vector3.up * 0.2f
            : Vector3.up;
    }

    private void EnsureStyles()
    {
        if (popupStyle != null) return;
        popupStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Clamp(Screen.height / 34, 16, 28),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        smallStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Clamp(Screen.height / 62, 11, 16),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.Clamp(Screen.height / 58, 12, 17),
            fontStyle = FontStyle.Bold
        };
    }

    private bool trainingPanelOpen; // 337: oculto por padrao

    private void OnGUI()
    {
        // 337: feedback de partida so em Partida (estado unico) - nada de
        // dica/painel vazando no login/lobby.
        if (NexusBootstrap.Current != NexusScreenState.Match)
            return;
        EnsureStyles();

        DrawDamagePopups();
        DrawFlash();
        DrawFinisher();
        if (NexusRound7.IsTraining)
        {
            Rect safe = Screen.safeArea;
            float safeTop = Screen.height - safe.yMax;
            if (GUI.Button(new Rect(safe.x + 10f, safeTop + 56f, 92f, 36f),
                    trainingPanelOpen ? "FECHAR" : "TREINO", buttonStyle))
                trainingPanelOpen = !trainingPanelOpen;
            if (trainingPanelOpen)
                DrawTrainingPanel();
        }
        DrawQuickSwitchButton();
    }

    private void DrawQuickSwitchButton()
    {
        NexusDeathmatchManager match = NexusDeathmatchManager.Instance;
        NexusSquadMatchController squad = FindObjectOfType<NexusSquadMatchController>();
        bool inMatch = (match != null && match.IsRunning) ||
                       (squad != null && squad.IsActive) || NexusRound7.IsTraining;
        if (!inMatch || !Application.isMobilePlatform) return;
        float w = Mathf.Clamp(Screen.width * 0.11f, 64f, 110f);
        Rect rect = new Rect(10f, Screen.height * 0.46f, w, 40f);
        if (GUI.Button(rect, "TROCA", buttonStyle))
        {
            NexusWeaponSystem system = FindObjectOfType<NexusWeaponSystem>();
            if (system != null) system.QuickSwitch();
        }
    }

    private void DrawTrainingPanel()
    {
        NexusDeathmatchManager match = NexusDeathmatchManager.Instance;
        if (match == null || !match.IsRunning) return;
        // Round 9 (prints): panel was clipped at the right edge / under the
        // fire button. Anchor inside the safe area, top-right, narrower.
        Rect safe = Screen.safeArea;
        float safeTop = Screen.height - safe.yMax;
        float w = Mathf.Clamp(Screen.width * 0.26f, 170f, 260f);
        Rect panel = new Rect(safe.xMax - w - 12f, safeTop + 56f, w, 132f);
        // 339: fundo translucido proprio, sem caixa padrao arredondada.
        Color oldPanel = GUI.color;
        GUI.color = new Color(0.01f, 0.03f, 0.04f, 0.72f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = oldPanel;
        GUI.Label(new Rect(panel.x, panel.y + 2f, w, 22f),
            "TREINO - MUNICAO INFINITA", smallStyle);
        float bw = (w - 18f) * 0.5f;
        if (GUI.Button(new Rect(panel.x + 6f, panel.y + 28f, bw, 40f),
                "TIRO: " + (botsShoot ? "ON" : "OFF"), buttonStyle))
            botsShoot = !botsShoot;
        if (GUI.Button(new Rect(panel.x + 12f + bw, panel.y + 28f, bw, 40f),
                "MOVER: " + (botsMove ? "ON" : "OFF"), buttonStyle))
            botsMove = !botsMove;
        if (GUI.Button(new Rect(panel.x + 6f, panel.y + 76f, w - 12f, 40f),
                "RESPAWN ALVOS", buttonStyle))
        {
            reviveAt.Clear();
            NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < bots.Length; i++)
            {
                if (bots[i] == null) continue;
                FPSDamageable d = bots[i].GetComponent<FPSDamageable>();
                bots[i].transform.position = TrainingSpawnSpot(i);
                if (d != null) d.health = 100;
                bots[i].gameObject.SetActive(true);
            }
        }
    }

    private void DrawDamagePopups()
    {
        if (NexusRound7.Popups.Count == 0) return;
        if (cachedCamera == null || Time.unscaledTime - cameraCacheAt > 1f)
        {
            cachedCamera = Camera.main;
            cameraCacheAt = Time.unscaledTime;
        }
        if (cachedCamera == null) return;

        float now = Time.unscaledTime;
        for (int i = NexusRound7.Popups.Count - 1; i >= 0; i--)
        {
            NexusRound7.DamagePopup popup = NexusRound7.Popups[i];
            float age = now - popup.born;
            if (age > 0.85f)
            {
                NexusRound7.Popups.RemoveAt(i);
                continue;
            }
            Vector3 rise = Vector3.up * (age * 0.9f);
            Vector3 screen = cachedCamera.WorldToScreenPoint(popup.world + rise);
            if (screen.z <= 0f) continue;
            float alpha = 1f - age / 0.85f;
            Color old = GUI.color;
            GUI.color = popup.headshot
                ? new Color(1f, 0.35f, 0.25f, alpha)
                : new Color(1f, 0.92f, 0.55f, alpha);
            string text = popup.amount.ToString();
            if (!string.IsNullOrEmpty(popup.region))
                text += " " + popup.region;
            if (popup.wallbang) text += " [WB]";
            Rect rect = new Rect(screen.x - 70f, Screen.height - screen.y - 16f, 140f, 32f);
            GUI.Label(rect, text, popupStyle);
            GUI.color = old;
        }
    }

    private void DrawFlash()
    {
        float now = Time.unscaledTime;
        if (now >= NexusRound7.FlashUntil) return;
        float remaining = NexusRound7.FlashUntil - now;
        float alpha = Mathf.Clamp01(remaining / Mathf.Max(0.2f, NexusRound7.FlashDuration));
        alpha = Mathf.Min(1f, alpha * 1.6f);
        Color old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
            Texture2D.whiteTexture);

        // Eye icon: procedural outline + pupil, readable through the white.
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.42f;
        float eyeW = Mathf.Clamp(Screen.width * 0.16f, 90f, 180f);
        float eyeH = eyeW * 0.45f;
        GUI.color = new Color(0.08f, 0.10f, 0.12f, Mathf.Clamp01(alpha + 0.25f));
        int steps = 24;
        for (int i = 0; i < steps; i++)
        {
            float t0 = i / (float)steps * Mathf.PI * 2f;
            float t1 = (i + 1) / (float)steps * Mathf.PI * 2f;
            Vector2 a = new Vector2(cx + Mathf.Cos(t0) * eyeW * 0.5f,
                cy + Mathf.Sin(t0) * eyeH * 0.5f);
            Vector2 b = new Vector2(cx + Mathf.Cos(t1) * eyeW * 0.5f,
                cy + Mathf.Sin(t1) * eyeH * 0.5f);
            DrawLine(a, b, 4f);
        }
        float pupil = eyeH * 0.34f;
        GUI.DrawTexture(new Rect(cx - pupil * 0.5f, cy - pupil * 0.5f, pupil, pupil),
            Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void DrawFinisher()
    {
        float now = Time.unscaledTime;
        if (now >= NexusRound7.FinisherUntil) return;
        float alpha = Mathf.Clamp01((NexusRound7.FinisherUntil - now) / 1.4f) * 0.55f;
        Color old = GUI.color;
        GUI.color = new Color(1f, 0.72f, 0.15f, alpha);
        float edge = Mathf.Clamp(Screen.height * 0.035f, 14f, 34f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, edge), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, Screen.height - edge, Screen.width, edge),
            Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, 0f, edge, Screen.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(Screen.width - edge, 0f, edge, Screen.height),
            Texture2D.whiteTexture);
        GUI.color = old;
    }

    private static void DrawLine(Vector2 a, Vector2 b, float thickness)
    {
        Vector2 delta = b - a;
        float length = delta.magnitude;
        if (length < 0.01f) return;
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        Matrix4x4 saved = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, a);
        GUI.DrawTexture(new Rect(a.x, a.y - thickness * 0.5f, length, thickness),
            Texture2D.whiteTexture);
        GUI.matrix = saved;
    }
}
