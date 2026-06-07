// stile bottoni azione — cerchi colorati con animazione bounce
using Godot;

public partial class UITheme : Node
{
    public override void _Ready()
    {
        foreach (var child in GetParent().GetChildren())
            if (child is Button btn) SetupButton(btn);
    }

    private static void SetupButton(Button btn)
    {
        Color accent = (string)btn.Name switch
        {
            "KnifeButton"   => new Color(0.90f, 0.22f, 0.22f),
            "SwapButton"    => new Color(0.22f, 0.65f, 0.95f),
            "ReloadButton"  => new Color(0.92f, 0.62f, 0.08f),
            "GrenadeButton" => new Color(0.28f, 0.88f, 0.30f),
            _               => new Color(0.55f, 0.55f, 0.70f),
        };

        btn.AddThemeStyleboxOverride("normal",  MakeCircle(new Color(0.05f, 0.05f, 0.10f, 0.42f), accent, 0.70f));
        btn.AddThemeStyleboxOverride("hover",   MakeCircle(new Color(0.10f, 0.10f, 0.18f, 0.65f), accent, 0.95f));
        btn.AddThemeStyleboxOverride("pressed", MakeCircle(new Color(accent.R * 0.32f, accent.G * 0.32f, accent.B * 0.42f, 0.80f), accent, 1.00f));
        btn.AddThemeColorOverride("font_color",         new Color(0.95f, 0.95f, 1.00f));
        btn.AddThemeColorOverride("font_hover_color",   Colors.White);
        btn.AddThemeColorOverride("font_pressed_color", Colors.White);

        // Center pivot for scale animation
        btn.PivotOffset = new Vector2(50f, 50f);

        btn.ButtonDown += () =>
        {
            var tw = btn.CreateTween()
                        .SetEase(Tween.EaseType.Out)
                        .SetTrans(Tween.TransitionType.Back);
            tw.TweenProperty(btn, "scale", new Vector2(0.82f, 0.82f), 0.07f);
        };

        btn.ButtonUp += () =>
        {
            var tw = btn.CreateTween()
                        .SetEase(Tween.EaseType.Out)
                        .SetTrans(Tween.TransitionType.Elastic);
            tw.TweenProperty(btn, "scale", Vector2.One, 0.22f);
        };
    }

    private static StyleBoxFlat MakeCircle(Color bg, Color border, float ba)
    {
        var s = new StyleBoxFlat();
        s.BgColor     = bg;
        s.BorderColor = new Color(border.R, border.G, border.B, ba);
        s.SetBorderWidthAll(3);
        s.SetCornerRadiusAll(50);   // radius 50 on a 100×100 button = perfect circle
        s.ContentMarginLeft   = 8f;
        s.ContentMarginRight  = 8f;
        s.ContentMarginTop    = 8f;
        s.ContentMarginBottom = 8f;
        return s;
    }
}
