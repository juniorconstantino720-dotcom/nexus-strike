using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Shared mobile FPS touch zones and sensitivity.</summary>
public static class NexusMobileControls
{
    public static float LookSensitivity = 0.11f;
    public static void SetLookSensitivity(float value)
    {
        LookSensitivity = Mathf.Clamp(value, 0.03f, 0.30f);
    }

    // Live-adjustable HUD/button size. Persisted so the player sets it once.
    public static float ControlScale { get; private set; } = 1f;
    public static float HudScale { get; private set; } = 1f;
    private const string ControlScaleKey = "NEXUS_CONTROL_SCALE_V2";
    private const string HudScaleKey = "NEXUS_HUD_SCALE_V2";

    static NexusMobileControls()
    {
        ControlScale = Mathf.Clamp(PlayerPrefs.GetFloat(ControlScaleKey, 0.84f), 0.65f, 1.10f);
        HudScale = Mathf.Clamp(PlayerPrefs.GetFloat(HudScaleKey, 0.92f), 0.70f, 1.20f);
    }

    public static void AdjustControlScale(float delta)
    {
        ControlScale = Mathf.Clamp(ControlScale + delta, 0.65f, 1.10f);
        PlayerPrefs.SetFloat(ControlScaleKey, ControlScale);
        PlayerPrefs.Save();
    }

    public static void AdjustHudScale(float delta)
    {
        HudScale = Mathf.Clamp(HudScale + delta, 0.70f, 1.20f);
        PlayerPrefs.SetFloat(HudScaleKey, HudScale);
        PlayerPrefs.Save();
    }

    private static readonly Rect MoveZone = new Rect(0.02f, 0.02f, 0.40f, 0.52f);
    // Look uses the whole right side; button zones are subtracted so a drag that
    // starts on the camera never turns into fire/aim/etc.
    private static readonly Rect LookZone = new Rect(0.42f, 0.02f, 0.58f, 0.96f);
    private static readonly Rect FireZone = new Rect(0.78f, 0.57f, 0.19f, 0.19f);
    private static readonly Rect JumpZone = new Rect(0.14f, 0.37f, 0.10f, 0.10f);
    private static readonly Rect CrouchZone = new Rect(0.93f, 0.78f, 0.08f, 0.08f);
    private static readonly Rect ReloadZone = new Rect(0.257f, 0.477f, 0.085f, 0.085f);
    private static readonly Rect AimZone = new Rect(0.657f, 0.757f, 0.085f, 0.085f);
    private static readonly Rect SwitchZone = new Rect(0.93f, 0.51f, 0.08f, 0.08f);
    private static readonly Rect CycleGrenadeZone = new Rect(0.492f, 0.662f, 0.075f, 0.075f);
    private static readonly Rect ThrowGrenadeZone = new Rect(0.025f, 0.375f, 0.09f, 0.09f);
    private static readonly Rect SlideZone = new Rect(0.65f, 0.54f, 0.08f, 0.08f);

    private static Vector2 Normalize(Vector2 point)
    {
        return new Vector2(point.x / Mathf.Max(1f, Screen.width),
            point.y / Mathf.Max(1f, Screen.height));
    }

    private static bool Contains(Rect area, Vector2 point)
    {
        return area.Contains(Normalize(point));
    }

    private static bool ContainsButton(Rect zone, Vector2 point)
    {
        Vector2 n = Normalize(point);
        Vector2 c = zone.center;
        float scale = ControlScale;
        Rect scaled = new Rect(c.x - zone.width * scale * 0.5f,
            c.y - zone.height * scale * 0.5f,
            zone.width * scale, zone.height * scale);
        return scaled.Contains(n);
    }

    public static Vector2 ReadMove(Touchscreen screen)
    {
        if (screen == null)
            return Vector2.zero;

        float radius = Mathf.Min(Screen.width, Screen.height) * 0.15f;
        foreach (var touch in screen.touches)
        {
            if (!touch.press.isPressed)
                continue;
            Vector2 start = touch.startPosition.ReadValue();
            if (!Contains(MoveZone, start) || IsMoveActionZone(start))
                continue;
            Vector2 current = touch.position.ReadValue();
            return Vector2.ClampMagnitude((current - start) / Mathf.Max(1f, radius), 1f);
        }
        return Vector2.zero;
    }

    private static bool IsMoveActionZone(Vector2 point)
    {
        // The left-side action buttons overlap the broad joystick hit area.
        // Exclude them so one finger press cannot trigger movement and an action.
        return ContainsButton(ThrowGrenadeZone, point) ||
               ContainsButton(JumpZone, point) ||
               ContainsButton(ReloadZone, point);
    }

    private static bool IsButtonZone(Vector2 point)
    {
        return ContainsButton(FireZone, point) || ContainsButton(JumpZone, point) ||
               ContainsButton(CrouchZone, point) || ContainsButton(ReloadZone, point) ||
               ContainsButton(AimZone, point) || ContainsButton(SwitchZone, point) ||
               ContainsButton(CycleGrenadeZone, point) || ContainsButton(ThrowGrenadeZone, point) ||
               ContainsButton(SlideZone, point) || Contains(MoveZone, point);
    }

    public static Vector2 ReadLook(Touchscreen screen)
    {
        if (screen == null)
            return Vector2.zero;

        Vector2 result = Vector2.zero;
        foreach (var touch in screen.touches)
        {
            if (!touch.press.isPressed)
                continue;
            Vector2 start = touch.startPosition.ReadValue();
            if (Contains(LookZone, start) && !IsButtonZone(start))
                result += touch.delta.ReadValue() * LookSensitivity;
        }
        return result;
    }

    public static bool FireHeld(Touchscreen screen) => IsHeld(screen, FireZone);
    public static bool AimHeld(Touchscreen screen) => IsHeld(screen, AimZone);
    public static bool JumpPressed(Touchscreen screen) => WasPressed(screen, JumpZone);
    public static bool CrouchPressed(Touchscreen screen) => WasPressed(screen, CrouchZone);
    public static bool ReloadPressed(Touchscreen screen) => WasPressed(screen, ReloadZone);
    public static bool SwitchWeaponPressed(Touchscreen screen) => WasPressed(screen, SwitchZone);
    public static bool CycleGrenadePressed(Touchscreen screen) => WasPressed(screen, CycleGrenadeZone);
    public static bool ThrowGrenadePressed(Touchscreen screen) => WasPressed(screen, ThrowGrenadeZone);
    public static bool SlidePressed(Touchscreen screen) => WasPressed(screen, SlideZone);

    private static bool IsHeld(Touchscreen screen, Rect zone)
    {
        if (screen == null)
            return false;
        foreach (var touch in screen.touches)
        {
            // Classify by where the finger STARTED, not where it is now, so a
            // camera drag never fires and a fire press stays fire while moving.
            if (touch.press.isPressed && ContainsButton(zone, touch.startPosition.ReadValue()))
                return true;
        }
        return false;
    }

    private static bool WasPressed(Touchscreen screen, Rect zone)
    {
        if (screen == null)
            return false;
        foreach (var touch in screen.touches)
        {
            if (touch.press.wasPressedThisFrame && ContainsButton(zone, touch.startPosition.ReadValue()))
                return true;
        }
        return false;
    }

    private static Texture2D controlDisc;\n    private static Texture2D controlRing;
    private static GUIStyle cachedSymbolStyle;
    private static GUIStyle cachedCaptionStyle;

    private static GUIStyle SymbolStyle()
    {
        if (cachedSymbolStyle == null)
        {
            cachedSymbolStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            cachedSymbolStyle.normal.textColor = Color.white;
        }
        return cachedSymbolStyle;
    }

    private static GUIStyle CaptionStyle()
    {
        if (cachedCaptionStyle == null)
        {
            cachedCaptionStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            cachedCaptionStyle.normal.textColor = new Color(0.86f, 0.95f, 0.96f, 0.82f);
        }
        return cachedCaptionStyle;
    }

    private static Texture2D GetControlDisc()
    {
        if (controlDisc != null)
            return controlDisc;

        const int size = 64;
        controlDisc = new Texture2D(size, size, TextureFormat.RGBA32, false);
        controlDisc.hideFlags = HideFlags.HideAndDontSave;
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), center);
            float alpha = Mathf.Clamp01(radius - distance + 0.75f);
            pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
        }
        controlDisc.SetPixels(pixels);
        controlDisc.Apply(false, true);
        return controlDisc;
    }

    private static Texture2D GetControlRing()
    {
        if (controlRing != null) return controlRing;
        const int size = 64;
        controlRing = new Texture2D(size, size, TextureFormat.RGBA32, false);
        controlRing.hideFlags = HideFlags.HideAndDontSave;
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float outer = size * 0.5f - 1f;
        float inner = outer - 3.2f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), center);
            float alpha = Mathf.Clamp01(Mathf.Min(outer - d + 0.75f, d - inner + 0.75f));
            pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
        }
        controlRing.SetPixels(pixels);
        controlRing.Apply(false, true);
        return controlRing;
    }

    private static Rect BottomLeftRect(Vector2 center, float diameter)
    {
        float x = center.x * Screen.width;
        float y = (1f - center.y) * Screen.height;
        float size = diameter * Mathf.Min(Screen.width, Screen.height);
        return new Rect(x - size * 0.5f, y - size * 0.5f, size, size);
    }

    private static void DrawDisc(Vector2 center, float diameter, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(BottomLeftRect(center, diameter * ControlScale), GetControlDisc());
        GUI.color = previous;
    }

    private static void DrawAction(Vector2 center, float diameter, string symbol, string caption, bool primary, bool pressed = false)
    {
        Color disc = primary
            ? new Color(1f, 0.82f, 0.08f, pressed ? 0.72f : 0.34f)
            : new Color(0.03f, 0.05f, 0.06f, pressed ? 0.66f : 0.38f);
        DrawDisc(center, diameter, disc);
        DrawRing(center, diameter * 1.02f, new Color(1f, 0.82f, 0.08f, pressed ? 0.75f : 0.42f));

        GUIStyle symbolStyle = SymbolStyle();
        symbolStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.028f * ControlScale), 12, 30);
        float d = diameter * ControlScale * Mathf.Min(Screen.width, Screen.height);
        Rect rect = BottomLeftRect(center, diameter);
        GUI.Label(rect, symbol, symbolStyle);

        if (!primary)
        {
            GUIStyle captionStyle = CaptionStyle();
            captionStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.012f * ControlScale), 8, 14);
            GUI.Label(new Rect(rect.x - d * 0.12f, rect.yMax - 1f, rect.width * 1.24f, 16f), caption, captionStyle);
        }
    }

    private static void DrawRing(Vector2 center, float diameter, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(BottomLeftRect(center, diameter * ControlScale), GetControlRing());
        GUI.color = previous;
    }

    /// <summary>Simple +/- strip for live button/HUD size. Works in lobby and pause menu.</summary>
    public static void DrawSizeControls(Rect area)
    {
        GUIStyle minus = SymbolStyle();
        minus.fontSize = 18;
        GUIStyle caption = CaptionStyle();
        caption.fontSize = 12;
        caption.alignment = TextAnchor.MiddleCenter;

        float step = Mathf.Clamp(area.height, 28f, 44f);
        float third = area.width / 3f;

        if (GUI.Button(new Rect(area.x, area.y, step, step), "-", minus))
            AdjustControlScale(-0.05f);
        GUI.Label(new Rect(area.x + step, area.y, third - step * 2f, step),
            "BOTAO " + Mathf.RoundToInt(ControlScale * 100f) + "%", caption);
        if (GUI.Button(new Rect(area.x + third - step, area.y, step, step), "+", minus))
            AdjustControlScale(0.05f);

        float x2 = area.x + third;
        if (GUI.Button(new Rect(x2, area.y, step, step), "-", minus))
            AdjustHudScale(-0.05f);
        GUI.Label(new Rect(x2 + step, area.y, third - step * 2f, step),
            "HUD " + Mathf.RoundToInt(HudScale * 100f) + "%", caption);
        if (GUI.Button(new Rect(x2 + third - step, area.y, step, step), "+", minus))
            AdjustHudScale(0.05f);
    }

    public static void DrawControls()
    {
        if (!Application.isMobilePlatform && Screen.width >= 900)
            return;

        Touchscreen screen = Touchscreen.current;
        float unit = Mathf.Min(Screen.width, Screen.height);
        Vector2 stickCenter = new Vector2(0.15f, 0.26f);
        Vector2 stickKnob = stickCenter;
        float stickDiameter = 0.28f;

        if (screen != null)
        {
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed)
                    continue;
                Vector2 start = touch.startPosition.ReadValue();
                if (!Contains(MoveZone, start) || IsMoveActionZone(start))
                    continue;

                stickCenter = Normalize(start);
                Vector2 delta = touch.position.ReadValue() - start;
                float radius = unit * 0.15f;
                Vector2 clamped = Vector2.ClampMagnitude(delta, radius);
                stickKnob = Normalize(start + clamped);
                break;
            }
        }

        // Joystick with a dark disc, thin yellow ring and lighter knob.
        DrawRing(stickCenter, stickDiameter, new Color(0.02f, 0.03f, 0.04f, 0.34f));
        DrawRing(stickCenter, stickDiameter * 0.98f, new Color(1f, 0.82f, 0.08f, 0.30f));
        DrawRing(stickKnob, stickDiameter * 0.36f, new Color(1f, 0.82f, 0.08f, 0.66f));

        // Left action cluster.
        DrawAction(new Vector2(0.07f, 0.42f), 0.060f, "◆", "GRANADA", false, ThrowGrenadePressed(screen));
        DrawAction(new Vector2(0.19f, 0.42f), 0.068f, "↑", "PULO", false, JumpPressed(screen));
        DrawAction(new Vector2(0.30f, 0.52f), 0.060f, "↻", "RECARGA", false, ReloadPressed(screen));

        // Right action cluster: compact fire disc + surrounding controls.
        DrawRing(new Vector2(0.87f, 0.66f), 0.120f, new Color(0.02f, 0.03f, 0.04f, 0.36f));
        DrawRing(new Vector2(0.87f, 0.66f), 0.116f, new Color(1f, 0.82f, 0.08f, 0.34f));
        DrawAction(new Vector2(0.87f, 0.66f), 0.100f, "●", "ATIRAR", true, FireHeld(screen));
        DrawAction(new Vector2(0.70f, 0.80f), 0.058f, "◎", "MIRAR", false, AimHeld(screen));
        DrawAction(new Vector2(0.97f, 0.82f), 0.055f, "↓", "AGACHAR", false, CrouchPressed(screen));
        DrawAction(new Vector2(0.97f, 0.55f), 0.055f, "⇄", "ARMA", false, SwitchWeaponPressed(screen));
        DrawAction(new Vector2(0.69f, 0.58f), 0.055f, "»", "SLIDE", false, SlidePressed(screen));
        DrawAction(new Vector2(0.53f, 0.70f), 0.052f, "G", "TIPO", false, CycleGrenadePressed(screen));
    }
}
