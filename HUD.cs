// Last Human — HUD di gioco
// TODO: il game over andrebbe rifatto più pulito, troppo codice in un metodo
using Godot;
using System;

public partial class HUD : CanvasLayer
{
    public static HUD Instance { get; private set; }

    // ── Nodes ─────────────────────────────────────────────────────────────────

    private ProgressBar _healthBar;
    private ColorRect   _damageFlash;
    private Label   _ammoLabel;
    private Label   _weaponLabel;
    private Label   _secondaryLabel;
    private Label   _roundLabel;
    private Label   _pointsLabel;
    private Label   _waveStatusLabel;
    private Label   _reloadLabel;
    private Label   _powerUpLabel;
    private Button  _interactButton;
    private MiniMap _miniMap;

    // Perk icons
    private Label _juggerIcon;
    private Label _speedIcon;
    private Label _doubleTapIcon;
    private Label _staminIcon;
    private Label _grenadeLabel;

    private Tween  _ammoPulseTween;
    private Action _interactAction;
    private object _interactSource;
    private Label  _fpsLabel;
    private float  _scoreFeedY = 0f;

    // ── Zombie counter ───────────────────────────────────────────────────
    private Label _zombieLabel;
    private Tween _zombiePulseTween;

    // ── Combo flash ──────────────────────────────────────────────────────
    private Label _comboLabel;
    private Tween _comboTween;

    // ── Session stats ────────────────────────────────────────────────────
    private int   _statPowerUps      = 0;
    private float _sessionTimeSec    = 0f;
    private Panel _statsPanel;           // injected into PauseOverlay at runtime

    // ── Constants ─────────────────────────────────────────────────────────────
    private const int ZombieAlertThreshold = 5;   // pulse red at or below this count

    // ── Pause / settings overlay ──────────────────────────────────────────────
    private Panel        _pauseOverlay;
    private Panel        _settingsPanel;
    private CanvasLayer  _mobileUI;   // joystick + action buttons

    // ── PaP overlay ───────────────────────────────────────────────────────────
    private Panel  _papOverlay;
    private Label  _papStatusLabel;
    private Button _papUpgradeButton;

    // ── Game-over tweens ──────────────────────────────────────────────────────
    private Tween _recTween;

    // ── Ready ─────────────────────────────────────────────────────────────────

    public override void _Ready()
    {
        Instance = this;

        _healthBar       = GetNode<ProgressBar>("HealthBar");
        _damageFlash     = GetNode<ColorRect>("DamageFlash");
        _secondaryLabel  = GetNode<Label>("SecondaryLabel");
        _ammoLabel       = GetNode<Label>("AmmoLabel");
        _weaponLabel     = GetNode<Label>("WeaponLabel");
        _roundLabel      = GetNode<Label>("RoundLabel");
        _pointsLabel     = GetNode<Label>("PointsLabel");
        _waveStatusLabel = GetNode<Label>("WaveStatusLabel");
        _reloadLabel     = GetNode<Label>("ReloadLabel");
        _powerUpLabel    = GetNode<Label>("PowerUpLabel");
        _interactButton  = GetNode<Button>("InteractButton");
        _miniMap         = GetNode<MiniMap>("MiniMap");

        _juggerIcon    = GetNode<Label>("PerkBar/JuggerIcon");
        _speedIcon     = GetNode<Label>("PerkBar/SpeedIcon");
        _doubleTapIcon = GetNode<Label>("PerkBar/DoubleTapIcon");
        _staminIcon    = GetNode<Label>("PerkBar/StaminIcon");
        _grenadeLabel  = GetNodeOrNull<Label>("GrenadeLabel");

        UpdateGrenades(3);

        _interactButton.Visible = false;
        _powerUpLabel.Visible   = false;

        // ── FPS label ─────────────────────────────────────────────────────────
        _fpsLabel = new Label { ZIndex = 200 };
        _fpsLabel.AddThemeFontSizeOverride("font_size", 18);
        _fpsLabel.AddThemeColorOverride("font_color", new Color(0.50f, 1f, 0.50f, 0.85f));
        _fpsLabel.Position = new Vector2(76f, 18f); // next to pause button
        _fpsLabel.Visible  = Settings.ShowFps;
        AddChild(_fpsLabel);

        // ── Zombie counter label ─────────────────────────────────────────
        _zombieLabel = new Label { ZIndex = 100, Visible = false };
        _zombieLabel.AddThemeFontSizeOverride("font_size", 20);
        _zombieLabel.AddThemeColorOverride("font_color", new Color(0.90f, 0.90f, 0.90f));
        _zombieLabel.Position = new Vector2(16f, 56f);
        AddChild(_zombieLabel);

        // ── Combo flash label ────────────────────────────────────────────
        _comboLabel = new Label
        {
            Text                = Loc.Get("combo"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center,
            ZIndex              = 220,
            Visible             = false,
        };
        _comboLabel.AddThemeFontSizeOverride("font_size", 52);
        _comboLabel.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0f));
        AddChild(_comboLabel);

        // ── Game signals ──────────────────────────────────────────────────────
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PointsChanged    += OnPointsChanged;
            GameManager.Instance.RoundChanged     += ShowRoundBanner;
            GameManager.Instance.GameOver         += ShowGameOver;
            GameManager.Instance.PowerUpActivated += OnPowerUpActivated;
            GameManager.Instance.PointsAdded      += ShowScoreFeed;
            GameManager.Instance.ComboActivated   += ShowCombo;
            // contatore statistiche
            GameManager.Instance.PowerUpActivated += OnPowerUpCount;
        }

        // ── Pause overlay ─────────────────────────────────────────────────────
        _pauseOverlay = GetNode<Panel>("PauseOverlay");
        _settingsPanel = GetNode<Panel>("PauseOverlay/SettingsPanel");

        GetNode<Button>("PauseButton").Pressed     += ShowPauseMenu;
        GetNode<Button>("PauseOverlay/ResumeButton").Pressed   += HidePauseMenu;
        GetNode<Button>("PauseOverlay/HomeButton").Pressed     += ExitToMenu;
        GetNode<Button>("PauseOverlay/SettingsButton").Pressed += () =>
        {
            _settingsPanel.Visible = true;
            if (_statsPanel != null && IsInstanceValid(_statsPanel)) _statsPanel.Visible = false;
            SetJoysticksEnabled(false);
        };
        GetNode<Button>("PauseOverlay/SettingsPanel/BackButton").Pressed += () =>
        {
            _settingsPanel.Visible = false;
            if (_statsPanel != null && IsInstanceValid(_statsPanel)) _statsPanel.Visible = true;
            SetJoysticksEnabled(true);
        };

        var musicSlider = GetNode<HSlider>("PauseOverlay/SettingsPanel/MusicSlider");
        var sfxSlider   = GetNode<HSlider>("PauseOverlay/SettingsPanel/SfxSlider");
        musicSlider.ValueChanged += v => AudioManager.Instance?.SetMusicVolume((float)v);
        sfxSlider.ValueChanged   += v => AudioManager.Instance?.SetSfxVolume((float)v);

        // ── PaP overlay (nodi in scena; logica upgrade spostata in PaPRoom) ──
        _papOverlay       = GetNode<Panel>("PaPOverlay");
        _papStatusLabel   = GetNode<Label>("PaPOverlay/PaPStatusLabel");
        _papUpgradeButton = GetNode<Button>("PaPOverlay/PaPUpgradeButton");
        // bottoni collegati ma ShowPaPRoom/HidePaPRoom sono no-op; overlay resta nascosto

        _interactButton.Pressed += TriggerInteract;
        CallDeferred(MethodName.ConnectToPlayer);
        CallDeferred(MethodName.ConnectToWaveManager);
        CallDeferred(MethodName.FindMobileUI);
        CallDeferred(MethodName.FadeIn);
    }

    // ── Fade in all'avvio ──────────────────────────────────────────────────────

    private void FadeIn()
    {
        var vp = GetViewport().GetVisibleRect().Size;
        var fadeRect = new ColorRect
        {
            Color    = new Color(0f, 0f, 0f, 1f),
            Size     = vp,
            ZIndex   = 400
        };
        AddChild(fadeRect);
        var tween = CreateTween();
        tween.TweenProperty(fadeRect, "color", new Color(0f, 0f, 0f, 0f), 0.5f);
        tween.TweenCallback(Callable.From(fadeRect.QueueFree));
    }

    private void ConnectToPlayer()
    {
        if (GetTree().GetFirstNodeInGroup("player") is Player player)
        {
            player.HealthChanged          += OnHealthChanged;
            player.AmmoChanged            += OnAmmoChanged;
            player.SecondaryWeaponChanged += OnSecondaryChanged;
        }
    }

    private void ConnectToWaveManager()
    {
        if (WaveManager.Instance == null) return;
        WaveManager.Instance.ZombieCountChanged += OnZombieCountChanged;
        WaveManager.Instance.WaveCompleted      += OnWaveCompleted;
    }

    // handler nominati per connect/disconnect signal
    private void OnPointsChanged(int pts)
    {
        if (IsInstanceValid(_pointsLabel)) _pointsLabel.Text = $"$ {pts}";
    }

    private void OnPowerUpCount(string _, float __) => _statPowerUps++;

    private void OnWaveCompleted(int _)
    {
        if (IsInstanceValid(_zombieLabel)) _zombieLabel.Visible = false;
    }

    public override void _ExitTree()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PointsChanged    -= OnPointsChanged;
            GameManager.Instance.RoundChanged     -= ShowRoundBanner;
            GameManager.Instance.GameOver         -= ShowGameOver;
            GameManager.Instance.PowerUpActivated -= OnPowerUpActivated;
            GameManager.Instance.PointsAdded      -= ShowScoreFeed;
            GameManager.Instance.ComboActivated   -= ShowCombo;
            GameManager.Instance.PowerUpActivated -= OnPowerUpCount;
        }
        if (WaveManager.Instance != null)
        {
            WaveManager.Instance.ZombieCountChanged -= OnZombieCountChanged;
            WaveManager.Instance.WaveCompleted      -= OnWaveCompleted;
        }
    }

    private void FindMobileUI()
        => _mobileUI = GetTree().Root.FindChild("UI", true, false) as CanvasLayer;

    private void SetJoysticksEnabled(bool enabled)
    {
        var mode = enabled ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
        var leftJoy  = GetNodeOrNull<CanvasItem>("../UI/LeftJoystick");
        var rightJoy = GetNodeOrNull<CanvasItem>("../UI/RightJoystick");
        if (leftJoy  != null) { leftJoy.ProcessMode  = mode; leftJoy.Visible  = enabled; }
        if (rightJoy != null) { rightJoy.ProcessMode = mode; rightJoy.Visible = enabled; }
    }

    // ── Process ───────────────────────────────────────────────────────────────

    public override void _Process(double delta)
    {
        if (_fpsLabel != null)
        {
            _fpsLabel.Visible = Settings.ShowFps;
            if (Settings.ShowFps) _fpsLabel.Text = Loc.Fmt("fps", Engine.GetFramesPerSecond());
        }

        if (!GetTree().Paused) _sessionTimeSec += (float)delta;
        if (GetTree().Paused) return; // don't update live labels while paused

        if (GameManager.Instance == null) return;

        if (GameManager.Instance.InstaKillActive)
        {
            _powerUpLabel.Visible = true;
            _powerUpLabel.AddThemeColorOverride("font_color", new Color(0.9f, 0.1f, 0.1f));
            _powerUpLabel.Text = Loc.Fmt("insta_kill", $"{GameManager.Instance.InstaKillTimeLeft:0}");
        }
        else if (GameManager.Instance.DoublePointsActive)
        {
            _powerUpLabel.Visible = true;
            _powerUpLabel.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0f));
            _powerUpLabel.Text = Loc.Fmt("double_pts", $"{GameManager.Instance.DoublePointsTimeLeft:0}");
        }
        else if (!_powerUpLabel.Text.StartsWith("NUKE") && !_powerUpLabel.Text.StartsWith("MAX"))
        {
            _powerUpLabel.Visible = false;
        }
    }

    // ── Health bar + damage flash ─────────────────────────────────────────────

    private void OnHealthChanged(int hp, int max)
    {
        _healthBar.MaxValue = max;
        _healthBar.Value    = hp;
        float pct = max > 0 ? (float)hp / max : 0f;
        _healthBar.Modulate = pct > 0.5f
            ? Colors.White
            : pct > 0.25f
                ? new Color(1f, 0.85f, 0.1f)
                : new Color(1f, 0.2f, 0.1f);
    }

    public void ShowDamageFlash()
    {
        _damageFlash.Color = new Color(0.85f, 0f, 0f, 0.42f);
        var tween = CreateTween();
        tween.TweenProperty(_damageFlash, "color", new Color(0.85f, 0f, 0f, 0f), 0.35f);
    }

    // ── Secondary weapon ─────────────────────────────────────────────────────

    private void OnSecondaryChanged(string name, int ammo, int reserve)
    {
        if (string.IsNullOrEmpty(name))
        {
            _secondaryLabel.Text    = "";
            _secondaryLabel.Visible = false;
        }
        else
        {
            _secondaryLabel.Text    = $"≡  {name}   {ammo} | {reserve}";
            _secondaryLabel.Visible = true;
        }
    }

    // ── Ammo ─────────────────────────────────────────────────────────────────

    private void OnAmmoChanged(int cur, int res, string weaponName)
    {
        _weaponLabel.Text    = weaponName;
        _ammoLabel.Text      = $"{cur} | {res}";
        _reloadLabel.Visible = cur == 0 && res > 0;

        // lampeggio rosso munizioni quando sono quasi finite
        _ammoPulseTween?.Kill();
        if (cur <= 3 && cur > 0)
        {
            _ammoPulseTween = CreateTween().SetLoops();
            _ammoPulseTween.TweenProperty(_ammoLabel, "modulate", new Color(1f, 0.15f, 0.15f), 0.3f);
            _ammoPulseTween.TweenProperty(_ammoLabel, "modulate", Colors.White, 0.3f);
        }
        else
        {
            _ammoLabel.Modulate = Colors.White;
        }
    }

    // ── Interact button ───────────────────────────────────────────────────────

    public void ShowInteractPrompt(string text, Action onInteract, object source)
    {
        _interactSource         = source;
        _interactAction         = onInteract;
        _interactButton.Text    = text;
        _interactButton.Visible = onInteract != null;
    }

    public void HideInteractPrompt(object source)
    {
        if (source != null && source != _interactSource) return;
        _interactSource         = null;
        _interactAction         = null;
        _interactButton.Visible = false;
    }

    public void TriggerInteract() => _interactAction?.Invoke();

    public void UpdateGrenades(int count)
    {
        if (_grenadeLabel == null) return;
        _grenadeLabel.Text = $"{count}";
    }

    // ── Perks ─────────────────────────────────────────────────────────────────

    public void UpdatePerks(Player p)
    {
        _juggerIcon.Visible    = p.HasJuggernog;
        _speedIcon.Visible     = p.HasSpeedCola;
        _doubleTapIcon.Visible = p.HasDoubleTap;
        _staminIcon.Visible    = p.HasStaminUp;
    }

    // ── Power-up flashes ─────────────────────────────────────────────────────

    private void OnPowerUpActivated(string name, float duration)
    {
        if (!IsInstanceValid(this) || duration > 0f) return;
        _powerUpLabel.AddThemeColorOverride("font_color", new Color(0.3f, 1f, 0.3f));
        _powerUpLabel.Text    = $"{name}!";
        _powerUpLabel.Visible = true;

        var t = new Timer { WaitTime = 2.0, OneShot = true };
        t.Timeout += () => { if (IsInstanceValid(_powerUpLabel)) _powerUpLabel.Visible = false; t.QueueFree(); };
        AddChild(t);
        t.Start();
    }

    // ── Score feed ───────────────────────────────────────────────────────────

    public void ShowScoreFeed(int amount)
    {
        if (!IsInstanceValid(this)) return;
        var vp  = GetViewport().GetVisibleRect().Size;
        var lbl = new Label { ZIndex = 150 };
        lbl.Text = $"+{amount}";
        lbl.AddThemeFontSizeOverride("font_size", amount >= 100 ? 22 : 18);
        lbl.AddThemeColorOverride("font_color",
            amount >= 500 ? new Color(1f, 0.85f, 0f)
            : amount >= 100 ? new Color(0.95f, 0.92f, 0.40f)
            : new Color(0.82f, 0.82f, 0.82f));
        lbl.Position = new Vector2(vp.X - 160f, 100f + _scoreFeedY);
        _scoreFeedY  = (_scoreFeedY + 28f) % 140f;
        AddChild(lbl);
        var tween = CreateTween();
        tween.TweenProperty(lbl, "position", lbl.Position + new Vector2(0f, -48f), 1.5f);
        tween.Parallel().TweenProperty(lbl, "modulate:a", 0f, 1.5f);
        tween.TweenCallback(Callable.From(() => lbl.QueueFree()));
    }

    // ── Banners ───────────────────────────────────────────────────────────────

    private void ShowRoundBanner(int round)
    {
        if (!IsInstanceValid(this)) return;
        // aggiorno solo la label piccola nell'angolo.
        // l'annuncio "ROUND X" a schermo pieno lo fa RoundInterlude.
        _roundLabel.Text = Loc.Fmt("round", round);
    }

    // ── Zombie counter ───────────────────────────────────────────────────

    private void OnZombieCountChanged(int remaining)
    {
        if (_zombieLabel == null) return;
        _zombieLabel.Visible = remaining > 0;
        if (remaining <= 0) return;

        _zombieLabel.Text = remaining == 1
            ? Loc.Get("last_zombie")
            : remaining <= ZombieAlertThreshold
                ? Loc.Fmt("last_zombies", remaining)
                : Loc.Fmt("zombie_count", remaining);

        _zombiePulseTween?.Kill();
        if (remaining <= ZombieAlertThreshold)
        {
            // bagliore rosso pulsante
            _zombieLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.15f, 0.15f));
            _zombiePulseTween = CreateTween().SetLoops();
            _zombiePulseTween.TweenProperty(_zombieLabel, "modulate:a", 0.35f, 0.35f);
            _zombiePulseTween.TweenProperty(_zombieLabel, "modulate:a", 1.00f, 0.35f);
        }
        else
        {
            _zombieLabel.AddThemeColorOverride("font_color", new Color(0.90f, 0.90f, 0.90f));
            _zombieLabel.Modulate = Colors.White;
        }
    }

    // ── Combo flash ──────────────────────────────────────────────────────

    private void ShowCombo()
    {
        if (!IsInstanceValid(this) || _comboLabel == null) return;

        // fermo l'animazione in corso e ricomincio
        _comboTween?.Kill();
        _comboTween = null;

        var vp = GetViewport().GetVisibleRect().Size;
        _comboLabel.Size     = new Vector2(vp.X, 80f);
        _comboLabel.Position = new Vector2(0f, vp.Y * 0.42f);
        _comboLabel.Modulate = Colors.White;
        _comboLabel.Visible  = true;

        _comboTween = CreateTween();
        // Pop in: scale from 0.7 → 1.0
        _comboLabel.Scale = new Vector2(0.7f, 0.7f);
        _comboLabel.PivotOffset = new Vector2(vp.X / 2f, 40f);
        _comboTween.TweenProperty(_comboLabel, "scale", Vector2.One, 0.12f)
                   .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        // Hold then fade
        _comboTween.TweenInterval(1.0f);
        _comboTween.TweenProperty(_comboLabel, "modulate:a", 0f, 0.4f);
        _comboTween.TweenCallback(Callable.From(() => _comboLabel.Visible = false));
    }

    private void ShowGameOver()
    {
        // Kill all looping tweens before pausing so they don't fire on freed nodes
        _ammoPulseTween?.Kill();
        _zombiePulseTween?.Kill();
        _comboTween?.Kill();

        GetTree().Paused = true;
        AudioManager.Instance?.FadeOutMusic(1.0f);
        if (_mobileUI != null) _mobileUI.Visible = false;

        // ── SEI MORTO overlay ─────────────────────────────────────────────────
        var vp = GetViewport().GetVisibleRect().Size;

        var deathOverlay = new ColorRect
        {
            Color    = new Color(0f, 0f, 0f, 0.85f),
            Size     = vp,
            Position = Vector2.Zero,
            ZIndex   = 400
        };
        AddChild(deathOverlay);

        // Title shadow
        var deathTitleShadow = new Label
        {
            Text                = Loc.Get("game_over"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center,
            Size                = new Vector2(vp.X, 120f),
            Position            = new Vector2(4f, vp.Y * 0.28f + 4f),
            ZIndex              = 401
        };
        deathTitleShadow.AddThemeFontSizeOverride("font_size", 104);
        deathTitleShadow.AddThemeColorOverride("font_color", new Color(0f, 0f, 0f, 0.80f));
        AddChild(deathTitleShadow);

        var deathTitle = new Label
        {
            Text                = Loc.Get("game_over"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center,
            Size                = new Vector2(vp.X, 120f),
            Position            = new Vector2(0f, vp.Y * 0.28f),
            ZIndex              = 401
        };
        deathTitle.AddThemeFontSizeOverride("font_size", 104);
        deathTitle.AddThemeColorOverride("font_color", new Color(0.90f, 0.05f, 0.05f));
        AddChild(deathTitle);

        var countdownLabel = new Label
        {
            Text                = "3",
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(vp.X, 100f),
            Position            = new Vector2(0f, vp.Y * 0.52f),
            ZIndex              = 401
        };
        countdownLabel.AddThemeFontSizeOverride("font_size", 72);
        countdownLabel.AddThemeColorOverride("font_color", new Color(0.90f, 0.90f, 0.90f));
        AddChild(countdownLabel);

        int count = 3;
        // ProcessMode.Always: il timer continua anche in pausa
        var countTimer = new Timer { WaitTime = 1.0f, OneShot = false, ProcessMode = ProcessModeEnum.Always };
        countTimer.Timeout += () =>
        {
            count--;
            if (count > 0)
            {
                if (IsInstanceValid(countdownLabel)) countdownLabel.Text = count.ToString();
            }
            else
            {
                countTimer.Stop();
                countTimer.QueueFree();
                if (!IsInstanceValid(this) || !IsInstanceValid(deathOverlay)) return;
                var tween = CreateTween();
                tween.TweenProperty(deathOverlay, "modulate:a", 0f, 0.4f);
                if (IsInstanceValid(deathTitleShadow)) tween.Parallel().TweenProperty(deathTitleShadow, "modulate:a", 0f, 0.4f);
                if (IsInstanceValid(deathTitle))       tween.Parallel().TweenProperty(deathTitle,       "modulate:a", 0f, 0.4f);
                if (IsInstanceValid(countdownLabel))   tween.Parallel().TweenProperty(countdownLabel,   "modulate:a", 0f, 0.4f);
                tween.TweenCallback(Callable.From(() =>
                {
                    if (IsInstanceValid(deathOverlay))      deathOverlay.QueueFree();
                    if (IsInstanceValid(deathTitleShadow))  deathTitleShadow.QueueFree();
                    if (IsInstanceValid(deathTitle))        deathTitle.QueueFree();
                    if (IsInstanceValid(countdownLabel))    countdownLabel.QueueFree();
                    if (IsInstanceValid(this))              ShowGameOverStats();
                }));
            }
        };
        AddChild(countTimer);
        countTimer.Start();
    }

    private void ShowGameOverStats()
    {
        var vp  = GetViewport().GetVisibleRect().Size;
        int gm  = GameManager.Instance?.Round       ?? 0;
        int pts = GameManager.Instance?.Points      ?? 0;
        int kls = GameManager.Instance?.ZombieKills ?? 0;

        var pulseTween = BuildGameOverTitle(vp);
        var (py, ph, pw) = BuildGameOverStatsPanel(vp, gm, pts, kls);
        BuildGameOverButtons(vp, py, ph, pw, pulseTween, gm, pts, kls);
    }

    private Tween BuildGameOverTitle(Vector2 vp)
    {
        var overlay = new ColorRect
        {
            Color    = new Color(0f, 0f, 0f, 0.92f),
            Size     = vp,
            Position = Vector2.Zero,
            ZIndex   = 300
        };
        AddChild(overlay);

        // Title shadow
        var titleShadow = new Label
        {
            Text                = Loc.Get("game_over"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center,
            Size                = new Vector2(vp.X, 90f),
            Position            = new Vector2(3f, vp.Y * 0.16f + 3f),
            ZIndex              = 301
        };
        titleShadow.AddThemeFontSizeOverride("font_size", 78);
        titleShadow.AddThemeColorOverride("font_color", new Color(0f, 0f, 0f, 0.85f));
        AddChild(titleShadow);

        // Title glow
        var titleGlow = new Label
        {
            Text                = Loc.Get("game_over"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center,
            Size                = new Vector2(vp.X, 90f),
            Position            = new Vector2(0f, vp.Y * 0.16f),
            ZIndex              = 301
        };
        titleGlow.AddThemeFontSizeOverride("font_size", 82);
        titleGlow.AddThemeColorOverride("font_color", new Color(0.65f, 0.02f, 0.02f, 0.25f));
        AddChild(titleGlow);

        var title = new Label
        {
            Text                = Loc.Get("game_over"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center,
            Size                = new Vector2(vp.X, 90f),
            Position            = new Vector2(0f, vp.Y * 0.16f),
            ZIndex              = 301
        };
        title.AddThemeFontSizeOverride("font_size", 78);
        title.AddThemeColorOverride("font_color", new Color(0.92f, 0.08f, 0.08f));
        AddChild(title);

        // Decorative line under title
        var titleLine = new ColorRect
        {
            Color    = new Color(0.85f, 0.08f, 0.08f, 0.45f),
            Size     = new Vector2(vp.X * 0.4f, 2f),
            Position = new Vector2(vp.X * 0.3f, vp.Y * 0.16f + 82f),
            ZIndex   = 301
        };
        AddChild(titleLine);

        var pulseTween = CreateTween().SetLoops();
        pulseTween.TweenProperty(title, "modulate:a", 0.55f, 0.6f);
        pulseTween.TweenProperty(title, "modulate:a", 1.0f,  0.6f);
        return pulseTween;
    }

    private (float py, float ph, float pw) BuildGameOverStatsPanel(Vector2 vp, int gm, int pts, int kls)
    {
        float pw = Mathf.Min(560f, vp.X * 0.85f);
        float ph = 310f;
        float px = (vp.X - pw) / 2f;
        float py = vp.Y * 0.34f;

        var panel = new Panel { Size = new Vector2(pw, ph), Position = new Vector2(px, py), ZIndex = 301 };
        AddChild(panel);

        // Top accent bar on panel
        var topAccent = new ColorRect
        {
            Color    = new Color(0.85f, 0.08f, 0.08f, 0.50f),
            Size     = new Vector2(pw, 3f),
            Position = Vector2.Zero
        };
        panel.AddChild(topAccent);

        int rowIdx = 0;
        void AddStat(string label, string value, float yOff, Color col)
        {
            // Alternating row background
            if (rowIdx % 2 == 0)
            {
                var rowBg = new ColorRect
                {
                    Color    = new Color(1f, 1f, 1f, 0.03f),
                    Size     = new Vector2(pw - 16f, 46f),
                    Position = new Vector2(8f, yOff - 2f)
                };
                panel.AddChild(rowBg);
            }
            rowIdx++;

            var lbl = new Label { Text = label, Size = new Vector2(pw * 0.55f, 46f),
                Position = new Vector2(pw * 0.06f, yOff), HorizontalAlignment = HorizontalAlignment.Left };
            lbl.AddThemeFontSizeOverride("font_size", 24);
            lbl.AddThemeColorOverride("font_color", new Color(0.68f, 0.68f, 0.72f));
            panel.AddChild(lbl);

            var val = new Label { Text = value, Size = new Vector2(pw * 0.36f, 46f),
                Position = new Vector2(pw * 0.56f, yOff), HorizontalAlignment = HorizontalAlignment.Right };
            val.AddThemeFontSizeOverride("font_size", 26);
            val.AddThemeColorOverride("font_color", col);
            panel.AddChild(val);
        }

        int survMins = (int)(_sessionTimeSec / 60f);
        int survSecs = (int)(_sessionTimeSec % 60f);

        AddStat(Loc.Get("round_reached"),  $"{gm}",                       18f,  new Color(0.95f, 0.95f, 0.95f));
        AddStat(Loc.Get("zombies_killed"), $"{kls}",                       72f,  new Color(0.95f, 0.95f, 0.95f));
        AddStat(Loc.Get("points_scored"),  $"{pts:N0}",                   126f,  new Color(1f, 0.88f, 0.15f));
        AddStat(Loc.Get("time_survived"),  $"{survMins:00}:{survSecs:00}", 180f,  new Color(0.65f, 0.85f, 0.95f));
        AddStat(Loc.Get("best_round"),     $"{Settings.BestRound}",        234f,  new Color(0.25f, 0.95f, 0.35f));

        if (GameManager.LastGameWasRecord)
        {
            var recLabel = new Label
            {
                Text                = Loc.Get("new_record"),
                HorizontalAlignment = HorizontalAlignment.Center,
                Size                = new Vector2(vp.X, 50f),
                Position            = new Vector2(0f, py - 56f),
                ZIndex              = 302
            };
            recLabel.AddThemeFontSizeOverride("font_size", 32);
            recLabel.AddThemeColorOverride("font_color", new Color(1f, 0.88f, 0f));
            AddChild(recLabel);

            _recTween = CreateTween().SetLoops();
            _recTween.TweenProperty(recLabel, "modulate:a", 0.35f, 0.45f);
            _recTween.TweenProperty(recLabel, "modulate:a", 1.0f,  0.45f);
        }

        return (py, ph, pw);
    }

    private void BuildGameOverButtons(Vector2 vp, float py, float ph, float pw, Tween pulseTween, int gm, int pts, int kls)
    {
        float bw  = Mathf.Min(220f, pw * 0.4f);
        float by  = py + ph + 24f;
        float bx1 = (vp.X / 2f) - bw - 16f;
        float bx2 = (vp.X / 2f) + 16f;

        var restartBtn = new Button { Text = Loc.Get("play_again"), Size = new Vector2(bw, 52f), Position = new Vector2(bx1, by), ZIndex = 302 };
        restartBtn.AddThemeFontSizeOverride("font_size", 20);
        restartBtn.Pressed += () =>
        {
            pulseTween.Kill();
            _recTween?.Kill();
            GetTree().Paused = false;
            GameManager.Instance?.ResetGame();
            GetTree().ChangeSceneToFile("res://main.tscn");
        };
        AddChild(restartBtn);

        var menuBtn = new Button { Text = Loc.Get("main_menu"), Size = new Vector2(bw, 52f), Position = new Vector2(bx2, by), ZIndex = 302 };
        menuBtn.AddThemeFontSizeOverride("font_size", 20);
        menuBtn.Pressed += () =>
        {
            pulseTween.Kill();
            _recTween?.Kill();
            GetTree().Paused = false;
            GetTree().ChangeSceneToFile("res://main_menu.tscn");
        };
        AddChild(menuBtn);

        BuildLeaderboardTable(vp, by + 52f + 20f, pw, gm, pts, kls);
    }

    private void BuildLeaderboardTable(Vector2 vp, float lbY, float lbW, int gm, int pts, int kls)
    {
        Leaderboard.Load();
        if (Leaderboard.Count == 0) return;

        float lbH = 36f + Leaderboard.Count * 34f;
        float lbX = (vp.X - lbW) / 2f;

        var lbPanel = new Panel { Size = new Vector2(lbW, lbH), Position = new Vector2(lbX, lbY), ZIndex = 301 };
        AddChild(lbPanel);

        var hdr = new Label
        {
            Text                = Loc.Get("top5"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(lbW, 30f),
            Position            = new Vector2(0f, 4f)
        };
        hdr.AddThemeFontSizeOverride("font_size", 18);
        hdr.AddThemeColorOverride("font_color", new Color(0.85f, 0.85f, 0.85f));
        lbPanel.AddChild(hdr);

        for (int i = 0; i < Leaderboard.Count; i++)
        {
            var e        = Leaderboard.Get(i);
            bool isMe    = e.Round == gm && e.Points == pts && e.Kills == kls;
            var rowColor = isMe ? new Color(1f, 0.88f, 0f) : new Color(0.75f, 0.75f, 0.75f);

            var row = new Label
            {
                Text                = $"#{i + 1}   Round {e.Round}   Kills {e.Kills}   {e.Points:N0} pts   {e.Date}",
                HorizontalAlignment = HorizontalAlignment.Center,
                Size                = new Vector2(lbW, 30f),
                Position            = new Vector2(0f, 36f + i * 34f)
            };
            row.AddThemeFontSizeOverride("font_size", 16);
            row.AddThemeColorOverride("font_color", rowColor);
            lbPanel.AddChild(row);
        }
    }

    // ── Map title card ───────────────────────────────────────────────────────

    public void ShowMapTitle(string mapName)
    {
        var vp    = GetViewport().GetVisibleRect().Size;
        var panel = new ColorRect
        {
            Color    = new Color(0f, 0f, 0f, 0.80f),
            Size     = new Vector2(vp.X, 100f),
            Position = new Vector2(0f, vp.Y * 0.42f),
            ZIndex   = 250
        };

        // Top/bottom accent lines
        var topLine = new ColorRect
        {
            Color    = new Color(0.85f, 0.08f, 0.08f, 0.55f),
            Size     = new Vector2(vp.X * 0.5f, 2f),
            Position = new Vector2(vp.X * 0.25f, vp.Y * 0.42f),
            ZIndex   = 251
        };
        var botLine = new ColorRect
        {
            Color    = new Color(0.85f, 0.08f, 0.08f, 0.55f),
            Size     = new Vector2(vp.X * 0.5f, 2f),
            Position = new Vector2(vp.X * 0.25f, vp.Y * 0.42f + 98f),
            ZIndex   = 251
        };

        var lbl = new Label
        {
            Text                = mapName,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center,
            Size                = new Vector2(vp.X, 100f),
            Position            = new Vector2(0f, vp.Y * 0.42f),
            ZIndex              = 252
        };
        lbl.AddThemeFontSizeOverride("font_size", 44);
        lbl.AddThemeColorOverride("font_color", new Color(0.95f, 0.90f, 0.75f));
        AddChild(panel);
        AddChild(topLine);
        AddChild(botLine);
        AddChild(lbl);

        var t = CreateTween();
        t.TweenInterval(2.5f);
        t.TweenProperty(panel,   "modulate:a", 0f, 0.5f);
        t.Parallel().TweenProperty(topLine, "modulate:a", 0f, 0.5f);
        t.Parallel().TweenProperty(botLine, "modulate:a", 0f, 0.5f);
        t.Parallel().TweenProperty(lbl,     "modulate:a", 0f, 0.5f);
        t.TweenCallback(Callable.From(() => { panel.QueueFree(); topLine.QueueFree(); botLine.QueueFree(); lbl.QueueFree(); }));
    }


    // ── Teleport flash ────────────────────────────────────────────────────────

    // flash schermo per teleport portale
    public void TeleportFlash(Color color)
    {
        var vp = GetViewport().GetVisibleRect().Size;
        var flash = new ColorRect { Color = color, Size = vp, ZIndex = 450 };
        AddChild(flash);
        var t = CreateTween();
        t.TweenProperty(flash, "color:a", 0f, 0.45f);
        t.TweenCallback(Callable.From(flash.QueueFree));
    }

    // ── Pause menu ────────────────────────────────────────────────────────────

    public void ShowPauseMenu()
    {
        // Nodes may already be freed if called during scene teardown after game over
        if (!IsInstanceValid(_pauseOverlay) || !IsInstanceValid(_settingsPanel)) return;

        _settingsPanel.Visible = false;
        _pauseOverlay.Visible  = true;
        GetTree().Paused       = true;
        if (_mobileUI != null) _mobileUI.Visible = false;

        // Rebuild stats panel
        if (_statsPanel != null && IsInstanceValid(_statsPanel))
            _statsPanel.QueueFree();
        _statsPanel = BuildStatsPanel();
        _pauseOverlay.AddChild(_statsPanel);
    }

    private Panel BuildStatsPanel()
    {
        var vp   = GetViewport().GetVisibleRect().Size;
        float pw = Mathf.Min(460f, vp.X * 0.80f);
        float ph = 160f;
        float px = (vp.X - pw) / 2f;
        float py = vp.Y * 0.56f;
        var panel = new Panel { Size = new Vector2(pw, ph), Position = new Vector2(px, py), ZIndex = 5 };

        // Top accent line
        var accent = new ColorRect
        {
            Color    = new Color(0.85f, 0.08f, 0.08f, 0.40f),
            Size     = new Vector2(pw, 2f),
            Position = Vector2.Zero
        };
        panel.AddChild(accent);

        int gm    = GameManager.Instance?.Round  ?? 0;
        int pts   = GameManager.Instance?.Points ?? 0;
        int kills = GameManager.Instance?.ZombieKills ?? 0;
        int mins  = (int)(_sessionTimeSec / 60f);
        int secs  = (int)(_sessionTimeSec % 60f);
        float ptsMin = _sessionTimeSec > 0f ? pts / (_sessionTimeSec / 60f) : 0f;

        int rowI = 0;
        void Row(string label, string value, float y, Color valCol)
        {
            if (rowI % 2 == 0)
            {
                var rowBg = new ColorRect
                {
                    Color    = new Color(1f, 1f, 1f, 0.025f),
                    Size     = new Vector2(pw - 12f, 34f),
                    Position = new Vector2(6f, y - 1f)
                };
                panel.AddChild(rowBg);
            }
            rowI++;

            var lbl = new Label { Text = label, Size = new Vector2(pw * 0.62f, 34f),
                Position = new Vector2(pw * 0.04f, y) };
            lbl.AddThemeFontSizeOverride("font_size", 18);
            lbl.AddThemeColorOverride("font_color", new Color(0.65f, 0.65f, 0.68f));
            panel.AddChild(lbl);
            var val = new Label { Text = value, Size = new Vector2(pw * 0.30f, 34f),
                Position = new Vector2(pw * 0.66f, y), HorizontalAlignment = HorizontalAlignment.Right };
            val.AddThemeFontSizeOverride("font_size", 18);
            val.AddThemeColorOverride("font_color", valCol);
            panel.AddChild(val);
        }

        Row(Loc.Get("kills"),    $"{kills}",             10f,  new Color(0.95f, 0.90f, 0.75f));
        Row(Loc.Get("pts_min"), $"{ptsMin:0}",           46f,  new Color(1f, 0.88f, 0.15f));
        Row(Loc.Get("powerups"), $"{_statPowerUps}",     82f,  new Color(0.65f, 0.85f, 0.95f));
        Row(Loc.Get("time"),    $"{mins:00}:{secs:00}",  118f, new Color(0.92f, 0.88f, 0.72f));

        return panel;
    }

    public void HidePauseMenu()
    {
        _pauseOverlay.Visible = false;
        GetTree().Paused      = false;
        if (_mobileUI != null) _mobileUI.Visible = true;
    }

    private void ExitToMenu()
    {
        GetTree().Paused = false;
        var vp = GetViewport().GetVisibleRect().Size;
        var fadeRect = new ColorRect
        {
            Color  = new Color(0f, 0f, 0f, 0f),
            Size   = vp,
            ZIndex = 500
        };
        AddChild(fadeRect);
        var tween = CreateTween();
        tween.TweenProperty(fadeRect, "color", new Color(0f, 0f, 0f, 1f), 0.35f);
        tween.TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile("res://main_menu.tscn")));
    }

    // PaP overlay — non più usato, upgrade avviene nella PaPRoom direttamente
    // non togliere questi metodi, qualcosa potrebbe ancora chiamarli
    public void ShowPaPRoom() { }
    public void HidePaPRoom() { }
}
