// spawna wall weapons, switch PaP, portale e mystery box
// posizioni fisse per ogni tema mappa, si autodistrugge dopo
using Godot;

public partial class SwitchSpawner : Node2D
{
    private struct MapLayout
    {
        public Vector2   WallMP5;
        public Vector2   WallShotgun;
        public Vector2[] Switches;     // length 3
        public Vector2   Portal;
        public Vector2   Box;
    }

    // ── SOBBORGO DISTRUTTO ────────────────────────────────────────────────────
    // Garage(spawn)·Strada·Casa·Cortile·Seminterrato
    private static readonly MapLayout _suburb = new()
    {
        WallMP5     = new(860f, 1280f),   // Garage
        WallShotgun = new(160f,  860f),   // Cortile (behind Lab door)
        Switches    = new[] { new Vector2(1060f,1200f), new Vector2(1760f,660f), new Vector2(1580f,140f) },
        Portal      = new(960f,  870f),   // Strada center
        Box         = new(1200f, 700f),   // Strada
    };

    // ── OSPEDALE ABBANDONATO ──────────────────────────────────────────────────
    // Ingresso(spawn)·Reparto Est·Radiologia·Chirurgia·Morgue
    private static readonly MapLayout _hospital = new()
    {
        WallMP5     = new(700f,  780f),   // Ingresso
        WallShotgun = new(480f,  860f),   // Chirurgia (behind Lab door)
        Switches    = new[] { new Vector2(1180f,900f), new Vector2(1780f,300f), new Vector2(900f,200f) },
        Portal      = new(1580f, 900f),   // Reparto Est
        Box         = new(960f,  900f),   // Ingresso center
    };

    // ── FABBRICA IN ROVINA ────────────────────────────────────────────────────
    // Capannone(spawn)·Magazzino·Forni·Officina·Deposito
    private static readonly MapLayout _factory = new()
    {
        WallMP5     = new(300f,  800f),   // Capannone
        WallShotgun = new(960f,  200f),   // Forni (behind South door)
        Switches    = new[] { new Vector2(1600f,900f), new Vector2(300f,300f), new Vector2(1600f,300f) },
        Portal      = new(960f, 1000f),   // Capannone center
        Box         = new(600f, 1000f),   // Capannone
    };

    // ── CHIESA GOTICA ─────────────────────────────────────────────────────────
    // Navata(spawn)·Cappella Sin·Cappella Des·Abside·Cripta
    private static readonly MapLayout _church = new()
    {
        WallMP5     = new(820f,  580f),   // Navata top
        WallShotgun = new(380f,  880f),   // Cappella Sin (behind East door)
        Switches    = new[] { new Vector2(1100f,1200f), new Vector2(620f,1060f), new Vector2(1820f,1060f) },
        Portal      = new(960f,  860f),   // Navata center
        Box         = new(840f,  700f),   // Navata
    };

    // ── METROPOLITANA SOMMERSA ────────────────────────────────────────────────
    // Banchina(spawn)·Tunnel N.·Deposito·Sala Ctrl·Galleria
    private static readonly MapLayout _metro = new()
    {
        WallMP5     = new(300f,  860f),   // Banchina
        WallShotgun = new(300f,  200f),   // Tunnel N. (behind East door)
        Switches    = new[] { new Vector2(1600f,750f), new Vector2(960f,200f), new Vector2(300f,1420f) },
        Portal      = new(960f,  860f),   // Banchina center
        Box         = new(1600f,1000f),   // Banchina right
    };

    public override void _Ready() => CallDeferred(MethodName.Spawn);

    private void Spawn()
    {
        var switchScene = GD.Load<PackedScene>("res://pap_switch.tscn");
        var portalScene = GD.Load<PackedScene>("res://pap_portal.tscn");
        var boxScene    = GD.Load<PackedScene>("res://mystery_box.tscn");
        var wwScene     = GD.Load<PackedScene>("res://wall_weapon.tscn");
        if (switchScene == null || portalScene == null) { QueueFree(); return; }

        var layout = GameMap.CurrentTheme switch
        {
            GameMap.MapTheme.Hospital => _hospital,
            GameMap.MapTheme.Factory  => _factory,
            GameMap.MapTheme.Church   => _church,
            GameMap.MapTheme.Subway   => _metro,
            _                         => _suburb,
        };

        var parent = GetParent();

        // ── Wall weapons ──────────────────────────────────────────────────────
        if (wwScene != null)
        {
            var mp5 = wwScene.Instantiate<WallWeapon>();
            mp5.Weapon  = WallWeapon.WeaponType.MP5;
            mp5.BuyCost = 1500;
            parent.AddChild(mp5);
            mp5.GlobalPosition = layout.WallMP5;

            var sg = wwScene.Instantiate<WallWeapon>();
            sg.Weapon  = WallWeapon.WeaponType.Shotgun;
            sg.BuyCost = 1200;
            parent.AddChild(sg);
            sg.GlobalPosition = layout.WallShotgun;
        }

        // ── PaP Switches ──────────────────────────────────────────────────────
        for (int i = 0; i < 3; i++)
        {
            var sw = switchScene.Instantiate<PaPSwitch>();
            sw.SwitchId = i;
            parent.AddChild(sw);
            sw.GlobalPosition = layout.Switches[i];
        }

        // ── PaP Portal ────────────────────────────────────────────────────────
        var portal = portalScene.Instantiate<PaPPortal>();
        parent.AddChild(portal);
        portal.GlobalPosition = layout.Portal;

        // ── Mystery Box ───────────────────────────────────────────────────────
        if (boxScene != null)
        {
            var box = boxScene.Instantiate<MysteryBox>();
            parent.AddChild(box);
            box.GlobalPosition = layout.Box;
        }

        QueueFree();
    }
}
