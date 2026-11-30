using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// Persistent account-level progression stored locally per authenticated account ID.
/// It is deliberately separate from competitive matchmaking rank.
/// </summary>
public static class NexusAccountProgression
{
    private static string preferenceKey = "NEXUS_PROGRESS_GUEST";
    private static int totalXP;

    public static int TotalXP => totalXP;
    public static int Level
    {
        get
        {
            int level = 1;
            int remaining = totalXP;
            while (level < 100)
            {
                int required = XPRequiredForLevel(level);
                if (remaining < required) break;
                remaining -= required;
                level++;
            }
            return level;
        }
    }

    public static int XPForNextLevel => XPRequiredForLevel(Level);

    public static int XPIntoLevel
    {
        get
        {
            int remaining = totalXP;
            for (int level = 1; level < Level; level++)
                remaining -= XPRequiredForLevel(level);
            return Mathf.Max(0, remaining);
        }
    }

    public static float LevelProgress => Mathf.Clamp01(XPIntoLevel / (float)Mathf.Max(1, XPForNextLevel));

    public static string RankName
    {
        get
        {
            int level = Level;
            if (level <= 5) return "RECRUTA";
            if (level <= 10) return "SOLDADO";
            if (level <= 20) return "CABO";
            if (level <= 30) return "SARGENTO";
            if (level <= 40) return "TENENTE";
            return "CAPITAO";
        }
    }

    public static void Bind(string accountUserId)
    {
        if (string.IsNullOrWhiteSpace(accountUserId))
        {
            preferenceKey = "NEXUS_PROGRESS_GUEST";
        }
        else
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(accountUserId));
                preferenceKey = "NEXUS_PROGRESS_" + BitConverter.ToString(hash).Replace("-", "").Substring(0, 24);
            }
        }

        totalXP = Mathf.Max(0, PlayerPrefs.GetInt(preferenceKey, 0));
    }

    public static void AddXP(int amount)
    {
        if (amount <= 0) return;
        totalXP = Mathf.Min(99999999, totalXP + amount);
        PlayerPrefs.SetInt(preferenceKey, totalXP);
        PlayerPrefs.Save();
    }

    private static int XPRequiredForLevel(int level)
    {
        return 1000 + Mathf.Max(0, level - 1) * 250;
    }
}
