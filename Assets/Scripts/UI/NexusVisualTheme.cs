using UnityEngine;

/// <summary>
/// Shared NEXUS STRIKE visual language: graphite/olive/cyan tactical panels,
/// bold diagonal accents and procedural textures for IMGUI screens.
/// Inspired by the reference gameplay UI shown in the playlist covers.
/// </summary>
public static class NexusVisualTheme
{
    public static readonly Color Yellow = new Color(1.00f, 0.62f, 0.12f, 1f); // Round 298: ambar de verdade (era verde-oliva, PASSE/MOEDAS ilegiveis)
    public static readonly Color DeepYellow = new Color(0.92f, 0.50f, 0.10f, 1f);
    public static readonly Color Red = new Color(1f, 0.302f, 0.302f, 1f);
    public static readonly Color Ink = new Color(0.055f, 0.085f, 0.105f, 0.58f); // 355: painel translucido, nao retangulo preto opaco
    public static readonly Color Panel = new Color(0.10f, 0.16f, 0.19f, 0.72f);
    public static readonly Color PanelLight = new Color(0.16f, 0.24f, 0.27f, 0.96f);
    public static readonly Color Text = new Color(0.94f, 0.97f, 0.98f, 1f);
    public static readonly Color Muted = new Color(0.68f, 0.79f, 0.82f, 1f);
    public static readonly Color Cyan = new Color(0.35f, 0.78f, 0.86f, 1f);

    private static Texture2D solid;
    private static Texture2D stripe;
    private static Texture2D gradient;
    private static Texture2D rounded;
    private static Texture2D orangeGradient;

    public static Texture2D OrangeGradient
    {
        get
        {
            if (orangeGradient == null)
            {
                orangeGradient = Make(2, 64, (x, y) =>
                    Color.Lerp(new Color(0.66f, 0.15f, 0.035f, 1f),
                               new Color(1.00f, 0.48f, 0.10f, 1f), y / 63f));
                orangeGradient.wrapMode = TextureWrapMode.Clamp;
                orangeGradient.filterMode = FilterMode.Bilinear;
            }
            return orangeGradient;
        }
    }

    private static Texture2D Rounded
    {
        get
        {
            if (rounded == null)
            {
                const int size = 64;
                rounded = Make(size, size, (x, y) =>
                {
                    float px = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                    float py = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    float radius = 0.20f;
                    float dx = Mathf.Max(0f, px - (1f - radius));
                    float dy = Mathf.Max(0f, py - (1f - radius));
                    float outside = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - outside * size));
                });
                rounded.wrapMode = TextureWrapMode.Clamp;
                rounded.filterMode = FilterMode.Bilinear;
            }
            return rounded;
        }
    }

    public static Texture2D Solid
    {
        get
        {
            if (solid == null)
                solid = Make(2, 2, (x, y) => Color.white);
            return solid;
        }
    }

    public static Texture2D Stripe
    {
        get
        {
            if (stripe == null)
            {
                stripe = Make(32, 32, (x, y) =>
                {
                    float v = (x + y) % 32f;
                    return v < 8f ? Yellow : (v < 10f ? DeepYellow : Ink);
                });
            }
            return stripe;
        }
    }

    public static Texture2D Sunset
    {
        get
        {
            if (gradient == null)
            {
                gradient = Make(4, 64, (x, y) =>
                    Color.Lerp(new Color(0.10f, 0.18f, 0.24f, 1f),
                        new Color(0.38f, 0.55f, 0.66f, 1f), y / 63f));
            }
            return gradient;
        }
    }

    private static Texture2D Make(int width, int height, System.Func<int, int, Color> pixel)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        Color[] colors = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                colors[y * width + x] = pixel(x, y);
        texture.SetPixels(colors);
        texture.Apply();
        return texture;
    }

    /// <summary>Draws a rounded tactical glass panel with a soft luminous edge.</summary>
    public static void DrawAngularPanel(Rect rect, Color fill, Color edge, float slant = 12f)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Color previous = GUI.color;
        GUI.color = new Color(edge.r, edge.g, edge.b, edge.a * 0.30f);
        GUI.DrawTexture(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), Rounded);
        GUI.color = edge;
        GUI.DrawTexture(rect, Rounded);
        Rect inner = new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width - 3f, rect.height - 3f);
        GUI.color = fill;
        GUI.DrawTexture(inner, Rounded);
        GUI.color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.72f);
        GUI.DrawTexture(new Rect(rect.x + 12f, rect.y + 2f, Mathf.Max(3f, slant), 1.5f), Solid);
        GUI.color = new Color(edge.r, edge.g, edge.b, 0.55f);
        GUI.DrawTexture(new Rect(rect.xMax - slant - 8f, rect.yMax - 3.5f, Mathf.Max(3f, slant), 1.5f), Solid);
        GUI.color = previous;
    }

    public static GUIStyle Label(int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = true)
    {
        int key = size;
        key = key * 31 + color.GetHashCode();
        key = key * 31 + (int)anchor;
        key = key * 31 + (bold ? 1 : 0);

        GUIStyle cached;
        if (labelCache.TryGetValue(key, out cached))
            return cached;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            alignment = anchor,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            wordWrap = false
        };
        style.normal.textColor = color;
        labelCache[key] = style;
        return style;
    }

    private static readonly System.Collections.Generic.Dictionary<int, GUIStyle> labelCache =
        new System.Collections.Generic.Dictionary<int, GUIStyle>();

    public static GUIStyle Button(int size)
    {
        GUIStyle style = new GUIStyle(GUI.skin.button)
        {
            fontSize = size,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = Text;
        style.hover.textColor = Color.white;
        return style;
    }
}
