// Last Human — menu principale con selezione mappa e settings
using System;
using Godot;

public partial class MainMenu : Control
{
    private Panel     _settingsPanel;
    private ColorRect _settingsBackdrop;
    private Button    _lbBtn;
    private Panel     _lbPanel;
    private ColorRect _lbBackdrop;
    private Label     _diffLabel;
    private float  _time = 0f;

    // selezione mappa
    private Panel  _mapPanel;
    private Label  _mapNameLabel;
    private Label  _mapDescLabel;
    private Control _mapPreview;
    private int    _selectedMapIndex = 0;

    private static readonly string[] MapKeys = {
        "map_suburb", "map_hospital", "map_factory", "map_church", "map_subway"
    };
    private static readonly string[] DescKeys = {
        "desc_suburb", "desc_hospital", "desc_factory", "desc_church", "desc_subway"
    };
    // Accent color per tema
    private static readonly Color[] MapColors = {
        new(0.50f, 0.42f, 0.22f),  // Suburb: earthy tan
        new(0.22f, 0.72f, 0.42f),  // Hospital: sickly green
        new(0.90f, 0.45f, 0.10f),  // Factory: fire orange
        new(0.55f, 0.28f, 0.80f),  // Church: gothic violet
        new(0.12f, 0.42f, 0.88f),  // Subway: cold blue
    };
    // Per-room fill colors for preview — distinct palette per theme
    private static readonly Color[][] RoomColors = {
        // Suburb: earthy concrete/asphalt
        new[]{ new Color(0.32f,0.28f,0.20f), new Color(0.22f,0.22f,0.18f), new Color(0.28f,0.24f,0.16f), new Color(0.18f,0.22f,0.14f), new Color(0.16f,0.18f,0.22f) },
        // Hospital: dingy green/grey
        new[]{ new Color(0.14f,0.20f,0.16f), new Color(0.10f,0.18f,0.14f), new Color(0.10f,0.16f,0.12f), new Color(0.12f,0.18f,0.14f), new Color(0.08f,0.12f,0.10f) },
        // Factory: warm concrete/rust
        new[]{ new Color(0.20f,0.16f,0.12f), new Color(0.18f,0.14f,0.10f), new Color(0.22f,0.14f,0.08f), new Color(0.16f,0.12f,0.08f), new Color(0.14f,0.12f,0.10f) },
        // Church: deep violet/stone
        new[]{ new Color(0.16f,0.12f,0.22f), new Color(0.12f,0.08f,0.18f), new Color(0.12f,0.08f,0.18f), new Color(0.14f,0.10f,0.20f), new Color(0.10f,0.06f,0.16f) },
        // Subway: dark concrete/steel
        new[]{ new Color(0.10f,0.12f,0.17f), new Color(0.06f,0.07f,0.12f), new Color(0.08f,0.09f,0.14f), new Color(0.08f,0.10f,0.14f), new Color(0.07f,0.08f,0.13f) },
    };

    // particelle cenere che cadono
    private const int NumParticles = 90;
    private readonly float[] _px     = new float[NumParticles];
    private readonly float[] _py     = new float[NumParticles];
    private readonly float[] _pvx    = new float[NumParticles];
    private readonly float[] _pvy    = new float[NumParticles];
    private readonly float[] _psize  = new float[NumParticles];
    private readonly float[] _palpha = new float[NumParticles];
    private readonly RandomNumberGenerator _rng = new();

    public override void _Ready()
    {
        _rng.Randomize();
        var vp = GetViewportRect().Size;
        for (int i = 0; i < NumParticles; i++)
            SpawnParticle(i, true, vp);

        Settings.Load();

        _settingsPanel = GetNode<Panel>("SettingsPanel");
        _settingsPanel.Visible = false;
        _settingsPanel.ZIndex  = 20;

        _settingsBackdrop = new ColorRect
        {
            Color       = new Color(0f, 0f, 0f, 0.60f),
            Size        = GetViewportRect().Size,
            ZIndex      = 15,
            Visible     = false,
            MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(_settingsBackdrop);

        // rimetto il pannello settings come ultimo figlio, altrimenti il backdrop
        // cattura tutti i tocchi prima dei bottoni del pannello
        RemoveChild(_settingsPanel);
        AddChild(_settingsPanel);

        _settingsPanel.VisibilityChanged += () => _settingsBackdrop.Visible = _settingsPanel.Visible;

        GetNode<Button>("PlaySoloButton").Pressed  += OnPlay;
        GetNode<Button>("SettingsButton").Pressed  += () => OpenSettings();
        GetNode<Button>("SettingsPanel/CloseBtn").Pressed += () => CloseSettings();

        // ── Leaderboard button (dynamic — not in .tscn) ───────────────────────
        var settingsBtn = GetNode<Button>("SettingsButton");
        var lbBtn = new Button
        {
            Text     = Loc.Get("leaderboard"),
            Size     = settingsBtn.Size,
            Position = settingsBtn.Position + new Vector2(0f, settingsBtn.Size.Y + 12f),
            ZIndex   = settingsBtn.ZIndex
        };
        lbBtn.AddThemeFontSizeOverride("font_size", settingsBtn.GetThemeFontSize("font_size"));
        lbBtn.Pressed += OpenLeaderboard;
        _lbBtn = lbBtn;
        AddChild(lbBtn);

        _diffLabel = GetNode<Label>("SettingsPanel/DiffValue");
        GetNode<Button>("SettingsPanel/EasyBtn").Pressed   += () => SetDiff(GameManager.Difficulty.Easy);
        GetNode<Button>("SettingsPanel/NormalBtn").Pressed += () => SetDiff(GameManager.Difficulty.Normal);
        GetNode<Button>("SettingsPanel/HardBtn").Pressed   += () => SetDiff(GameManager.Difficulty.Hard);

        // ── Volume sliders ────────────────────────────────────────────────────
        var masterSlider = GetNode<HSlider>("SettingsPanel/MasterSlider");
        var musicSlider  = GetNode<HSlider>("SettingsPanel/MusicSlider");
        var sfxSlider    = GetNode<HSlider>("SettingsPanel/SfxSlider");
        var masterVal    = GetNode<Label>("SettingsPanel/MasterValue");
        var musicVal     = GetNode<Label>("SettingsPanel/MusicValue");
        var sfxVal       = GetNode<Label>("SettingsPanel/SfxValue");

        masterSlider.Value = Settings.MasterVolume * 100f;
        musicSlider.Value  = Settings.MusicVolume  * 100f;
        sfxSlider.Value    = Settings.SfxVolume    * 100f;
        masterVal.Text     = $"{(int)(Settings.MasterVolume * 100f)}%";
        musicVal.Text      = $"{(int)(Settings.MusicVolume  * 100f)}%";
        sfxVal.Text        = $"{(int)(Settings.SfxVolume    * 100f)}%";

        SetupVolumeSlider(masterSlider, masterVal,
            f => Settings.MasterVolume = f,
            f => AudioManager.Instance?.SetMasterVolume(f));
        SetupVolumeSlider(musicSlider, musicVal,
            f => Settings.MusicVolume = f,
            f => AudioManager.Instance?.SetMusicVolume(f));
        SetupVolumeSlider(sfxSlider, sfxVal,
            f => Settings.SfxVolume = f,
            f => AudioManager.Instance?.SetSfxVolume(f));

        // ── Toggles ───────────────────────────────────────────────────────────
        var muteBtn       = GetNode<CheckButton>("SettingsPanel/MuteCheck");
        var fullscreenBtn = GetNode<CheckButton>("SettingsPanel/FullscreenCheck");
        var fpsBtn        = GetNode<CheckButton>("SettingsPanel/FpsCheck");

        muteBtn.ButtonPressed       = Settings.Muted;
        fullscreenBtn.ButtonPressed = Settings.Fullscreen;
        fpsBtn.ButtonPressed        = Settings.ShowFps;

        muteBtn.Toggled += v =>
        {
            Settings.Muted = v;
            AudioManager.Instance?.SetMuted(v);
        };
        fullscreenBtn.Toggled += v =>
        {
            Settings.Fullscreen = v;
            Settings.ApplyDisplay();
        };
        fpsBtn.Toggled += v => Settings.ShowFps = v;

        // ── Language toggle ───────────────────────────────────────────────────
        var langLabel = new Label
        {
            Text     = Loc.Get("language") + ":",
            Size     = new Vector2(120f, 32f),
            Position = fpsBtn.Position + new Vector2(0f, fpsBtn.Size.Y + 12f)
        };
        langLabel.AddThemeFontSizeOverride("font_size", 16);
        langLabel.AddThemeColorOverride("font_color", new Color(0.80f, 0.80f, 0.80f));
        _settingsPanel.AddChild(langLabel);

        var langBtn = new Button
        {
            Text     = Settings.Language == 1 ? "Italiano" : "English",
            Size     = new Vector2(140f, 36f),
            Position = langLabel.Position + new Vector2(130f, -2f)
        };
        langBtn.AddThemeFontSizeOverride("font_size", 16);
        langBtn.Pressed += () =>
        {
            Settings.Language = Settings.Language == 0 ? 1 : 0;
            Settings.ApplyLanguage();
            langBtn.Text = Settings.Language == 1 ? "Italiano" : "English";
            Settings.Save();
        };
        _settingsPanel.AddChild(langBtn);

        // ── Reset button ──────────────────────────────────────────────────────
        GetNode<Button>("SettingsPanel/ResetBtn").Pressed += () =>
        {
            Settings.MasterVolume = 0.85f;
            Settings.MusicVolume  = 0.80f;
            Settings.SfxVolume    = 0.90f;
            Settings.Muted        = false;
            Settings.Fullscreen   = false;
            Settings.ShowFps      = false;

            masterSlider.Value          = 85f;
            musicSlider.Value           = 80f;
            sfxSlider.Value             = 90f;
            muteBtn.ButtonPressed       = false;
            fullscreenBtn.ButtonPressed = false;
            fpsBtn.ButtonPressed        = false;

            Settings.Apply();
        };

        Leaderboard.Load();
        BuildLeaderboardPanel();

        UpdateDiffLabel();
        CallDeferred(MethodName.StartMenuMusic);
        CallDeferred(MethodName.ApplyLoadedSettings);
        CallDeferred(MethodName.ShowIntroSplash);
    }

    // ── Leaderboard panel (built once, shown/hidden on demand) ────────────────

    private void BuildLeaderboardPanel()
    {
        var vp  = GetViewportRect().Size;
        float pw = Mathf.Min(640f, vp.X * 0.88f);
        float ph = 80f + Leaderboard.MaxEntries * 42f;
        float px = (vp.X - pw) / 2f;
        float py = (vp.Y - ph) / 2f;

        // Full-screen backdrop — blocks main menu interaction and closes on click
        _lbBackdrop = new ColorRect
        {
            Color       = new Color(0f, 0f, 0f, 0.72f),
            Size        = vp,
            ZIndex      = 195,
            Visible     = false,
            MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(_lbBackdrop);
        _lbBackdrop.GuiInput += e =>
        {
            if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
                CloseLeaderboard();
        };

        _lbPanel = new Panel
        {
            Size     = new Vector2(pw, ph),
            Position = new Vector2(px, py),
            ZIndex   = 200,
            Visible  = false
        };
        AddChild(_lbPanel);
        _lbPanel.VisibilityChanged += () => _lbBackdrop.Visible = _lbPanel.Visible;

        var title = new Label
        {
            Text                = Loc.Get("lb_title"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(pw, 42f),
            Position            = new Vector2(0f, 8f)
        };
        title.AddThemeFontSizeOverride("font_size", 24);
        title.AddThemeColorOverride("font_color", new Color(0.95f, 0.85f, 0.15f));
        _lbPanel.AddChild(title);

        // Entry rows — created once; refreshed in OpenLeaderboard()
        for (int i = 0; i < Leaderboard.MaxEntries; i++)
        {
            var lbl = new Label
            {
                Name                = $"LBRow{i}",
                Text                = "",
                HorizontalAlignment = HorizontalAlignment.Center,
                Size                = new Vector2(pw, 36f),
                Position            = new Vector2(0f, 52f + i * 42f)
            };
            lbl.AddThemeFontSizeOverride("font_size", 18);
            lbl.AddThemeColorOverride("font_color", new Color(0.88f, 0.88f, 0.88f));
            _lbPanel.AddChild(lbl);
        }

        var closeBtn = new Button
        {
            Text     = Loc.Get("close"),
            Size     = new Vector2(120f, 40f),
            Position = new Vector2((pw - 120f) / 2f, ph - 48f)
        };
        closeBtn.AddThemeFontSizeOverride("font_size", 16);
        closeBtn.Pressed += CloseLeaderboard;
        _lbPanel.AddChild(closeBtn);
    }

    private void CloseLeaderboard() => _lbPanel.Visible = false;

    private void OpenLeaderboard()
    {
        Leaderboard.Load();
        for (int i = 0; i < Leaderboard.MaxEntries; i++)
        {
            var lbl = _lbPanel.GetNodeOrNull<Label>($"LBRow{i}");
            if (lbl == null) continue;
            if (i < Leaderboard.Count)
            {
                var e = Leaderboard.Get(i);
                lbl.Text = Loc.Fmt("lb_entry", i + 1, e.Round, e.Kills, e.Points.ToString("N0"), e.Date);
            }
            else
            {
                lbl.Text = Loc.Fmt("lb_empty", i + 1);
            }
        }
        _lbPanel.Visible = true;
    }

    private void ApplyLoadedSettings() => Settings.Apply();

    private void OpenSettings()
    {
        _lbBtn.Disabled        = true;
        _settingsPanel.Visible = true;
    }

    private void CloseSettings()
    {
        Settings.Save();
        Settings.Apply();
        _settingsPanel.Visible = false;
        _lbBtn.Disabled        = false;
    }

    private void SpawnParticle(int i, bool anywhere, Vector2 vp)
    {
        _px[i]    = _rng.RandfRange(0f, vp.X);
        _py[i]    = anywhere ? _rng.RandfRange(0f, vp.Y) : _rng.RandfRange(-24f, -4f);
        _pvx[i]   = _rng.RandfRange(-22f, 22f);
        _pvy[i]   = _rng.RandfRange(24f, 68f);
        _psize[i] = _rng.RandfRange(1.0f, 3.8f);
        _palpha[i]= _rng.RandfRange(0.12f, 0.60f);
    }

    // splash iniziale — schermata nera col titolo prima del menu
    private void ShowIntroSplash()
    {
        var vp = GetViewportRect().Size;
        var bg = new ColorRect
        {
            Color       = Colors.Black,
            Size        = vp,
            ZIndex      = 999,
            MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(bg);

        var title = new Label
        {
            Text                = "LAST HUMAN",
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(vp.X, 80f),
            Position            = new Vector2(0f, vp.Y * 0.36f),
            ZIndex              = 1000
        };
        title.AddThemeFontSizeOverride("font_size", 72);
        title.AddThemeColorOverride("font_color", new Color(0.85f, 0.08f, 0.08f));
        AddChild(title);

        var titleSub = new Label
        {
            Text                = "SURVIVAL",
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(vp.X, 60f),
            Position            = new Vector2(0f, vp.Y * 0.36f + 68f),
            ZIndex              = 1000
        };
        titleSub.AddThemeFontSizeOverride("font_size", 42);
        titleSub.AddThemeColorOverride("font_color", new Color(0.72f, 0.06f, 0.06f));
        AddChild(titleSub);

        var sub = new Label
        {
            Text                = Loc.Get("subtitle"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(vp.X, 30f),
            Position            = new Vector2(0f, vp.Y * 0.36f + 120f),
            ZIndex              = 1000
        };
        sub.AddThemeFontSizeOverride("font_size", 16);
        sub.AddThemeColorOverride("font_color", new Color(0.50f, 0.50f, 0.55f, 0.55f));
        AddChild(sub);

        var tw = CreateTween();
        tw.TweenInterval(1.5f);
        tw.TweenProperty(bg,       "modulate:a", 0f, 0.6f);
        tw.Parallel().TweenProperty(title,    "modulate:a", 0f, 0.6f);
        tw.Parallel().TweenProperty(titleSub, "modulate:a", 0f, 0.6f);
        tw.Parallel().TweenProperty(sub,      "modulate:a", 0f, 0.6f);
        tw.TweenCallback(Callable.From(() =>
        {
            bg.QueueFree(); title.QueueFree(); titleSub.QueueFree(); sub.QueueFree();
        }));
    }

    private void StartMenuMusic()
    {
        AudioManager.Instance?.PlayMusic("res://audio/menu_music.mp3", -12f);
    }

    // ── Loop ─────────────────────────────────────────────────────────────────

    public override void _Process(double delta)
    {
        _time += (float)delta;
        var vp = GetViewportRect().Size;
        for (int i = 0; i < NumParticles; i++)
        {
            _px[i] += _pvx[i] * (float)delta;
            _py[i] += _pvy[i] * (float)delta;
            if (_py[i] > vp.Y + 20f) SpawnParticle(i, false, vp);
        }
        QueueRedraw();
    }

    // ── Drawing ───────────────────────────────────────────────────────────────

    public override void _Draw()
    {
        var vp = GetViewportRect().Size;

        // ── Base background ───────────────────────────────────────────────────
        DrawRect(new Rect2(Vector2.Zero, vp), new Color(0.04f, 0.03f, 0.05f));

        // Subtle perspective grid
        var gc = new Color(0.09f, 0.07f, 0.11f, 0.45f);
        for (float x = 0f; x < vp.X; x += 80f)
            DrawLine(new Vector2(x, 0f), new Vector2(x, vp.Y), gc, 1f);
        for (float y = 0f; y < vp.Y; y += 80f)
            DrawLine(new Vector2(0f, y), new Vector2(vp.X, y), gc, 1f);

        // ── Blood fog rising from bottom ──────────────────────────────────────
        float fp = 0.55f + 0.20f * Mathf.Sin(_time * 1.7f);
        DrawRect(new Rect2(0f, vp.Y * 0.52f, vp.X, vp.Y * 0.48f), new Color(0.22f, 0.02f, 0.02f, 0.14f * fp));
        DrawRect(new Rect2(0f, vp.Y * 0.66f, vp.X, vp.Y * 0.34f), new Color(0.28f, 0.03f, 0.03f, 0.20f * fp));
        DrawRect(new Rect2(0f, vp.Y * 0.78f, vp.X, vp.Y * 0.22f), new Color(0.34f, 0.04f, 0.04f, 0.28f * fp));
        DrawRect(new Rect2(0f, vp.Y * 0.88f, vp.X, vp.Y * 0.12f), new Color(0.42f, 0.05f, 0.05f, 0.38f * fp));

        // ── Falling ash particles ─────────────────────────────────────────────
        for (int i = 0; i < NumParticles; i++)
            DrawCircle(new Vector2(_px[i], _py[i]), _psize[i],
                new Color(0.56f, 0.50f, 0.42f, _palpha[i]));

        // ── Pulsing red vignette border ───────────────────────────────────────
        float v = 0.32f + 0.14f * Mathf.Sin(_time * 1.4f);
        DrawRect(new Rect2(0f, 0f, vp.X, 8f),       new Color(0.65f, 0.04f, 0.04f, v));
        DrawRect(new Rect2(0f, vp.Y-8f, vp.X, 8f),  new Color(0.65f, 0.04f, 0.04f, v));
        DrawRect(new Rect2(0f, 0f, 8f, vp.Y),       new Color(0.65f, 0.04f, 0.04f, v));
        DrawRect(new Rect2(vp.X-8f, 0f, 8f, vp.Y),  new Color(0.65f, 0.04f, 0.04f, v));

        // Corner accent brackets
        float ca = 0.55f + 0.25f * Mathf.Sin(_time * 2.1f);
        float bLen = 70f, bW = 8f;
        // TL
        DrawRect(new Rect2(0f, 0f, bLen, bW), new Color(0.9f, 0.05f, 0.05f, ca));
        DrawRect(new Rect2(0f, 0f, bW, bLen), new Color(0.9f, 0.05f, 0.05f, ca));
        // TR
        DrawRect(new Rect2(vp.X-bLen, 0f, bLen, bW), new Color(0.9f, 0.05f, 0.05f, ca));
        DrawRect(new Rect2(vp.X-bW, 0f, bW, bLen),   new Color(0.9f, 0.05f, 0.05f, ca));
        // BL
        DrawRect(new Rect2(0f, vp.Y-bW, bLen, bW),   new Color(0.9f, 0.05f, 0.05f, ca));
        DrawRect(new Rect2(0f, vp.Y-bLen, bW, bLen),  new Color(0.9f, 0.05f, 0.05f, ca));
        // BR
        DrawRect(new Rect2(vp.X-bLen, vp.Y-bW, bLen, bW), new Color(0.9f, 0.05f, 0.05f, ca));
        DrawRect(new Rect2(vp.X-bW, vp.Y-bLen, bW, bLen),  new Color(0.9f, 0.05f, 0.05f, ca));

        // ── Animated title ────────────────────────────────────────────────────
        float flicker = 0.88f + 0.12f * Mathf.Sin(_time * 12.7f) * Mathf.Sin(_time * 5.3f);
        float glow    = 0.50f + 0.30f * Mathf.Sin(_time * 2.3f);
        float ty      = vp.Y * 0.20f;
        float cx      = vp.X * 0.5f;

        // ── Title: "LAST HUMAN" on line 1, "SURVIVAL" below ──────────────────
        string titleTop = "LAST HUMAN";
        string titleBot = "SURVIVAL";

        // Outer glow layers
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, ty), titleTop,
            HorizontalAlignment.Center, vp.X, 92, new Color(0.6f, 0.01f, 0.01f, glow * 0.16f));
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, ty), titleTop,
            HorizontalAlignment.Center, vp.X, 88, new Color(0.72f, 0.02f, 0.02f, glow * 0.28f));
        // Drop shadow
        DrawString(ThemeDB.FallbackFont, new Vector2(4f, ty + 4f), titleTop,
            HorizontalAlignment.Center, vp.X, 84, new Color(0f, 0f, 0f, 0.95f));
        // Main text
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, ty), titleTop,
            HorizontalAlignment.Center, vp.X, 84, new Color(0.93f, 0.11f, 0.09f, flicker));

        // "SURVIVAL" subtitle — wider letter-spacing feel via larger size, lighter color
        float subY = ty + 42f;
        DrawString(ThemeDB.FallbackFont, new Vector2(3f, subY + 3f), titleBot,
            HorizontalAlignment.Center, vp.X, 52, new Color(0f, 0f, 0f, 0.90f));
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, subY), titleBot,
            HorizontalAlignment.Center, vp.X, 52, new Color(0.78f, 0.08f, 0.06f, flicker * 0.92f));
        // Glow under SURVIVAL
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, subY), titleBot,
            HorizontalAlignment.Center, vp.X, 56, new Color(0.55f, 0.02f, 0.02f, glow * 0.18f));

        // Decorative lines + diamond under title
        float la = 0.28f + 0.16f * Mathf.Sin(_time * 3.2f);
        float lx0 = cx - 440f, lx1 = cx - 20f, rx0 = cx + 20f, rx1 = cx + 440f;
        float lineY = subY + 24f;
        DrawLine(new Vector2(lx0, lineY), new Vector2(lx1, lineY), new Color(0.70f, 0.06f, 0.06f, la * 2f), 1.5f);
        DrawLine(new Vector2(rx0, lineY), new Vector2(rx1, lineY), new Color(0.70f, 0.06f, 0.06f, la * 2f), 1.5f);
        // Diamond
        var dc = new Color(0.95f, 0.10f, 0.10f, la * 3.5f);
        DrawLine(new Vector2(cx - 10f, lineY), new Vector2(cx, lineY - 10f), dc, 1.5f);
        DrawLine(new Vector2(cx, lineY - 10f), new Vector2(cx + 10f, lineY), dc, 1.5f);
        DrawLine(new Vector2(cx - 10f, lineY), new Vector2(cx, lineY + 10f), dc, 1.5f);
        DrawLine(new Vector2(cx, lineY + 10f), new Vector2(cx + 10f, lineY), dc, 1.5f);

        // Tagline below decorative line
        float tagY = lineY + 22f;
        float tagA = 0.35f + 0.15f * Mathf.Sin(_time * 1.8f);
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, tagY), Loc.Get("subtitle"),
            HorizontalAlignment.Center, vp.X, 16, new Color(0.55f, 0.50f, 0.50f, tagA));

        // Version
        DrawString(ThemeDB.FallbackFont, new Vector2(vp.X - 24f, vp.Y - 24f),
            Loc.Get("version"),
            HorizontalAlignment.Right, -1, 14, new Color(0.30f, 0.30f, 0.30f, 0.50f));
    }

    // ── Actions ───────────────────────────────────────────────────────────────

    // ── Map selection panel ───────────────────────────────────────────────────

    private void OnPlay()
    {
        if (_mapPanel == null) BuildMapSelectPanel();
        _selectedMapIndex = (int)GameMap.CurrentTheme;
        RefreshMapPanel();
        _mapPanel.Visible = true;
    }

    private void BuildMapSelectPanel()
    {
        var vp = GetViewportRect().Size;
        float pw = 860f, ph = 560f;

        // Dark backdrop
        var backdrop = new ColorRect
        {
            Color       = new Color(0f, 0f, 0f, 0.72f),
            Size        = vp,
            ZIndex      = 280,
            MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(backdrop);

        _mapPanel = new Panel
        {
            Size     = new Vector2(pw, ph),
            Position = new Vector2((vp.X - pw) / 2f, (vp.Y - ph) / 2f),
            ZIndex   = 290,
            Visible  = false
        };
        AddChild(_mapPanel);
        backdrop.Visible = false;
        // sincronizza il backdrop col pannello
        _mapPanel.VisibilityChanged += () => backdrop.Visible = _mapPanel.Visible;

        // Header gradient bar
        var headerBar = new ColorRect
        {
            Color    = new Color(0.85f, 0.08f, 0.08f, 0.18f),
            Size     = new Vector2(pw, 52f),
            Position = Vector2.Zero
        };
        _mapPanel.AddChild(headerBar);

        // Title
        var title = new Label
        {
            Text                = Loc.Get("choose_map"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(pw, 48f),
            Position            = new Vector2(0f, 10f)
        };
        title.AddThemeFontSizeOverride("font_size", 28);
        title.AddThemeColorOverride("font_color", new Color(0.95f, 0.12f, 0.12f));
        _mapPanel.AddChild(title);

        // Map name label
        _mapNameLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(pw, 38f),
            Position            = new Vector2(0f, 60f)
        };
        _mapNameLabel.AddThemeFontSizeOverride("font_size", 22);
        _mapNameLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.88f, 0.30f));
        _mapPanel.AddChild(_mapNameLabel);

        // Description label
        _mapDescLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(pw, 28f),
            Position            = new Vector2(0f, 96f)
        };
        _mapDescLabel.AddThemeFontSizeOverride("font_size", 14);
        _mapDescLabel.AddThemeColorOverride("font_color", new Color(0.65f, 0.65f, 0.65f));
        _mapPanel.AddChild(_mapDescLabel);

        // Map preview area (room diagram)
        _mapPreview = new Control
        {
            Size     = new Vector2(520f, 310f),
            Position = new Vector2((pw - 520f) / 2f, 132f)
        };
        _mapPreview.Draw += DrawMapPreview;
        _mapPanel.AddChild(_mapPreview);

        // Left arrow
        var leftArrow = new Button
        {
            Text     = "◄",
            Size     = new Vector2(60f, 60f),
            Position = new Vector2(20f, 132f + 125f)
        };
        leftArrow.AddThemeFontSizeOverride("font_size", 28);
        leftArrow.Pressed += () =>
        {
            _selectedMapIndex = (_selectedMapIndex + MapKeys.Length - 1) % MapKeys.Length;
            RefreshMapPanel();
        };
        _mapPanel.AddChild(leftArrow);

        // Right arrow
        var rightArrow = new Button
        {
            Text     = "►",
            Size     = new Vector2(60f, 60f),
            Position = new Vector2(pw - 80f, 132f + 125f)
        };
        rightArrow.AddThemeFontSizeOverride("font_size", 28);
        rightArrow.Pressed += () =>
        {
            _selectedMapIndex = (_selectedMapIndex + 1) % MapKeys.Length;
            RefreshMapPanel();
        };
        _mapPanel.AddChild(rightArrow);

        // Dots indicator
        for (int i = 0; i < MapKeys.Length; i++)
        {
            int idx = i;
            var dot = new Label
            {
                Name     = $"Dot{i}",
                Text     = "●",
                Size     = new Vector2(30f, 24f),
                Position = new Vector2(pw / 2f - (MapKeys.Length * 22f) / 2f + i * 22f, 455f)
            };
            dot.AddThemeFontSizeOverride("font_size", 14);
            _mapPanel.AddChild(dot);
        }

        // Back button
        var backBtn = new Button
        {
            Text     = Loc.Get("back"),
            Size     = new Vector2(160f, 50f),
            Position = new Vector2(pw / 2f - 180f, 492f)
        };
        backBtn.AddThemeFontSizeOverride("font_size", 18);
        backBtn.Pressed += () => _mapPanel.Visible = false;
        _mapPanel.AddChild(backBtn);

        // Start button
        var startBtn = new Button
        {
            Text     = Loc.Get("start"),
            Size     = new Vector2(160f, 50f),
            Position = new Vector2(pw / 2f + 20f, 492f)
        };
        startBtn.AddThemeFontSizeOverride("font_size", 18);
        startBtn.Pressed += StartWithSelectedMap;
        _mapPanel.AddChild(startBtn);
    }

    private void RefreshMapPanel()
    {
        if (_mapNameLabel == null) return;
        _mapNameLabel.Text = Loc.Get(MapKeys[_selectedMapIndex]);
        _mapDescLabel.Text = Loc.Get(DescKeys[_selectedMapIndex]);
        _mapPreview?.QueueRedraw();

        // Update dots
        for (int i = 0; i < MapKeys.Length; i++)
        {
            var dot = _mapPanel.GetNodeOrNull<Label>($"Dot{i}");
            if (dot == null) continue;
            bool sel = i == _selectedMapIndex;
            dot.AddThemeColorOverride("font_color",
                sel ? MapColors[_selectedMapIndex] : new Color(0.35f, 0.35f, 0.35f));
        }
    }

    private void DrawMapPreview()
    {
        if (_mapPreview == null) return;
        var rc = RoomColors[_selectedMapIndex];
        var ac = MapColors[_selectedMapIndex];

        // Dark background
        _mapPreview.DrawRect(new Rect2(0, 0, 520, 310), new Color(0.06f, 0.06f, 0.07f));

        // Scale: total map 1920×1720 → preview 520×310
        const float sx = 520f / 1920f, sy = 310f / 1720f;

        void Room(float rx, float ry, float rw, float rh, Color c)
        {
            var r = new Rect2(rx * sx, ry * sy, rw * sx, rh * sy);
            _mapPreview.DrawRect(r, c);
            _mapPreview.DrawRect(r, new Color(ac.R, ac.G, ac.B, 0.90f), false, 2f);
        }
        void Door(float dx, float dy, float dw, float dh)
            => _mapPreview.DrawRect(new Rect2(dx * sx, dy * sy, dw * sx, dh * sy),
                new Color(1f, 1f, 1f, 0.95f));

        var dark = new Color(0.02f, 0.02f, 0.03f);
        switch (_selectedMapIndex)
        {
            case 0: // Sobborgo Distrutto — suburb layout
                // Dead zones
                _mapPreview.DrawRect(new Rect2(640*sx,   40*sy,  840*sx, 520*sy), dark);  // top middle
                _mapPreview.DrawRect(new Rect2(600*sx, 1120*sy,  160*sx, 560*sy), dark);  // left of Garage
                _mapPreview.DrawRect(new Rect2(1160*sx,1120*sy,  720*sx, 560*sy), dark);  // right of Garage
                _mapPreview.DrawRect(new Rect2(760*sx, 1440*sy,  400*sx, 240*sy), dark);  // below Garage
                _mapPreview.DrawRect(new Rect2(40*sx,  1520*sy,  560*sx, 160*sy), dark);  // below Semi
                Room(760,  1160,  400,  280, rc[0]);  // Garage (spawn)
                Room(640,   560, 1240,  560, rc[1]);  // Strada
                Room(1480,   40,  400,  480, rc[2]);  // Casa
                Room(40,     40,  560, 1080, rc[3]);  // Cortile
                Room(40,   1160,  560,  360, rc[4]);  // Seminterrato
                Door(800,  1120,  280,   40);  // Garage → Strada
                Door(1500,  520,  340,   40);  // Strada → Casa
                Door(600,   680,   40,  200);  // Strada → Cortile
                Door(100,  1120,  400,   40);  // Cortile → Seminterrato
                break;

            case 1: // Ospedale Abbandonato — center ingresso + 4 wings
                Room(640,  680,  640,  360, rc[0]);  // Ingresso (spawn)
                Room(1280,  40,  600, 1640, rc[1]);  // Reparto Est (right column)
                Room(640,   40,  600,  600, rc[2]);  // Radiologia (top-center)
                Room(40,    40,  560, 1640, rc[3]);  // Chirurgia (left column)
                Room(640, 1080,  600,  600, rc[4]);  // Morgue (bottom-center)
                Door(1240, 780,   40,  200);   // → Reparto Est
                Door(680,  640,  560,   40);   // → Radiologia
                Door(600,  780,   40,  200);   // → Chirurgia
                Door(680, 1040,  560,   40);   // → Morgue
                break;

            case 2: // Fabbrica in Rovina — capannone + 3 north rooms + deposito
                Room(40,   680, 1840,  640, rc[0]);  // Capannone (spawn, full-width)
                Room(40,    40,  560,  600, rc[1]);  // Magazzino
                Room(640,   40,  640,  600, rc[2]);  // Forni
                Room(1320,  40,  560,  600, rc[3]);  // Officina
                Room(40,  1360, 1840,  320, rc[4]);  // Deposito (bottom strip)
                Door(40,   640,  560,   40);   // → Magazzino
                Door(640,  640,  640,   40);   // → Forni
                Door(1320, 640,  560,   40);   // → Officina
                Door(40,  1320, 1840,   40);   // → Deposito
                break;

            case 3: // Chiesa Gotica — cross shape
                _mapPreview.DrawRect(new Rect2(40*sx,   40*sy, 720*sx, 520*sy), dark);   // TL corner
                _mapPreview.DrawRect(new Rect2(1200*sx, 40*sy, 680*sx, 520*sy), dark);   // TR corner
                _mapPreview.DrawRect(new Rect2(40*sx, 1280*sy, 720*sx, 400*sy), dark);   // BL corner
                _mapPreview.DrawRect(new Rect2(1200*sx,1280*sy, 680*sx, 400*sy), dark);  // BR corner
                Room(760,  440,  400,  840, rc[0]);  // Navata (spawn, center vertical)
                Room(40,   560,  680,  600, rc[1]);  // Cappella Sin (left)
                Room(1200, 560,  680,  600, rc[2]);  // Cappella Des (right)
                Room(760,   40,  400,  360, rc[3]);  // Abside (top)
                Room(760, 1320,  400,  360, rc[4]);  // Cripta (bottom)
                Door(720,  680,   40,  320);   // → Cappella Sin
                Door(1160, 680,   40,  320);   // → Cappella Des
                Door(760,  400,  400,   40);   // → Abside
                Door(760, 1280,  400,   40);   // → Cripta
                break;

            case 4: // Metropolitana Sommersa — platform + tunnel + 3 lower rooms
                Room(40,   600, 1840,  520, rc[0]);  // Banchina (spawn, center platform)
                Room(40,    40, 1840,  520, rc[1]);  // Tunnel Nord (top, locked)
                Room(40,  1160,  560,  520, rc[2]);  // Deposito (BL)
                Room(640, 1160,  560,  520, rc[3]);  // Sala Ctrl (BC)
                Room(1240,1160,  640,  520, rc[4]);  // Galleria (BR)
                Door(40,   560, 1840,   40);   // → Tunnel Nord (full-width)
                Door(40,  1120,  560,   40);   // → Deposito
                Door(640, 1120,  560,   40);   // → Sala Ctrl
                Door(1240,1120,  640,   40);   // → Galleria
                break;
        }

        // Outer walls
        var wallC = new Color(0.55f, 0.55f, 0.58f);
        _mapPreview.DrawRect(new Rect2(0,     0, 520f,   5f), wallC);
        _mapPreview.DrawRect(new Rect2(0,  305f, 520f,   5f), wallC);
        _mapPreview.DrawRect(new Rect2(0,     0,   5f, 310f), wallC);
        _mapPreview.DrawRect(new Rect2(515f,  0,   5f, 310f), wallC);

        DrawThemeLandmark(ac, sx, sy);
    }

    private void DrawThemeLandmark(Color ac, float sx, float sy)
    {
        // Center of the starting room per theme (world coords → preview coords)
        float cx, cy;
        switch (_selectedMapIndex)
        {
            case 1:  cx = 960f * sx;  cy = 860f * sy;  break;  // Hospital: ingresso centre
            case 2:  cx = 960f * sx;  cy = 1000f * sy; break;  // Factory:  capannone centre
            case 3:  cx = 960f * sx;  cy = 860f * sy;  break;  // Church:   navata centre
            case 4:  cx = 960f * sx;  cy = 860f * sy;  break;  // Subway:   banchina centre
            default: cx = 960f * sx;  cy = 1300f * sy; break;  // Suburb:   Garage centre
        }

        switch (_selectedMapIndex)
        {
            case 0: // Suburb — garage door (frame + 3 horizontal slats)
                _mapPreview.DrawRect(new Rect2(cx - 18f, cy - 14f, 36f, 3f), new Color(ac.R, ac.G, ac.B, 0.80f));
                _mapPreview.DrawRect(new Rect2(cx - 18f, cy - 14f,  3f, 26f), new Color(ac.R, ac.G, ac.B, 0.80f));
                _mapPreview.DrawRect(new Rect2(cx + 15f, cy - 14f,  3f, 26f), new Color(ac.R, ac.G, ac.B, 0.80f));
                for (int i = 0; i < 3; i++)
                    _mapPreview.DrawRect(new Rect2(cx - 14f, cy - 8f + i * 8f, 28f, 3f),
                        new Color(ac.R, ac.G, ac.B, 0.60f));
                break;
            case 1: // Hospital — cross/medical symbol (vertical + horizontal bar)
                _mapPreview.DrawRect(new Rect2(cx - 4f,  cy - 16f,  8f, 32f), new Color(ac.R, ac.G, ac.B, 0.80f));
                _mapPreview.DrawRect(new Rect2(cx - 16f, cy -  4f, 32f,  8f), new Color(ac.R, ac.G, ac.B, 0.80f));
                break;
            case 2: // Factory — furnace/flame (base + 2 flame tongues)
                _mapPreview.DrawRect(new Rect2(cx - 12f, cy - 2f, 24f, 14f), new Color(ac.R, ac.G, ac.B, 0.80f));
                _mapPreview.DrawArc(new Vector2(cx - 4f, cy - 2f), 8f, Mathf.Pi, Mathf.Tau, 10,
                    new Color(ac.R, ac.G, ac.B, 0.80f), 2.5f);
                _mapPreview.DrawArc(new Vector2(cx + 4f, cy - 2f), 8f, Mathf.Pi, Mathf.Tau, 10,
                    new Color(ac.R, ac.G, ac.B, 0.70f), 2.5f);
                break;
            case 3: // Church — gothic arch (arch + 2 side pillars)
                _mapPreview.DrawArc(new Vector2(cx, cy - 4f), 14f, Mathf.Pi, Mathf.Tau, 12,
                    new Color(ac.R, ac.G, ac.B, 0.80f), 2.5f);
                _mapPreview.DrawRect(new Rect2(cx - 16f, cy - 4f,  4f, 18f), new Color(ac.R, ac.G, ac.B, 0.80f));
                _mapPreview.DrawRect(new Rect2(cx + 12f, cy - 4f,  4f, 18f), new Color(ac.R, ac.G, ac.B, 0.80f));
                _mapPreview.DrawRect(new Rect2(cx -  2f, cy - 20f, 4f, 10f), new Color(ac.R, ac.G, ac.B, 0.65f));
                break;
            case 4: // Subway — train silhouette (rect body + 2 windows)
                _mapPreview.DrawRect(new Rect2(cx - 20f, cy - 10f, 40f, 20f), new Color(ac.R, ac.G, ac.B, 0.80f));
                _mapPreview.DrawRect(new Rect2(cx - 16f, cy -  6f, 10f, 10f), new Color(0.02f,0.05f,0.12f,0.90f));
                _mapPreview.DrawRect(new Rect2(cx +  6f, cy -  6f, 10f, 10f), new Color(0.02f,0.05f,0.12f,0.90f));
                _mapPreview.DrawRect(new Rect2(cx - 22f, cy +  8f,  6f,  4f), new Color(ac.R, ac.G, ac.B, 0.60f));
                _mapPreview.DrawRect(new Rect2(cx + 16f, cy +  8f,  6f,  4f), new Color(ac.R, ac.G, ac.B, 0.60f));
                break;
        }
    }

    private void StartWithSelectedMap()
    {
        _mapPanel.Visible = false;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetGame();
        }
        // setta il tema scelto dall'utente (dopo il reset)
        GameMap.SetTheme((GameMap.MapTheme)_selectedMapIndex);

        var vp       = GetViewportRect().Size;
        var fadeRect = new ColorRect { Color = new Color(0f, 0f, 0f, 0f), Size = vp, ZIndex = 500 };
        AddChild(fadeRect);
        var tween = CreateTween();
        tween.TweenProperty(fadeRect, "color", new Color(0f, 0f, 0f, 1f), 0.35f);
        tween.TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://main.tscn")));
    }

    private static void SetupVolumeSlider(HSlider slider, Label val,
        Action<float> setSetting, Action<float> setAudio)
    {
        slider.ValueChanged += v =>
        {
            float f = (float)v / 100f;
            setSetting(f);
            val.Text = $"{(int)v}%";
            setAudio(f);
        };
    }

    private void SetDiff(GameManager.Difficulty d)
    {
        if (GameManager.Instance != null) GameManager.Instance.CurrentDifficulty = d;
        UpdateDiffLabel();
    }

    private void UpdateDiffLabel()
    {
        var d = GameManager.Instance?.CurrentDifficulty ?? GameManager.Difficulty.Normal;
        _diffLabel.Text = d.ToString();
    }
}
