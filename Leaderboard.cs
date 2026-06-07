using Godot;
using System;
using System.Collections.Generic;

// classifica top-5 salvata su file — ordine: round più alto, poi punti
public static class Leaderboard
{
    public struct Entry
    {
        public int    Round;
        public int    Points;
        public int    Kills;
        public string Date;
    }

    public const int MaxEntries = 5;

    private static readonly Entry[] _entries = new Entry[MaxEntries];
    private static int  _count  = 0;
    private static bool _loaded = false;

    public static int   Count      => _count;
    public static Entry Get(int i) => _entries[i];

    // ── Public API ────────────────────────────────────────────────────────────

    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        _count  = 0;

        var cfg = new ConfigFile();
        if (cfg.Load("user://leaderboard.cfg") != Error.Ok) return;

        int n = Mathf.Min((int)(long)cfg.GetValue("meta", "count", (long)0), MaxEntries);
        for (int i = 0; i < n; i++)
        {
            string sec = $"entry_{i}";
            _entries[_count++] = new Entry
            {
                Round  = (int)(long)cfg.GetValue(sec, "round",  (long)0),
                Points = (int)(long)cfg.GetValue(sec, "points", (long)0),
                Kills  = (int)(long)cfg.GetValue(sec, "kills",  (long)0),
                Date   = (string)cfg.GetValue(sec, "date", ""),
            };
        }
    }

    // prova a inserire nella top-5, ritorna true se è un nuovo record
    public static bool Submit(int round, int points, int kills)
    {
        Load();

        var newEntry = new Entry
        {
            Round  = round,
            Points = points,
            Kills  = kills,
            Date   = DateTime.Now.ToString("yyyy-MM-dd"),
        };

        bool qualifies;
        if (_count < MaxEntries)
        {
            qualifies = true;
        }
        else
        {
            // Compare against the current worst (last after sort = lowest rank)
            if (_count == 0) return false; // safety guard: empty leaderboard
            var worst = _entries[_count - 1];
            qualifies = round > worst.Round || (round == worst.Round && points > worst.Points);
        }

        if (!qualifies) return false;

        // Insert — overwrite last slot if full, then sort
        if (_count < MaxEntries) _count++;
        _entries[_count - 1] = newEntry;

        Array.Sort(_entries, 0, _count, Comparer<Entry>.Create((a, b) =>
            a.Round != b.Round
                ? b.Round.CompareTo(a.Round)
                : b.Points.CompareTo(a.Points)));

        Save();
        return true;
    }

    // ── Persistence ───────────────────────────────────────────────────────────

    private static void Save()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("meta", "count", (long)_count);
        for (int i = 0; i < _count; i++)
        {
            string sec = $"entry_{i}";
            cfg.SetValue(sec, "round",  (long)_entries[i].Round);
            cfg.SetValue(sec, "points", (long)_entries[i].Points);
            cfg.SetValue(sec, "kills",  (long)_entries[i].Kills);
            cfg.SetValue(sec, "date",   _entries[i].Date);
        }
        cfg.Save("user://leaderboard.cfg");
    }
}
