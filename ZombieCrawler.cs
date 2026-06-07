using Godot;

// crawler — piatto, lento, poca vita, dal round 5
public partial class ZombieCrawler : Zombie
{
    public ZombieCrawler()
    {
        // Base stats — WaveManager overrides MaxHealth/Speed/Damage per round.
        Speed          = 30f;
        MaxHealth      = 40;
        Damage         = 15;
        AttackCooldown = 1.2f;
        Variant        = ZombieVariant.Standard;
    }

    public override void _Ready()
    {
        // Add collision shape before base._Ready() so MoveAndSlide works
        var col = new CollisionShape2D();
        col.Shape = new CircleShape2D { Radius = 14f };
        AddChild(col);

        base._Ready();

        // Flat silhouette — scale squishes the drawn body into an ellipse
        Scale    = new Vector2(1.0f, 0.32f);
        Modulate = new Color(0.30f, 0.55f, 0.22f, 1f);
    }

    public override void _Draw()
    {
        // Body (drawn in local space; Scale squishes it into a flat ellipse)
        DrawCircle(Vector2.Zero, 20f, new Color(0.25f, 0.48f, 0.18f));
        DrawCircle(Vector2.Zero, 20f, new Color(0.12f, 0.28f, 0.08f), false, 2f);
        DrawCircle(new Vector2(16f, 0f), 9f, new Color(0.20f, 0.40f, 0.14f)); // head

        // Hit flash + health bar from base
        base._Draw();
    }
}
