using Godot;

// impostazioni salvate su file — volume, sensibilità, FPS, difficoltà
public static class Settings
{
    // ── Values ────────────────────────────────────────────────────────────────
    public static float MasterVolume = 0.85f;   // 0–1 linear
    public static float MusicVolume  = 0.80f;
    public static float SfxVolume    = 0.90f;
    public static bool  Muted        = false;
    public static bool  Fullscreen   = false;
    public static bool  ShowFps      = false;
    public static int   Language     = 0;        // 0=EN, 1=IT

    // ── Best scores (persisted across sessions) ───────────────────────────────
    public static int   BestRound    = 0;
    public static int   BestPoints   = 0;

    // ── Persistence ───────────────────────────────────────────────────────────
    private const string FilePath = "user://settings.cfg";
    private const string Sec      = "s";

    public static void Save()
    {
        var cfg = new ConfigFile();
        cfg.SetValue(Sec, "master",     MasterVolume);
        cfg.SetValue(Sec, "music",      MusicVolume);
        cfg.SetValue(Sec, "sfx",        SfxVolume);
        cfg.SetValue(Sec, "muted",      Muted);
        cfg.SetValue(Sec, "fs",         Fullscreen);
        cfg.SetValue(Sec, "showfps",    ShowFps);
        cfg.SetValue(Sec, "lang",       Language);
        cfg.SetValue(Sec, "bestRound",  BestRound);
        cfg.SetValue(Sec, "bestPoints", BestPoints);
        cfg.Save(FilePath);
    }

    public static void Load()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(FilePath) != Error.Ok) return;
        MasterVolume = (float)cfg.GetValue(Sec, "master",     0.85f);
        MusicVolume  = (float)cfg.GetValue(Sec, "music",      0.80f);
        SfxVolume    = (float)cfg.GetValue(Sec, "sfx",        0.90f);
        Muted        = (bool) cfg.GetValue(Sec, "muted",      false);
        Fullscreen   = (bool) cfg.GetValue(Sec, "fs",         false);
        ShowFps      = (bool) cfg.GetValue(Sec, "showfps",    false);
        Language     = (int)  cfg.GetValue(Sec, "lang",       0);
        BestRound    = (int)  cfg.GetValue(Sec, "bestRound",  0);
        BestPoints   = (int)  cfg.GetValue(Sec, "bestPoints", 0);
    }

    // ── Apply ─────────────────────────────────────────────────────────────────

    // applica le impostazioni ai vari sottosistemi Godot
    public static void Apply()
    {
        ApplyAudio();
        ApplyDisplay();
        ApplyLanguage();
    }

    public static void ApplyAudio()
    {
        AudioManager.Instance?.SetMasterVolume(MasterVolume);
        AudioManager.Instance?.SetMusicVolume(MusicVolume);
        AudioManager.Instance?.SetSfxVolume(SfxVolume);
        AudioManager.Instance?.SetMuted(Muted);
    }

    public static void ApplyDisplay()
    {
        DisplayServer.WindowSetMode(Fullscreen
            ? DisplayServer.WindowMode.Fullscreen
            : DisplayServer.WindowMode.Windowed);
    }

    public static void ApplyLanguage()
    {
        Loc.Current = Language == 1 ? Loc.Lang.IT : Loc.Lang.EN;
    }
}
