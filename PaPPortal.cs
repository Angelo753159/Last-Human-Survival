using Godot;

// portale PaP — entry (richiede 3 switch) e exit (sempre attivo)
public partial class PaPPortal : Area2D
{
    [Export] public bool  RequiresSwitches = true;
    [Export] public bool  IsExitPortal     = false;
    [Export] public Color PortalColor      = new(0.55f, 0.10f, 0.95f);

    private bool  _active = false;
    private float _time   = 0f;

    public override void _Ready()
    {
        // Add default collision shape when instantiated via code (no .tscn shape present)
        bool hasShape = false;
        foreach (var child in GetChildren())
            if (child is CollisionShape2D) { hasShape = true; break; }
        if (!hasShape)
        {
            CollisionLayer = 0;
            CollisionMask  = 1u;
            AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 48f } });
        }

        if (IsExitPortal || !RequiresSwitches)
        {
            _active = true;
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.PaPPortalActivated += OnPortalActivated;
            if (GameManager.Instance.AllSwitchesActivated) _active = true;
        }

        BodyEntered += OnBodyEntered;
        BodyExited  += OnBodyExited;
    }

    public override void _ExitTree()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.PaPPortalActivated -= OnPortalActivated;
    }

    private void OnPortalActivated()
    {
        _active = true;
        AudioManager.Instance?.PlaySfx("res://audio/sfx_weapon_switch.wav", 6f, 0.45f);
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        if (_active) QueueRedraw();
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is not Player) return;

        if (IsExitPortal)
        {
            HUD.Instance?.ShowInteractPrompt(Loc.Get("portal_exit"), OpenPaPRoom, this);
            return;
        }

        if (_active)
        {
            HUD.Instance?.ShowInteractPrompt(Loc.Get("portal_enter"), OpenPaPRoom, this);
        }
        else
        {
            int done = GameManager.Instance?.SwitchesActivatedCount ?? 0;
            HUD.Instance?.ShowInteractPrompt(Loc.Fmt("portal_locked", done), null, this);
        }
    }

    private void OnBodyExited(Node2D body)
    {
        if (body is Player) HUD.Instance?.HideInteractPrompt(this);
    }

    private void OpenPaPRoom()
    {
        HUD.Instance?.HideInteractPrompt(this);
        var player = GetTree().GetFirstNodeInGroup("player") as Player;
        if (player == null) return;

        AudioManager.Instance?.PlaySfx("res://audio/sfx_weapon_switch.wav", 5f, 0.30f);
        HUD.Instance?.TeleportFlash(IsExitPortal
            ? new Color(0.15f, 0.85f, 0.40f, 0.85f)   // green flash for exit
            : new Color(0.55f, 0.10f, 0.95f, 0.85f));  // purple flash for entry

        if (IsExitPortal)
            player.ReturnFromPaP();
        else
            player.TeleportToPaP();
    }

    // ── Visuals ───────────────────────────────────────────────────────────────

    public override void _Draw()
    {
        if (!_active)
        {
            DrawArc(Vector2.Zero, 32f, 0f, Mathf.Tau, 32, new Color(0.35f, 0.35f, 0.35f, 0.45f), 2f);
            DrawString(ThemeDB.FallbackFont, new Vector2(0f, 56f), Loc.Get("locked"),
                HorizontalAlignment.Center, 80f, 12, new Color(0.5f, 0.5f, 0.5f, 0.6f));
            return;
        }

        float t = _time;
        var c = PortalColor;

        // Orbiting particles
        for (int i = 0; i < 8; i++)
        {
            float angle  = t * 1.8f + i * (Mathf.Tau / 8f);
            float radius = 54f + Mathf.Sin(t * 2.5f + i * 0.8f) * 5f;
            var   pt     = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
            DrawCircle(pt, 4.5f, new Color(c.R, c.G, c.B, 0.75f));
        }

        // Pulsing ring
        float ra = 0.45f + 0.20f * Mathf.Sin(t * 4f);
        DrawArc(Vector2.Zero, 38f, 0f, Mathf.Tau, 56, new Color(c.R, c.G, c.B, ra), 3.5f);

        // Inner glow
        float pulse = 0.55f + 0.20f * Mathf.Sin(t * 5.5f);
        DrawCircle(Vector2.Zero, 24f, new Color(c.R, c.G, c.B, pulse));
        DrawCircle(Vector2.Zero, 13f, new Color(1f, 1f, 1f, 0.55f * pulse));

        string lbl = IsExitPortal ? Loc.Get("portal_exit").ToUpper() : "PORTAL";
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, 76f), lbl,
            HorizontalAlignment.Center, 80f, 14, new Color(c.R, c.G, c.B, 0.85f));
    }
}
