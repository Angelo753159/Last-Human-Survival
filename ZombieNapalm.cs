using Godot;

// zombie napalm — lascia scia di fuoco, esplode alla morte, dal round 8
public partial class ZombieNapalm : Zombie
{
    [Export] public float TrailInterval    = 0.55f;  // seconds between fire pool spawns
    [Export] public float ExplosionRadius  = 90f;
    [Export] public int   ExplosionDamage  = 80;

    private float _trailTimer = 0f;

    public ZombieNapalm()
    {
        Speed          = 58f;
        MaxHealth      = 180;
        Damage         = 18;
        AttackCooldown = 1.1f;
        Variant        = ZombieVariant.Standard;
    }

    public override void _Ready()
    {
        var col = new CollisionShape2D();
        col.Shape = new CircleShape2D { Radius = 16f };
        AddChild(col);

        base._Ready();

        Modulate = new Color(1.0f, 0.40f, 0.05f, 1f); // orange-fire tint
    }

    // ── Extra draw: animated fire ring ───────────────────────────────────────

    public override void _Draw()
    {
        // Body
        DrawCircle(Vector2.Zero, 18f, new Color(0.70f, 0.22f, 0.04f));
        DrawCircle(Vector2.Zero, 18f, new Color(0.90f, 0.40f, 0.05f), false, 2f);
        DrawCircle(new Vector2(14f, 0f), 9f, new Color(0.80f, 0.30f, 0.04f)); // head

        // Pulsing fire aura
        float pulse = 0.55f + 0.35f * Mathf.Sin((float)Time.GetTicksMsec() * 0.006f);
        DrawCircle(Vector2.Zero, 28f, new Color(0.95f, 0.38f, 0.04f, 0.28f * pulse));

        // Hit flash + health bar from base
        base._Draw();
    }

    // ── Fire trail ────────────────────────────────────────────────────────────

    protected override void SpecialPhysicsUpdate(double delta)
    {
        QueueRedraw(); // keep fire-aura animation alive every physics frame
        _trailTimer += (float)delta;
        if (_trailTimer < TrailInterval) return;
        _trailTimer = 0f;

        SpawnFireTrail();
    }

    private void SpawnFireTrail()
    {
        var trail = new FireTrail();
        GetTree().CurrentScene.CallDeferred(Node.MethodName.AddChild, trail);
        trail.SetDeferred(Node2D.PropertyName.GlobalPosition, GlobalPosition);
    }

    // ── Death explosion ───────────────────────────────────────────────────────

    protected override void OnDieExtra()
    {
        // Camera shake
        if (GetTree().GetFirstNodeInGroup("player") is Player p && IsInstanceValid(p))
        {
            float dist = p.GlobalPosition.DistanceTo(GlobalPosition);
            if (dist < ExplosionRadius)
            {
                int dmg = (int)(ExplosionDamage * Mathf.Lerp(1f, 0.3f, dist / ExplosionRadius));
                p.TakeDamage(dmg);
            }
            p.TriggerCameraShake(14f, 0.35f);
        }

        // Large fire pool at death position
        var deathFire = new FireTrail { LifeTime = 6f, Radius = 36f, TickDamage = 12 };
        GetTree().CurrentScene.CallDeferred(Node.MethodName.AddChild, deathFire);
        deathFire.SetDeferred(Node2D.PropertyName.GlobalPosition, GlobalPosition);

        AudioManager.Instance?.PlaySfx("res://audio/sfx_explosion.wav", 4f, (float)GD.RandRange(0.80, 0.95));
    }
}
