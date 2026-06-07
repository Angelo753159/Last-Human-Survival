// bottone scambio arma
using Godot;

public partial class SwapButton : TouchButton
{
    public override void _Ready()
    {
        Text = "";
        Flat = true;

        var normal = new StyleBoxFlat();
        normal.BgColor         = new Color(0.10f, 0.10f, 0.10f, 0.75f);
        normal.BorderColor     = new Color(0.20f, 0.50f, 0.90f, 1.00f);
        normal.SetBorderWidthAll(2);
        normal.SetCornerRadiusAll(40);
        AddThemeStyleboxOverride("normal",  normal);
        AddThemeStyleboxOverride("hover",   normal);
        AddThemeStyleboxOverride("pressed", normal);

        ButtonDown += () => Modulate = new Color(1.5f, 1.5f, 1.5f);
        ButtonUp   += () => Modulate = Colors.White;
    }

    public override void _Draw()
    {
        float cx = Size.X * 0.5f;
        float cy = Size.Y * 0.5f;

        var arrowColor = new Color(0.40f, 0.70f, 1.00f, 0.95f);
        var arrowDark  = new Color(0.15f, 0.40f, 0.75f, 0.85f);

        // Glow
        DrawArc(new Vector2(cx, cy), 28f, 0f, Mathf.Tau,
            36, new Color(0.20f, 0.50f, 0.90f, 0.20f), 6f);

        // ── Top arrow: left-to-right ──────────────────────────────────────────
        float topY = cy - 10f;
        DrawLine(new Vector2(cx - 18f, topY), new Vector2(cx + 10f, topY), arrowColor, 3f);
        // Arrowhead right
        DrawPolygon(
            new[] { new Vector2(cx + 18f, topY), new Vector2(cx + 8f, topY - 7f), new Vector2(cx + 8f, topY + 7f) },
            new[] { arrowColor, arrowDark, arrowDark });

        // ── Bottom arrow: right-to-left ───────────────────────────────────────
        float botY = cy + 10f;
        DrawLine(new Vector2(cx + 18f, botY), new Vector2(cx - 10f, botY), arrowColor, 3f);
        // Arrowhead left
        DrawPolygon(
            new[] { new Vector2(cx - 18f, botY), new Vector2(cx - 8f, botY - 7f), new Vector2(cx - 8f, botY + 7f) },
            new[] { arrowColor, arrowDark, arrowDark });
    }
}
