using Godot;

public partial class Bullet : Area2D
{
    [Export] public float Speed    = 900f;
    [Export] public float Lifetime = 2f;

    public int  Damage      { get; set; } = 34;
    public bool IsUpgraded  { get; set; } = false;
    // evita danno doppio se colpisce sia head hitbox che body
    public bool WasConsumed { get; set; } = false;

    private Vector2 _direction;
    private Vector2 _origin;   // spawn position — used to wall-check before dealing damage
    private float   _elapsed;

    public override void _Ready()
    {
        // direzione dalla rotazione settata dal Player
        _direction = Vector2.Right.Rotated(GlobalRotation);
        _origin    = GlobalPosition;

        // PaP: scia viola al posto di gialla
        if (IsUpgraded)
        {
            if (GetNodeOrNull<Line2D>("Trail") is Line2D trail)
                trail.DefaultColor = new Color(0.65f, 0.10f, 1.00f, 1.0f);
            if (GetNodeOrNull<Line2D>("Glow")  is Line2D glow)
                glow.DefaultColor  = new Color(0.75f, 0.25f, 1.00f, 0.55f);
        }

        BodyEntered += OnBodyEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        _elapsed       += (float)delta;
        GlobalPosition += _direction * Speed * (float)delta;
        if (_elapsed >= Lifetime) { QueueFree(); return; }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (IsUpgraded)
        {
            // PaP: nucleo viola + alone
            DrawCircle(Vector2.Zero, 5.5f, new Color(0.80f, 0.20f, 1.00f));
            DrawCircle(Vector2.Zero, 9.0f, new Color(0.65f, 0.10f, 1.00f, 0.38f));
        }
        else
        {
            // standard: nucleo giallo + bagliore
            DrawCircle(Vector2.Zero, 3.5f, new Color(1.00f, 0.95f, 0.72f));
            DrawCircle(Vector2.Zero, 6.0f, new Color(1.00f, 0.88f, 0.30f, 0.30f));
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (WasConsumed) { QueueFree(); return; }  // head hitbox already handled this
        if (body is Zombie zombie)
        {
            // se c'è un muro tra spawn e posizione attuale, il proiettile ha attraversato
            // un muro (problema ordine segnali Area2D) — fermo senza danno
            if (WallBetween(_origin, GlobalPosition)) { QueueFree(); return; }
            WasConsumed = true;
            zombie.TakeDamage(Damage, DamageType.Bullet);
            QueueFree();
        }
        else if (body is StaticBody2D)
        {
            QueueFree();
        }
    }

    // raycast solo sul layer muri (collision layer 8)
    private bool WallBetween(Vector2 from, Vector2 to)
    {
        var space = GetWorld2D().DirectSpaceState;
        var query = PhysicsRayQueryParameters2D.Create(from, to, 8u);
        query.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        return space.IntersectRay(query).Count > 0;
    }
}
