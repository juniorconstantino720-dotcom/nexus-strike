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

    // ---- Local competitive rank/class (no servers, no matchmaking) ----
    public static int RankPoints => TotalXP / 10 + TotalKills * 25 + TotalHeadshots * 10;
    public static string CompetitiveRank
    {
        get
        {
            int points = RankPoints;
            if (points < 500) return "BRONZE";
            if (points < 1500) return "PRATA";
            if (points < 3500) return "OURO";
            if (points < 7000) return "PLATINA";
            if (points < 12000) return "DIAMANTE";
            return "MESTRE";
        }
    }
    public static string OperatorClass
    {
        get
        {
            if (TotalKills <= 0) return "RECRUTA";
            float hsRatio = TotalHeadshots / (float)Mathf.Max(1, TotalKills);
            if (hsRatio >= 0.35f) return "ATIRADOR";
            if (hsRatio >= 0.20f) return "ASSALTO";
            return "SUPORTE";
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

    // ---- Round 9: local credits for the cosmetic store (no real money).
    // Earned in matches/missions; a one-time starter grant makes the store
    // usable on first open. Stored per account like the rest of progress.
    public static int Credits
    {
        get
        {
            string key = preferenceKey + "_CREDITS";
            if (!PlayerPrefs.HasKey(key))
            {
                PlayerPrefs.SetInt(key, 1000);
                PlayerPrefs.Save();
            }
            return Mathf.Max(0, PlayerPrefs.GetInt(key, 0));
        }
    }

    public static void AddCredits(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(preferenceKey + "_CREDITS",
            Mathf.Min(9999999, Credits + amount));
        PlayerPrefs.Save();
    }

    public static bool SpendCredits(int amount)
    {
        if (amount < 0 || Credits < amount) return false;
        PlayerPrefs.SetInt(preferenceKey + "_CREDITS", Credits - amount);
        PlayerPrefs.Save();
        return true;
    }

    public static void AddXP(int amount)
    {
        if (amount <= 0) return;
        totalXP = Mathf.Min(99999999, totalXP + amount);
        PlayerPrefs.SetInt(preferenceKey, totalXP);
        PlayerPrefs.Save();
    }

    // ---- Local stats + daily/weekly missions (no Firebase, no purchases) ----
    public const int DailyKillGoal = 10;
    public const int WeeklyKillGoal = 50;
    private static int sessionKills;
    public static int SessionKills => sessionKills;
    public static int PassTier => 1 + Level / 2;
    public static int NextPassTierLevel => (Level / 2 + 1) * 2;
    public static int WeeklyKills
    {
        get
        {
            string week = WeekKey();
            return PlayerPrefs.GetString(preferenceKey + "_WEEK", "") == week
                ? PlayerPrefs.GetInt(preferenceKey + "_WEEKLY", 0) : 0;
        }
    }
    private static string WeekKey()
    {
        System.Globalization.CultureInfo culture = System.Globalization.CultureInfo.InvariantCulture;
        int week = culture.Calendar.GetWeekOfYear(DateTime.Now,
            System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
        return DateTime.Now.Year + "W" + week;
    }
    public static int TotalKills => PlayerPrefs.GetInt(preferenceKey + "_KILLS", 0);
    public static int TotalHeadshots => PlayerPrefs.GetInt(preferenceKey + "_HS", 0);
    public static int DailyKills
    {
        get
        {
            string today = DateTime.Now.ToString("yyyyMMdd");
            return PlayerPrefs.GetString(preferenceKey + "_DAY", "") == today
                ? PlayerPrefs.GetInt(preferenceKey + "_DAILY", 0) : 0;
        }
    }

    /// <summary>Returns true on the kill that completes today's mission.</summary>
    public static bool RegisterKill(bool headshot)
    {
        sessionKills++;
        string week = WeekKey();
        int weekly = WeeklyKills + 1;
        PlayerPrefs.SetString(preferenceKey + "_WEEK", week);
        PlayerPrefs.SetInt(preferenceKey + "_WEEKLY", weekly);
        if (weekly == WeeklyKillGoal)
        {
            AddXP(500);
            AddCredits(800);
        }
        PlayerPrefs.SetInt(preferenceKey + "_KILLS", TotalKills + 1);
        if (headshot)
            PlayerPrefs.SetInt(preferenceKey + "_HS", TotalHeadshots + 1);
        string today = DateTime.Now.ToString("yyyyMMdd");
        int daily = DailyKills + 1;
        PlayerPrefs.SetString(preferenceKey + "_DAY", today);
        PlayerPrefs.SetInt(preferenceKey + "_DAILY", daily);
        PlayerPrefs.Save();
        AddCredits(10);
        if (daily == DailyKillGoal)
        {
            AddXP(200);
            AddCredits(300);
            return true;
        }
        return false;
    }

    private static int XPRequiredForLevel(int level)
    {
        return 1000 + Mathf.Max(0, level - 1) * 250;
    }
}
