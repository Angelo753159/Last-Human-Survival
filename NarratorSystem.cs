// narratore — mostra testo in coda con effetto typewriter
using Godot;
using System.Collections.Generic;

// mette in coda testi e li mostra uno alla volta, lettera per lettera
public partial class NarratorSystem : CanvasLayer
{
    public static NarratorSystem Instance { get; private set; }

    // ── Constants ─────────────────────────────────────────────────────────────
    private const float TypewriterInterval = 0.04f;  // seconds per character
    private const float DisplayDuration    = 2.0f;   // hold time after full text
    private const float FadeDuration       = 0.5f;   // fade-out time

    // ── State ─────────────────────────────────────────────────────────────────
    private readonly Queue<string> _queue = new();
    private bool   _busy        = false;
    private Label  _label;
    private string _fullText    = "";
    private int    _charIndex   = 0;
    private float  _typeTimer   = 0f;
    private float  _holdTimer   = 0f;
    private bool   _holding     = false;
    private Tween  _fadeTween;

    public override void _Ready()
    {
        Instance = this;
        Layer    = 190;

        var vp = GetViewport()?.GetVisibleRect().Size ?? new Vector2(1920, 1080);

        _label = new Label
        {
            Text                = "",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center,
            Size                = new Vector2(vp.X * 0.7f, 60f),
            Position            = new Vector2(vp.X * 0.15f, vp.Y * 0.78f),
            ZIndex              = 191,
            Visible             = false,
        };
        _label.AddThemeFontSizeOverride("font_size", 24);
        _label.AddThemeColorOverride("font_color", new Color(0.95f, 0.90f, 0.75f));
        AddChild(_label);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public static void Say(string text)
    {
        if (Instance == null) return;
        Instance._queue.Enqueue(text);
        if (!Instance._busy) Instance.ShowNext();
    }

    // ── Internal ──────────────────────────────────────────────────────────────

    private void ShowNext()
    {
        if (_queue.Count == 0) { _busy = false; return; }
        _busy      = true;
        _fullText  = _queue.Dequeue();
        _charIndex = 0;
        _typeTimer = 0f;
        _holdTimer = 0f;
        _holding   = false;

        _fadeTween?.Kill();
        _label.Modulate = Colors.White;
        _label.Text     = "";
        _label.Visible  = true;
    }

    public override void _Process(double delta)
    {
        if (!_busy || _label == null) return;

        if (!_holding)
        {
            // Typewriter
            _typeTimer += (float)delta;
            while (_typeTimer >= TypewriterInterval && _charIndex < _fullText.Length)
            {
                _typeTimer -= TypewriterInterval;
                _charIndex++;
                _label.Text = _fullText[.._charIndex];
            }
            if (_charIndex >= _fullText.Length)
            {
                _label.Text = _fullText;
                _holding    = true;
            }
        }
        else
        {
            // Hold then fade
            _holdTimer += (float)delta;
            if (_holdTimer >= DisplayDuration)
            {
                _holding = false;
                _fadeTween = CreateTween();
                _fadeTween.TweenProperty(_label, "modulate:a", 0f, FadeDuration);
                _fadeTween.TweenCallback(Callable.From(() =>
                {
                    _label.Visible = false;
                    _label.Text    = "";
                    ShowNext();
                }));
            }
        }
    }
}
