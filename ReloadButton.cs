// bottone reload con icona freccia circolare
using Godot;

public partial class ReloadButton : TouchButton
{
    private float _time;

    public override void _Ready()
    {
        Text = "";
        Flat = true;

        var normal = new StyleBoxFlat();
        normal.BgColor         = new Color(0.10f, 0.10f, 0.10f, 0.75f);
        normal.BorderColor     = new Color(0.90f, 0.80f, 0.10f, 1.00f);
        normal.SetBorderWidthAll(2);
        normal.SetCornerRadiusAll(40);
        AddThemeStyleboxOverride("normal",  normal);
        AddThemeStyleboxOverride("hover",   normal);
        AddThemeStyleboxOverride("pressed", normal);

        ButtonDown += () => Modulate = new Color(1.5f, 1.5f, 1.5f);
        ButtonUp   += () => Modulate = Colors.White;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float cx = Size.X * 0.5f;
        float cy = Size.Y * 0.5f;

        var arrowColor = new Color(0.95f, 0.85f, 0.20f, 0.95f);
        var arrowDark  = new Color(0.70f, 0.60f, 0.10f, 0.85f);
        float pulse    = 0.55f + 0.22f * Mathf.Sin(_time * 2.8f);

        // Outer glow
        DrawArc(new Vector2(cx, cy), 28f, 0f, Mathf.Tau,
            36, new Color(0.95f, 0.80f, 0.10f, pulse * 0.25f), 6f);

        // Circular arrow arc (~300°)
        float arcStart = Mathf.Pi * 0.25f;
        float arcEnd   = Mathf.Pi * 1.95f;
        DrawArc(new Vector2(cx, cy), 18f, arcStart, arcEnd, 32, arrowColor, 3.5f);

        // Arrowhead at arc end
        float ah = arcEnd;
        var tip      = new Vector2(cx + 18f * Mathf.Cos(ah), cy + 18f * Mathf.Sin(ah));
        var ahLeft   = new Vector2(cx + 18f * Mathf.Cos(ah - 0.55f), cy + 18f * Mathf.Sin(ah - 0.55f)) + new Vector2(Mathf.Cos(ah + Mathf.Pi * 0.5f), Mathf.Sin(ah + Mathf.Pi * 0.5f)) * 6f;
        var ahRight  = new Vector2(cx + 18f * Mathf.Cos(ah - 0.55f), cy + 18f * Mathf.Sin(ah - 0.55f)) - new Vector2(Mathf.Cos(ah + Mathf.Pi * 0.5f), Mathf.Sin(ah + Mathf.Pi * 0.5f)) * 6f;
        DrawPolygon(new[] { tip, ahLeft, ahRight }, new[] { arrowColor, arrowDark, arrowDark });

        // Inner circle (magazine)
        DrawArc(new Vector2(cx, cy), 8f, 0f, Mathf.Tau, 24,
            new Color(0.90f, 0.80f, 0.15f, 0.60f), 2f);
    }
}
