using Godot;

// macchina Pack-a-Punch — potenzia l'arma corrente per 5000 punti
public partial class PackAPunch : Area2D
{
    private static readonly Color PaPColor = new(0.60f, 0.10f, 0.95f);

    private bool _upgrading = false;

    public override void _Ready()
    {
        // Add default collision shape when instantiated via code (no .tscn shape)
        bool hasShape = false;
        foreach (var child in GetChildren())
            if (child is CollisionShape2D) { hasShape = true; break; }
        if (!hasShape)
        {
            CollisionLayer = 0;
            CollisionMask  = 1u;
            AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(80f, 100f) } });
        }

        BodyEntered += OnBodyEntered;
        BodyExited  += OnBodyExited;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is not Player player) return;

        if (player.IsWeaponPaPd())
            HUD.Instance?.ShowInteractPrompt(Loc.Get("pap_already"), null, this);
        else if (_upgrading)
            HUD.Instance?.ShowInteractPrompt(Loc.Get("pap_upgrading"), null, this);
        else
            HUD.Instance?.ShowInteractPrompt(Loc.Get("pap_upgrade"), TryUpgrade, this);
    }

    private void OnBodyExited(Node2D body)
    {
        if (body is Player) HUD.Instance?.HideInteractPrompt(this);
    }

    private void TryUpgrade()
    {
        var player = GetTree().GetFirstNodeInGroup("player") as Player;
        if (player == null || _upgrading) return;

        if (player.IsWeaponPaPd())
        {
            HUD.Instance?.ShowInteractPrompt(Loc.Get("pap_already"), null, this);
            return;
        }
        if ((GameManager.Instance?.Points ?? 0) < 5000)
        {
            HUD.Instance?.ShowInteractPrompt(
                Loc.Fmt("pap_need", GameManager.Instance?.Points ?? 0), null, this);
            return;
        }

        GameManager.Instance!.SpendPoints(5000);
        HUD.Instance?.HideInteractPrompt(this);
        _upgrading = true;

        PlayUpgradeAnimation();

        // Apply the upgrade after the animation finishes
        var t = new Timer { WaitTime = 1.5f, OneShot = true };
        t.Timeout += () =>
        {
            if (IsInstanceValid(player)) player.PackAPunchWeapon();
            _upgrading = false;
            t.QueueFree();
        };
        AddChild(t);
        t.Start();
    }

    private void PlayUpgradeAnimation()
    {
        // Machine glow burst: flash bright purple then fade back to white
        var tw = CreateTween();
        tw.TweenProperty(this, "modulate", new Color(1.6f, 0.4f, 2.8f, 1f), 0.20f);
        tw.TweenProperty(this, "modulate", Colors.White, 1.30f);

        // Purple particle burst at machine position
        var burst = new CpuParticles2D
        {
            ZIndex             = 20,
            Emitting           = true,
            OneShot            = true,
            Explosiveness      = 0.98f,
            Amount             = 52,
            Lifetime           = 1.6f,
            Direction          = Vector2.Zero,
            Spread             = 180f,
            InitialVelocityMin = 55f,
            InitialVelocityMax = 230f,
            Gravity            = new Vector2(0f, -40f),
            ScaleAmountMin     = 2.5f,
            ScaleAmountMax     = 7f,
            Color              = new Color(0.65f, 0.10f, 1.00f),
        };
        GetTree().CurrentScene.AddChild(burst);
        burst.GlobalPosition = GlobalPosition + new Vector2(0f, -20f);

        var cleanTimer = new Timer { WaitTime = 2.2f, OneShot = true };
        cleanTimer.Timeout += () => { if (IsInstanceValid(burst)) burst.QueueFree(); cleanTimer.QueueFree(); };
        AddChild(cleanTimer);
        cleanTimer.Start();

        // Floating "UPGRADING…" label
        var lbl = new Label { ZIndex = 30 };
        lbl.Text = Loc.Get("pap_upgrading");
        lbl.AddThemeFontSizeOverride("font_size", 20);
        lbl.AddThemeColorOverride("font_color", new Color(0.78f, 0.22f, 1.00f));
        GetTree().CurrentScene.AddChild(lbl);
        lbl.GlobalPosition = GlobalPosition + new Vector2(-55f, -95f);

        var lt = lbl.CreateTween();
        lt.TweenProperty(lbl, "position", lbl.Position + new Vector2(0f, -55f), 1.5f);
        lt.Parallel().TweenProperty(lbl, "modulate:a", 0f, 1.5f);
        lt.TweenCallback(Callable.From(lbl.QueueFree));
    }

    // ── Visuals ───────────────────────────────────────────────────────────────

    private float _glowTime = 0f;

    public override void _Process(double delta)
    {
        _glowTime += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float glow = 0.55f + 0.35f * Mathf.Sin(_glowTime * 2.2f);
        var dimPaP = PaPColor.Darkened(0.4f);

        // Drop shadow
        DrawRect(new Rect2(-22f, -54f, 48f, 78f), new Color(0f, 0f, 0f, 0.30f));

        // Cabinet body
        DrawRect(new Rect2(-24f, -56f, 48f, 78f), new Color(0.05f, 0.02f, 0.08f));

        // Side 3D highlights
        DrawRect(new Rect2(-24f, -56f, 3f, 78f), new Color(PaPColor.R * 0.3f, PaPColor.G * 0.3f, PaPColor.B * 0.3f, 0.45f));
        DrawRect(new Rect2(21f, -56f, 3f, 78f), new Color(0.02f, 0.01f, 0.04f, 0.85f));

        // Top colored panel
        DrawRect(new Rect2(-24f, -56f, 48f, 22f), new Color(PaPColor.R, PaPColor.G, PaPColor.B, 0.85f));
        DrawRect(new Rect2(-24f, -56f, 48f, 4f), PaPColor.Lightened(0.3f));

        // Glass panel
        DrawRect(new Rect2(-20f, -32f, 40f, 38f), new Color(0.08f, 0.04f, 0.14f, 0.95f));
        DrawRect(new Rect2(-20f, -32f, 40f, 38f), new Color(dimPaP.R, dimPaP.G, dimPaP.B, 0.70f), false, 1.5f);

        // Shimmer on glass
        float shimX = (Mathf.Sin(_glowTime * 1.5f) * 0.5f + 0.5f) * 32f - 18f;
        DrawRect(new Rect2(shimX, -32f, 4f, 38f), new Color(1f, 1f, 1f, 0.04f));

        // Glow outline
        DrawRect(new Rect2(-24f, -56f, 48f, 78f), new Color(PaPColor.R, PaPColor.G, PaPColor.B, glow * 0.55f), false, 2.5f);

        // Labels
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, -14f), Loc.Get("pap_label_top"),
            HorizontalAlignment.Center, 46f, 9, new Color(PaPColor.R, PaPColor.G, PaPColor.B, glow));
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, 0f), Loc.Get("pap_label_bot"),
            HorizontalAlignment.Center, 46f, 9, new Color(PaPColor.R, PaPColor.G, PaPColor.B, glow));

        // Coin slot
        DrawRect(new Rect2(-8f, 10f, 16f, 4f), new Color(0.20f, 0.16f, 0.12f));
        DrawRect(new Rect2(-4f, 11f, 8f, 2f), new Color(0.06f, 0.04f, 0.08f));

        // Price
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, 28f), "$5000",
            HorizontalAlignment.Center, 46f, 10, new Color(0.90f, 0.90f, 0.85f, 0.90f));
    }
}
