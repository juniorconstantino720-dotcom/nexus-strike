using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Shared mobile FPS touch zones and sensitivity.</summary>
public static class NexusMobileControls
{
    public static float LookSensitivity = 0.11f;
    public static float AimLookSensitivity = 0.065f;

    public static void SetLookSensitivity(float value)
    {
        LookSensitivity = Mathf.Clamp(value, 0.03f, 0.30f);
    }

    public static void SetAimLookSensitivity(float value)
    {
        AimLookSensitivity = Mathf.Clamp(value, 0.02f, 0.25f);
    }

    // --- Gyro aim (opt-in, off by default) and touch aim assist ---
    // Gyro axes depend on device orientation, so this ships disabled and is
    // enabled by the player in Settings after checking direction on device.
    // Invert keys exist so a flipped axis can be corrected without a rebuild:
    // NEXUS_GYRO_INVERT_X / NEXUS_GYRO_INVERT_Y (0/1).
    public const string GyroEnabledKey = "NEXUS_GYRO_ENABLED";
    public const string GyroSensitivityKey = "NEXUS_GYRO_SENS";
    public const string AimAssistKey = "NEXUS_AIM_ASSIST";
    public static bool GyroEnabled { get; private set; }
    public static float GyroSensitivity { get; private set; } = 1f;
    public static bool AimAssistEnabled { get; private set; } = true;
    private static bool gyroDeviceEnabled;

    public static void SetGyroEnabled(bool value)
    {
        GyroEnabled = value;
        PlayerPrefs.SetInt(GyroEnabledKey, value ? 1 : 0);
        PlayerPrefs.Save();
        if (!value)
            gyroDeviceEnabled = false;
    }

    public static void SetGyroSensitivity(float value)
    {
        GyroSensitivity = Mathf.Clamp(value, 0.2f, 3f);
        PlayerPrefs.SetFloat(GyroSensitivityKey, GyroSensitivity);
        PlayerPrefs.Save();
    }

    public static void SetAimAssistEnabled(bool value)
    {
        AimAssistEnabled = value;
        PlayerPrefs.SetInt(AimAssistKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Gyro look delta in degrees for this frame, added on top of touch look.
    /// Returns zero when disabled, unavailable, or the reading is implausible
    /// (drift/spike guard). ADS reduces the effect for fine aim.
    /// </summary>
    public static Vector2 ReadGyroLook(bool aiming)
    {
        if (!GyroEnabled || !Application.isMobilePlatform)
            return Vector2.zero;

        UnityEngine.InputSystem.Gyroscope gyro =
            UnityEngine.InputSystem.Gyroscope.current;
        if (gyro == null)
            return Vector2.zero;

        if (!gyroDeviceEnabled)
        {
            UnityEngine.InputSystem.InputSystem.EnableDevice(gyro);
            gyroDeviceEnabled = true;
        }

        // Angular velocity is rad/s around device axes (x right, y up,
        // z out of screen, in portrait). The game is landscape-only.
        Vector3 rate = gyro.angularVelocity.ReadValue();
        if (float.IsNaN(rate.x) || float.IsNaN(rate.y) ||
            float.IsInfinity(rate.x) || float.IsInfinity(rate.y))
            return Vector2.zero;

        const float deadZone = 0.015f; // rad/s, kills hand tremor/drift
        if (Mathf.Abs(rate.x) < deadZone) rate.x = 0f;
        if (Mathf.Abs(rate.y) < deadZone) rate.y = 0f;

        // Landscape: tilting the top of the phone away/toward the player
        // rotates around the device x axis (pitch); turning left/right
        // rotates around the device y axis (yaw). The sign flips between
        // landscape-left and landscape-right.
        float orientationSign =
            Screen.orientation == ScreenOrientation.LandscapeRight ? -1f : 1f;
        float yaw = -rate.y * orientationSign;
        float pitch = rate.x * orientationSign;
        if (PlayerPrefs.GetInt("NEXUS_GYRO_INVERT_X", 0) == 1) yaw = -yaw;
        if (PlayerPrefs.GetInt("NEXUS_GYRO_INVERT_Y", 0) == 1) pitch = -pitch;

        float scale = GyroSensitivity * Mathf.Rad2Deg * Time.deltaTime;
        if (aiming)
            scale *= 0.45f;

        Vector2 delta = new Vector2(yaw * scale, pitch * scale);
        // Hard per-frame cap so a sensor spike can never spin the camera.
        delta.x = Mathf.Clamp(delta.x, -6f, 6f);
        delta.y = Mathf.Clamp(delta.y, -6f, 6f);
        return delta;
    }

    // Live-adjustable HUD/button size. Persisted so the player sets it once.
    public static float ControlScale { get; private set; } = 0.95f;
    public static float HudScale { get; private set; } = 1f;
    public static float ControlOpacity { get; private set; } = 0.22f;
    private const string ControlScaleKey = "NEXUS_CONTROL_SCALE";
    private const string HudScaleKey = "NEXUS_HUD_SCALE";
    private const string ControlOpacityKey = "NEXUS_CONTROL_OPACITY";

    static NexusMobileControls()
    {
        // Round 8: video showed giant opaque cyan discs. Migrate once to
        // a clean Standoff-like default; player can still resize after.
        if (PlayerPrefs.GetInt("NEXUS_HUD_R8", 0) != 1)
        {
            PlayerPrefs.SetFloat(ControlScaleKey, 0.95f);
            PlayerPrefs.SetFloat(ControlOpacityKey, 0.22f);
            PlayerPrefs.SetInt("NEXUS_HUD_R8", 1);
            PlayerPrefs.Save();
        }
        ControlScale = Mathf.Clamp(PlayerPrefs.GetFloat(ControlScaleKey, 0.95f), 0.70f, 1.30f);
        HudScale = Mathf.Clamp(PlayerPrefs.GetFloat(HudScaleKey, 1f), 0.75f, 1.35f);
        ControlOpacity = Mathf.Clamp(PlayerPrefs.GetFloat(ControlOpacityKey, 0.22f), 0.10f, 0.55f);
        LookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("NEXUS_TOUCH_SENS", 0.11f), 0.03f, 0.30f);
        AimLookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("NEXUS_TOUCH_ADS_SENS", 0.065f), 0.02f, 0.25f);
        GyroEnabled = PlayerPrefs.GetInt(GyroEnabledKey, 0) == 1;
        GyroSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(GyroSensitivityKey, 1f), 0.2f, 3f);
        AimAssistEnabled = PlayerPrefs.GetInt(AimAssistKey, 1) == 1;
    }

    public static void AdjustControlScale(float delta)
    {
        ControlScale = Mathf.Clamp(ControlScale + delta, 0.70f, 1.30f);
        PlayerPrefs.SetFloat(ControlScaleKey, ControlScale);
        PlayerPrefs.Save();
    }

    public static void AdjustHudScale(float delta)
    {
        HudScale = Mathf.Clamp(HudScale + delta, 0.75f, 1.35f);
        PlayerPrefs.SetFloat(HudScaleKey, HudScale);
        PlayerPrefs.Save();
    }

    public static void AdjustControlOpacity(float delta)
    {
        ControlOpacity = Mathf.Clamp(ControlOpacity + delta, 0.10f, 0.55f);
        PlayerPrefs.SetFloat(ControlOpacityKey, ControlOpacity);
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

    private static Rect LayoutZone(string id, Rect bottomLeftFallback)
    {
        Rect topFallback = new Rect(bottomLeftFallback.x,
            1f - bottomLeftFallback.y - bottomLeftFallback.height,
            bottomLeftFallback.width, bottomLeftFallback.height);
        Rect topRect = NexusHUDLayout.GetNormalizedRect(id, topFallback);
        return new Rect(topRect.x, 1f - topRect.y - topRect.height,
            topRect.width, topRect.height);
    }

    private static float LayoutDiameter(string id, Rect fallback)
    {
        Rect rect = LayoutZone(id, fallback);
        return Mathf.Max(rect.width, rect.height);
    }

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
            if (!Contains(LayoutZone("joystick", MoveZone), start))
                continue;
            Vector2 current = touch.position.ReadValue();
            Vector2 input = Vector2.ClampMagnitude((current - start) / Mathf.Max(1f, radius), 1f);
            const float deadZone = 0.08f;
            float magnitude = input.magnitude;
            if (magnitude <= deadZone)
                return Vector2.zero;

            // Rescale after the dead zone so full stick travel still reaches 1.
            float adjustedMagnitude = Mathf.InverseLerp(deadZone, 1f, magnitude);
            return input.normalized * adjustedMagnitude;
        }
        return Vector2.zero;
    }

    private static bool IsButtonZone(Vector2 point)
    {
        return ContainsButton(LayoutZone("fire", FireZone), point) ||
               ContainsButton(LayoutZone("jump", JumpZone), point) ||
               ContainsButton(LayoutZone("crouch", CrouchZone), point) ||
               ContainsButton(LayoutZone("reload", ReloadZone), point) ||
               ContainsButton(LayoutZone("aim", AimZone), point) ||
               ContainsButton(LayoutZone("switch", SwitchZone), point) ||
               ContainsButton(LayoutZone("grenadeType", CycleGrenadeZone), point) ||
               ContainsButton(LayoutZone("grenade", ThrowGrenadeZone), point) ||
               ContainsButton(LayoutZone("slide", SlideZone), point) ||
               Contains(LayoutZone("joystick", MoveZone), point);
    }

    public static Vector2 ReadLook(Touchscreen screen)
    {
        if (screen == null)
            return Vector2.zero;

        Vector2 result = Vector2.zero;
        float sensitivity = AimHeld(screen) ? AimLookSensitivity : LookSensitivity;
        foreach (var touch in screen.touches)
        {
            if (!touch.press.isPressed)
                continue;
            Vector2 start = touch.startPosition.ReadValue();
            bool startedOnFire = ContainsButton(LayoutZone("fire", FireZone), start);
            // A finger that begins on FIRE can keep shooting while its drag also
            // controls camera look; other action buttons remain isolated.
            if (Contains(LookZone, start) && (!IsButtonZone(start) || startedOnFire))
                result += touch.delta.ReadValue() * sensitivity;
        }
        return result;
    }

    public static bool FireHeld(Touchscreen screen) => IsHeld(screen, LayoutZone("fire", FireZone));
    public static bool AimHeld(Touchscreen screen) => IsHeld(screen, LayoutZone("aim", AimZone));
    public static bool JumpPressed(Touchscreen screen) => WasPressed(screen, LayoutZone("jump", JumpZone));
    public static bool JumpHeld(Touchscreen screen) => IsHeld(screen, LayoutZone("jump", JumpZone));
    public static bool CrouchPressed(Touchscreen screen) => WasPressed(screen, LayoutZone("crouch", CrouchZone));
    public static bool ReloadPressed(Touchscreen screen) => WasPressed(screen, LayoutZone("reload", ReloadZone));
    public static bool SwitchWeaponPressed(Touchscreen screen) => WasPressed(screen, LayoutZone("switch", SwitchZone));
    public static bool CycleGrenadePressed(Touchscreen screen) => WasPressed(screen, LayoutZone("grenadeType", CycleGrenadeZone));
    public static bool ThrowGrenadePressed(Touchscreen screen) => WasPressed(screen, LayoutZone("grenade", ThrowGrenadeZone));
    public static bool SlidePressed(Touchscreen screen) => WasPressed(screen, LayoutZone("slide", SlideZone));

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

    private static Texture2D controlDisc;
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
        // Controls stay readable while allowing the combat scene to remain visible underneath.
        Color disc = primary
            ? new Color(1f, 0.34f, 0.13f, pressed ? Mathf.Clamp(ControlOpacity * 2.1f, 0.48f, 0.90f) : ControlOpacity * 0.56f)
            : new Color(0.03f, 0.05f, 0.06f, pressed ? Mathf.Clamp(ControlOpacity * 1.8f, 0.42f, 0.82f) : ControlOpacity * 0.62f);
        // Cyan outer ring and orange primary action match the approved palette;
        // avoid the distracting yellow treatment on the combat controls.
        DrawDisc(center, diameter * 1.05f,
            new Color(1f, 1f, 1f, pressed ? 0.55f : ControlOpacity * 0.85f));
        DrawDisc(center, diameter, disc);

        GUIStyle symbolStyle = SymbolStyle();
        symbolStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.044f * ControlScale), 15, 38);
        float d = diameter * ControlScale * Mathf.Min(Screen.width, Screen.height);
        Rect rect = BottomLeftRect(center, diameter * ControlScale);
        GUI.Label(rect, symbol, symbolStyle);

        if (!primary)
        {
            GUIStyle captionStyle = CaptionStyle();
            captionStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.023f * ControlScale), 11, 19);
            GUI.Label(new Rect(rect.x - d * 0.12f, rect.yMax - 1f, rect.width * 1.24f, 16f), caption, captionStyle);
        }
    }

    private static void DrawRing(Vector2 center, float diameter, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(BottomLeftRect(center, diameter * ControlScale), GetControlDisc());
        GUI.color = previous;
    }

    /// <summary>Simple +/- strip for live button/HUD size. Works in lobby and pause menu.</summary>
    public static void DrawSizeControls(Rect area)
    {
        GUIStyle minus = SymbolStyle();
        minus.fontSize = Mathf.Clamp(Mathf.RoundToInt(area.height * 0.55f), 18, 30);
        GUIStyle caption = CaptionStyle();
        caption.fontSize = Mathf.Clamp(Mathf.RoundToInt(area.height * 0.34f), 12, 20);
        caption.alignment = TextAnchor.MiddleCenter;

        float step = Mathf.Clamp(area.height, 32f, 56f);
        float third = area.width / 3f;

        if (GUI.Button(new Rect(area.x, area.y, step, step), "-", minus))
            AdjustControlScale(-0.05f);
        GUI.Label(new Rect(area.x + step, area.y, third - step * 2f, step),
            "BOTOES " + Mathf.RoundToInt(ControlScale * 100f) + "%", caption);
        if (GUI.Button(new Rect(area.x + third - step, area.y, step, step), "+", minus))
            AdjustControlScale(0.05f);

        float x2 = area.x + third;
        if (GUI.Button(new Rect(x2, area.y, step, step), "-", minus))
            AdjustHudScale(-0.05f);
        GUI.Label(new Rect(x2 + step, area.y, third - step * 2f, step),
            "HUD " + Mathf.RoundToInt(HudScale * 100f) + "%", caption);
        if (GUI.Button(new Rect(x2 + third - step, area.y, step, step), "+", minus))
            AdjustHudScale(0.05f);

        float x3 = area.x + third * 2f;
        if (GUI.Button(new Rect(x3, area.y, step, step), "-", minus))
            AdjustControlOpacity(-0.04f);
        GUI.Label(new Rect(x3 + step, area.y, third - step * 2f, step),
            "OPACIDADE " + Mathf.RoundToInt(ControlOpacity * 100f) + "%", caption);
        if (GUI.Button(new Rect(x3 + third - step, area.y, step, step), "+", minus))
            AdjustControlOpacity(0.04f);
    }

    public static void DrawControls()
    {
        if (!Application.isMobilePlatform && Screen.width >= 900)
            return;

        Touchscreen screen = Touchscreen.current;
        float unit = Mathf.Min(Screen.width, Screen.height);
        Rect moveZone = LayoutZone("joystick", MoveZone);
        Vector2 stickCenter = moveZone.center;
        Vector2 stickKnob = stickCenter;
        float stickDiameter = 0.21f; // visual only; touch zone stays MoveZone

        if (screen != null)
        {
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed)
                    continue;
                Vector2 start = touch.startPosition.ReadValue();
                if (!Contains(moveZone, start))
                    continue;

                stickCenter = Normalize(start);
                Vector2 delta = touch.position.ReadValue() - start;
                float radius = unit * 0.15f;
                Vector2 clamped = Vector2.ClampMagnitude(delta, radius);
                stickKnob = Normalize(start + clamped);
                break;
            }
        }

        DrawDisc(stickCenter, stickDiameter * 1.05f, new Color(1f, 1f, 1f, ControlOpacity * 0.55f));
        DrawDisc(stickCenter, stickDiameter, new Color(0.02f, 0.035f, 0.05f, ControlOpacity * 0.85f));
        DrawDisc(stickKnob, stickDiameter * 0.40f, new Color(1f, 1f, 1f, Mathf.Clamp(ControlOpacity * 1.5f, 0.28f, 0.65f)));

        DrawLayoutAction("grenade", ThrowGrenadeZone, "◆", "GRANADA", false, ThrowGrenadePressed(screen));
        DrawLayoutAction("jump", JumpZone, "↑", "PULAR", false, JumpPressed(screen));
        DrawLayoutAction("reload", ReloadZone, "↻", "RECARREGAR", false, ReloadPressed(screen));

        Rect fire = LayoutZone("fire", FireZone);
        DrawAction(fire.center, 0.145f, "●", "ATIRAR", true, FireHeld(screen));

        DrawLayoutAction("aim", AimZone, "◎", "MIRAR", false, AimHeld(screen));
        DrawLayoutAction("crouch", CrouchZone, "↓", "AGACHAR", false, CrouchPressed(screen));
        DrawLayoutAction("switch", SwitchZone, "⇄", "ARMA", false, SwitchWeaponPressed(screen));
        DrawLayoutAction("slide", SlideZone, "»", "DESLIZAR", false, SlidePressed(screen));
        DrawLayoutAction("grenadeType", CycleGrenadeZone, "G", "TIPO", false, CycleGrenadePressed(screen));
    }

    private static void DrawLayoutAction(string id, Rect fallback, string symbol,
        string caption, bool primary, bool pressed)
    {
        Rect zone = LayoutZone(id, fallback);
        DrawAction(zone.center, Mathf.Min(Mathf.Max(zone.width, zone.height), 0.088f), symbol, caption, primary, pressed);
    }

}
