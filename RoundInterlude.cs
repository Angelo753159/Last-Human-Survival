// Last Human — banner tra un round e l'altro
using Godot;

public partial class RoundInterlude : CanvasLayer
{
    public static RoundInterlude Instance { get; private set; }

    // Container Control so we can tween Modulate (CanvasLayer has no Modulate)
    private Control _container;
    private Label   _roundLabel;
    private Label   _subLabel;

    public override void _Ready()
    {
        Instance = this;
        Layer    = 300;
        Visible  = false;

        var vp = GetViewport()?.GetVisibleRect().Size ?? new Vector2(1920, 1080);

        _container = new Control
        {
            Size        = vp,
            Modulate    = new Color(1f, 1f, 1f, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        AddChild(_container);

        // Dark cinematic backdrop band
        var bgBand = new ColorRect
        {
            Color    = new Color(0f, 0f, 0f, 0.72f),
            Size     = new Vector2(vp.X, 220f),
            Position = new Vector2(0f, vp.Y * 0.38f)
        };
        _container.AddChild(bgBand);

        // Top accent line
        var topLine = new ColorRect
        {
            Color    = new Color(0.85f, 0.08f, 0.08f, 0.65f),
            Size     = new Vector2(vp.X * 0.6f, 3f),
            Position = new Vector2(vp.X * 0.2f, vp.Y * 0.38f + 4f)
        };
        _container.AddChild(topLine);

        // Bottom accent line
        var botLine = new ColorRect
        {
            Color    = new Color(0.85f, 0.08f, 0.08f, 0.65f),
            Size     = new Vector2(vp.X * 0.6f, 3f),
            Position = new Vector2(vp.X * 0.2f, vp.Y * 0.38f + 213f)
        };
        _container.AddChild(botLine);

        _roundLabel = new Label
        {
            Text                = "",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment   = VerticalAlignment.Center,
            Size                = new Vector2(vp.X, 120f),
            Position            = new Vector2(0f, vp.Y * 0.40f),
            ZIndex              = 1
        };
        _roundLabel.AddThemeFontSizeOverride("font_size", 96);
        _roundLabel.AddThemeColorOverride("font_color", new Color(0.92f, 0.88f, 0.72f));
        _container.AddChild(_roundLabel);

        _subLabel = new Label
        {
            Text                = "",
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(vp.X, 44f),
            Position            = new Vector2(0f, vp.Y * 0.40f + 110f),
            ZIndex              = 1
        };
        _subLabel.AddThemeFontSizeOverride("font_size", 26);
        _subLabel.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.15f));
        _container.AddChild(_subLabel);

        CallDeferred(MethodName.ConnectSignals);
    }

    private void ConnectSignals()
    {
        if (WaveManager.Instance != null)
            WaveManager.Instance.WaveStarted += OnWaveStarted;
    }

    private void OnWaveStarted(int wave)
    {
        if (wave <= 1) return;
        Show(wave);
    }

    public void Show(int round)
    {
        Color titleColor = round % 10 == 0
            ? new Color(1f,    0.40f, 0.10f)
            : round % 5 == 0
                ? new Color(1f,    0.85f, 0.15f)
                : new Color(0.92f, 0.88f, 0.72f);
        _roundLabel.AddThemeColorOverride("font_color", titleColor);
        _roundLabel.Text  = Loc.Fmt("round_banner", round);
        _subLabel.Text    = MilestoneText(round);
        _subLabel.Visible = _subLabel.Text.Length > 0;

        _container.Modulate = new Color(1f, 1f, 1f, 0f);
        Visible = true;

        var tween = CreateTween();
        tween.TweenProperty(_container, "modulate:a", 1f,  0.15f);
        tween.TweenInterval(2.5f);   // tiene il banner visibile abbastanza
        tween.TweenProperty(_container, "modulate:a", 0f,  0.35f);
        tween.TweenCallback(Callable.From(() => { if (IsInstanceValid(this)) Visible = false; }));
    }

    private static string MilestoneText(int r) => r switch
    {
        5  => Loc.Get("halfway"),
        10 => "★  ROUND 10  ★",
        15 => "★  ROUND 15  ★",
        20 => "★  ROUND 20  ★",
        25 => "★  ROUND 25  ★",
        30 => "★  ROUND 30  ★",
        _  => ""
    };
}
