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

    private const string SaveKey = "NEXUS_STRIKE_HUD_LAYOUT_V1";
    private static LayoutData data;
    private static string selectedId = "";
    private static bool dragging;
    private static bool resizing;
    private static Vector2 lastPointer;

    private static readonly Item[] Defaults =
    {
        new Item("score", "PLACAR / TEMPO", new Rect(0.405f, 0.018f, 0.19f, 0.095f)),
        new Item("killfeed", "FEED DE ELIMINACOES", new Rect(0.72f, 0.135f, 0.26f, 0.19f)),
        new Item("health", "VIDA", new Rect(0.025f, 0.835f, 0.27f, 0.12f)),
        new Item("ammo", "ARMA / MUNICAO", new Rect(0.71f, 0.835f, 0.265f, 0.12f)),
        new Item("crosshair", "MIRA", new Rect(0.46f, 0.465f, 0.08f, 0.07f)),
        new Item("minimap", "MINIMAPA", new Rect(0.025f, 0.025f, 0.19f, 0.22f))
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
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                LayoutData loaded = JsonUtility.FromJson<LayoutData>(json);
                if (loaded != null && loaded.items != null && loaded.items.Count == Defaults.Length)
                {
                    bool valid = true;
                    foreach (Item item in loaded.items)
                    {
                        if (item == null || string.IsNullOrEmpty(item.id))
                        {
                            valid = false;
                            break;
                        }
                    }
                    if (valid)
                        data = loaded;
                }
            }
            catch (Exception)
            {
                data = new LayoutData();
            }
        }

        if (data.items.Count == 0)
        {
            for (int i = 0; i < Defaults.Length; i++)
                data.items.Add(new Item(Defaults[i].id, Defaults[i].title, Defaults[i].rect));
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
            fontSize = Mathf.Clamp(Screen.height / 76, 10, 14),
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        hint.normal.textColor = new Color(0.68f, 0.82f, 0.85f);

        Color old = GUI.color;
        GUI.color = new Color(0.025f, 0.045f, 0.055f, 0.92f);
        GUI.Box(new Rect(0f, 0f, width, height), GUIContent.none);
        GUI.color = old;

        GUI.Label(new Rect(6f, 4f, width - 12f, 22f),
            "PREVIA  -  ARRASTE PARA MOVER / PUXE O CANTO PARA REDIMENSIONAR", hint);

        for (int i = 0; i < Data.items.Count; i++)
        {
            Item item = Data.items[i];
            Rect rect = new Rect(item.rect.x * width, item.rect.y * height,
                item.rect.width * width, item.rect.height * height);
            bool selected = item.id == selectedId;

            Color previous = GUI.color;
            GUI.color = selected
                ? new Color(0.03f, 0.58f, 0.60f, 0.85f)
                : new Color(0.08f, 0.18f, 0.22f, 0.78f);
            GUI.Box(rect, item.title);
            GUI.color = previous;

            if (selected)
            {
                Rect handle = new Rect(rect.xMax - 18f, rect.yMax - 18f, 18f, 18f);
                GUI.color = new Color(0.35f, 1f, 0.88f, 1f);
                GUI.Box(handle, "+");
                GUI.color = previous;
            }
        }

        HandlePointer(evt, width, height);
        GUI.EndGroup();
    }

    private static void HandlePointer(Event evt, float width, float height)
    {
        if (evt == null)
            return;

        if (evt.type == EventType.MouseDown && evt.button == 0)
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
                Rect handle = new Rect(rect.xMax - 22f, rect.yMax - 22f, 22f, 22f);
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
        else if (evt.type == EventType.MouseDrag && (dragging || resizing))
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
                selected.rect.height = Mathf.Clamp(selected.rect.height, 0.035f, 0.28f);
                selected.rect.x = Mathf.Clamp(selected.rect.x, 0f, 1f - selected.rect.width);
                selected.rect.y = Mathf.Clamp(selected.rect.y, 0f, 1f - selected.rect.height);
                lastPointer = evt.mousePosition;
                evt.Use();
            }
        }
        else if (evt.type == EventType.MouseUp && (dragging || resizing))
        {
            dragging = false;
            resizing = false;
            Save();
            evt.Use();
        }
    }
}
