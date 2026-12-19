using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persistent normalized layout for all major in-match HUD elements.
/// The lobby editor and live HUD share the same saved rectangles.
/// </summary>
public static class NexusHUDLayout
{
    [Serializable]
    public sealed class Item
    {
        public string id;
        public string title;
        public Rect rect;

        public Item(string itemId, string itemTitle, Rect normalizedRect)
        {
            id = itemId;
            title = itemTitle;
            rect = normalizedRect;
        }
    }

    [Serializable]
    private sealed class LayoutData
    {
        public List<Item> items = new List<Item>();
    }

    private const string SaveKey = "NEXUS_STRIKE_HUD_LAYOUT_V5"; // 339: reset de novo, retangulo preto persistiu na 338
    private static LayoutData data;
    private static string selectedId = "";
    private static bool dragging;
    private static bool resizing;
    private static Vector2 lastPointer;

    private static readonly Item[] Defaults =
    {
        new Item("score", "PLACAR / TEMPO", new Rect(0.40f, 0.015f, 0.20f, 0.09f)),
        new Item("killfeed", "FEED DE ELIMINACOES", new Rect(0.76f, 0.10f, 0.22f, 0.14f)),
        new Item("health", "VIDA / COLETE", new Rect(0.43f, 0.925f, 0.14f, 0.055f)),
        new Item("ammo", "ARMA / MUNICAO", new Rect(0.83f, 0.905f, 0.15f, 0.07f)),
        new Item("crosshair", "MIRA", new Rect(0.46f, 0.465f, 0.08f, 0.07f)),
        new Item("minimap", "MINIMAPA", new Rect(0.015f, 0.02f, 0.13f, 0.23f)),
        new Item("joystick", "MOVIMENTO", new Rect(0.02f, 0.70f, 0.25f, 0.25f)),
        new Item("fire", "ATIRAR", new Rect(0.78f, 0.25f, 0.18f, 0.18f)),
        new Item("aim", "MIRAR", new Rect(0.64f, 0.14f, 0.12f, 0.12f)),
        new Item("jump", "PULAR", new Rect(0.13f, 0.52f, 0.12f, 0.12f)),
        new Item("reload", "RECARREGAR", new Rect(0.32f, 0.58f, 0.12f, 0.12f)),
        new Item("crouch", "AGACHAR", new Rect(0.85f, 0.12f, 0.12f, 0.12f)),
        new Item("switch", "TROCAR ARMA", new Rect(0.85f, 0.39f, 0.12f, 0.12f)),
        new Item("grenade", "GRANADA", new Rect(0.34f, 0.68f, 0.10f, 0.10f)),
        new Item("grenadeType", "TIPO GRANADA", new Rect(0.475f, 0.245f, 0.11f, 0.11f)),
        new Item("slide", "DESLIZAR", new Rect(0.63f, 0.36f, 0.12f, 0.12f))
    };

    private static LayoutData Data
    {
        get
        {
            if (data == null)
                Load();
            return data;
        }
    }

    private static void Load()
    {
        data = new LayoutData();
        LayoutData loaded = null;
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                loaded = JsonUtility.FromJson<LayoutData>(json);
            }
            catch (Exception)
            {
                loaded = null;
            }
        }

        // Merge by stable ID so players keep existing placements while newly
        // added touch controls receive safe, usable defaults.
        for (int i = 0; i < Defaults.Length; i++)
        {
            Item source = null;
            if (loaded != null && loaded.items != null)
            {
                for (int j = 0; j < loaded.items.Count; j++)
                {
                    Item candidate = loaded.items[j];
                    if (candidate != null && candidate.id == Defaults[i].id)
                    {
                        source = candidate;
                        break;
                    }
                }
            }

            Rect rect = source != null ? source.rect : Defaults[i].rect;
            // 339: painel (vida/municao/feed/mapa/placar/mira) tem teto
            // pequeno; controle de toque mantem area confortavel.
            bool touch = IsTouchControl(Defaults[i].id);
            rect.width = Mathf.Clamp(rect.width, 0.045f, touch ? 0.26f : 0.20f);
            rect.height = Mathf.Clamp(rect.height, 0.045f, touch ? 0.26f : 0.14f);
            rect.x = Mathf.Clamp(rect.x, 0f, 1f - rect.width);
            rect.y = Mathf.Clamp(rect.y, 0f, 1f - rect.height);
            data.items.Add(new Item(Defaults[i].id, Defaults[i].title, rect));
        }
    }

    private static Item Find(string id)
    {
        for (int i = 0; i < Data.items.Count; i++)
        {
            if (Data.items[i].id == id)
                return Data.items[i];
        }
        return null;
    }

    public static Rect GetRect(string id)
    {
        Item item = Find(id);
        return item != null ? ToPixels(item.rect) : new Rect(0f, 0f, 1f, 1f);
    }

    public static Rect GetNormalizedRect(string id, Rect fallback)
    {
        Item item = Find(id);
        return item != null ? item.rect : fallback;
    }

    public static Rect ToPixels(Rect normalized)
    {
        return new Rect(normalized.x * Screen.width, normalized.y * Screen.height,
            normalized.width * Screen.width, normalized.height * Screen.height);
    }

    public static void Reset()
    {
        Data.items.Clear();
        for (int i = 0; i < Defaults.Length; i++)
            Data.items.Add(new Item(Defaults[i].id, Defaults[i].title, Defaults[i].rect));
        Save();
    }

    public static void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    private static Texture2D circleTexture;
    private static Texture2D circleRingTexture;

    private static Texture2D CircleTexture
    {
        get
        {
            if (circleTexture != null) return circleTexture;
            const int size = 64;
            circleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            circleTexture.name = "NEXUS_HUD_Editor_Circle";
            circleTexture.hideFlags = HideFlags.HideAndDontSave;
            circleTexture.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                float alpha = 1f - Mathf.SmoothStep(0.94f, 1f, distance);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            circleTexture.SetPixels(pixels);
            circleTexture.Apply(false, true);
            return circleTexture;
        }
    }

    // Circular outline for touch controls. Rectangular edge strips made the
    // mobile HUD preview look like oversized square buttons.
    private static Texture2D CircleRingTexture
    {
        get
        {
            if (circleRingTexture != null) return circleRingTexture;
            const int size = 64;
            circleRingTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            circleRingTexture.name = "NEXUS_HUD_Editor_Circle_Ring";
            circleRingTexture.hideFlags = HideFlags.HideAndDontSave;
            circleRingTexture.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                float outer = 1f - Mathf.SmoothStep(0.94f, 1f, distance);
                float inner = Mathf.SmoothStep(0.82f, 0.90f, distance);
                float alpha = outer * inner;
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            circleRingTexture.SetPixels(pixels);
            circleRingTexture.Apply(false, true);
            return circleRingTexture;
        }
    }

    private static bool IsTouchControl(string id)
    {
        return id == "joystick" || id == "fire" || id == "aim" || id == "jump" ||
            id == "reload" || id == "crouch" || id == "switch" || id == "grenade" ||
            id == "grenadeType" || id == "slide";
    }

    private static Rect EditorRect(Item item, float width, float height)
    {
        Rect rect = new Rect(item.rect.x * width, item.rect.y * height,
            item.rect.width * width, item.rect.height * height);
        if (IsTouchControl(item.id))
        {
            Vector2 center = rect.center;
            rect.width *= NexusMobileControls.ControlScale;
            rect.height *= NexusMobileControls.ControlScale;
            rect.center = center;
        }
        return rect;
    }

    public static void DrawEditor(Rect viewport)
    {
        GUI.BeginGroup(viewport);
        float width = viewport.width;
        float height = viewport.height;
        Event evt = Event.current;
        Color old = GUI.color;

        GUI.color = new Color(0.012f, 0.025f, 0.030f, 1f);
        GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
        GUI.color = new Color(0.16f, 0.28f, 0.27f, 0.30f);
        for (int x = 0; x < width; x += 28)
            GUI.DrawTexture(new Rect(x, 0f, 1f, height), Texture2D.whiteTexture);
        for (int y = 0; y < height; y += 28)
            GUI.DrawTexture(new Rect(0f, y, width, 1f), Texture2D.whiteTexture);
        GUI.color = new Color(0.35f, 0.56f, 0.50f, 0.45f);
        GUI.DrawTexture(new Rect(width * 0.5f, 0f, 1f, height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, height * 0.5f, width, 1f), Texture2D.whiteTexture);
        GUI.color = old;

        GUIStyle micro = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Clamp(Screen.height / 105, 8, 11),
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };
        micro.normal.textColor = new Color(0.75f, 0.84f, 0.81f, 0.88f);
        GUI.Label(new Rect(4f, 2f, width - 8f, 16f),
            "PRÉVIA DE COMBATE  •  TOQUE PARA SELECIONAR", micro);
        GUIStyle selectedLabel = new GUIStyle(micro)
        {
            fontSize = Mathf.Clamp(Screen.height / 78, 10, 14)
        };
        selectedLabel.normal.textColor = Color.white;

        for (int i = 0; i < Data.items.Count; i++)
        {
            Item item = Data.items[i];
            Rect rect = EditorRect(item, width, height);
            bool selected = item.id == selectedId;
            bool touchControl = IsTouchControl(item.id);
            Color tint = selected ? new Color(0.20f, 0.88f, 0.82f, 0.92f) :
                new Color(0.57f, 0.72f, 0.68f, 0.43f);

            if (touchControl)
            {
                GUI.color = new Color(0.02f, 0.05f, 0.06f, selected ? 0.88f : 0.58f);
                GUI.DrawTexture(rect, CircleTexture);
                GUI.color = tint;
                GUI.DrawTexture(rect, CircleRingTexture);
                string glyph = item.id == "joystick" ? "MOVE" :
                    item.id == "fire" ? "FIRE" : item.id == "aim" ? "ADS" :
                    item.id == "jump" ? "JUMP" : item.id == "reload" ? "R" :
                    item.id == "crouch" ? "C" : item.id == "switch" ? "SWAP" :
                    item.id == "grenade" ? "G" : item.id == "grenadeType" ? "TYPE" : "SLIDE";
                GUI.color = selected ? Color.white : new Color(0.88f, 0.94f, 0.91f, 0.84f);
                GUI.Label(rect, glyph, selectedLabel);
            }
            else
            {
                GUI.color = selected ? new Color(0.10f, 0.36f, 0.34f, 0.86f) :
                    new Color(0.08f, 0.15f, 0.16f, 0.52f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = tint;
                float edge = selected ? 2.5f : 1f;
                GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, edge), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x, rect.yMax - edge, rect.width, edge), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x, rect.y, edge, rect.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.xMax - edge, rect.y, edge, rect.height), Texture2D.whiteTexture);
                string label = item.id == "score" ? "SCORE / TIME" :
                    item.id == "health" ? "HP / ARMOR" : item.id == "ammo" ? "AMMO" :
                    item.id == "minimap" ? "MAP" : item.id == "killfeed" ? "FEED" : "CROSSHAIR";
                GUI.color = selected ? Color.white : new Color(0.82f, 0.90f, 0.88f, 0.78f);
                GUI.Label(rect, label, micro);
            }

            if (selected)
            {
                Rect tag = new Rect(rect.x, Mathf.Max(18f, rect.y - 19f),
                    Mathf.Clamp(rect.width + 42f, 74f, 190f), 17f);
                GUI.color = new Color(0.05f, 0.13f, 0.13f, 0.96f);
                GUI.DrawTexture(tag, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(tag, item.title, selectedLabel);
                float handleSize = Mathf.Clamp(Mathf.Min(width, height) * 0.055f, 14f, 22f);
                Rect handle = new Rect(rect.xMax - handleSize * 0.5f,
                    rect.yMax - handleSize * 0.5f, handleSize, handleSize);
                GUI.color = new Color(0.22f, 0.92f, 0.82f, 1f);
                GUI.DrawTexture(handle, CircleTexture);
            }
        }

        GUI.color = old;
        HandlePointer(evt, width, height);
        GUI.EndGroup();
    }

    private static void HandlePointer(Event evt, float width, float height)
    {
        if (evt == null)
            return;

        if ((evt.type == EventType.MouseDown || evt.type == EventType.TouchDown) && evt.button == 0)
        {
            Vector2 point = evt.mousePosition;
            for (int i = Data.items.Count - 1; i >= 0; i--)
            {
                Item item = Data.items[i];
                Rect rect = new Rect(item.rect.x * width, item.rect.y * height,
                    item.rect.width * width, item.rect.height * height);
                if (!rect.Contains(point))
                    continue;

                selectedId = item.id;
                float handleSize = Mathf.Clamp(Mathf.Min(width, height) * 0.075f, 24f, 38f);
                Rect handle = new Rect(rect.xMax - handleSize, rect.yMax - handleSize, handleSize, handleSize);
                resizing = handle.Contains(point);
                dragging = !resizing;
                lastPointer = point;
                evt.Use();
                return;
            }

            selectedId = "";
            dragging = false;
            resizing = false;
        }
        else if ((evt.type == EventType.MouseDrag || evt.type == EventType.TouchMove) && (dragging || resizing))
        {
            Item selected = Find(selectedId);
            if (selected != null)
            {
                Vector2 delta = evt.mousePosition - lastPointer;
                if (dragging)
                {
                    selected.rect.x += delta.x / Mathf.Max(1f, width);
                    selected.rect.y += delta.y / Mathf.Max(1f, height);
                }
                else
                {
                    selected.rect.width += delta.x / Mathf.Max(1f, width);
                    selected.rect.height += delta.y / Mathf.Max(1f, height);
                }

                selected.rect.width = Mathf.Clamp(selected.rect.width, 0.045f, 0.55f);
                selected.rect.height = Mathf.Clamp(selected.rect.height, 0.045f, 0.35f);
                selected.rect.x = Mathf.Clamp(selected.rect.x, 0f, 1f - selected.rect.width);
                selected.rect.y = Mathf.Clamp(selected.rect.y, 0f, 1f - selected.rect.height);
                lastPointer = evt.mousePosition;
                evt.Use();
            }
        }
        else if ((evt.type == EventType.MouseUp || evt.type == EventType.TouchUp) && (dragging || resizing))
        {
            dragging = false;
            resizing = false;
            Save();
            evt.Use();
        }
    }
}
