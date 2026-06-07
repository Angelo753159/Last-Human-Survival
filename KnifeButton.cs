// bottone coltello
using Godot;

public partial class KnifeButton : TouchButton
{
    public override void _Ready()
    {
        Text = "";
        Flat = true;

        var normal = new StyleBoxFlat();
        normal.BgColor         = new Color(0.10f, 0.10f, 0.10f, 0.75f);
        normal.BorderColor     = new Color(0.60f, 0.60f, 0.70f, 1.00f);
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

        // ── Lama pugnale ─────────────────────────────────────────────────────
        // lama disegnata a ~45° (alto-destra → basso-sinistra)
        var bladeLight = new Color(0.85f, 0.85f, 0.90f, 0.95f);
        var bladeDark  = new Color(0.50f, 0.52f, 0.58f, 0.95f);
        var edgeColor  = new Color(0.95f, 0.95f, 1.00f, 0.90f);
        var guardColor = new Color(0.45f, 0.45f, 0.50f, 0.95f);
        var gripColor  = new Color(0.30f, 0.20f, 0.12f, 0.95f);
        var wrapColor  = new Color(0.55f, 0.35f, 0.20f, 0.85f);

        // corpo lama (rombo allungato a 45°)
        var tip  = new Vector2(cx + 22f, cy - 22f);
        var left = new Vector2(cx - 18f, cy - 2f);
        var base_ = new Vector2(cx - 8f,  cy + 12f);
        var right = new Vector2(cx + 4f,  cy -  4f);

        DrawPolygon(new[] { tip, left, base_, right }, new[] { bladeLight, bladeDark, bladeDark, bladeLight });

        // filo tagliente
        DrawLine(tip, left, edgeColor, 1.5f);

        // ── Guardia ──────────────────────────────────────────────────────────
        var guardMid = new Vector2(cx - 8f, cy + 12f);
        DrawLine(new Vector2(guardMid.X - 10f, guardMid.Y - 10f),
                 new Vector2(guardMid.X + 10f, guardMid.Y + 10f),
                 guardColor, 5f);
        DrawLine(new Vector2(guardMid.X - 10f, guardMid.Y - 10f),
                 new Vector2(guardMid.X + 10f, guardMid.Y + 10f),
                 new Color(0.70f, 0.70f, 0.75f, 0.60f), 2f);

        // ── Impugnatura ────────────────────────────────────────────────────
        var gripStart = new Vector2(guardMid.X - 6f,  guardMid.Y + 6f);
        var gripEnd   = new Vector2(guardMid.X - 18f, guardMid.Y + 18f);
        DrawLine(gripStart, gripEnd, gripColor, 7f);

        // fascette sull'impugnatura
        for (int i = 0; i < 3; i++)
        {
            float t = (i + 1) / 4f;
            var p = gripStart.Lerp(gripEnd, t);
            DrawLine(new Vector2(p.X - 4f, p.Y + 4f),
                     new Vector2(p.X + 4f, p.Y - 4f),
                     wrapColor, 1.5f);
        }

        // pomolo
        DrawCircle(gripEnd, 4f, guardColor);
    }
}
