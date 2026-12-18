using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// NexusSave — versioned JSON save file replacing PlayerPrefs for game
/// settings/progress (NOT for account/login: NexusSecureStore and
/// NexusAccountService keep their own storage and are never read here).
///
/// File: Application.persistentDataPath/nexus-save-v1.json
/// Shape (JsonUtility has no Dictionary support, so pairs are lists):
///   { "version": 1,
///     "ints":    [ { "key": "...", "value": 0 } ],
///     "floats":  [ { "key": "...", "value": 0.0 } ],
///     "strings": [ { "key": "...", "value": "..." } ] }
///
/// Semantics mirror PlayerPrefs: Set* only changes memory; call Save()
/// to persist. First load (no save file yet) imports the known legacy
/// PlayerPrefs keys listed in MigrateFromPlayerPrefs() and writes the
/// JSON file once. PlayerPrefs itself is never modified or deleted, so
/// rollback to an older build keeps working.
///
/// Main-thread only (Application.persistentDataPath / PlayerPrefs).
/// Not encrypted: never store tokens, passwords or other secrets here.
/// </summary>
public static class NexusSave
{
    public const int CurrentVersion = 1;
    private const string FileName = "nexus-save-v1.json";

    // Upper bound (exclusive) for enumerating dynamic PlayerPrefs keys
    // during migration, e.g. NEXUS_OWN_SKIN_&lt;i&gt;. PlayerPrefs cannot list
    // its keys, so indices >= this bound are NOT migrated. Today's
    // catalogs are tiny (9 skins / 5 stickers / 5 charms); raise this if
    // a catalog ever approaches it.
    private const int DynamicIndexBound = 256;

    private static readonly Dictionary<string, int> Ints =
        new Dictionary<string, int>();
    private static readonly Dictionary<string, float> Floats =
        new Dictionary<string, float>();
    private static readonly Dictionary<string, string> Strings =
        new Dictionary<string, string>();

    private static bool _loaded;
    private static bool _dirty;
    // A save written by a newer build: load it read-only instead of
    // overwriting (and silently downgrading) it on Save().
    private static bool _futureVersion;
    private static string _filePath;

    /// <summary>Absolute path of the JSON file (valid after first use).</summary>
    public static string FilePath
    {
        get { EnsureLoaded(); return _filePath; }
    }

    /// <summary>Optional explicit early load + legacy migration at boot.
    /// Every API call also loads lazily, so this is never required.</summary>
    public static void Initialize()
    {
        EnsureLoaded();
    }

    // ---------------------------------------------------------------- API

    public static int GetInt(string key, int defaultValue = 0)
    {
        if (!IsValidKey(key)) return defaultValue;
        EnsureLoaded();
        int value;
        return Ints.TryGetValue(key, out value) ? value : defaultValue;
    }

    public static void SetInt(string key, int value)
    {
        if (!IsValidKey(key)) return;
        EnsureLoaded();
        // One key, one type (like PlayerPrefs): drop other-type entries.
        Floats.Remove(key);
        Strings.Remove(key);
        int old;
        if (!Ints.TryGetValue(key, out old) || old != value)
        {
            Ints[key] = value;
            _dirty = true;
        }
    }

    public static float GetFloat(string key, float defaultValue = 0f)
    {
        if (!IsValidKey(key)) return defaultValue;
        EnsureLoaded();
        float value;
        return Floats.TryGetValue(key, out value) ? value : defaultValue;
    }

    public static void SetFloat(string key, float value)
    {
        if (!IsValidKey(key)) return;
        // NaN/Infinity have no JSON representation; JsonUtility would
        // emit invalid JSON, so refuse them and keep the old value.
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            Debug.LogWarning("[NexusSave] Ignoring non-finite float for key '" + key + "'.");
            return;
        }
        EnsureLoaded();
        Ints.Remove(key);
        Strings.Remove(key);
        float old;
        if (!Floats.TryGetValue(key, out old) || old != value)
        {
            Floats[key] = value;
            _dirty = true;
        }
    }

    public static string GetString(string key, string defaultValue = "")
    {
        if (!IsValidKey(key)) return defaultValue;
        EnsureLoaded();
        string value;
        return Strings.TryGetValue(key, out value) ? value : defaultValue;
    }

    public static void SetString(string key, string value)
    {
        if (!IsValidKey(key)) return;
        EnsureLoaded();
        Ints.Remove(key);
        Floats.Remove(key);
        string stored = value ?? string.Empty;
        string old;
        if (!Strings.TryGetValue(key, out old) || old != stored)
        {
            Strings[key] = stored;
            _dirty = true;
        }
    }

    /// <summary>True if the key exists in any of the three types.</summary>
    public static bool HasKey(string key)
    {
        if (!IsValidKey(key)) return false;
        EnsureLoaded();
        return Ints.ContainsKey(key) || Floats.ContainsKey(key) ||
               Strings.ContainsKey(key);
    }

    /// <summary>Removes the key from all types. In-memory only until Save().</summary>
    public static void DeleteKey(string key)
    {
        if (!IsValidKey(key)) return;
        EnsureLoaded();
        if (Ints.Remove(key) | Floats.Remove(key) | Strings.Remove(key))
            _dirty = true;
    }

    /// <summary>
    /// Persists to disk atomically: write nexus-save-v1.json.tmp in the
    /// same directory, then move/replace over the real file, so a crash
    /// or kill mid-write never leaves a truncated save. Returns false
    /// (and keeps the dirty flag, so a later Save() retries) on IO
    /// failure or when the on-disk file is from a newer version.
    /// No-op returning true when nothing changed and the file exists.
    /// </summary>
    public static bool Save()
    {
        EnsureLoaded();
        if (_futureVersion)
        {
            Debug.LogWarning("[NexusSave] Save file is from a newer version; refusing to overwrite it.");
            return false;
        }
        if (!_dirty && File.Exists(_filePath))
            return true;

        string tmpPath = _filePath + ".tmp";
        try
        {
            string directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string json = JsonUtility.ToJson(BuildData(), true);
            File.WriteAllText(tmpPath, json, new UTF8Encoding(false));

            if (File.Exists(_filePath))
            {
                try
                {
                    // Atomic replace where the platform supports it.
                    File.Replace(tmpPath, _filePath, null);
                }
                catch (Exception)
                {
                    // Fallback (some mobile filesystems): delete + move.
                    // Small non-atomic window; the .tmp is already complete.
                    File.Delete(_filePath);
                    File.Move(tmpPath, _filePath);
                }
            }
            else
            {
                File.Move(tmpPath, _filePath);
            }

            _dirty = false;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[NexusSave] Save failed: " + e.Message);
            TryDelete(tmpPath);
            return false;
        }
    }

    // ------------------------------------------------------------- loading

    private static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true; // set first: no re-entry, even on failure paths
        try
        {
            _filePath = Path.Combine(Application.persistentDataPath, FileName);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[NexusSave] No persistentDataPath: " + e.Message);
            _filePath = FileName;
        }

        if (File.Exists(_filePath))
        {
            if (TryLoadFile(_filePath))
                return;
            // Corrupt/unreadable: preserve it for forensics instead of
            // destroying it, then fall through to legacy migration so
            // the player keeps their settings.
            PreserveCorruptFile();
        }

        // First run (or unrecoverable file): import legacy PlayerPrefs.
        try
        {
            MigrateFromPlayerPrefs();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[NexusSave] PlayerPrefs migration failed: " + e.Message);
        }
        _dirty = true;
        Save(); // creates the file so migration runs exactly once
    }

    private static bool TryLoadFile(string path)
    {
        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrEmpty(json)) return false;
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null) return false;

            if (data.version > CurrentVersion)
            {
                _futureVersion = true;
                Debug.LogWarning("[NexusSave] Save version " + data.version +
                                 " > " + CurrentVersion + "; loading read-only.");
            }
            // version <= 0 (missing field) is treated as the v1 shape.

            Ints.Clear();
            Floats.Clear();
            Strings.Clear();
            if (data.ints != null)
                foreach (IntPair pair in data.ints)
                    if (pair != null && IsValidKey(pair.key))
                        Ints[pair.key] = pair.value;
            if (data.floats != null)
                foreach (FloatPair pair in data.floats)
                    if (pair != null && IsValidKey(pair.key) &&
                        !float.IsNaN(pair.value) && !float.IsInfinity(pair.value))
                        Floats[pair.key] = pair.value;
            if (data.strings != null)
                foreach (StringPair pair in data.strings)
                    if (pair != null && IsValidKey(pair.key))
                        Strings[pair.key] = pair.value ?? string.Empty;

            _dirty = false;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[NexusSave] Load failed for " + path + ": " + e.Message);
            return false;
        }
    }

    private static void PreserveCorruptFile()
    {
        try
        {
            string stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            File.Move(_filePath, _filePath + ".corrupt-" + stamp);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[NexusSave] Could not preserve corrupt save: " + e.Message);
            TryDelete(_filePath);
        }
    }

    private static SaveData BuildData()
    {
        SaveData data = new SaveData();
        data.version = CurrentVersion;
        data.ints = new List<IntPair>(Ints.Count);
        data.floats = new List<FloatPair>(Floats.Count);
        data.strings = new List<StringPair>(Strings.Count);

        // Sorted keys: stable, diff-friendly file contents.
        List<string> keys = new List<string>(Ints.Keys);
        keys.Sort(StringComparer.Ordinal);
        foreach (string key in keys)
            data.ints.Add(new IntPair { key = key, value = Ints[key] });

        keys = new List<string>(Floats.Keys);
        keys.Sort(StringComparer.Ordinal);
        foreach (string key in keys)
            data.floats.Add(new FloatPair { key = key, value = Floats[key] });

        keys = new List<string>(Strings.Keys);
        keys.Sort(StringComparer.Ordinal);
        foreach (string key in keys)
            data.strings.Add(new StringPair { key = key, value = Strings[key] });

        return data;
    }

    // ----------------------------------------------------------- migration

    /// <summary>
    /// One-time import of known legacy PlayerPrefs keys (found by grepping
    /// Assets/Scripts for PlayerPrefs). Only keys that actually exist are
    /// imported; defaults stay with the callers. PlayerPrefs is left
    /// untouched.
    ///
    /// Deliberately NOT imported:
    /// - Account/login keys: "firebase.*" (NexusAccountService) and
    ///   "nexus.auth.*" (NexusSecureStore). Out of scope by design.
    /// - Account progression "NEXUS_PROGRESS_&lt;hash&gt;*" (NexusAccountProgression
    ///   derives the suffix from the account id): PlayerPrefs cannot list
    ///   keys, so the hash cannot be discovered here. Only the fixed
    ///   guest variant is imported; the account layer must migrate its
    ///   own key when it adopts NexusSave.
    /// - Dynamic indices >= DynamicIndexBound (see that constant).
    /// </summary>
    private static void MigrateFromPlayerPrefs()
    {
        string[] intKeys =
        {
            // Performance / display (NexusMobilePerformance, lobby, HUD)
            "NEXUS_TARGET_FPS",
            "NEXUS_QUALITY_PRESET",
            "NEXUS_SHOW_FPS",
            "NEXUS_FPS_MIGRATED_285",
            // Controls (NexusMobileControls)
            "NEXUS_GYRO_ENABLED",
            "NEXUS_GYRO_INVERT_X",
            "NEXUS_GYRO_INVERT_Y",
            "NEXUS_AIM_ASSIST",
            "NEXUS_HUD_R8",
            // Crosshair (NexusStandoffHUD)
            "NEXUS_CROSSHAIR_STYLE",
            "NEXUS_CROSSHAIR_COLOR",
            // Weapon / cosmetics equipped (NexusWeaponSystem, FPSWeapon)
            "NEXUS_SILENCER",
            "NEXUS_WEAPON_SKIN",
            "NEXUS_STICKER",
            "NEXUS_CHARM",
            // Server (NexusLobbyUI) and updater (NexusUpdater)
            "NEXUS_SERVER_PORT",
            "NEXUS_UPDATE_PENDING_BUILD",
            // Guest progression (NexusAccountProgression, guest variant)
            "NEXUS_PROGRESS_GUEST",
            "NEXUS_PROGRESS_GUEST_CREDITS",
            "NEXUS_PROGRESS_GUEST_WEEKLY",
            "NEXUS_PROGRESS_GUEST_KILLS",
            "NEXUS_PROGRESS_GUEST_HS",
            "NEXUS_PROGRESS_GUEST_DAILY",
        };
        foreach (string key in intKeys)
            if (PlayerPrefs.HasKey(key))
                Ints[key] = PlayerPrefs.GetInt(key, 0);

        string[] floatKeys =
        {
            "NEXUS_MASTER_VOLUME",   // NexusMobilePerformance
            "NEXUS_TOUCH_SENS",      // NexusMobileControls / lobbies
            "NEXUS_TOUCH_ADS_SENS",
            "NEXUS_MOUSE_SENS",      // NexusLobbyUI
            "NEXUS_GYRO_SENS",       // NexusMobileControls
            "NEXUS_CONTROL_SCALE",
            "NEXUS_HUD_SCALE",
            "NEXUS_CONTROL_OPACITY",
        };
        foreach (string key in floatKeys)
            if (PlayerPrefs.HasKey(key))
            {
                float value = PlayerPrefs.GetFloat(key, 0f);
                if (!float.IsNaN(value) && !float.IsInfinity(value))
                    Floats[key] = value;
            }

        string[] stringKeys =
        {
            "NEXUS_MODE",                    // lobby / defuse / training
            "NEXUS_SERVER_ADDR",             // NexusLobbyUI
            "NEXUS_STRIKE_HUD_LAYOUT_V3",    // NexusHUDLayout (JSON blob)
            "nexus_daily_reward",            // NexusRound320
            "NEXUS_PROGRESS_GUEST_WEEK",     // guest progression
            "NEXUS_PROGRESS_GUEST_DAY",
        };
        foreach (string key in stringKeys)
            if (PlayerPrefs.HasKey(key))
                Strings[key] = PlayerPrefs.GetString(key, string.Empty);

        // Dynamic int keys with an index suffix (NexusWeaponSystem):
        // ownership flags and StatTrak kill counters per skin.
        string[] dynamicPrefixes =
        {
            "NEXUS_OWN_SKIN_",
            "NEXUS_OWN_STICKER_",
            "NEXUS_OWN_CHARM_",
            "NEXUS_STATTRAK_",
        };
        foreach (string prefix in dynamicPrefixes)
            for (int i = 0; i < DynamicIndexBound; i++)
            {
                string key = prefix + i;
                if (PlayerPrefs.HasKey(key))
                    Ints[key] = PlayerPrefs.GetInt(key, 0);
            }
    }

    // -------------------------------------------------------------- helpers

    private static bool IsValidKey(string key)
    {
        if (!string.IsNullOrEmpty(key)) return true;
        Debug.LogWarning("[NexusSave] Ignoring null/empty key.");
        return false;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception)
        {
            // Best effort only; a stale .tmp is overwritten next Save().
        }
    }

    // -------------------------------------------------------- serializable

    [Serializable]
    private class SaveData
    {
        public int version = CurrentVersion;
        public List<IntPair> ints = new List<IntPair>();
        public List<FloatPair> floats = new List<FloatPair>();
        public List<StringPair> strings = new List<StringPair>();
    }

    [Serializable]
    private class IntPair
    {
        public string key;
        public int value;
    }

    [Serializable]
    private class FloatPair
    {
        public string key;
        public float value;
    }

    [Serializable]
    private class StringPair
    {
        public string key;
        public string value;
    }
}
