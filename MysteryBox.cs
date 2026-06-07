using System.Collections.Generic;
using Godot;

// mystery box — costa 950, dopo l'uso si sposta in una posizione random
// stati: idle (pulsa), spinning (gira lettere), waiting pickup
public partial class MysteryBox : Node2D
{
    [Export] public int Cost = 950;

    private enum BoxState { Idle, Spinning, WaitingPickup }
    private BoxState _state      = BoxState.Idle;
    private float    _time       = 0f;
    private string   _spinLetter = "?";
    private string   _revealName = "";
    private float    _pickupTimer= 0f;
    private const float PickupWindow = 8f;

    private Area2D     _trigger;
    private Timer      _spinTimer;
    private WeaponStats _chosenWeapon;

    private static readonly RandomNumberGenerator Rng = new();

    // Forbidden zones per theme — 160×160 boxes (80px margin) around fixed interactables.
    // Sources: PerkSpawner.cs, SwitchSpawner.cs (WallWeapons, Switches, Portal).
    private static readonly Dictionary<GameMap.MapTheme, Rect2[]> _forbiddenZones = new()
    {
        [GameMap.MapTheme.Bunker] = new Rect2[]
        {
            // Perks
            new( 760f, 1300f, 160f, 160f), // Garage   (840,1380)
            new( 640f,  600f, 160f, 160f), // Strada   (720,680)
            new(1720f,  340f, 160f, 160f), // Casa     (1800,420)
            new( 400f,  340f, 160f, 160f), // Cortile  (480,420)
            // Wall weapons
            new( 780f, 1200f, 160f, 160f), // MP5      (860,1280)
            new(  80f,  780f, 160f, 160f), // Shotgun  (160,860)
            // Portal
            new( 880f,  790f, 160f, 160f), // Portal   (960,870)
            // PaP Switches
            new( 980f, 1120f, 160f, 160f), // Sw0 (1060,1200)
            new(1680f,  580f, 160f, 160f), // Sw1 (1760,660)
            new(1500f,   60f, 160f, 160f), // Sw2 (1580,140)
        },
        [GameMap.MapTheme.Hospital] = new Rect2[]
        {
            // Perks
            new(1280f,  120f, 160f, 160f), // Reparto Est (1360,200)
            new( 620f,  120f, 160f, 160f), // Radiologia  (700,200)
            new(  20f, 1120f, 160f, 160f), // Chirurgia   (100,1200)
            new( 820f, 1300f, 160f, 160f), // Morgue      (900,1380)
            // Wall weapons
            new( 620f,  700f, 160f, 160f), // MP5     (700,780)
            new( 400f,  780f, 160f, 160f), // Shotgun (480,860)
            // Portal
            new(1500f,  820f, 160f, 160f), // Portal  (1580,900)
            // PaP Switches
            new(1100f,  820f, 160f, 160f), // Sw0 (1180,900)
            new(1700f,  220f, 160f, 160f), // Sw1 (1780,300)
            new( 820f,  120f, 160f, 160f), // Sw2 (900,200)
        },
        [GameMap.MapTheme.Factory] = new Rect2[]
        {
            // Perks
            new(  40f,  120f, 160f, 160f), // Magazzino  (120,200)
            new(1080f,  120f, 160f, 160f), // Forni      (1160,200)
            new(1700f,  120f, 160f, 160f), // Officina   (1780,200)
            new( 880f, 1420f, 160f, 160f), // Deposito   (960,1500)
            // Wall weapons
            new( 220f,  720f, 160f, 160f), // MP5     (300,800)
            new( 880f,  120f, 160f, 160f), // Shotgun (960,200)
            // Portal
            new( 880f,  920f, 160f, 160f), // Portal  (960,1000)
            // PaP Switches
            new(1520f,  820f, 160f, 160f), // Sw0 (1600,900)
            new( 220f,  220f, 160f, 160f), // Sw1 (300,300)
            new(1520f,  220f, 160f, 160f), // Sw2 (1600,300)
        },
        [GameMap.MapTheme.Church] = new Rect2[]
        {
            // Perks
            new(  40f,  680f, 160f, 160f), // Capp.Sin (120,760)
            new(1740f,  680f, 160f, 160f), // Capp.Des (1820,760)
            new( 880f,   80f, 160f, 160f), // Abside   (960,160)
            new( 880f, 1420f, 160f, 160f), // Cripta   (960,1500)
            // Wall weapons
            new( 740f,  500f, 160f, 160f), // MP5     (820,580)
            new( 300f,  800f, 160f, 160f), // Shotgun (380,880)
            // Portal
            new( 880f,  780f, 160f, 160f), // Portal  (960,860)
            // PaP Switches
            new(1020f, 1120f, 160f, 160f), // Sw0 (1100,1200)
            new( 540f,  980f, 160f, 160f), // Sw1 (620,1060)
            new(1740f,  980f, 160f, 160f), // Sw2 (1820,1060)
        },
        [GameMap.MapTheme.Subway] = new Rect2[]
        {
            // Perks
            new(1620f,  220f, 160f, 160f), // Tunnel N.  (1700,300)
            new( 220f, 1500f, 160f, 160f), // Deposito   (300,1580)
            new( 840f, 1340f, 160f, 160f), // Sala Ctrl  (920,1420)
            new(1480f, 1340f, 160f, 160f), // Galleria   (1560,1420)
            // Wall weapons
            new( 220f,  780f, 160f, 160f), // MP5     (300,860)
            new( 220f,  120f, 160f, 160f), // Shotgun (300,200)
            // Portal
            new( 880f,  780f, 160f, 160f), // Portal  (960,860)
            // PaP Switches
            new(1520f,  670f, 160f, 160f), // Sw0 (1600,750)
            new( 880f,  120f, 160f, 160f), // Sw1 (960,200)
            new( 220f, 1340f, 160f, 160f), // Sw2 (300,1420)
        },
    };

    // Theme-specific relocation pools (one pool per map, spread across all rooms)
    private static readonly Vector2[] _subReloc =
    {
        new(960f,1300f),  new(840f,1240f),                    // Garage
        new(1200f,700f),  new(760f,700f),  new(1760f,760f),  // Strada
        new(1680f,260f),  new(1560f,400f),                    // Casa
        new(300f,400f),   new(500f,200f),                     // Cortile
        new(300f,1380f),  new(480f,1300f),                    // Seminterrato
    };
    private static readonly Vector2[] _hospReloc =
    {
        new(960f,860f),   new(720f,780f),                     // Ingresso
        new(1580f,400f),  new(1780f,1000f),                   // Reparto Est
        new(900f,320f),   new(1100f,500f),                    // Radiologia
        new(300f,800f),   new(500f,1400f),                    // Chirurgia
        new(900f,1400f),  new(700f,1560f),                    // Morgue
    };
    private static readonly Vector2[] _factReloc =
    {
        new(960f,1000f),  new(400f,800f),  new(1600f,1100f), // Capannone
        new(300f,200f),   new(480f,480f),                     // Magazzino
        new(960f,320f),   new(720f,480f),                     // Forni
        new(1600f,320f),  new(1780f,480f),                    // Officina
        new(960f,1500f),  new(200f,1450f),                    // Deposito
    };
    private static readonly Vector2[] _churchReloc =
    {
        new(960f,860f),   new(840f,600f),  new(1100f,1100f), // Navata
        new(340f,860f),   new(600f,1000f),                    // Capp. Sin
        new(1540f,860f),  new(1820f,700f),                    // Capp. Des
        new(960f,200f),   new(820f,300f),                     // Abside
        new(960f,1480f),  new(1100f,1380f),                   // Cripta
    };
    private static readonly Vector2[] _metroReloc =
    {
        new(300f,860f),   new(960f,860f),  new(1600f,860f),  // Banchina
        new(300f,300f),   new(960f,200f),  new(1700f,300f),  // Tunnel N.
        new(300f,1380f),  new(480f,1560f),                    // Deposito
        new(920f,1380f),  new(700f,1560f),                    // Sala Ctrl
        new(1560f,1380f), new(1780f,1500f),                   // Galleria
    };

    public override void _Ready()
    {
        AddToGroup("mystery_box");
        _trigger = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitoring = true };
        var shape = new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(120f, 100f) }
        };
        _trigger.AddChild(shape);
        AddChild(_trigger);

        _trigger.BodyEntered += b =>
        {
            if (b is not Player) return;
            if (_state == BoxState.Idle)
                HUD.Instance?.ShowInteractPrompt($"{Loc.Get("mystery_box")}  [{Cost}$]", TryInteract, this);
            else if (_state == BoxState.WaitingPickup)
                HUD.Instance?.ShowInteractPrompt(Loc.Fmt("pick_up", _revealName), CollectWeapon, this);
        };
        _trigger.BodyExited += b =>
        {
            if (b is Player) HUD.Instance?.HideInteractPrompt(this);
        };
    }

    public override void _ExitTree()
    {
        if (_spinTimer != null && IsInstanceValid(_spinTimer))
        {
            _spinTimer.Stop();
            _spinTimer.QueueFree();
            _spinTimer = null;
        }
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();

        if (_state == BoxState.WaitingPickup)
        {
            _pickupTimer -= (float)delta;
            if (_pickupTimer <= 0f)
            {
                // Time expired — weapon disappears, no refund
                HUD.Instance?.HideInteractPrompt(this);
                _state = BoxState.Idle;
                Relocate();
            }
        }
    }

    public void TryInteract()
    {
        if (_state != BoxState.Idle) return;
        if (!GameManager.Instance.SpendPoints(Cost)) return;
        _state = BoxState.Spinning;
        HUD.Instance?.HideInteractPrompt(this);

        // Spin sound
        AudioManager.Instance?.PlaySfx("res://audio/sfx_weapon_switch.wav", 4f, 0.75f);

        _spinTimer = new Timer { WaitTime = 0.08, OneShot = false };
        int ticks = 0;
        _spinTimer.Timeout += () =>
        {
            var random = WeaponStats.MysteryPool[Rng.RandiRange(0, WeaponStats.MysteryPool.Length - 1)];
            _spinLetter = random.Name[..1];
            ticks++;
            if (ticks >= 22)
            {
                _chosenWeapon = random;
                _spinTimer.Stop();
                _spinTimer.QueueFree();
                _spinTimer = null;
                GiveWeapon();
            }
        };
        AddChild(_spinTimer);
        _spinTimer.Start();
    }

    private void GiveWeapon()
    {
        var player = GetTree().GetFirstNodeInGroup("player") as Player;
        if (player == null) { Relocate(); return; }

        // ── Duplicate check ───────────────────────────────────────────────────
        bool dupActive    = _chosenWeapon.Name == player.ActiveWeaponName;
        bool dupHolstered = _chosenWeapon.Name == player.HolsteredWeaponName;

        if (dupActive || dupHolstered)
        {
            GameManager.Instance?.AddPoints(Cost);
            HUD.Instance?.ShowInteractPrompt(Loc.Get("already_owned"), null, this);
            var refundTimer = new Timer { WaitTime = 2.5, OneShot = true };
            refundTimer.Timeout += () => { HUD.Instance?.HideInteractPrompt(this); refundTimer.QueueFree(); };
            AddChild(refundTimer);
            refundTimer.Start();
            _state = BoxState.Idle;
            Relocate();
            return;
        }

        // ── Enter pickup window: player has 8s to collect the weapon ─────────
        _revealName  = _chosenWeapon.Name;
        _pickupTimer = PickupWindow;
        _state       = BoxState.WaitingPickup;
        AudioManager.Instance?.PlaySfx("res://audio/sfx_weapon_switch.wav", 4f, 1.25f);

        // Show prompt immediately (player is in range since they just interacted)
        HUD.Instance?.ShowInteractPrompt(Loc.Fmt("pick_up", _revealName), CollectWeapon, this);
    }

    private void CollectWeapon()
    {
        if (_state != BoxState.WaitingPickup) return;
        var player = GetTree().GetFirstNodeInGroup("player") as Player;
        if (player == null) return;

        if (string.IsNullOrEmpty(player.HolsteredWeaponName))
            player.EquipInHolsterSlot(_chosenWeapon);
        else
            player.EquipInActiveSlot(_chosenWeapon);

        HUD.Instance?.HideInteractPrompt(this);
        _state = BoxState.Idle;
        Relocate();
    }

    private bool IsInForbiddenZone(Vector2 pos)
    {
        var zones = _forbiddenZones.GetValueOrDefault(
            GameMap.CurrentTheme, System.Array.Empty<Rect2>());
        foreach (var zone in zones)
            if (zone.HasPoint(pos)) return true;
        return false;
    }

    private void Relocate()
    {
        var pool = GameMap.CurrentTheme switch
        {
            GameMap.MapTheme.Hospital => _hospReloc,
            GameMap.MapTheme.Factory  => _factReloc,
            GameMap.MapTheme.Church   => _churchReloc,
            GameMap.MapTheme.Subway   => _metroReloc,
            _                         => _subReloc,
        };

        Vector2 newPos;
        int attempts = 0;
        do
        {
            newPos = pool[Rng.RandiRange(0, pool.Length - 1)];
            attempts++;
        } while (IsInForbiddenZone(newPos) && attempts < 20);

        // Relocation animation: shrink + fade out, teleport, pop back in
        var tween = CreateTween();
        tween.TweenProperty(this, "scale",      Vector2.Zero, 0.25f)
             .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        tween.Parallel().TweenProperty(this, "modulate:a", 0f, 0.25f);
        tween.TweenCallback(Callable.From(() =>
        {
            GlobalPosition = newPos;
            Scale          = Vector2.Zero;
            Modulate       = Colors.White;
        }));
        tween.TweenProperty(this, "scale", Vector2.One, 0.30f)
             .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(this, "modulate:a", 1f, 0.30f);
    }

    // ── Draw ─────────────────────────────────────────────────────────────────

    public override void _Draw()
    {
        float t    = _time;
        var gold   = new Color(0.78f, 0.62f, 0.08f);
        var lite   = new Color(1.00f, 0.90f, 0.40f);
        float bob  = Mathf.Sin(t * 2.2f) * 4f;

        // ── Persistent blue light beam — always visible ─────────────────
        float blueA = 0.12f + 0.08f * Mathf.Sin(t * 2.8f);
        DrawRect(new Rect2(-10f, -240f + bob, 20f, 220f), new Color(0.20f, 0.50f, 1.00f, blueA));
        DrawRect(new Rect2(-5f,  -240f + bob, 10f, 220f), new Color(0.40f, 0.70f, 1.00f, blueA * 0.55f));

        // ── Golden beam (Spinning only) ───────────────────────────────────────
        if (_state == BoxState.Spinning)
        {
            float ba = 0.20f + 0.18f * Mathf.Sin(t * 10f);
            DrawRect(new Rect2(-16f, -180f + bob, 32f, 156f), new Color(1f, 0.92f, 0.38f, ba));
            DrawRect(new Rect2(-7f,  -180f + bob, 14f, 156f), new Color(1f, 1.00f, 0.80f, ba * 0.6f));
        }

        // ── Box shadow ────────────────────────────────────────────────────────
        DrawRect(new Rect2(-30f, 28f + bob, 60f, 10f), new Color(0f, 0f, 0f, 0.28f));

        // ── Box body ──────────────────────────────────────────────────────────
        var body = new Color(gold.R * 0.65f, gold.G * 0.55f, gold.B * 0.08f, 0.96f);
        DrawRect(new Rect2(-28f, -26f + bob, 56f, 52f), body);

        // Inner panel (slightly lighter)
        DrawRect(new Rect2(-22f, -20f + bob, 44f, 40f), new Color(gold.R * 0.80f, gold.G * 0.68f, gold.B * 0.12f, 0.85f));

        // Pulsing glow border
        float glow = _state == BoxState.Spinning
            ? 0.55f + 0.40f * Mathf.Sin(t * 14f)
            : 0.30f + 0.22f * Mathf.Sin(t * 2.8f);
        DrawRect(new Rect2(-28f, -26f + bob, 56f, 52f), new Color(lite.R, lite.G, lite.B, glow), false, 2.5f);

        // Inner cross lines
        DrawLine(new Vector2(-18f, bob), new Vector2(18f, bob),
            new Color(lite.R, lite.G, lite.B, 0.18f), 1.5f);
        DrawLine(new Vector2(0f, -16f + bob), new Vector2(0f, 22f + bob),
            new Color(lite.R, lite.G, lite.B, 0.18f), 1.5f);

        // Corner ornaments
        float[] cx = { -20f, 20f, -20f, 20f };
        float[] cy = { -18f, -18f, 20f,  20f };
        for (int i = 0; i < 4; i++)
        {
            float ca = 0.55f + 0.35f * Mathf.Sin(t * 3.5f + i * 0.8f);
            DrawCircle(new Vector2(cx[i], cy[i] + bob), 3.5f, new Color(1f, 0.95f, 0.55f, ca));
        }

        // ── Center text ───────────────────────────────────────────────────────
        string text = _state switch
        {
            BoxState.Spinning      => _spinLetter,
            BoxState.WaitingPickup => (_revealName.Length > 5 ? _revealName[..5] : _revealName),
            _                      => "?",
        };
        int fs = _state == BoxState.Idle ? 30 : 18;
        float ta = _state == BoxState.WaitingPickup
            ? 0.7f + 0.3f * Mathf.Sin(t * 8f)
            : 0.95f;
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, 6f + bob), text,
            HorizontalAlignment.Center, 58f, fs, new Color(1f, 0.95f, 0.68f, ta));

        // ── Label below ───────────────────────────────────────────────────────
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, 40f + bob), Loc.Get("mystery_box").ToUpper(),
            HorizontalAlignment.Center, 80f, 10, new Color(gold.R, gold.G, gold.B, 0.72f));
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, 52f + bob), $"${Cost}",
            HorizontalAlignment.Center, 60f, 10, new Color(0.78f, 0.78f, 0.78f, 0.60f));
    }
}
