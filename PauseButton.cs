using Godot;

// pausa — le due barre vengono disegnate in _Draw
public partial class PauseButton : Button
{
    public override void _Ready()
    {
        Text = "";
        Flat = true;

        var normal = new StyleBoxFlat();
        normal.BgColor         = new Color(0.10f, 0.10f, 0.10f, 0.55f);
        normal.BorderColor     = new Color(0.80f, 0.80f, 0.80f, 0.50f);
        normal.SetBorderWidthAll(2);
        normal.SetCornerRadiusAll(12);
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

        var barColor = new Color(0.90f, 0.90f, 0.90f, 0.90f);

        // Left bar
        DrawRect(new Rect2(cx - 11f, cy - 14f, 8f, 28f), barColor);
        // Right bar
        DrawRect(new Rect2(cx + 3f,  cy - 14f, 8f, 28f), barColor);
    }
}
