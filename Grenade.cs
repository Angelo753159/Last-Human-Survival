// TODO: aggiungere sfx_explosion.wav in res://audio/
using Godot;

public partial class Grenade : Area2D
{
    [Export] public float FuseTime    = 2.0f;
    [Export] public float BlastRadius = 130f;
    [Export] public int   BlastDamage = 1200;

    private const float PostExplosionLifetime = 0.18f;

    private Vector2 _velocity;
    private float   _elapsed          = 0f;
    private float   _postExplosionTimer = 0f;
    private bool    _exploded         = false;

    public void Launch(Vector2 direction, float speed = 340f)
    {
        _velocity = direction.Normalized() * speed;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_exploded)
        {
            // aspetto un attimo per mostrare il flash dell'esplosione
            _postExplosionTimer += (float)delta;
            if (_postExplosionTimer >= PostExplosionLifetime) QueueFree();
            return;
        }

        _elapsed += (float)delta;
        GlobalPosition += _velocity * (float)delta;
        _velocity      *= 0.965f; // friction
        QueueRedraw();
        if (_elapsed >= FuseTime) Explode();
    }

    private void Explode()
    {
        if (_exploded) return;
        _exploded = true;

        foreach (var node in GetTree().GetNodesInGroup("zombie"))
        {
            if (node is Zombie z && IsInstanceValid(z))
            {
                float d = z.GlobalPosition.DistanceTo(GlobalPosition);
                if (d < BlastRadius && !WallBetween(GlobalPosition, z.GlobalPosition))
                {
                    int dmg = (int)(BlastDamage * Mathf.Lerp(1f, 0.4f, d / BlastRadius));
                    z.TakeDamage(dmg, DamageType.Grenade);
                }
            }
        }

        AudioManager.Instance?.PlaySfx("res://audio/sfx_explosion.wav", 8f, 0.42f);
        if (GetTree().GetFirstNodeInGroup("player") is Player p)
            p.TriggerCameraShake(18f, 0.4f);
        QueueRedraw();
    }

    private bool WallBetween(Vector2 from, Vector2 to)
    {
        var space = GetWorld2D().DirectSpaceState;
        var query = PhysicsRayQueryParameters2D.Create(from, to, 8u);
        query.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        return space.IntersectRay(query).Count > 0;
    }

    public override void _Draw()
    {
        if (_exploded)
        {
            DrawCircle(Vector2.Zero, BlastRadius * 0.65f, new Color(1f, 0.50f, 0.05f, 0.55f));
            DrawCircle(Vector2.Zero, BlastRadius * 0.35f, new Color(1f, 0.90f, 0.20f, 0.85f));
            DrawCircle(Vector2.Zero, BlastRadius * 0.15f, new Color(1f, 1f,    0.9f, 1.0f));
            return;
        }

        // Body
        DrawCircle(Vector2.Zero, 7f, new Color(0.28f, 0.33f, 0.22f));
        DrawCircle(Vector2.Zero, 7f, new Color(0.5f, 0.55f, 0.4f), false, 1.5f);

        // Fuse blink — accelerates as detonation approaches
        float blinkFreq = 8f + (_elapsed / FuseTime) * 20f;
        float blinkA    = Mathf.Sin(_elapsed * blinkFreq) * 0.5f + 0.5f;
        DrawCircle(Vector2.Zero, 3.5f, new Color(1f, 0.2f, 0.05f, blinkA));
    }
}
