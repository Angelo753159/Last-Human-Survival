using Godot;

public enum PowerUpType { MaxAmmo, InstaKill, DoublePoints, Nuke, DeathMachine }

// power-up drop dagli zombie — lampeggia prima di scomparire
public partial class PowerUp : Area2D
{
    [Export] public PowerUpType Type = PowerUpType.MaxAmmo;

    private const float Lifetime = 26f;
    private float _elapsed = 0f;

    // ── Visuals ───────────────────────────────────────────────────────────────

    private static Color ColorFor(PowerUpType t) => t switch
    {
        PowerUpType.MaxAmmo       => new Color(0.2f,  0.8f,  1f),
        PowerUpType.InstaKill     => new Color(0.9f,  0.1f,  0.1f),
        PowerUpType.DoublePoints  => new Color(1f,    0.85f, 0f),
        PowerUpType.Nuke          => new Color(0.3f,  1f,    0.3f),
        PowerUpType.DeathMachine  => new Color(1f,    0.65f, 0f),
        _                         => Colors.White
    };

    private static string LabelFor(PowerUpType t) => t switch
    {
        PowerUpType.MaxAmmo       => Loc.Get("pu_max_ammo"),
        PowerUpType.InstaKill     => Loc.Get("pu_insta_kill"),
        PowerUpType.DoublePoints  => Loc.Get("pu_double_pts"),
        PowerUpType.Nuke          => Loc.Get("pu_nuke"),
        PowerUpType.DeathMachine  => Loc.Get("pu_death_machine"),
        _                         => "???"
    };

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    public override void _Ready() => BodyEntered += OnBodyEntered;

    public override void _Process(double delta)
    {
        _elapsed += (float)delta;
        if (_elapsed >= Lifetime) { QueueFree(); return; }
        QueueRedraw();
    }

    // ── Pickup ────────────────────────────────────────────────────────────────

    private void OnBodyEntered(Node2D body)
    {
        if (body is not Player) return;
        Apply();
        QueueFree();
    }

    private void Apply()
    {
        switch (Type)
        {
            case PowerUpType.MaxAmmo:
                (GetTree().GetFirstNodeInGroup("player") as Player)?.RefillAmmo();
                break;
            case PowerUpType.InstaKill:
                GameManager.Instance?.ActivateInstaKill(30f);
                break;
            case PowerUpType.DoublePoints:
                GameManager.Instance?.ActivateDoublePoints(30f);
                break;
            case PowerUpType.Nuke:
                GameManager.Instance?.TriggerNuke();
                break;
            case PowerUpType.DeathMachine:
                (GetTree().GetFirstNodeInGroup("player") as Player)?.ActivateDeathMachine(30f);
                break;
        }
    }

    // ── Draw ──────────────────────────────────────────────────────────────────

    public override void _Draw()
    {
        bool flashing = _elapsed > Lifetime * 0.65f;
        bool show     = !flashing || (int)(_elapsed * 6) % 2 == 0;
        if (!show) return;

        var  col   = ColorFor(Type);
        var  bg    = new Color(col.R * 0.12f, col.G * 0.12f, col.B * 0.12f, 0.92f);
        var  box   = new Rect2(-24f, -16f, 48f, 32f);

        DrawRect(box, bg);
        DrawRect(box, col, false, 2.5f);
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, 6f), LabelFor(Type),
            HorizontalAlignment.Center, 46f, 9, col);
    }
}
