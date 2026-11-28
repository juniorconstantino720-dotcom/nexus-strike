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

    public static void DrawControls()
    {
        if (!Application.isMobilePlatform)
            return;

        float unit = Mathf.Min(Screen.width, Screen.height);
        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Mathf.RoundToInt(unit * 0.025f), 12, 23),
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;
        Color old = GUI.color;
        GUI.color = new Color(0.06f, 0.09f, 0.12f, 0.58f);
        DrawBox(new Rect(0.07f, 0.10f, 0.22f, 0.22f), "MOVE", style);
        DrawBox(new Rect(0.79f, 0.31f, 0.18f, 0.28f), "FIRE", style);
        DrawBox(new Rect(0.83f, 0.04f, 0.14f, 0.17f), "JUMP", style);
        DrawBox(new Rect(0.64f, 0.04f, 0.15f, 0.17f), "CROUCH", style);
        DrawBox(new Rect(0.81f, 0.80f, 0.17f, 0.15f), "RELOAD", style);
        DrawBox(new Rect(0.62f, 0.80f, 0.16f, 0.15f), "AIM", style);
        DrawBox(new Rect(0.42f, 0.80f, 0.16f, 0.15f), "WEAPON", style);
        GUI.color = old;
    }

    private static void DrawBox(Rect normalizedBottomLeft, string text, GUIStyle style)
    {
        Rect rect = new Rect(
            normalizedBottomLeft.x * Screen.width,
            (1f - normalizedBottomLeft.y - normalizedBottomLeft.height) * Screen.height,
            normalizedBottomLeft.width * Screen.width,
            normalizedBottomLeft.height * Screen.height);
        GUI.Box(rect, text, style);
    }
}
