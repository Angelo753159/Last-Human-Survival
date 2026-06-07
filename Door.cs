// porta acquistabile — blocca il passaggio con un muro fisico + overlay scuro
// quando comprata sblocca gli spawn point della stanza
using Godot;

// in main.tscn: settare BlockerSize, LockedRoomBounds, UnlockSpawnGroup, Cost
public partial class Door : Node2D
{
    [Export] public Vector2 BlockerSize      = new(40, 100);
    [Export] public Rect2   LockedRoomBounds = new(0, 0, 0, 0);
    [Export] public string  UnlockSpawnGroup = "";
    [Export] public int     Cost             = 750;
    [Export] public string  DoorLabel        = "Open Door";
    [Export] public Color   DoorColor        = new(0.75f, 0.60f, 0.05f, 1f);
    // false = porta creata da codice (non-Bunker), sempre visibile
    [Export] public bool   ForBunkerOnly    = true;

    private bool         _opened  = false;
    private StaticBody2D _blocker;
    private ColorRect    _visual;
    private ColorRect    _glowBorder; // pulsing highlight border
    private Area2D       _trigger;
    private Polygon2D    _overlay;   // dark cover over locked room
    private float        _pulseTime  = 0f;

    public override void _Ready()
    {
        // porte del Bunker: sugli altri temi si aprono da sole (posizioni sbagliate)
        if (ForBunkerOnly && GameMap.CurrentTheme != GameMap.MapTheme.Bunker)
        {
            if (!string.IsNullOrEmpty(UnlockSpawnGroup))
                foreach (var node in GetTree().GetNodesInGroup(UnlockSpawnGroup))
                    node.AddToGroup("spawn_point");
            return;
        }

        BuildBlocker();
        BuildOverlay();
        BuildTrigger();
    }

    // ── Construction ─────────────────────────────────────────────────────────

    private void BuildBlocker()
    {
        _blocker = new StaticBody2D { CollisionLayer = 8, CollisionMask = 0 };
        _blocker.AddChild(new CollisionShape2D
        {
            Shape    = new RectangleShape2D { Size = BlockerSize },
            Position = BlockerSize / 2f
        });
        AddChild(_blocker);

        // bordo luminoso pulsante
        const int border = 7;
        _glowBorder = new ColorRect
        {
            Color    = new Color(1f, 0.92f, 0.05f, 0.90f),
            Size     = BlockerSize + new Vector2(border * 2, border * 2),
            Position = new Vector2(-border, -border),
            ZIndex   = -1
        };
        AddChild(_glowBorder);

        _visual = new ColorRect { Color = DoorColor, Size = BlockerSize };
        AddChild(_visual);

        // strisce sopra e sotto
        var edgeColor = new Color(1f, 0.95f, 0.05f, 1f);
        AddChild(new ColorRect { Color = edgeColor, Size = new Vector2(BlockerSize.X, 7) });
        AddChild(new ColorRect { Color = edgeColor, Size = new Vector2(BlockerSize.X, 7),
            Position = new Vector2(0, BlockerSize.Y - 7) });

        // striscia centrale decorativa
        AddChild(new ColorRect
        {
            Color    = new Color(1f, 0.95f, 0.05f, 0.55f),
            Size     = new Vector2(BlockerSize.X, 3),
            Position = new Vector2(0, BlockerSize.Y / 2f - 1.5f),
            ZIndex   = 1
        });

        // etichetta costo sopra la porta
        var costLabel = new Label
        {
            Text                = $"{Cost} pts",
            HorizontalAlignment = HorizontalAlignment.Center,
            Size                = new Vector2(Mathf.Max(BlockerSize.X, 80), 22),
            Position            = new Vector2((BlockerSize.X - Mathf.Max(BlockerSize.X, 80)) / 2f, -26),
            ZIndex              = 10
        };
        costLabel.AddThemeFontSizeOverride("font_size", 16);
        costLabel.AddThemeColorOverride("font_color", new Color(1f, 0.95f, 0.1f, 1f));
        AddChild(costLabel);
    }

    public override void _Process(double delta)
    {
        if (_opened || _glowBorder == null || !IsInstanceValid(_glowBorder)) return;
        _pulseTime += (float)delta;
        float alpha = 0.15f + 0.70f * (0.5f + 0.5f * Mathf.Sin(_pulseTime * Mathf.Pi / 0.8f));
        _glowBorder.Color = new Color(1f, 0.85f, 0.1f, alpha);
    }

    private void BuildOverlay()
    {
        if (LockedRoomBounds.Size == Vector2.Zero) return;

        _overlay = new Polygon2D
        {
            Color    = new Color(0f, 0f, 0f, 0.92f),
            ZIndex   = 5,
            Position = LockedRoomBounds.Position,
            Polygon  = new[]
            {
                Vector2.Zero,
                new Vector2(LockedRoomBounds.Size.X, 0),
                new Vector2(LockedRoomBounds.Size.X, LockedRoomBounds.Size.Y),
                new Vector2(0, LockedRoomBounds.Size.Y)
            }
        };

        // scritta LOCKED nell'overlay scuro
        var lbl = new Label
        {
            Text     = $"{Loc.Get("locked")}\n{Cost} pts",
            Position = LockedRoomBounds.Size / 2f - new Vector2(60, 30),
            ZIndex   = 6
        };
        lbl.AddThemeFontSizeOverride("font_size", 32);
        lbl.AddThemeColorOverride("font_color", new Color(0.5f, 0.5f, 0.5f, 0.6f));
        _overlay.AddChild(lbl);

        // differito perché il parent potrebbe non essere ancora nell'albero
        CallDeferred(MethodName.AddOverlayToScene);
    }

    private void AddOverlayToScene()
    {
        if (_overlay == null) return;
        GetTree().CurrentScene.AddChild(_overlay);
    }

    private void BuildTrigger()
    {
        var triggerSize = BlockerSize + new Vector2(100, 100);
        _trigger = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitoring = true };
        _trigger.AddChild(new CollisionShape2D
        {
            Shape    = new RectangleShape2D { Size = triggerSize },
            Position = BlockerSize / 2f
        });
        AddChild(_trigger);

        _trigger.BodyEntered += OnBodyEntered;
        _trigger.BodyExited  += OnBodyExited;
    }

    // ── Interaction ───────────────────────────────────────────────────────────

    private void OnBodyEntered(Node2D body)
    {
        if (_opened || body is not Player) return;
        HUD.Instance?.ShowInteractPrompt($"{DoorLabel}\n{Cost} pts", TryInteract, this);
    }

    private void OnBodyExited(Node2D body)
    {
        if (body is not Player) return;
        HUD.Instance?.HideInteractPrompt(this);
    }

    public void TryInteract()
    {
        if (_opened) return;
        if (GameManager.Instance == null || !GameManager.Instance.SpendPoints(Cost))
        {
            HUD.Instance?.ShowInteractPrompt(Loc.Fmt("need_pts", Cost), null, this);
            return;
        }

        _opened = true;
        HUD.Instance?.HideInteractPrompt(this);
        SetProcess(false);

        // rimuovo porta + overlay
        _blocker?.QueueFree();
        _visual?.QueueFree();
        _glowBorder?.QueueFree();
        _overlay?.QueueFree();
        _trigger?.QueueFree();

        // sblocco spawn della nuova stanza
        if (!string.IsNullOrEmpty(UnlockSpawnGroup))
        {
            foreach (var node in GetTree().GetNodesInGroup(UnlockSpawnGroup))
                node.AddToGroup("spawn_point");
        }

        // aggiorno minimappa
        MiniMap.OnRoomUnlocked(Name);

        // ri-bako la nav per i temi non-Bunker così gli zombie passano
        if (GameMap.CurrentTheme != GameMap.MapTheme.Bunker)
        {
            foreach (var node in GetTree().GetNodesInGroup("nav_region"))
            {
                if (node is NavigationRegion2D nr && IsInstanceValid(nr))
                {
                    // aspetto 0.1s prima di ri-bakare la nav (il PhysicsServer deve processare
                    // la rimozione della collision shape della porta)
                    var doorBakeDelay = new Timer { WaitTime = 0.1f, OneShot = true };
                    doorBakeDelay.Timeout += () =>
                    {
                        if (IsInstanceValid(nr)) nr.BakeNavigationPolygon();
                        doorBakeDelay.QueueFree();
                    };
                    AddChild(doorBakeDelay);
                    doorBakeDelay.Start();
                }
            }
        }
    }
}
