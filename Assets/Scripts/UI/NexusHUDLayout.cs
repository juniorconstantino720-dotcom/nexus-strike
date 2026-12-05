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

    private const string SaveKey = "NEXUS_STRIKE_HUD_LAYOUT_V2";
    private static LayoutData data;
    private static string selectedId = "";
    private static bool dragging;
    private static bool resizing;
    private static Vector2 lastPointer;

    private static readonly Item[] Defaults =
    {
        new Item("score", "PLACAR / TEMPO", new Rect(0.40f, 0.015f, 0.20f, 0.09f)),
        new Item("killfeed", "FEED DE ELIMINACOES", new Rect(0.70f, 0.24f, 0.28f, 0.18f)),
        new Item("health", "VIDA / COLETE", new Rect(0.025f, 0.43f, 0.28f, 0.09f)),
        new Item("ammo", "ARMA / MUNICAO", new Rect(0.65f, 0.86f, 0.32f, 0.10f)),
        new Item("crosshair", "MIRA", new Rect(0.46f, 0.465f, 0.08f, 0.07f)),
        new Item("minimap", "MINIMAPA", new Rect(0.02f, 0.02f, 0.20f, 0.22f)),
        new Item("joystick", "MOVIMENTO", new Rect(0.02f, 0.70f, 0.25f, 0.25f)),
        new Item("fire", "ATIRAR", new Rect(0.78f, 0.25f, 0.18f, 0.18f)),
        new Item("aim", "MIRAR", new Rect(0.64f, 0.14f, 0.12f, 0.12f)),
        new Item("jump", "PULAR", new Rect(0.13f, 0.52f, 0.12f, 0.12f)),
        new Item("reload", "RECARREGAR", new Rect(0.32f, 0.58f, 0.12f, 0.12f)),
        new Item("crouch", "AGACHAR", new Rect(0.85f, 0.12f, 0.12f, 0.12f)),
        new Item("switch", "TROCAR ARMA", new Rect(0.85f, 0.39f, 0.12f, 0.12f)),
        new Item("grenade", "GRANADA", new Rect(0.01f, 0.52f, 0.12f, 0.12f)),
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
            rect.width = Mathf.Clamp(rect.width, 0.045f, 0.55f);
            rect.height = Mathf.Clamp(rect.height, 0.045f, 0.35f);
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

    public static void DrawEditor(Rect viewport)
    {
        GUI.BeginGroup(viewport);
        float width = viewport.width;
        float height = viewport.height;
        Event evt = Event.current;

        GUIStyle hint = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Clamp(Screen.height / 76, 11, 15),
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        hint.normal.textColor = new Color(0.74f, 0.86f, 0.90f);

        Color old = GUI.color;
        GUI.color = new Color(0.018f, 0.032f, 0.050f, 1f);
        GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
        GUI.color = new Color(0.08f, 0.17f, 0.23f, 0.42f);
        GUI.DrawTexture(new Rect(0f, height * 0.48f, width, height * 0.02f), Texture2D.whiteTexture);
        GUI.color = old;

        GUI.Label(new Rect(6f, 3f, width - 12f, 22f),
            "PREVIA DA PARTIDA  |  TOQUE E ARRASTE OS CONTROLES", hint);

        GUIStyle itemStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = Mathf.Clamp(Screen.height / 78, 10, 14),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            padding = new RectOffset(3, 3, 2, 2)
        };
        GUIStyle selectedStyle = new GUIStyle(itemStyle)
        {
            fontSize = Mathf.Clamp(Screen.height / 68, 11, 16)
        };

        for (int i = 0; i < Data.items.Count; i++)
        {
            Item item = Data.items[i];
            Rect rect = new Rect(item.rect.x * width, item.rect.y * height,
                item.rect.width * width, item.rect.height * height);
            bool selected = item.id == selectedId;
            bool touchControl = item.id == "joystick" || item.id == "fire" ||
                item.id == "aim" || item.id == "jump" || item.id == "reload" ||
                item.id == "crouch" || item.id == "switch" || item.id == "grenade" ||
                item.id == "grenadeType" || item.id == "slide";

            if (touchControl)
            {
                Vector2 center = rect.center;
                rect.width *= NexusMobileControls.ControlScale;
                rect.height *= NexusMobileControls.ControlScale;
                rect.center = center;
            }

            Color fill = selected
                ? new Color(1f, 0.72f, 0.08f, 0.82f)
                : touchControl
                    ? new Color(0.04f, 0.35f, 0.43f, 0.72f)
                    : new Color(0.08f, 0.16f, 0.22f, 0.86f);
            GUI.color = selected ? NexusVisualTheme.Yellow : new Color(0.34f, 0.84f, 0.90f, 0.95f);
            GUI.DrawTexture(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f),
                Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(rect, item.title, selected ? selectedStyle : itemStyle);

            if (selected)
            {
                float handleSize = Mathf.Clamp(Mathf.Min(width, height) * 0.075f, 24f, 38f);
                Rect handle = new Rect(rect.xMax - handleSize, rect.yMax - handleSize,
                    handleSize, handleSize);
                GUI.color = new Color(1f, 0.82f, 0.08f, 1f);
                GUI.DrawTexture(handle, Texture2D.whiteTexture);
                GUI.color = Color.black;
                GUI.Label(handle, "↘", NexusVisualTheme.Button(16));
                GUI.color = old;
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
