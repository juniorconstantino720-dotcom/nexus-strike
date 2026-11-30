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

    private static readonly Rect MoveZone = new Rect(0.02f, 0.02f, 0.40f, 0.52f);
    private static readonly Rect LookZone = new Rect(0.43f, 0.18f, 0.34f, 0.54f);
    private static readonly Rect FireZone = new Rect(0.79f, 0.29f, 0.19f, 0.38f);
    private static readonly Rect JumpZone = new Rect(0.83f, 0.03f, 0.15f, 0.19f);
    private static readonly Rect CrouchZone = new Rect(0.64f, 0.03f, 0.16f, 0.19f);
    private static readonly Rect ReloadZone = new Rect(0.81f, 0.79f, 0.17f, 0.18f);
    private static readonly Rect AimZone = new Rect(0.62f, 0.79f, 0.16f, 0.18f);
    private static readonly Rect SwitchZone = new Rect(0.42f, 0.79f, 0.16f, 0.18f);
    private static readonly Rect CycleGrenadeZone = new Rect(0.045f, 0.58f, 0.15f, 0.17f);
    private static readonly Rect ThrowGrenadeZone = new Rect(0.205f, 0.58f, 0.15f, 0.17f);
    private static readonly Rect SlideZone = new Rect(0.56f, 0.58f, 0.11f, 0.17f);

    private static Vector2 Normalize(Vector2 point)
    {
        return new Vector2(point.x / Mathf.Max(1f, Screen.width),
            point.y / Mathf.Max(1f, Screen.height));
    }

    private static bool Contains(Rect area, Vector2 point)
    {
        return area.Contains(Normalize(point));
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
            if (!Contains(MoveZone, start))
                continue;
            Vector2 current = touch.position.ReadValue();
            return Vector2.ClampMagnitude((current - start) / Mathf.Max(1f, radius), 1f);
        }
        return Vector2.zero;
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
            if (Contains(LookZone, start))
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
            if (touch.press.isPressed && Contains(zone, touch.position.ReadValue()))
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
            if (touch.press.wasPressedThisFrame && Contains(zone, touch.position.ReadValue()))
                return true;
        }
        return false;
    }

    private static Texture2D controlDisc;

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
        GUI.DrawTexture(BottomLeftRect(center, diameter), GetControlDisc());
        GUI.color = previous;
    }

    private static void DrawAction(Vector2 center, float diameter, string symbol, string caption, bool primary)
    {
        DrawDisc(center, diameter, primary
            ? new Color(0.12f, 0.78f, 0.72f, 0.42f)
            : new Color(0.035f, 0.075f, 0.09f, 0.48f));

        GUIStyle symbolStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.032f), 15, 27),
            fontStyle = FontStyle.Bold
        };
        symbolStyle.normal.textColor = Color.white;
        float d = diameter * Mathf.Min(Screen.width, Screen.height);
        Rect rect = BottomLeftRect(center, diameter);
        GUI.Label(rect, symbol, symbolStyle);

        GUIStyle captionStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.014f), 8, 12),
            fontStyle = FontStyle.Bold
        };
        captionStyle.normal.textColor = new Color(0.86f, 0.95f, 0.96f, 0.88f);
        GUI.Label(new Rect(rect.x - d * 0.12f, rect.yMax - 1f, rect.width * 1.24f, 18f), caption, captionStyle);
    }

    public static void DrawControls()
    {
        if (!Application.isMobilePlatform && Screen.width >= 900)
            return;

        Touchscreen screen = Touchscreen.current;
        float unit = Mathf.Min(Screen.width, Screen.height);
        Vector2 stickCenter = new Vector2(0.18f, 0.20f);
        Vector2 stickKnob = stickCenter;
        float stickDiameter = 0.30f;

        if (screen != null)
        {
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed)
                    continue;
                Vector2 start = touch.startPosition.ReadValue();
                if (!Contains(MoveZone, start))
                    continue;

                stickCenter = Normalize(start);
                Vector2 delta = touch.position.ReadValue() - start;
                float radius = unit * 0.15f;
                Vector2 clamped = Vector2.ClampMagnitude(delta, radius);
                stickKnob = Normalize(start + clamped);
                break;
            }
        }

        DrawDisc(stickCenter, stickDiameter, new Color(0.025f, 0.055f, 0.07f, 0.40f));
        DrawDisc(stickCenter, stickDiameter * 0.82f, new Color(0.28f, 0.48f, 0.50f, 0.20f));
        DrawDisc(stickKnob, stickDiameter * 0.43f, new Color(0.20f, 0.88f, 0.81f, 0.82f));

        DrawAction(new Vector2(0.885f, 0.45f), 0.145f, "●", "ATIRAR", true);
        DrawAction(new Vector2(0.895f, 0.125f), 0.085f, "↑", "PULAR", false);
        DrawAction(new Vector2(0.715f, 0.125f), 0.085f, "↓", "AGACHAR", false);
        DrawAction(new Vector2(0.895f, 0.875f), 0.080f, "↻", "RECARREGAR", false);
        DrawAction(new Vector2(0.700f, 0.875f), 0.080f, "◎", "MIRAR", false);
        DrawAction(new Vector2(0.500f, 0.875f), 0.080f, "⇄", "ARMA", false);
        DrawAction(new Vector2(0.120f, 0.665f), 0.105f, "G", "TIPO", false);
        DrawAction(new Vector2(0.280f, 0.665f), 0.105f, "↗", "GRANADA", true);
        DrawAction(new Vector2(0.615f, 0.665f), 0.090f, "»", "SLIDE", false);
    }
}
