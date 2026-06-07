// Last Human — zombie base class
// navigazione waypoint (bunker) o NavigationAgent2D (altre mappe)
using Godot;

public partial class Zombie : CharacterBody2D
{
    public enum ZombieVariant { Standard, Runner, Brute }

    [Export] public float         Speed         = 80f;
    [Export] public int           MaxHealth     = 150;
    [Export] public int           Damage        = 25;
    [Export] public float         AttackCooldown= 1f;
    public          ZombieVariant Variant       = ZombieVariant.Standard;

    // ── Spawn type ──────────────────────────────────────────────────────
    public enum SpawnType { WallHole, Window, Manhole, Rooftop }

    // ── Constants ─────────────────────────────────────────────────────────────
    private const float PATH_UPDATE_INTERVAL = 0.3f;
    private const float STUCK_CHECK_INTERVAL = 1.0f;
    private const float STUCK_THRESHOLD      = 8.0f;
    private const float STUCK_PUSH_FORCE     = 60.0f;
    private const float NO_PATH_TIMEOUT      = 2.0f;

    // ── Power-up drop rates (total 8%) ────────────────────────────────────────
    private const float DROP_MAX_AMMO      = 0.030f;
    private const float DROP_DOUBLE_POINTS = 0.020f;
    private const float DROP_INSTA_KILL    = 0.015f;
    private const float DROP_NUKE          = 0.010f;
    private const float DROP_DEATH_MACHINE = 0.005f;

    protected int    _health;
    protected Player _player;
    private   Timer               _attackTimer;
    private   Timer               _groanTimer;
    private   AudioStreamPlayer2D _groanPlayer;
    private   bool                _canAttack         = true;
    protected float  _hitFlashTimer     = 0f;
    protected const float HitFlashDuration = 0.12f;
    private Vector2 _knockback = Vector2.Zero;

    // ── NavigationAgent2D — usato per i temi non-Bunker ────────────────────────
    private NavigationAgent2D _navAgent;
    private float   _pathUpdateTimer = 0f;
    private float   _noPathTimer     = 0f;

    // ── Anti-stuck system ─────────────────────────────────────────────────────
    private float   _stuckTimer      = 0f;
    private Vector2 _lastPosition    = Vector2.Zero;
    private int     _unstuckAttempts = 0;
    private const int MAX_UNSTUCK_ATTEMPTS = 3;

    // ── Line-of-sight cache ──────────────────────────────────────────────────
    private bool  _canSeePlayer     = false;
    private float _losCheckTimer    = 0f;
    private const float LOS_CHECK_INTERVAL = 0.25f;

    // ── Damage type tracking ─────────────────────────────────────────────
    protected DamageType _lastDamageType = DamageType.Bullet;
    private   Area2D     _headHitbox;

    // ── Spawn animation ─────────────────────────────────────────────────
    public    SpawnType _spawnType        = SpawnType.WallHole;
    protected bool      _isSpawning      = false;

    // Cached once per game session — protected so subclasses can drop power-ups
    protected static PackedScene _powerUpScene;

    // Cached groan audio stream — loaded once in _Ready to avoid per-groan disk reads
    private AudioStream _groanStream;

    public override void _Ready()
    {
        _health = MaxHealth;
        AddToGroup("zombie");

        // Apply variant visuals
        switch (Variant)
        {
            case ZombieVariant.Runner:
                Modulate = new Color(1f, 0.30f, 0.30f, 1f);
                Scale    = new Vector2(0.80f, 0.80f);
                break;
            case ZombieVariant.Brute:
                Modulate = new Color(0.45f, 0.22f, 0.65f, 1f);
                Scale    = new Vector2(1.50f, 1.50f);
                break;
        }

        // Ensure zombie is on layer 2 regardless of how it was instantiated.
        // New-created variants (Crawler, Napalm, PentagonThief) default to layer 1,
        // which makes bullets pass through them.
        CollisionLayer = 2;
        // Include wall layer (layer 4 = bitmask 8) so MoveAndSlide respects walls.
        CollisionMask |= 8;

        _attackTimer = new Timer { WaitTime = AttackCooldown, OneShot = true };
        _attackTimer.Timeout += () => _canAttack = true;
        AddChild(_attackTimer);

        _groanPlayer = new AudioStreamPlayer2D
        {
            MaxDistance = 600f,
            Bus         = "Master"
        };
        AddChild(_groanPlayer);
        _groanStream = GD.Load<AudioStream>("res://audio/zombie_groan_1.mp3");

        // Random groaning every 3-6 seconds — staggered so not all zombies groan at once
        _groanTimer = new Timer { WaitTime = GD.RandRange(2.0, 6.0), OneShot = true };
        _groanTimer.Timeout += OnGroanTimer;
        AddChild(_groanTimer);
        _groanTimer.Start();

        _player = GetTree().GetFirstNodeInGroup("player") as Player;

        // ── Head hitbox — small Area2D in the facing direction ──────────
        _headHitbox = new Area2D { CollisionLayer = 0, CollisionMask = 4, Monitoring = true, Name = "HeadHitbox" };
        _headHitbox.AddToGroup("zombie_head");
        _headHitbox.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 8f }, Position = new Vector2(18f, 0f) });
        _headHitbox.AreaEntered += OnHeadHit;
        AddChild(_headHitbox);

        // ── NavigationAgent2D — only for non-Bunker themes ──────────────
        if (GameMap.CurrentTheme != GameMap.MapTheme.Bunker)
        {
            _navAgent = new NavigationAgent2D
            {
                PathDesiredDistance   = 8f,
                TargetDesiredDistance = 16f,
                Radius                = 16f,
                MaxSpeed              = Speed,
                AvoidanceEnabled      = false,
            };
            AddChild(_navAgent);
            // Stagger initial path updates so not all zombies query at once
            _pathUpdateTimer = (float)GD.RandRange(0.0, PATH_UPDATE_INTERVAL);
        }

        // Carica la scena power-up una volta sola (lazy no longer needed — load in _Ready)
        _powerUpScene ??= GD.Load<PackedScene>("res://power_up.tscn");

        // Spawn animation — played after being added to the scene
        CallDeferred(MethodName.StartSpawnAnimation);
    }

    // ── Spawn animation ─────────────────────────────────────────────────

    protected virtual void StartSpawnAnimation()
    {
        _isSpawning = true;
        Modulate    = new Color(1f, 1f, 1f, 0f);

        var tween = CreateTween();
        switch (_spawnType)
        {
            case SpawnType.Manhole:
                // Rise from below: start small + transparent, pop up
                Scale = new Vector2(0.3f, 0.3f);
                tween.TweenProperty(this, "scale", Vector2.One,      0.45f)
                     .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                tween.Parallel().TweenProperty(this, "modulate:a", 1f, 0.35f);
                break;
            case SpawnType.Rooftop:
                // Drop from above: start offset up, fade in
                Position += new Vector2(0f, -60f);
                tween.TweenProperty(this, "position", Position + new Vector2(0f, 60f), 0.4f)
                     .SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
                tween.Parallel().TweenProperty(this, "modulate:a", 1f, 0.25f);
                break;
            case SpawnType.Window:
                // Crawl through: slide in from side + fade
                Position += new Vector2(-30f, 0f);
                tween.TweenProperty(this, "position", Position + new Vector2(30f, 0f), 0.35f)
                     .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                tween.Parallel().TweenProperty(this, "modulate:a", 1f, 0.30f);
                break;
            default: // WallHole
                tween.TweenProperty(this, "modulate:a", 1f, 0.30f);
                break;
        }
        tween.TweenCallback(Callable.From(() => _isSpawning = false));
    }

    private void OnHeadHit(Area2D area)
    {
        if (area is Bullet b && !b.WasConsumed && IsInstanceValid(b))
        {
            b.WasConsumed    = true;
            b.CollisionLayer = 0;
            b.CollisionMask  = 0;
            TakeDamage(b.Damage, DamageType.Headshot);
            b.QueueFree();
        }
    }

    private void OnGroanTimer()
    {
        if (_health <= 0 || !IsInsideTree()) return;
        // Priority slot check — only groan if this zombie is close enough
        if (AudioManager.Instance?.RegisterZombieAudio(GlobalPosition) == true)
        {
            if (_groanStream != null && _groanPlayer != null && IsInstanceValid(_groanPlayer))
            {
                _groanPlayer.Stream     = _groanStream;
                _groanPlayer.VolumeDb   = -12f;
                _groanPlayer.PitchScale = (float)GD.RandRange(0.88, 1.12);
                _groanPlayer.Play();
            }
        }
        if (_groanTimer != null && IsInstanceValid(_groanTimer) && IsInsideTree())
        {
            _groanTimer.WaitTime = GD.RandRange(3.0, 6.0);
            _groanTimer.Start();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsInsideTree()) return;
        if (_isSpawning) return;
        if (GameManager.PlayerInPaPRoom) return;

        if (_player == null || !IsInstanceValid(_player))
            _player = GetTree().GetFirstNodeInGroup("player") as Player;
        if (_player == null) return;

        float dt = (float)delta;

        // aggiorna LOS periodicamente (raycast su wall layer)
        _losCheckTimer += dt;
        if (_losCheckTimer >= LOS_CHECK_INTERVAL)
        {
            _losCheckTimer = 0f;
            _canSeePlayer  = CheckLineOfSight();
        }

        if (GameMap.CurrentTheme == GameMap.MapTheme.Bunker)
        {
            // ── Bunker: waypoint navigation ───────────────────────────────────
            _stuckTimer += dt;
            if (_stuckTimer >= STUCK_CHECK_INTERVAL)
            {
                _stuckTimer = 0f;
                if (GlobalPosition.DistanceTo(_lastPosition) < STUCK_THRESHOLD)
                {
                    var nudgeDir = new Vector2(
                        (float)GD.RandRange(-1.0, 1.0),
                        (float)GD.RandRange(-1.0, 1.0));
                    if (nudgeDir.LengthSquared() > 0.001f)
                        _knockback += nudgeDir.Normalized() * Speed * 0.3f;
                }
                _lastPosition = GlobalPosition;
            }

            Vector2 target = GetNavigationTarget();
            Velocity = (target - GlobalPosition).Normalized() * Speed + _knockback;
            _knockback = _knockback.Lerp(Vector2.Zero, 8f * dt);
            if (_canSeePlayer)
                LookAt(_player.GlobalPosition);
            MoveAndSlide();
        }
        else
        {
            // ── Non-Bunker: NavigationAgent2D navigation ─────────────────────

            // 1. Aggiorna target periodicamente
            _pathUpdateTimer += dt;
            if (_pathUpdateTimer >= PATH_UPDATE_INTERVAL)
            {
                _pathUpdateTimer = 0f;
                if (_navAgent != null && IsInstanceValid(_navAgent))
                    _navAgent.TargetPosition = _player.GlobalPosition;
            }

            // 2. Controlla se bloccato
            _stuckTimer += dt;
            if (_stuckTimer >= STUCK_CHECK_INTERVAL)
            {
                _stuckTimer = 0f;
                float moved = GlobalPosition.DistanceTo(_lastPosition);
                if (moved < STUCK_THRESHOLD
                    && _navAgent != null && IsInstanceValid(_navAgent)
                    && !_navAgent.IsNavigationFinished())
                    HandleStuck();
                else
                    _unstuckAttempts = 0;
                _lastPosition = GlobalPosition;
            }

            // 3. Movimento
            if (_navAgent != null && IsInstanceValid(_navAgent))
            {
                // direct chase solo se ha LOS — altrimenti aspetta un path valido
                bool directChase = false;
                if (_navAgent.GetCurrentNavigationPath().Length == 0)
                {
                    _noPathTimer += dt;
                    if (_noPathTimer >= NO_PATH_TIMEOUT && _canSeePlayer)
                        directChase = true;
                }
                else
                {
                    _noPathTimer = 0f;
                }

                Vector2 moveDir = Vector2.Zero;
                if (directChase || (_navAgent.IsNavigationFinished() && _canSeePlayer))
                {
                    moveDir = (_player.GlobalPosition - GlobalPosition).Normalized();
                }
                else if (!_navAgent.IsNavigationFinished())
                {
                    Vector2 next = _navAgent.GetNextPathPosition();
                    moveDir = (next - GlobalPosition).Normalized();
                }

                if (moveDir != Vector2.Zero)
                {
                    Velocity   = moveDir * Speed + _knockback;
                    _knockback = _knockback.Lerp(Vector2.Zero, 8f * dt);
                    if (_canSeePlayer)
                        LookAt(_player.GlobalPosition);
                    MoveAndSlide();
                }
            }
        }

        // attacca solo se vede il player (no danno attraverso muri)
        if (_canSeePlayer && (_player.GlobalPosition - GlobalPosition).Length() < 55f && _canAttack)
            Attack();

        SpecialPhysicsUpdate(delta);

        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= dt;
            QueueRedraw();
        }
        else if (_health < MaxHealth) QueueRedraw();
    }

    // ── Line-of-sight — raycast su wall layer (bit 8) ─────────────────────────

    private bool CheckLineOfSight()
    {
        if (_player == null || !IsInstanceValid(_player)) return false;
        var space = GetWorld2D()?.DirectSpaceState;
        if (space == null) return false;
        var query = PhysicsRayQueryParameters2D.Create(GlobalPosition, _player.GlobalPosition, 8u);
        query.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        return space.IntersectRay(query).Count == 0;
    }

    // ── Room-aware navigation ─────────────────────────────────────────────────
    // Rooms shrunk slightly inward so zombies inside door gaps return 0 (passage)
    // and chase the player directly through the opening.

    // Sobborgo Distrutto room interiors (expanded 40px outward to cover wall edges and corridors)
    private static readonly Rect2 _r1 = new( 760f, 1100f,  680f,  480f); // Garage
    private static readonly Rect2 _r2 = new( 600f,  440f, 1320f,  700f); // Strada
    private static readonly Rect2 _r3 = new(1440f,   20f,  460f,  520f); // Casa
    private static readonly Rect2 _r4 = new(  20f,   20f,  640f, 1120f); // Cortile
    private static readonly Rect2 _r5 = new(  20f, 1120f,  640f,  560f); // Seminterrato

    // Door waypoints — placed 60px PAST each wall on the destination side so
    // MoveAndSlide keeps a downward/upward/lateral pull while sliding through the gap.
    private static readonly Vector2 _doorGarageN  = new(1000f, 1040f); // Garage  → Strada (above wall y=1100)
    private static readonly Vector2 _doorGarageS  = new(1000f, 1200f); // Strada  → Garage (below wall y=1140)
    private static readonly Vector2 _doorCasaN    = new(1680f,  440f); // Strada  → Casa   (above wall y=500)
    private static readonly Vector2 _doorCasaS    = new(1680f,  600f); // Casa    → Strada (below wall y=540)
    private static readonly Vector2 _doorCortileW = new( 580f,  850f); // Strada  → Cortile (left  of wall x=640)
    private static readonly Vector2 _doorCortileE = new( 740f,  850f); // Cortile → Strada  (right of wall x=680)
    private static readonly Vector2 _doorSubN     = new( 290f, 1040f); // Sem     → Cortile (above wall y=1100)
    private static readonly Vector2 _doorSubS     = new( 290f, 1200f); // Cortile → Sem     (below wall y=1140)

    private static int RoomOf(Vector2 p)
    {
        if (_r1.HasPoint(p)) return 1;
        if (_r2.HasPoint(p)) return 2;
        if (_r3.HasPoint(p)) return 3;
        if (_r4.HasPoint(p)) return 4;
        if (_r5.HasPoint(p)) return 5;
        return 0; // inside a passage — chase directly
    }

    private Vector2 GetNavigationTarget()
    {
        // Bunker theme only — waypoint navigation.
        // Each waypoint is 60px past the wall on the destination side so the
        // velocity vector retains a wall-crossing component while MoveAndSlide
        // slides the zombie along the wall into the gap.
        int zr = RoomOf(GlobalPosition);
        int pr = RoomOf(_player.GlobalPosition);

        if (zr == pr || zr == 0) return _player.GlobalPosition;

        return zr switch
        {
            1 => _doorGarageN,            // Garage  → target above wall, into Strada
            2 => pr == 3
                     ? _doorCasaN         // Strada  → target above wall, into Casa
                     : pr == 4 || pr == 5
                         ? _doorCortileW  // Strada  → target left of wall, into Cortile
                         : _doorGarageS,  // Strada  → target below wall, into Garage
            3 => _doorCasaS,              // Casa    → target below wall, into Strada
            4 => pr == 5
                     ? _doorSubS          // Cortile → target below wall, into Sem
                     : _doorCortileE,     // Cortile → target right of wall, into Strada
            5 => _doorSubN,               // Sem     → target above wall, into Cortile
            _ => _player.GlobalPosition,
        };
    }

    private void Unstuck()
    {
        var push = new Vector2(
            (float)GD.RandRange(-1.0, 1.0),
            (float)GD.RandRange(-1.0, 1.0)
        ).Normalized() * STUCK_PUSH_FORCE;

        Velocity = push;
        MoveAndSlide();

        if (_player != null && IsInstanceValid(_player)
            && _navAgent != null && IsInstanceValid(_navAgent))
        {
            var offset = new Vector2(
                (float)GD.RandRange(-32.0, 32.0),
                (float)GD.RandRange(-32.0, 32.0)
            );
            _navAgent.TargetPosition = _player.GlobalPosition + offset;
        }
    }

    private void HandleStuck()
    {
        _unstuckAttempts++;
        if (_unstuckAttempts >= MAX_UNSTUCK_ATTEMPTS)
        {
            ForceUnstuck();
            _unstuckAttempts = 0;
        }
        else
        {
            Unstuck();
        }
    }

    private void ForceUnstuck()
    {
        var rng = new RandomNumberGenerator();
        GlobalPosition += new Vector2(
            rng.RandfRange(-50f, 50f),
            rng.RandfRange(-50f, 50f)
        );
        if (_navAgent != null && IsInstanceValid(_navAgent) && IsInstanceValid(_player))
            _navAgent.TargetPosition = _player.GlobalPosition;
    }

    // ── Health bar (world-space) ──────────────────────────────────────────────

    public override void _Draw()
    {
        // White flash overlay on hit
        if (_hitFlashTimer > 0f)
        {
            float alpha = (_hitFlashTimer / HitFlashDuration) * 0.75f;
            DrawCircle(Vector2.Zero, 30f * Scale.X, new Color(1f, 1f, 1f, alpha));
        }

        if (_health >= MaxHealth) return;

        const float W = 64f;
        const float H = 8f;
        var bg = new Rect2(-W / 2f, -52f, W, H);

        DrawRect(bg, new Color(0.15f, 0.15f, 0.15f, 0.85f));

        float pct       = Mathf.Clamp((float)_health / MaxHealth, 0f, 1f);
        Color fillColor = pct > 0.5f
            ? new Color(0.15f, 0.85f, 0.2f)
            : pct > 0.25f
                ? new Color(0.95f, 0.65f, 0.1f)
                : new Color(0.9f,  0.12f, 0.1f);

        DrawRect(new Rect2(bg.Position, new Vector2(W * pct, H)), fillColor);
        DrawRect(bg, new Color(0f, 0f, 0f, 0.6f), false, 1f);
    }

    // ── Virtual hooks for subclasses ──────────────────────────────────────────

    // override nelle sottoclassi per comportamento custom
    protected virtual void SpecialPhysicsUpdate(double delta) { }

    // override per effetti alla morte
    protected virtual void OnDieExtra() { }

    // ── Combat ────────────────────────────────────────────────────────────────

    private void Attack()
    {
        _canAttack = false;
        _attackTimer.Start();
        _player?.TakeDamage(Damage);
    }

    // danno allo zombie
    public void TakeDamage(int amount, DamageType type = DamageType.Bullet)
    {
        if (!IsInsideTree() || _isSpawning) return; // invincible during spawn
        _lastDamageType = type;
        // Insta-Kill: always lethal regardless of amount
        int dmg = GameManager.Instance?.InstaKillActive == true ? _health + 1 : amount;
        _health -= dmg;

        // Award hit points: headshot gets base + bonus
        int hitPts = GameManager.PtsHit;
        if (type == DamageType.Headshot)
            hitPts += GameManager.PtsHeadshotBonus;
        // Brute gets additional per-hit points even if not killed
        else if (Variant == ZombieVariant.Brute && type == DamageType.Bullet)
            hitPts += GameManager.PtsBruteDamage;
        GameManager.Instance?.AddScore(hitPts, type);

        // Trigger hit flash
        _hitFlashTimer = HitFlashDuration;
        QueueRedraw();

        // Knockback impulse away from player
        if (_player != null && IsInstanceValid(_player))
            _knockback = (GlobalPosition - _player.GlobalPosition).Normalized() * 180f;

        // Floating damage number with DamageType color
        SpawnDamageNumber(dmg, type);

        // Blood burst on hit
        SpawnBloodParticles(GlobalPosition, 8, 140f);

        if (_health <= 0) Die();
    }

    private void SpawnDamageNumber(int dmg, DamageType type = DamageType.Bullet)
    {
        if (!IsInsideTree()) return;
        var lbl = new Label { ZIndex = 50 };
        lbl.Text = dmg.ToString();

        // Font size: headshots and large hits get bigger text
        int fontSize = (type == DamageType.Headshot || dmg >= 150) ? 22 : 16;
        lbl.AddThemeFontSizeOverride("font_size", fontSize);

        // Color by damage type: white=Bullet, yellow=Headshot, orange=Knife, red=Grenade/Fire, green=kill (handled in Die)
        Color numColor = type switch
        {
            DamageType.Headshot => new Color(1f,   0.95f, 0.10f),  // yellow
            DamageType.Knife    => new Color(1f,   0.50f, 0.05f),  // orange
            DamageType.Grenade  => new Color(1f,   0.30f, 0.10f),  // red-orange
            DamageType.Fire     => new Color(1f,   0.45f, 0.00f),  // deep orange
            _                   => new Color(0.95f, 0.95f, 0.95f), // white (Bullet)
        };
        lbl.AddThemeColorOverride("font_color", numColor);

        GetTree().CurrentScene.AddChild(lbl);
        lbl.GlobalPosition = GlobalPosition + new Vector2((float)GD.RandRange(-12f, 12f), -28f);
        var t = lbl.CreateTween();
        t.TweenProperty(lbl, "position", lbl.Position + new Vector2(0f, -44f), 0.75f);
        t.Parallel().TweenProperty(lbl, "modulate:a", 0f, 0.75f);
        t.TweenCallback(Callable.From(lbl.QueueFree));
    }

    private void Die()
    {
        _attackTimer?.Stop();
        _groanTimer?.Stop();
        // disabilito tutto il nodo per evitare warning can_process durante il free
        ProcessMode = ProcessModeEnum.Disabled;
        if (_navAgent != null && IsInstanceValid(_navAgent))
        {
            _navAgent.QueueFree();
            _navAgent = null;
        }
        _attackTimer?.QueueFree();
        _groanTimer?.QueueFree();
        _attackTimer = null;
        _groanTimer  = null;
        AudioManager.Instance?.PlayZombieSfx("res://audio/zombie_death.mp3", -10f, (float)GD.RandRange(0.85, 1.1));
        GameManager.Instance?.AddKillPoints(Variant, _lastDamageType);
        GameManager.Instance?.OnZombieKilled();
        WaveManager.Instance?.OnZombieDied();
        SpawnBloodParticles(GlobalPosition, 22, 220f);  // death burst
        OnDieExtra();
        TryDropPowerUp();
        _groanPlayer?.Stop();
        QueueFree();
    }

    private void SpawnBloodParticles(Vector2 worldPos, int amount, float speed)
    {
        if (!IsInsideTree()) return;
        var p = new CpuParticles2D
        {
            GlobalPosition     = worldPos,
            ZIndex             = 15,
            Emitting           = true,
            OneShot            = true,
            Explosiveness      = 0.92f,
            Amount             = amount,
            Lifetime           = 0.55f,
            Direction          = Vector2.Zero,
            Spread             = 180f,
            InitialVelocityMin = speed * 0.35f,
            InitialVelocityMax = speed,
            Gravity            = new Vector2(0f, 280f),
            ScaleAmountMin     = 2.5f,
            ScaleAmountMax     = 7f,
            Color              = new Color(0.68f, 0.04f, 0.04f, 0.95f),
        };
        GetTree().CurrentScene.AddChild(p);
        p.Restart();
        var t = GetTree().CreateTimer(1.4f, false);
        t.Timeout += () => { if (IsInstanceValid(p)) p.QueueFree(); };
    }

    // ── Power-up drops ────────────────────────────────────────────────────────
    // Drop rates: see DROP_* constants above — total 8%.

    private void TryDropPowerUp()
    {
        float roll = GD.Randf();
        int wave   = WaveManager.Instance?.CurrentWave ?? 0;
        // DeathMachine available from round 4, one eligible round every 4-5 rounds
        bool canDropDM = wave >= 4 && (wave % 4 == 0 || wave % 5 == 0);

        PowerUpType? drop = null;
        if (canDropDM && roll < DROP_DEATH_MACHINE)
        {
            drop = PowerUpType.DeathMachine;
        }
        else
        {
            float t = 0f;
            if      (roll < (t += DROP_NUKE))          drop = PowerUpType.Nuke;
            else if (roll < (t += DROP_INSTA_KILL))    drop = PowerUpType.InstaKill;
            else if (roll < (t += DROP_DOUBLE_POINTS)) drop = PowerUpType.DoublePoints;
            else if (roll < (t += DROP_MAX_AMMO))      drop = PowerUpType.MaxAmmo;
        }

        if (drop == null) return;

        if (_powerUpScene == null) return;

        var pu       = _powerUpScene.Instantiate<PowerUp>();
        pu.Type      = drop.Value;
        var spawnPos = GlobalPosition;
        GetTree().CurrentScene.CallDeferred(Node.MethodName.AddChild, pu);
        pu.SetDeferred(Node2D.PropertyName.GlobalPosition, spawnPos);
    }
}
