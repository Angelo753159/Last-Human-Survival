// icona granata nell'HUD (24x24)
using Godot;

public partial class GrenadeIcon : Control
{
    private float _time;

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float cx = Size.X * 0.5f;
        float cy = Size.Y * 0.5f + 2f;

        float pulse = 0.65f + 0.25f * Mathf.Sin(_time * 2.8f);

        // Body
        var bodyDark  = new Color(0.24f, 0.32f, 0.14f, 0.95f);
        var bodyMid   = new Color(0.38f, 0.50f, 0.22f, 0.95f);
        var bodyLight = new Color(0.55f, 0.68f, 0.35f, 0.85f);
        var segLine   = new Color(0.15f, 0.20f, 0.08f, 0.80f);

        DrawEllipse(cx, cy, 7f, 9f, bodyDark);
        DrawEllipse(cx, cy, 6f, 8f, bodyMid);
        DrawEllipse(cx - 1.5f, cy - 2f, 2.5f, 3f, bodyLight);

        // Segmentation
        DrawLine(new Vector2(cx - 6.5f, cy), new Vector2(cx + 6.5f, cy), segLine, 0.8f);
        DrawLine(new Vector2(cx, cy - 8.5f), new Vector2(cx, cy + 8.5f), segLine, 0.8f);

        // Neck
        DrawRect(new Rect2(cx - 2.5f, cy - 12f, 5f, 4f),
            new Color(0.20f, 0.26f, 0.12f, 0.95f));

        // Pin ring
        var pinColor = new Color(0.82f, 0.78f, 0.52f, pulse);
        DrawArc(new Vector2(cx - 3f, cy - 13f), 2.5f,
            Mathf.Pi * 0.4f, Mathf.Pi * 1.6f, 10, pinColor, 1.2f);
    }

    private void DrawEllipse(float cx, float cy, float rx, float ry,
        Color color, int steps = 20)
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
