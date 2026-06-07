using Godot;

// stanza PaP fuori mappa — ci si arriva col portale, contiene la macchina upgrade
public partial class PaPRoom : Node2D
{
    public static readonly Vector2 Center = new(2400f, 400f);
    public static readonly Vector2 MachinePosition = new(2400f, 420f);
    public static readonly Vector2 PlayerEntry = new(2400f, 560f);

    private static readonly Color FloorCol  = new(0.07f, 0.04f, 0.11f);
    private static readonly Color WallFill  = new(0.16f, 0.09f, 0.22f);
    private static readonly Color WallTop   = new(0.42f, 0.18f, 0.62f);
    private static readonly Color BrickLine = new(0.10f, 0.05f, 0.14f, 0.65f);
    private static readonly Color GridColor = new(0.16f, 0.08f, 0.22f, 0.45f);
    private static readonly Color GlowCol   = new(0.55f, 0.10f, 0.95f);

    public override void _Ready()
    {
        // Fill the strip between main map (x=1920) and this room so the
        // Godot default background doesn't show through.
        AddRect(new Rect2(1920f, 0f, 900f, 1800f), new Color(0.03f, 0.03f, 0.04f), -5);

        // Floor
        AddRect(new Rect2(2100f, 100f, 600f, 600f), FloorCol, -1);
        AddGrid(new Rect2(2100f, 100f, 600f, 600f), 80f);
        AddCornerShadow(new Rect2(2100f, 100f, 600f, 600f));

        // Decorative corner pillars
        foreach (var cp in new Vector2[] {
            new(2150f, 150f), new(2630f, 150f),
            new(2150f, 630f), new(2630f, 630f) })
        {
            AddRect(new Rect2(cp.X - 22f, cp.Y - 22f, 44f, 44f), WallFill, 2);
            AddRect(new Rect2(cp.X - 22f, cp.Y - 22f, 44f, 3f),  WallTop,  3);
        }

        // Walls — fully sealed (no physical doors; entry/exit via portals only)
        AddWall(new Rect2(2100f, 100f, 600f,  40f));  // top
        AddWall(new Rect2(2100f, 660f, 600f,  40f));  // bottom
        AddWall(new Rect2(2100f, 140f,  40f, 520f));  // left
        AddWall(new Rect2(2660f, 140f,  40f, 520f));  // right

        // Atmospheric glow pools
        AddLightPool(Center, 210f, new Color(GlowCol.R, GlowCol.G, GlowCol.B, 0.14f));
        AddLightPool(Center, 95f,  new Color(0.80f, 0.25f, 1.00f, 0.22f));
        AddLightPool(new Vector2(2200f, 220f), 70f, new Color(GlowCol.R, GlowCol.G, GlowCol.B, 0.10f));
        AddLightPool(new Vector2(2600f, 220f), 70f, new Color(GlowCol.R, GlowCol.G, GlowCol.B, 0.10f));
        AddLightPool(new Vector2(2200f, 580f), 70f, new Color(GlowCol.R, GlowCol.G, GlowCol.B, 0.10f));
        AddLightPool(new Vector2(2600f, 580f), 70f, new Color(GlowCol.R, GlowCol.G, GlowCol.B, 0.10f));

        // Room label above the top wall
        var lbl = new Label { Text = Loc.Get("pap_label_top") + "-" + Loc.Get("pap_label_bot"), Position = new Vector2(2240f, 112f), ZIndex = 5 };
        lbl.AddThemeFontSizeOverride("font_size", 18);
        lbl.AddThemeColorOverride("font_color", new Color(0.72f, 0.28f, 1.00f, 0.80f));
        AddChild(lbl);

        Callable.From(SpawnInteractables).CallDeferred();
    }

    // ── Draw arcane floor rings ───────────────────────────────────────────────

    public override void _Draw()
    {
        var c1 = new Color(0.40f, 0.10f, 0.65f, 0.28f);
        var c2 = new Color(0.30f, 0.08f, 0.50f, 0.18f);
        DrawArc(Center, 70f,  0f, Mathf.Tau, 48, c1, 2.5f);
        DrawArc(Center, 125f, 0f, Mathf.Tau, 64, c1, 2.0f);
        DrawArc(Center, 185f, 0f, Mathf.Tau, 80, c2, 1.5f);
    }

    // ── Spawn machine and exit portal ─────────────────────────────────────────

    private void SpawnInteractables()
    {
        // Pack-a-Punch upgrade machine — positioned in the upper half (visually centered)
        var machine = new PackAPunch();
        GetTree().CurrentScene.AddChild(machine);
        machine.GlobalPosition = MachinePosition;

        // Exit portal — left wall, green tint, always active
        var exit = new PaPPortal
        {
            RequiresSwitches = false,
            IsExitPortal     = true,
            PortalColor      = new Color(0.15f, 0.85f, 0.40f)
        };
        GetTree().CurrentScene.AddChild(exit);
        exit.GlobalPosition = new Vector2(2168f, 400f);
    }

    // ── Helpers (mirror GameMap's drawing infrastructure) ────────────────────

    private void AddRect(Rect2 r, Color c, int z = 0)
    {
        var rect = new ColorRect { Color = c, Size = r.Size, ZIndex = z, Position = r.Position };
        AddChild(rect);
    }

    private void AddWall(Rect2 r)
    {
        AddRect(r, WallFill, 1);
        for (float y = r.Position.Y + 14f; y < r.End.Y - 1f; y += 14f)
            AddChild(new ColorRect
            {
                Color    = BrickLine,
                Size     = new Vector2(r.Size.X, 1f),
                ZIndex   = 2,
                Position = new Vector2(r.Position.X, y)
            });
        AddChild(new ColorRect { Color = WallTop, Size = new Vector2(r.Size.X, 3f), ZIndex = 2, Position = r.Position });

        var body = new StaticBody2D { CollisionLayer = 8, CollisionMask = 0 };
        body.Position = r.GetCenter();
        body.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = r.Size } });
        AddChild(body);
    }

    private void AddGrid(Rect2 room, float step)
    {
        for (float x = room.Position.X + step; x < room.End.X - 1; x += step)
            AddChild(new ColorRect
            {
                Color    = GridColor,
                Size     = new Vector2(1f, room.Size.Y),
                ZIndex   = 0,
                Position = new Vector2(x, room.Position.Y)
            });
        for (float y = room.Position.Y + step; y < room.End.Y - 1; y += step)
            AddChild(new ColorRect
            {
                Color    = GridColor,
                Size     = new Vector2(room.Size.X, 1f),
                ZIndex   = 0,
                Position = new Vector2(room.Position.X, y)
            });
    }

    private void AddCornerShadow(Rect2 room)
    {
        const float D = 80f;
        var c = new Color(0f, 0f, 0f, 0.35f);
        AddRect(new Rect2(room.Position,                               new Vector2(D, room.Size.Y)), c, 0);
        AddRect(new Rect2(room.End.X - D, room.Position.Y,            D, room.Size.Y),              c, 0);
        AddRect(new Rect2(room.Position,                               new Vector2(room.Size.X, D)), c, 0);
        AddRect(new Rect2(room.Position.X, room.End.Y - D, room.Size.X, D),                         c, 0);
    }

    private void AddLightPool(Vector2 pos, float radius, Color tint)
    {
        const int Pts = 28;
        for (int i = 4; i >= 1; i--)
        {
            float r = radius * i / 4f;
            float a = tint.A * (5f - i) * 0.4f;
            var   pts = new Vector2[Pts];
            for (int j = 0; j < Pts; j++)
            {
                float angle = j * Mathf.Tau / Pts;
                pts[j] = pos + new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
            }
            AddChild(new Polygon2D { Color = new Color(tint.R, tint.G, tint.B, a), ZIndex = 0, Polygon = pts });
        }
    }
}
