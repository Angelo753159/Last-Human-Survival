using Godot;

// arma a muro — sagoma disegnata proceduralmente
public partial class WallWeapon : Node2D
{
    public enum WeaponType { MP5, Shotgun }

    [Export] public WeaponType Weapon  = WeaponType.MP5;
    [Export] public int        BuyCost = 1500;

    private Area2D _trigger;
    private Label  _nameLabel;
    private bool   _purchased = false;
    private int    _ammoCost;

    public override void _Ready()
    {
        AddToGroup("wall_weapon");
        _ammoCost = BuyCost / 3;
        var stats = GetStats();

        _nameLabel = new Label
        {
            Text     = $"{stats.Name}\n{BuyCost} pts",
            Position = new Vector2(-56f, -62f),
            ZIndex   = 5
        };
        _nameLabel.AddThemeFontSizeOverride("font_size", 16);
        // Chalk color (desaturated) until purchased
        _nameLabel.AddThemeColorOverride("font_color", new Color(0.72f, 0.70f, 0.76f, 0.80f));
        AddChild(_nameLabel);

        _trigger = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitoring = true };
        _trigger.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(160, 120) }
        });
        AddChild(_trigger);
        _trigger.BodyEntered += OnBodyEntered;
        _trigger.BodyExited  += OnBodyExited;
    }

    // ── Draw ──────────────────────────────────────────────────────────────────

    public override void _Draw()
    {
        // Chalk state before purchase: desaturated + semi-transparent
        Color body = _purchased
            ? GetWeaponColor()
            : new Color(0.72f, 0.70f, 0.76f, 0.55f);
        Color dark = body.Darkened(0.40f);
        Color lite = body.Lightened(0.38f);

        // Backing plate
        DrawRect(new Rect2(-38f, -34f, 76f, 50f), new Color(0.07f, 0.07f, 0.09f, 0.90f));
        DrawRect(new Rect2(-38f, -34f, 76f, 50f), new Color(0.28f, 0.26f, 0.30f, 0.70f), false, 1.2f);
        // Corner screws
        var sc = new Color(0.36f, 0.34f, 0.38f, 0.85f);
        DrawCircle(new Vector2(-30f, -26f), 2.5f, sc);
        DrawCircle(new Vector2( 30f, -26f), 2.5f, sc);
        DrawCircle(new Vector2(-30f,  8f),  2.5f, sc);
        DrawCircle(new Vector2( 30f,  8f),  2.5f, sc);

        switch (Weapon)
        {
            case WeaponType.MP5:     DrawMP5(body, dark, lite);     break;
            case WeaponType.Shotgun: DrawShotgun(body, dark, lite); break;
        }

        if (_purchased)
        {
            DrawRect(new Rect2(-38f, -34f, 76f, 50f), new Color(0.1f, 0.9f, 0.1f, 0.07f));
            DrawRect(new Rect2(16f, 8f, 20f, 6f), new Color(0.18f, 0.78f, 0.18f, 0.75f));
        }
    }

    private void DrawMP5(Color body, Color dark, Color lite)
    {
        // Stock
        DrawRect(new Rect2(-33f, -5f, 13f, 9f), dark);
        DrawRect(new Rect2(-33f, -5f, 13f, 2f), dark.Lightened(0.18f));
        // Receiver
        DrawRect(new Rect2(-20f, -9f, 36f, 16f), body);
        // Handguard
        DrawRect(new Rect2(3f, -7f, 13f, 12f), body.Lightened(0.06f));
        // Barrel
        DrawRect(new Rect2(16f, -4f, 20f, 6f), dark.Lightened(0.12f));
        // Muzzle tip
        DrawRect(new Rect2(34f, -5f, 4f, 8f), dark);
        // Magazine
        DrawPolygon(new Vector2[] {
            new Vector2(-9f, 7f), new Vector2(1f, 7f),
            new Vector2(0f, 21f), new Vector2(-7f, 21f)
        }, new Color[] { body });
        // Pistol grip
        DrawRect(new Rect2(-4f, 7f, 9f, 10f), dark.Lightened(0.05f));
        DrawRect(new Rect2(-4f, 7f, 9f, 2f),  dark.Lightened(0.22f));
        // Foregrip
        DrawRect(new Rect2(4f, 5f, 7f, 8f), dark);
        // Top rail
        DrawRect(new Rect2(-20f, -12f, 36f, 3f), lite);
        // Rear sight
        DrawRect(new Rect2(-14f, -16f, 6f, 4f), lite);
        DrawRect(new Rect2(-11f, -12f, 1f, 4f), new Color(0.04f, 0.04f, 0.05f));
        // Front sight
        DrawRect(new Rect2(8f, -15f, 3f, 6f), lite);
        // Outline
        DrawRect(new Rect2(-20f, -9f, 36f, 16f), new Color(0f, 0f, 0f, 0.45f), false, 1f);
        DrawRect(new Rect2(16f, -4f, 20f, 6f),   new Color(0f, 0f, 0f, 0.35f), false, 0.8f);
    }

    private void DrawShotgun(Color body, Color dark, Color lite)
    {
        // Wood stock
        var wood = new Color(0.40f, 0.22f, 0.10f);
        DrawRect(new Rect2(-33f, -7f, 13f, 14f), wood);
        DrawRect(new Rect2(-33f, -7f, 13f, 2.5f), new Color(0.54f, 0.32f, 0.14f));
        // Receiver (chunky)
        DrawRect(new Rect2(-20f, -10f, 34f, 18f), body);
        // Pump slide
        DrawRect(new Rect2(2f, 8f, 16f, 7f), dark.Lightened(0.1f));
        DrawRect(new Rect2(2f, 8f, 16f, 2f), dark.Lightened(0.25f));
        // Double barrel (top)
        DrawRect(new Rect2(14f, -8f, 24f, 8f), dark.Lightened(0.12f));
        // Double barrel (bottom)
        DrawRect(new Rect2(14f, 0f, 24f, 8f), dark.Lightened(0.08f));
        // Rib between barrels
        DrawRect(new Rect2(14f, -1f, 24f, 2f), new Color(0.04f, 0.04f, 0.05f, 0.9f));
        // Muzzle block
        DrawRect(new Rect2(37f, -9f, 5f, 18f), dark);
        DrawCircle(new Vector2(39f, -4f), 3f, new Color(0.04f, 0.04f, 0.05f));
        DrawCircle(new Vector2(39f,  4f), 3f, new Color(0.04f, 0.04f, 0.05f));
        // Top rib
        DrawRect(new Rect2(14f, -10f, 24f, 2f), lite);
        // Bead sights
        DrawCircle(new Vector2(37f, -9f), 2.5f, lite);
        DrawCircle(new Vector2(37f,  9f), 2.5f, lite);
        // Trigger guard
        DrawPolygon(new Vector2[] {
            new Vector2(-8f, 8f), new Vector2(2f, 8f),
            new Vector2(3f, 18f), new Vector2(-7f, 18f)
        }, new Color[] { dark });
        // Outline
        DrawRect(new Rect2(-20f, -10f, 34f, 18f), new Color(0f, 0f, 0f, 0.45f), false, 1f);
        DrawRect(new Rect2(14f, -8f, 23f, 16f),   new Color(0f, 0f, 0f, 0.35f), false, 0.8f);
    }

    // ── Interaction ───────────────────────────────────────────────────────────

    private void OnBodyEntered(Node2D body)
    {
        if (body is not Player) return;
        var stats = GetStats();
        string text = _purchased
            ? Loc.Fmt("refill", stats.Name, _ammoCost)
            : Loc.Fmt("buy_weapon", stats.Name, BuyCost);
        HUD.Instance?.ShowInteractPrompt(text, TryInteract, this);
    }

    private void OnBodyExited(Node2D body)
    {
        if (body is not Player) return;
        HUD.Instance?.HideInteractPrompt(this);
    }

    public void TryInteract()
    {
        var player = GetTree().GetFirstNodeInGroup("player") as Player;
        if (player == null) return;
        var stats = GetStats();

        if (!_purchased)
        {
            if (!GameManager.Instance.SpendPoints(BuyCost)) return;
            player.EquipWeapon(stats);
            _purchased = true;
            _nameLabel.Text = $"{stats.Name}\nRELOAD {_ammoCost}";
            _nameLabel.AddThemeColorOverride("font_color", new Color(0.85f, 0.92f, 0.72f, 1f));
            QueueRedraw();
            SpawnBuyDust();
        }
        else
        {
            if (!GameManager.Instance.SpendPoints(_ammoCost)) return;
            player.EquipWeapon(stats);
        }
        HUD.Instance?.HideInteractPrompt(this);
    }

    private void SpawnBuyDust()
    {
        var dust = new CpuParticles2D
        {
            GlobalPosition     = GlobalPosition,
            ZIndex             = 20,
            Emitting           = true,
            OneShot            = true,
            Explosiveness      = 0.85f,
            Amount             = 18,
            Lifetime           = 0.55f,
            Direction          = new Vector2(0f, -1f),
            Spread             = 60f,
            InitialVelocityMin = 30f,
            InitialVelocityMax = 90f,
            Gravity            = new Vector2(0f, 120f),
            ScaleAmountMin     = 2f,
            ScaleAmountMax     = 5f,
            Color              = new Color(0.85f, 0.82f, 0.72f, 0.80f),
        };
        GetTree().CurrentScene.AddChild(dust);
        dust.Restart();
        var t = GetTree().CreateTimer(1.2f, false);
        t.Timeout += () => { if (IsInstanceValid(dust)) dust.QueueFree(); };
    }

    private WeaponStats GetStats() => Weapon switch
    {
        WeaponType.MP5     => WeaponStats.MP5,
        WeaponType.Shotgun => WeaponStats.Shotgun,
        _                  => WeaponStats.MP5
    };

    private Color GetWeaponColor() => Weapon switch
    {
        WeaponType.MP5     => new Color(0.48f, 0.50f, 0.60f),
        WeaponType.Shotgun => new Color(0.46f, 0.30f, 0.18f),
        _                  => new Color(0.44f, 0.44f, 0.48f)
    };
}
