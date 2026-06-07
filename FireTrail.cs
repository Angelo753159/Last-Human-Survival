using Godot;

// pozza di fuoco lasciata dal napalm — danno tick al player, si dissolve
public partial class FireTrail : Area2D
{
    [Export] public float LifeTime   = 4.5f;  // seconds before disappearing
    [Export] public float Radius     = 22f;   // visual and collision radius
    [Export] public int   TickDamage = 8;     // damage per tick
    [Export] public float TickRate   = 0.6f;  // seconds between ticks

    private const float FadeDuration = 1.5f;  // seconds before disappearing during which alpha fades

    private float _elapsed   = 0f;
    private float _tickAccum = 0f;
    private bool  _playerInside = false;

    public override void _Ready()
    {
        var col = new CollisionShape2D();
        col.Shape = new CircleShape2D { Radius = Radius };
        AddChild(col);

        // layer 4 per overlap col player (layer 1)
        CollisionLayer = 4u;
        CollisionMask  = 1u;

        BodyEntered += b => { if (b is Player) _playerInside = true;  };
        BodyExited  += b => { if (b is Player) _playerInside = false; };
    }

    public override void _Process(double delta)
    {
        _elapsed   += (float)delta;
        _tickAccum += (float)delta;

        // tick danno
        if (_playerInside && _tickAccum >= TickRate)
        {
            _tickAccum -= TickRate;
            if (GetTree().GetFirstNodeInGroup("player") is Player p && IsInstanceValid(p))
                p.TakeDamage(TickDamage);
        }

        // dissolvenza negli ultimi secondi
        float remaining = LifeTime - _elapsed;
        if (remaining < FadeDuration)
            Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(remaining / FadeDuration, 0f, 1f));

        if (_elapsed >= LifeTime)
            QueueFree();

        QueueRedraw();
    }

    public override void _Draw()
    {
        float alpha = Modulate.A;
        // alone esterno
        DrawCircle(Vector2.Zero, Radius,          new Color(0.85f, 0.25f, 0.02f, 0.35f * alpha));
        // nucleo
        DrawCircle(Vector2.Zero, Radius * 0.55f,  new Color(1.00f, 0.55f, 0.05f, 0.55f * alpha));
        // centro luminoso
        DrawCircle(Vector2.Zero, Radius * 0.22f,  new Color(1.00f, 0.90f, 0.30f, 0.80f * alpha));
    }
}
