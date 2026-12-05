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
        new Item("health", "VIDA / COLETE", new Rect(0.025f, 0.78f, 0.27f, 0.105f)),
        new Item("ammo", "ARMA / MUNICAO", new Rect(0.70f, 0.86f, 0.27f, 0.105f)),
        new Item("crosshair", "MIRA", new Rect(0.46f, 0.465f, 0.08f, 0.07f)),
        new Item("minimap", "MINIMAPA", new Rect(0.02f, 0.02f, 0.20f, 0.20f))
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

    private static Texture2D editorDisc;

    private static Texture2D GetEditorDisc()
    {
        if (editorDisc != null) return editorDisc;
        const int size = 64;
        editorDisc = new Texture2D(size, size, TextureFormat.RGBA32, false);
        editorDisc.hideFlags = HideFlags.HideAndDontSave;
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2(31.5f, 31.5f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), center);
            float a = Mathf.Clamp01(31f - d + 0.75f);
            pixels[y * size + x] = new Color(1f, 1f, 1f, a);
        }
        editorDisc.SetPixels(pixels);
        editorDisc.Apply(false, true);
        return editorDisc;
    }

    private static void DrawPreviewButton(Vector2 center, float diameter, string symbol, string caption, bool primary, float width, float height)
    {
        float size = diameter * Mathf.Min(width, height);
        Rect rect = new Rect(center.x * width - size * 0.5f, (1f - center.y) * height - size * 0.5f, size, size);
        Color old = GUI.color;
        GUI.color = primary ? new Color(1f, 0.78f, 0.08f, 0.42f) : new Color(0.08f, 0.13f, 0.17f, 0.72f);
        GUI.DrawTexture(rect, GetEditorDisc());
        GUI.color = new Color(1f, 0.82f, 0.12f, 0.72f);
        GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f), GetEditorDisc());
        GUI.color = Color.white;
        GUIStyle symbolStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.Clamp((int)(size * 0.28f), 10, 22) };
        symbolStyle.normal.textColor = Color.white;
        GUI.Label(rect, symbol, symbolStyle);
        GUIStyle captionStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp((int)(height * 0.018f), 8, 11) };
        captionStyle.normal.textColor = new Color(0.88f, 0.94f, 0.96f, 0.9f);
        GUI.Label(new Rect(rect.x - 12f, rect.yMax - 1f, rect.width + 24f, 16f), caption, captionStyle);
        GUI.color = old;
    }

    public static void DrawEditor(Rect viewport)
    {
        GUI.BeginGroup(viewport);
        float width = viewport.width;
        float height = viewport.height;
        Event evt = Event.current;
        Color old = GUI.color;

        // Tactical preview canvas: quiet background, subtle lane lines and a clear reticle.
        GUI.color = new Color(0.025f, 0.045f, 0.065f, 0.98f);
        GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
        GUI.color = new Color(0.18f, 0.28f, 0.34f, 0.34f);
        GUI.DrawTexture(new Rect(0f, height * 0.54f, width, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(width * 0.5f, 0f, 1f, height), Texture2D.whiteTexture);
        GUI.color = new Color(0.52f, 0.78f, 0.82f, 0.7f);
        GUI.Label(new Rect(10f, 5f, width - 20f, 20f), "PRÉVIA DA PARTIDA  •  TOQUE E ARRASTE OS CONTROLES", GUI.skin.label);

        // Compact information groups, using their actual saved positions.
        for (int i = 0; i < Data.items.Count; i++)
        {
            Item item = Data.items[i];
            Rect rect = new Rect(item.rect.x * width, item.rect.y * height,
                item.rect.width * width, item.rect.height * height);
            bool selected = item.id == selectedId;
            Color fill = selected ? new Color(0.05f, 0.62f, 0.64f, 0.62f) : new Color(0.035f, 0.07f, 0.09f, 0.70f);
            GUI.color = fill;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = selected ? new Color(0.42f, 1f, 0.9f, 1f) : new Color(0.48f, 0.75f, 0.78f, 0.7f);
            GUI.Box(rect, GUIContent.none);
            GUI.color = Color.white;
            GUIStyle itemStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.Clamp((int)(height * 0.022f), 9, 13) };
            itemStyle.normal.textColor = new Color(0.92f, 0.97f, 0.98f, 0.94f);
            GUI.Label(rect, item.title, itemStyle);
            if (selected)
            {
                Rect handle = new Rect(rect.xMax - 15f, rect.yMax - 15f, 15f, 15f);
                GUI.color = new Color(1f, 0.82f, 0.08f, 1f);
                GUI.DrawTexture(handle, Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }

        // Touch controls are represented as circular controls, not giant rectangular hitboxes.
        DrawPreviewButton(new Vector2(0.15f, 0.25f), 0.27f, "●", "MOVIMENTO", true, width, height);
        DrawPreviewButton(new Vector2(0.87f, 0.66f), 0.13f, "●", "ATIRAR", true, width, height);
        DrawPreviewButton(new Vector2(0.70f, 0.80f), 0.072f, "◎", "MIRAR", false, width, height);
        DrawPreviewButton(new Vector2(0.96f, 0.82f), 0.066f, "↓", "AGACHAR", false, width, height);
        DrawPreviewButton(new Vector2(0.96f, 0.55f), 0.066f, "⇄", "ARMA", false, width, height);
        DrawPreviewButton(new Vector2(0.69f, 0.55f), 0.066f, "»", "DESLIZAR", false, width, height);
        DrawPreviewButton(new Vector2(0.30f, 0.52f), 0.066f, "↻", "RECARREGAR", false, width, height);
        DrawPreviewButton(new Vector2(0.08f, 0.43f), 0.066f, "◆", "GRANADA", false, width, height);
        DrawPreviewButton(new Vector2(0.19f, 0.43f), 0.066f, "↑", "PULAR", false, width, height);
        GUI.color = old;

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
