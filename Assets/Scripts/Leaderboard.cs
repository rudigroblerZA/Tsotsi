using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// Top runs on this device, best first, saved in PlayerPrefs.
public class Leaderboard
{
    public const int Size = 5;
    const string Key = "leaderboard";
    const string NameKey = "player_name";
    public const int MaxNameLength = 10;
    const string LegacyBestKey = "best_score";   // single best score saved by earlier versions

    public struct Entry
    {
        public int score, distance, loot;
        public string name;
    }

    public readonly List<Entry> Entries = new List<Entry>();
    /// The name used last time, offered as the default for the next entry.
    public string LastName { get; private set; }
    public int Best { get { return Entries.Count > 0 ? Entries[0].score : 0; } }

    public Leaderboard()
    {
        foreach (string row in PlayerPrefs.GetString(Key, "").Split(';'))
        {
            string[] f = row.Split(':');
            var e = new Entry();
            e.name = f.Length > 3 ? f[3] : "TSOTSI";   // boards saved before names existed have 3 fields
            if (f.Length >= 3 && int.TryParse(f[0], out e.score) && int.TryParse(f[1], out e.distance) && int.TryParse(f[2], out e.loot))
                Entries.Add(e);
        }
        if (Entries.Count > Size) Entries.RemoveRange(Size, Entries.Count - Size);

        LastName = PlayerPrefs.GetString(NameKey, "TSOTSI");

        int legacy = PlayerPrefs.GetInt(LegacyBestKey, 0);
        if (Entries.Count == 0 && legacy > 0) Entries.Add(new Entry { score = legacy, distance = legacy, loot = 0, name = LastName });
    }

    /// Records a run. Returns its position on the board (0 = first) or -1 if it didn't make it.
    public int Submit(int score, int distance, int loot)
    {
        if (score <= 0) return -1;
        int rank = 0;
        while (rank < Entries.Count && Entries[rank].score >= score) rank++;   // ties rank below older runs
        if (rank >= Size) return -1;

        Entries.Insert(rank, new Entry { score = score, distance = distance, loot = loot, name = LastName });
        if (Entries.Count > Size) Entries.RemoveAt(Size);

        Save();
        return rank;
    }

    /// Letters, digits and spaces only, upper case, so names can't break the save format.
    public static string Clean(string raw)
    {
        var sb = new StringBuilder();
        foreach (char c in raw.ToUpperInvariant())
            if ((char.IsLetterOrDigit(c) || c == ' ') && sb.Length < MaxNameLength) sb.Append(c);
        return sb.ToString();
    }

    /// Puts a name on the run at rank and remembers it for next time.
    public void Rename(int rank, string name)
    {
        name = Clean(name).Trim();
        if (name.Length == 0 || rank < 0 || rank >= Entries.Count) return;
        Entry e = Entries[rank];
        e.name = name;
        Entries[rank] = e;
        LastName = name;
        PlayerPrefs.SetString(NameKey, name);
        Save();
    }

    void Save()
    {
        var sb = new StringBuilder();
        foreach (Entry e in Entries)
        {
            if (sb.Length > 0) sb.Append(';');
            sb.Append(e.score).Append(':').Append(e.distance).Append(':').Append(e.loot).Append(':').Append(e.name);
        }
        PlayerPrefs.SetString(Key, sb.ToString());
        PlayerPrefs.Save();
    }
}
