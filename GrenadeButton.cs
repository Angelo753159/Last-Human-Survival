// bottone granata — disegna l'icona proceduralmente
using Godot;

public partial class GrenadeButton : TouchButton
{
    private float _time;

    public override void _Ready()
    {
        Text = "";
        Flat = true;

        var normal = new StyleBoxFlat();
        normal.BgColor         = new Color(0.10f, 0.10f, 0.10f, 0.75f);
        normal.BorderColor     = new Color(0.90f, 0.50f, 0.10f, 1.00f);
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
        float cy = Size.Y * 0.5f + 4f;    // shift body slightly down to centre visually

        bool held = ButtonPressed;
        float pulse = 0.55f + 0.22f * Mathf.Sin(_time * 3.2f);
        float glow  = held ? 1.0f : pulse;

        // ── Outer glow ring ───────────────────────────────────────────────────
        DrawArc(new Vector2(cx, cy), 30f, 0f, Mathf.Tau,
            36, new Color(0.75f, 0.58f, 0.10f, glow * 0.30f), 7f);

        // ── Grenade body (filled ellipse) ──────────────────────────────────────
        var bodyDark  = new Color(0.24f, 0.32f, 0.14f, 0.97f);
        var bodyMid   = new Color(0.32f, 0.42f, 0.20f, 0.97f);
        var bodyLight = new Color(0.48f, 0.60f, 0.30f, 0.90f);
        var segLine   = new Color(0.15f, 0.20f, 0.08f, 0.85f);

        DrawEllipse(cx, cy, 22f, 28f, bodyDark);
        DrawEllipse(cx, cy, 19f, 25f, bodyMid);

        // Highlight (top-left quadrant)
        DrawEllipse(cx - 5f, cy - 6f, 9f, 10f, bodyLight);

        // linee a griglia stile ananas
        float hSpacing = 9.5f;
        for (int i = -1; i <= 1; i++)
        {
            float y = cy + i * hSpacing;
            float halfW = Mathf.Sqrt(Mathf.Max(0f, 1f - (i * hSpacing / 28f) * (i * hSpacing / 28f))) * 22f;
            DrawLine(new Vector2(cx - halfW, y), new Vector2(cx + halfW, y), segLine, 1.3f);
        }
        DrawLine(new Vector2(cx, cy - 27f), new Vector2(cx, cy + 27f), segLine, 1.3f);

        // ── Neck ──────────────────────────────────────────────────────────────
        var neckColor = new Color(0.20f, 0.26f, 0.12f, 0.97f);
        DrawRect(new Rect2(cx - 7f, cy - 36f, 14f, 11f), neckColor);
        DrawRect(new Rect2(cx - 7f, cy - 36f, 14f, 11f), segLine, false, 1f);

        // ── Safety lever (spoon) ──────────────────────────────────────────────
        DrawRect(new Rect2(cx + 7f, cy - 34f, 4f, 22f),
            new Color(0.50f, 0.58f, 0.30f, 0.92f));

        // ── Pin ring ──────────────────────────────────────────────────────────
        var pinColor = new Color(0.82f, 0.78f, 0.52f, 0.92f);
        DrawArc(new Vector2(cx - 9f, cy - 38f), 6f,
            Mathf.Pi * 0.45f, Mathf.Pi * 1.55f, 14, pinColor, 2.2f);
        // coda anello spoletta
        DrawLine(new Vector2(cx - 9f, cy - 44f), new Vector2(cx - 16f, cy - 41f), pinColor, 2f);
    }

    // Helper — filled ellipse via polygon
    private void DrawEllipse(float cx, float cy, float rx, float ry,
        Color color, int steps = 28)
    {
        var pts = new Vector2[steps];
        for (int i = 0; i < steps; i++)
        {
            float a = Mathf.Tau * i / steps;
            pts[i] = new Vector2(cx + rx * Mathf.Cos(a), cy + ry * Mathf.Sin(a));
        }
        DrawPolygon(pts, new[] { color });
    }
}
