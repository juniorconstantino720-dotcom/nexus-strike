using UnityEngine;

/// <summary>
/// Shared NEXUS STRIKE visual language: yellow/black/red angular panels,
/// bold diagonal accents and procedural textures for IMGUI screens.
/// Inspired by the reference gameplay UI shown in the playlist covers.
/// </summary>
public static class NexusVisualTheme
{
    public static readonly Color Yellow = new Color(0.94f, 0.525f, 0.122f, 1f);
    public static readonly Color DeepYellow = new Color(1f, 0.827f, 0.302f, 1f);
    public static readonly Color Red = new Color(1f, 0.302f, 0.302f, 1f);
    public static readonly Color Ink = new Color(0.063f, 0.102f, 0.149f, 0.96f);
    public static readonly Color Panel = new Color(0.063f, 0.102f, 0.149f, 0.94f);
    public static readonly Color PanelLight = new Color(0.114f, 0.188f, 0.267f, 0.96f);
    public static readonly Color Text = new Color(0.94f, 0.97f, 0.98f, 1f);
    public static readonly Color Muted = new Color(0.61f, 0.72f, 0.78f, 1f);
    public static readonly Color Cyan = new Color(0.208f, 0.878f, 0.816f, 1f);

    private static Texture2D solid;
    private static Texture2D stripe;
    private static Texture2D gradient;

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
                    Color.Lerp(new Color(0.12f, 0.08f, 0.20f, 1f),
                        new Color(1f, 0.52f, 0.18f, 1f), y / 63f));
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

    /// <summary>Draws a slanted-edged panel used across menus and HUD.</summary>
    public static void DrawAngularPanel(Rect rect, Color fill, Color edge, float slant = 12f)
    {
        Color previous = GUI.color;
        GUI.color = edge;
        GUI.DrawTexture(rect, Solid);
        Rect inner = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f);
        GUI.color = fill;
        GUI.DrawTexture(inner, Solid);

        GUI.color = Yellow;
        GUI.DrawTexture(new Rect(rect.x, rect.y, Mathf.Max(2f, slant), 3f), Solid);
        GUI.DrawTexture(new Rect(rect.xMax - slant, rect.yMax - 3f, slant, 3f), Solid);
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
