using Godot;

// leva per attivare il portale PaP — servono tutte e 3 per sbloccarlo
public partial class PaPSwitch : Area2D
{
    [Export] public int SwitchId = 0;

    private bool _activated = false;

    private static readonly Color Inactive = new(0.55f, 0.55f, 0.60f);
    private static readonly Color Active   = new(0.15f, 0.90f, 0.30f);
    private static readonly Color Glow     = new(0.10f, 1.00f, 0.25f, 0.30f);

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
        BodyExited  += OnBodyExited;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is not Player) return;
        if (_activated)
            HUD.Instance?.ShowInteractPrompt(Loc.Fmt("switch_done", SwitchId + 1), null, this);
        else
            HUD.Instance?.ShowInteractPrompt(Loc.Fmt("switch_activate", SwitchId + 1), Activate, this);
    }

    private void OnBodyExited(Node2D body)
    {
        if (body is Player) HUD.Instance?.HideInteractPrompt(this);
    }

    private void Activate()
    {
        if (_activated) return;
        _activated = true;
        GameManager.Instance?.ActivatePaPSwitch(SwitchId);
        HUD.Instance?.HideInteractPrompt(this);
        AudioManager.Instance?.PlaySfx("res://audio/sfx_weapon_switch.wav", 2f, 0.55f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        Color col = _activated ? Active : Inactive;

        // Active glow behind
        if (_activated)
            DrawCircle(Vector2.Zero, 42f, Glow);

        // Base plate
        DrawRect(new Rect2(-22f, -28f, 44f, 46f), col.Darkened(0.55f));
        DrawRect(new Rect2(-22f, -28f, 44f, 46f), col, false, 2f);

        // Lever stem + knob
        Vector2 pivotBase = new(0f, 10f);
        Vector2 leverTip  = _activated ? new(10f, -14f) : new(-10f, -14f);
        DrawLine(pivotBase, leverTip, col, 5f, true);
        DrawCircle(leverTip, 7f, col);

        // Indicator dot
        Color dot = _activated ? new Color(0f, 1f, 0.3f) : new Color(0.9f, 0.2f, 0.1f);
        DrawCircle(new Vector2(0f, 14f), 5f, dot);

        // Number label
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, 30f), (SwitchId + 1).ToString(),
            HorizontalAlignment.Center, -1, 13, col);
    }
}
