using Godot;

// mappa procedurale — 5 stanze con porte acquistabili
// layout Bunker: Garage→Strada→Casa/Cortile/Seminterrato
public partial class GameMap : Node2D
{
    public static readonly Rect2 Room1   = new(800,  1140, 600, 400);  // Garage (spawn)
    public static readonly Rect2 Room2   = new(640,   480, 1240, 620); // Strada
    public static readonly Rect2 Room3   = new(1480,   40,  400, 460); // Casa
    public static readonly Rect2 Room4   = new(40,     40,  600, 1060);// Cortile
    public static readonly Rect2 Room5   = new(40,   1140,  600, 500); // Seminterrato

    // stanza PaP fuori mappa
    public static readonly Rect2 PaPRoomBounds = new(2100f, 100f, 600f, 600f);

    // ── Map themes ────────────────────────────────────────────────────────────
    public enum MapTheme { Bunker, Hospital, Factory, Church, Subway }

    public  static MapTheme CurrentTheme { get; private set; } = MapTheme.Bunker;
    private static MapTheme _lastTheme  = MapTheme.Bunker;
    private static bool     _themeInit  = false;

    public static string CurrentMapName => CurrentTheme switch
    {
        MapTheme.Hospital => Loc.Get("map_hospital"),
        MapTheme.Factory  => Loc.Get("map_factory"),
        MapTheme.Church   => Loc.Get("map_church"),
        MapTheme.Subway   => Loc.Get("map_subway"),
        _                 => Loc.Get("map_suburb"),
    };

    public static void PickRandomTheme()
    {
        var all = new[] { MapTheme.Bunker, MapTheme.Hospital, MapTheme.Factory, MapTheme.Church, MapTheme.Subway };
        MapTheme picked;
        do { picked = all[(int)GD.RandRange(0, all.Length - 0.001f)]; }
        while (picked == _lastTheme);
        _lastTheme   = picked;
        CurrentTheme = picked;
        _themeInit   = true;
    }

    // chiamato dalla selezione mappa
    public static void SetTheme(MapTheme t)
    {
        _lastTheme   = t;
        CurrentTheme = t;
        _themeInit   = true;
    }

    // ── Palette ───────────────────────────────────────────────────────────────
    private static readonly Color BgColor    = new(0.03f, 0.03f, 0.04f);
    private static readonly Color FloorStart = new(0.09f, 0.10f, 0.12f);
    private static readonly Color FloorEast  = new(0.08f, 0.10f, 0.09f);
    private static readonly Color FloorSouth = new(0.10f, 0.08f, 0.08f);
    private static readonly Color FloorLab   = new(0.06f, 0.09f, 0.07f);
    private static readonly Color FloorR5    = new(0.07f, 0.09f, 0.11f);
    private static readonly Color GridColor  = new(0.14f, 0.14f, 0.17f, 0.55f);
    private static readonly Color WallFill   = new(0.17f, 0.17f, 0.20f);
    private static readonly Color WallTop    = new(0.32f, 0.32f, 0.36f);
    private static readonly Color BrickLine  = new(0.11f, 0.11f, 0.13f, 0.65f);

    private readonly RandomNumberGenerator _rng = new();

    // ── Shared light texture (radial gradient, generated once) ───────────────
    private static Texture2D _lightTex;
    private static Texture2D GetLightTexture()
    {
        if (_lightTex != null) return _lightTex;
        const int S = 128;
        var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8);
        float c = S * 0.5f;
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float d = new Vector2(x - c, y - c).Length() / c;
            float a = Mathf.Pow(Mathf.Clamp(1f - d, 0f, 1f), 1.8f);
            img.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        _lightTex = ImageTexture.CreateFromImage(img);
        return _lightTex;
    }

    private void AddPointLight(Vector2 pos, Color color, float scale, float energy, int zIndex = 10)
    {
        var light = new PointLight2D
        {
            Texture      = GetLightTexture(),
            TextureScale = scale,
            Energy       = energy,
            Color        = color,
            ZIndex       = zIndex
        };
        light.Position = pos;
        AddChild(light);
    }

    public override void _Ready()
    {
        _rng.Randomize();
        if (!_themeInit) PickRandomTheme();

        // ── Ambient darkness — makes dynamic lights visible ───────────────────
        var cm = new CanvasModulate { Color = new Color(0.18f, 0.16f, 0.20f) };
        AddChild(cm);

        Rect(new Rect2(0, 0, 1920, 1780), BgColor, -5);
        switch (CurrentTheme)
        {
            case MapTheme.Hospital: DrawHospitalMap(); break;
            case MapTheme.Factory:  DrawFactoryMap();  break;
            case MapTheme.Church:   DrawChurchMap();   break;
            case MapTheme.Subway:   DrawSubwayMap();   break;
            default:                DrawSuburbMap();   break;
        }

        // setup porte e spawn point per il tema scelto
        // differito: la scena deve essere caricata prima
        CallDeferred(MethodName.SetupNonBunkerGame);
    }

    // ── Non-Bunker door & spawn-point setup ───────────────────────────────────

    private static PackedScene _doorSceneCached;
    private static PackedScene GetDoorScene() =>
        _doorSceneCached ??= GD.Load<PackedScene>("res://door.tscn");

    private void SetupNonBunkerGame()
    {
        // pulisco il gruppo spawn_point; ogni tema aggiunge i suoi
        var spawnNodes = GetTree().GetNodesInGroup("spawn_point");
        for (int i = spawnNodes.Count - 1; i >= 0; i--)
            spawnNodes[i].RemoveFromGroup("spawn_point");

        switch (CurrentTheme)
        {
            case MapTheme.Bunker:   SetupSuburbGame();   break;
            case MapTheme.Hospital: SetupHospitalGame(); break;
            case MapTheme.Factory:  SetupFactoryGame();  break;
            case MapTheme.Church:   SetupChurchGame();   break;
            case MapTheme.Subway:   SetupSubwayGame();   break;
        }

        // riposiziono il player nella stanza iniziale del tema.
        // main.tscn lo mette nel garage Bunker (960, 1300); sugli altri temi
        // quella posizione finisce in una stanza bloccata.
        if (CurrentTheme != MapTheme.Bunker)
        {
            var player = GetTree().GetFirstNodeInGroup("player") as Player;
            if (player != null)
                player.GlobalPosition = new Vector2(960f, 860f); // center of every non-Bunker starting room

            // NavigationRegion2D per temi non-Bunker — contorno mappa percorribile
            SetupNavigationRegion();
        }
    }

    // ── NavigationRegion2D setup ─────────────────────────────────────────

    private void SetupNavigationRegion()
    {
        var region = new NavigationRegion2D { Name = "NavRegion" };
        region.AddToGroup("nav_region");

        // poligono percorribile intera mappa (leggermente dentro i bordi)
        var poly = new NavigationPolygon();
        poly.ParsedGeometryType  = NavigationPolygon.ParsedGeometryTypeEnum.StaticColliders;
        poly.ParsedCollisionMask = 8u;   // wall layer
        poly.AgentRadius         = 16f;  // erode navmesh 16px from walls so zombies don't wedge in corners

        // contorno dell'intera area giocabile
        poly.AddOutline(new[]
        {
            new Vector2(30f,   30f),
            new Vector2(1890f, 30f),
            new Vector2(1890f, 1690f),
            new Vector2(30f,   1690f),
        });
        region.NavigationPolygon = poly;
        GetTree().CurrentScene.AddChild(region);

        // aspetto un po' prima di fare il bake — serve che i muri siano registrati
        var bakeDelay = new Timer { WaitTime = 0.8f, OneShot = true };
        bakeDelay.Timeout += () =>
        {
            region.BakeNavigationPolygon();
            bakeDelay.QueueFree();
        };
        AddChild(bakeDelay);
        bakeDelay.Start();
    }

    // ── Barricade helper ─────────────────────────────────────────────────
    private void AddBarricade(Vector2 pos, float rotDeg = 0f)
    {
        var b = new Barricade();
        GetTree().CurrentScene.AddChild(b);
        b.GlobalPosition = pos;
        b.GlobalRotation = Mathf.DegToRad(rotDeg);
    }

    // Helper: spawn a Marker2D in a group at world position
    private void AddSpawnPoint(Vector2 pos, string group = "spawn_point")
    {
        var m = new Marker2D();
        m.AddToGroup(group);
        GetTree().CurrentScene.AddChild(m);
        m.GlobalPosition = pos;
    }

    // Helper: instantiate a Door at the given configuration
    private void AddDoor(string name_, Vector2 pos, Vector2 size, int cost,
        string label, Rect2 lockedRoom, string spawnGroup, Color? color = null)
    {
        var door = GetDoorScene().Instantiate<Door>();
        door.Name             = name_;
        door.ForBunkerOnly    = false;
        door.Position         = pos;
        door.BlockerSize      = size;
        door.Cost             = cost;
        door.DoorLabel        = label;
        door.LockedRoomBounds = lockedRoom;
        door.UnlockSpawnGroup = spawnGroup;
        if (color.HasValue) door.DoorColor = color.Value;
        GetTree().CurrentScene.AddChild(door);
    }

    // ── Ospedale Abbandonato (Hospital theme) ─────────────────────────────────
    // Ingresso (spawn) ↔ Reparto Est · Radiologia · Chirurgia · Morgue
    // Layout: center column (Ingresso+Radiologia+Morgue) flanked by tall east/west wings.
    //   Ingresso:   x=680-1240, y=680-1040
    //   Reparto Est: x=1280-1880, y=40-1680  (East door x=1240-1280, y=780-980)
    //   Radiologia: x=680-1240, y=40-640     (South door x=680-1240, y=640-680)
    //   Chirurgia:  x=40-640, y=40-1680      (Lab door x=640-680, y=780-980)
    //   Morgue:     x=680-1240, y=1080-1680  (R5 door x=680-1240, y=1040-1080)
    private void SetupHospitalGame()
    {
        AddSpawnPoint(new(860f,  760f)); AddSpawnPoint(new(1000f, 960f));
        AddSpawnPoint(new(960f,  860f));

        AddSpawnPoint(new(1450f, 200f),  "spawn_hosp_east");
        AddSpawnPoint(new(1700f, 860f),  "spawn_hosp_east");
        AddSpawnPoint(new(1600f, 1400f), "spawn_hosp_east");
        AddDoor("DoorHospEast", new(1240f, 780f), new(40f, 200f), 500, Loc.Get("door_east_wing"),
            new Rect2(1280f, 40f, 600f, 1640f), "spawn_hosp_east", new Color(0.20f, 0.45f, 0.65f));

        AddSpawnPoint(new(800f,  200f),  "spawn_hosp_south");
        AddSpawnPoint(new(1100f, 420f),  "spawn_hosp_south");
        AddDoor("DoorHospSouth", new(680f, 640f), new(560f, 40f), 500, Loc.Get("door_radiology"),
            new Rect2(680f, 40f, 560f, 600f), "spawn_hosp_south", new Color(0.25f, 0.55f, 0.35f));

        AddSpawnPoint(new(200f,  200f),  "spawn_hosp_lab");
        AddSpawnPoint(new(400f,  860f),  "spawn_hosp_lab");
        AddSpawnPoint(new(200f, 1400f),  "spawn_hosp_lab");
        AddDoor("DoorHospLab", new(640f, 780f), new(40f, 200f), 800, Loc.Get("door_surgery"),
            new Rect2(40f, 40f, 600f, 1640f), "spawn_hosp_lab", new Color(0.60f, 0.20f, 0.20f));

        AddSpawnPoint(new(800f, 1200f),  "spawn_hosp_r5");
        AddSpawnPoint(new(1100f,1500f),  "spawn_hosp_r5");
        AddDoor("DoorHospR5", new(680f, 1040f), new(560f, 40f), 1200, Loc.Get("door_morgue"),
            new Rect2(680f, 1080f, 560f, 600f), "spawn_hosp_r5", new Color(0.30f, 0.15f, 0.40f));

        AddBarricade(new(860f, 680f), 0f);    // Ingresso north entry
        AddBarricade(new(1000f, 680f), 0f);
        AddBarricade(new(860f, 1040f), 0f);   // Ingresso south entry
    }

    // ── Fabbrica in Rovina (Factory theme) ───────────────────────────────────
    // Capannone (spawn, full-width) ↔ 3 locked north rooms + 1 locked south room.
    //   Capannone:  x=40-1880, y=680-1320
    //   Magazzino:  x=40-600,  y=40-640  (East door y=640-680, x=40-600)
    //   Forni:      x=640-1280,y=40-640  (South door y=640-680, x=640-1280)
    //   Officina:   x=1320-1880,y=40-640 (Lab door y=640-680, x=1320-1880)
    //   Deposito:   x=40-1880, y=1360-1680 (R5 door y=1320-1360, x=40-1880)
    private void SetupFactoryGame()
    {
        AddSpawnPoint(new(300f,  860f)); AddSpawnPoint(new(960f,  860f));
        AddSpawnPoint(new(1600f, 860f)); AddSpawnPoint(new(960f, 1200f));

        AddSpawnPoint(new(200f,  200f), "spawn_fact_east");
        AddSpawnPoint(new(400f,  420f), "spawn_fact_east");
        AddDoor("DoorFactEast", new(40f, 640f), new(560f, 40f), 500, Loc.Get("door_warehouse"),
            new Rect2(40f, 40f, 560f, 600f), "spawn_fact_east", new Color(0.65f, 0.45f, 0.20f));

        AddSpawnPoint(new(720f,  200f), "spawn_fact_south");
        AddSpawnPoint(new(1100f, 420f), "spawn_fact_south");
        AddDoor("DoorFactSouth", new(640f, 640f), new(640f, 40f), 700, Loc.Get("door_ovens"),
            new Rect2(640f, 40f, 640f, 600f), "spawn_fact_south", new Color(0.80f, 0.30f, 0.10f));

        AddSpawnPoint(new(1420f, 200f), "spawn_fact_lab");
        AddSpawnPoint(new(1700f, 420f), "spawn_fact_lab");
        AddDoor("DoorFactLab", new(1320f, 640f), new(560f, 40f), 900, Loc.Get("door_workshop"),
            new Rect2(1320f, 40f, 560f, 600f), "spawn_fact_lab", new Color(0.40f, 0.45f, 0.65f));

        AddSpawnPoint(new(300f,  1500f), "spawn_fact_r5");
        AddSpawnPoint(new(960f,  1540f), "spawn_fact_r5");
        AddSpawnPoint(new(1600f, 1500f), "spawn_fact_r5");
        AddDoor("DoorFactR5", new(40f, 1320f), new(1840f, 40f), 1200, Loc.Get("door_depot"),
            new Rect2(40f, 1360f, 1840f, 320f), "spawn_fact_r5", new Color(0.25f, 0.25f, 0.35f));

        AddBarricade(new(300f,  680f), 0f);   // Capannone northwest
        AddBarricade(new(960f,  680f), 0f);   // Capannone center
        AddBarricade(new(1620f, 680f), 0f);   // Capannone northeast
    }

    // ── Chiesa Gotica (Church theme) ─────────────────────────────────────────
    // Central nave (spawn, tall column) + 2 side chapels + altar + crypt.
    //   Navata:      x=760-1160, y=440-1280
    //   Cappella Sin: x=40-720, y=560-1160  (East door x=720-760, y=680-1000)
    //   Cappella Des: x=1200-1880,y=560-1160 (South door x=1160-1200, y=680-1000)
    //   Abside:      x=760-1160, y=40-400   (Lab door x=760-1160, y=400-440)
    //   Cripta:      x=760-1160, y=1320-1680 (R5 door x=760-1160, y=1280-1320)
    private void SetupChurchGame()
    {
        AddSpawnPoint(new(860f,  580f)); AddSpawnPoint(new(960f,  860f));
        AddSpawnPoint(new(1060f,1150f));

        AddSpawnPoint(new(200f,  760f), "spawn_church_east");
        AddSpawnPoint(new(400f, 1000f), "spawn_church_east");
        AddSpawnPoint(new(600f,  700f), "spawn_church_east");
        AddDoor("DoorChurchEast", new(720f, 680f), new(40f, 320f), 600, Loc.Get("door_left_chap"),
            new Rect2(40f, 560f, 680f, 600f), "spawn_church_east", new Color(0.50f, 0.25f, 0.80f));

        AddSpawnPoint(new(1700f, 760f), "spawn_church_south");
        AddSpawnPoint(new(1500f,1000f), "spawn_church_south");
        AddDoor("DoorChurchSouth", new(1160f, 680f), new(40f, 320f), 600, Loc.Get("door_right_chap"),
            new Rect2(1200f, 560f, 680f, 600f), "spawn_church_south", new Color(0.50f, 0.25f, 0.80f));

        AddSpawnPoint(new(860f, 200f), "spawn_church_lab");
        AddSpawnPoint(new(1060f, 320f), "spawn_church_lab");
        AddDoor("DoorChurchLab", new(760f, 400f), new(400f, 40f), 1000, Loc.Get("door_apse"),
            new Rect2(760f, 40f, 400f, 360f), "spawn_church_lab", new Color(0.70f, 0.55f, 0.20f));

        AddSpawnPoint(new(860f, 1400f), "spawn_church_r5");
        AddSpawnPoint(new(1060f,1580f), "spawn_church_r5");
        AddDoor("DoorChurchR5", new(760f, 1280f), new(400f, 40f), 1400, Loc.Get("door_crypt"),
            new Rect2(760f, 1320f, 400f, 360f), "spawn_church_r5", new Color(0.15f, 0.10f, 0.25f));

        AddBarricade(new(860f,  440f), 0f);   // Navata north
        AddBarricade(new(960f, 1280f), 0f);   // Navata south
        AddBarricade(new(760f,  860f), 90f);  // Navata west wall (rotated)
    }

    // ── Metropolitana Sommersa (Subway theme) ─────────────────────────────────
    private void SetupSubwayGame()
    {
        // Banchina (Room1) — always open, full-width platform y=600-1120
        AddSpawnPoint(new(300f,  860f)); AddSpawnPoint(new(960f,  860f));
        AddSpawnPoint(new(1600f, 860f));

        // Tunnel N. (Room2) — DoorMetroEast → "East" → _room2Unlocked
        // Full-width top section y=40-560; door at y=560-600 full width
        AddSpawnPoint(new(300f,  300f), "spawn_metro_east");
        AddSpawnPoint(new(960f,  200f), "spawn_metro_east");
        AddSpawnPoint(new(1600f, 300f), "spawn_metro_east");
        AddDoor("DoorMetroEast", new(40f,560f), new(1840f,40f), 500, Loc.Get("door_tunnel_n"),
            new Rect2(40f,40f,1840f,520f), "spawn_metro_east", new Color(0.12f,0.35f,0.70f));

        // Deposito (Room3) — DoorMetroSouth → "South" → _room3Unlocked
        // Bottom-left y=1160-1680
        AddSpawnPoint(new(200f, 1380f), "spawn_metro_south");
        AddSpawnPoint(new(450f, 1560f), "spawn_metro_south");
        AddDoor("DoorMetroSouth", new(40f,1120f), new(560f,40f), 600, Loc.Get("door_storage"),
            new Rect2(40f,1160f,560f,520f), "spawn_metro_south", new Color(0.45f,0.30f,0.15f));

        // Sala Ctrl. (Room4) — DoorMetroLab → "Lab" → _room4Unlocked
        // Bottom-center y=1160-1680
        AddSpawnPoint(new(860f, 1380f), "spawn_metro_lab");
        AddSpawnPoint(new(1060f,1560f), "spawn_metro_lab");
        AddDoor("DoorMetroLab", new(640f,1120f), new(560f,40f), 900, Loc.Get("door_ctrl_room"),
            new Rect2(640f,1160f,560f,520f), "spawn_metro_lab", new Color(0.20f,0.50f,0.30f));

        // Galleria (Room5) — DoorMetroR5 → "R5" → _room5Unlocked
        // Bottom-right y=1160-1680
        AddSpawnPoint(new(1380f,1380f), "spawn_metro_r5");
        AddSpawnPoint(new(1720f,1560f), "spawn_metro_r5");
        AddDoor("DoorMetroR5", new(1240f,1120f), new(640f,40f), 1200, Loc.Get("door_gallery"),
            new Rect2(1240f,1160f,640f,520f), "spawn_metro_r5", new Color(0.50f,0.20f,0.50f));

        AddBarricade(new(300f,  600f), 0f);   // Banchina west entry
        AddBarricade(new(960f,  600f), 0f);   // Banchina center entry
        AddBarricade(new(1620f, 600f), 0f);   // Banchina east entry
    }

    // ── Sobborgo Distrutto door & spawn-point setup ──────────────────────────────
    private void SetupSuburbGame()
    {
        // Garage (Room1) — always open: x:800-1400, y:1140-1540
        AddSpawnPoint(new(960f, 1240f)); AddSpawnPoint(new(1160f, 1460f));
        AddSpawnPoint(new(1080f, 1340f));

        // Strada (Room2) — DoorSubEast: door at y=1100-1140, x=860-1140
        AddSpawnPoint(new(740f,  600f),  "spawn_sub_east");
        AddSpawnPoint(new(1200f, 580f),  "spawn_sub_east");
        AddSpawnPoint(new(1760f, 580f),  "spawn_sub_east");
        AddSpawnPoint(new(740f, 1020f),  "spawn_sub_east");
        AddSpawnPoint(new(1760f,1020f),  "spawn_sub_east");
        AddDoor("DoorSubEast", new(860f, 1100f), new(280f, 40f), 500, Loc.Get("door_street"),
            new Rect2(640f, 480f, 1240f, 620f), "spawn_sub_east");

        // Casa (Room3) — DoorSubSouth: door at y=500-540, x=1540-1820
        AddSpawnPoint(new(1560f, 120f),  "spawn_sub_south");
        AddSpawnPoint(new(1820f, 280f),  "spawn_sub_south");
        AddSpawnPoint(new(1620f, 400f),  "spawn_sub_south");
        AddDoor("DoorSubSouth", new(1540f, 500f), new(280f, 40f), 1000, Loc.Get("door_house"),
            new Rect2(1480f, 40f, 400f, 460f), "spawn_sub_south", new Color(0.55f,0.35f,0.20f));

        // Cortile (Room4) — DoorSubLab: door at x=640-680, y=740-960
        AddSpawnPoint(new(120f,  200f),  "spawn_sub_lab");
        AddSpawnPoint(new(480f,  420f),  "spawn_sub_lab");
        AddSpawnPoint(new(200f,  900f),  "spawn_sub_lab");
        AddSpawnPoint(new(480f,  800f),  "spawn_sub_lab");
        AddDoor("DoorSubLab", new(640f, 740f), new(40f, 220f), 1500, Loc.Get("door_yard"),
            new Rect2(40f, 40f, 600f, 1060f), "spawn_sub_lab", new Color(0.35f,0.55f,0.25f));

        // Seminterrato (Room5) — DoorSubR5: door at y=1100-1140, x=80-500
        AddSpawnPoint(new(120f, 1240f),  "spawn_sub_r5");
        AddSpawnPoint(new(500f, 1460f),  "spawn_sub_r5");
        AddSpawnPoint(new(320f, 1380f),  "spawn_sub_r5");
        AddDoor("DoorSubR5", new(80f, 1100f), new(420f, 40f), 2000, Loc.Get("door_basement"),
            new Rect2(40f, 1140f, 600f, 500f), "spawn_sub_r5", new Color(0.20f,0.30f,0.55f));

        AddBarricade(new(960f, 1144f), 0f);
        AddBarricade(new(1100f,1144f), 0f);
        AddBarricade(new(1080f, 1540f), 0f);
    }

    // ── SOBBORGO DISTRUTTO (Bunker theme) ────────────────────────────────────────
    // Garage (spawn) → Strada → Casa / Cortile → Seminterrato.
    private void DrawSuburbMap()
    {
        var floors = GetFloorColors();
        var tint   = GetAmbientTint();
        var names  = GetRoomNames();

        // Room floors — Room1-5 now larger; walls updated below.
        Rect(Room1, floors[0]); Grid(Room1, 64); CornerShadow(Room1);  // Garage
        Rect(Room2, floors[1]); Grid(Room2, 64); CornerShadow(Room2);  // Strada
        Rect(Room3, floors[2]); Grid(Room3, 48); CornerShadow(Room3);  // Casa
        Rect(Room4, floors[3]); Grid(Room4, 64); CornerShadow(Room4);  // Cortile
        Rect(Room5, floors[4]); Grid(Room5, 48); CornerShadow(Room5);  // Seminterrato
        Rect(new Rect2(640f, 740f, 40f, 220f), floors[3], 0); // Cortile–Strada passage floor

        // ── Strada (x:640-1880, y:480-1100) ────────────────────────────────────
        FloorStripe(new Vector2(640f, 790f), new Vector2(1880f, 790f), new Color(0.18f,0.17f,0.10f,0.22f));
        for (float rx = 700f; rx < 1860f; rx += 80f)
            Rect(new Rect2(rx, 787f, 40f, 6f), new Color(0.28f,0.26f,0.10f,0.30f), 1);
        // Cars solid — centrati lontano dai muri (clearance ≥90px)
        Car(new Rect2(730f, 600f, 140f, 58f));  // isola sx — left edge 730, clearance 90px da x=640
        TireTracks(new Vector2(730f, 629f), new Vector2(1000f, 629f));
        FireBarrel(new Vector2(1200f, 820f));   // solido — 560px da sx, 280px da dx, 280px da bottom
        LightPool(new Vector2(1200f, 820f), 80f, new Color(1f,0.55f,0.05f,0.10f));
        Barricade(new Vector2(1000f, 700f)); Barricade(new Vector2(1540f, 1020f));
        Rubble(new Vector2(800f, 1060f)); Rubble(new Vector2(1220f, 500f));
        Puddle(new Vector2(900f, 860f), 55f, 32f); Puddle(new Vector2(1640f, 700f), 45f, 26f);
        Sandbags(new Vector2(680f, 820f));
        WallLabel(new Vector2(660f, 488f), names[1].ToUpper(), new Color(0.38f,0.35f,0.28f,0.50f));
        WallSign(new Vector2(960f, 488f), "STRADA PRINCIPALE", new Color(0.55f,0.50f,0.28f,0.55f));

        // ── Garage (x:800-1400, y:1140-1540) ────────────────────────────────────
        Crate(new Vector2(1160f, 1420f));        // isola dx — clearance 222px dx, 102px bottom
        FireBarrel(new Vector2(1260f, 1220f));   // angolo liberato — clearance 126px dx, 62px top
        LightPool(new Vector2(1260f, 1220f), 70f, new Color(1f,0.55f,0.05f,0.10f));
        Rubble(new Vector2(1060f, 1360f));
        Pipes(new Vector2(804f, 1144f), new Vector2(1396f, 1144f));
        WallSign(new Vector2(1080f, 1154f), "GARAGE", new Color(0.60f,0.55f,0.28f,0.55f));

        // ── Casa (x:1480-1880, y:40-500) ────────────────────────────────────────
        LabTable(new Rect2(1630f, 220f, 140f, 50f)); // centro — clearance 150px sx, 230px top, 230px bottom
        Computer(new Rect2(1640f, 192f, 90f, 28f));
        Locker(new Vector2(1600f, 180f));    // clearance 108px da sx, 152px top
        Crate(new Vector2(1760f, 280f));     // clearance 102px da dx ✓
        ToxicBarrel(new Vector2(1720f, 260f)); // clearance 146px dx, 220px top ✓ — spostato da 390 (dist 136px da DoorSubSouth)
        Rubble(new Vector2(1560f, 260f));
        Pipes(new Vector2(1484f, 44f), new Vector2(1876f, 44f));
        FireBarrel(new Vector2(1700f, 200f));
        LightPool(new Vector2(1700f, 200f), 70f, new Color(1f,0.55f,0.05f,0.10f));
        WallLabel(new Vector2(1500f, 48f), names[2].ToUpper(), new Color(0.42f,0.36f,0.28f,0.55f));

        // ── Cortile (x:40-640, y:40-1100) ───────────────────────────────────────
        ToxicBarrel(new Vector2(300f, 280f));  // clearance 246px sx, 146px top
        ToxicBarrel(new Vector2(420f, 600f));  // clearance 366px sx, 234px dx
        FireBarrel(new Vector2(200f, 900f));   // clearance 146px sx, 182px bottom
        LightPool(new Vector2(200f, 900f), 80f, new Color(1f,0.55f,0.05f,0.10f));
        Rubble(new Vector2(100f, 400f)); Rubble(new Vector2(480f, 960f));
        Barricade(new Vector2(300f, 540f)); Barricade(new Vector2(300f, 720f));
        Sandbags(new Vector2(120f, 860f));
        Rect(new Rect2(160f, 460f, 200f, 12f), new Color(0.25f,0.22f,0.15f), 2);
        Rect(new Rect2(340f, 770f, 180f, 12f), new Color(0.25f,0.22f,0.15f), 2);
        Pipes(new Vector2(44f, 44f), new Vector2(44f, 1096f));
        Puddle(new Vector2(200f, 700f), 50f, 30f); Puddle(new Vector2(480f, 400f), 40f, 24f);
        WallLabel(new Vector2(60f, 48f), names[3].ToUpper(), new Color(0.28f,0.40f,0.25f,0.55f));

        // ── Seminterrato (x:40-640, y:1140-1640) ─────────────────────────────────
        Locker(new Vector2(200f, 1300f));      // clearance 148px sx, 132px top
        Locker(new Vector2(200f, 1480f));      // clearance 148px sx, 134px bottom (1640-18-1480=142)
        BrokenEquipment(new Rect2(380f, 1320f, 60f, 40f)); // clearance 200px dx, 168px top
        ToxicBarrel(new Vector2(480f, 1520f)); // clearance 146px dx, 102px bottom
        Crate(new Vector2(360f, 1500f));       // clearance 306px sx, 104px bottom
        Pipes(new Vector2(44f, 1144f), new Vector2(636f, 1144f));
        Puddle(new Vector2(300f, 1380f), 60f, 36f);
        FireBarrel(new Vector2(480f, 1320f));
        LightPool(new Vector2(480f, 1320f), 70f, new Color(1f,0.55f,0.05f,0.10f));
        Rubble(new Vector2(350f, 1470f));
        WallLabel(new Vector2(60f, 1148f), names[4].ToUpper(), new Color(0.28f,0.32f,0.42f,0.55f));

        AddBlood(Room1, 5); AddBlood(Room2, 8); AddBlood(Room3, 4);
        AddBlood(Room4, 5); AddBlood(Room5, 4);

        // ── Walls ──────────────────────────────────────────────────────────────
        Wall(new Rect2(0,    0,    1920, 40));    // top outer
        Wall(new Rect2(0,    1680, 1920, 40));    // bottom outer
        Wall(new Rect2(0,    40,   40,  1640));   // left outer
        Wall(new Rect2(1880, 40,   40,  1640));   // right outer

        Wall(new Rect2(1440, 40,  40, 460));      // Casa left wall (y=40-500)
        Wall(new Rect2(640,  500, 800, 40));      // dead zone cap x=640-1440, y=500-540
        Wall(new Rect2(1480, 500, 30, 40));       // Casa bottom-left of door (chamfer 30px)
        Wall(new Rect2(1850, 500, 30, 40));       // Casa bottom-right of door (chamfer 30px)

        // muro destro Cortile: varco porta y=710-990 (280px, smusso 30px)
        Wall(new Rect2(640, 40,  40, 670));       // above door (y=40-710)
        Wall(new Rect2(640, 990, 40, 110));       // below door (y=990-1100)

        // muro orizzontale y=1100-1140: varchi a x=80-530 (Sem) e x=830-1170 (Garage) — smusso 30px
        Wall(new Rect2(40,   1100, 40,  40));     // x=40-80
        Wall(new Rect2(530,  1100, 300, 40));     // x=530-830 (shared centre, chamfered both ends)
        Wall(new Rect2(1170, 1100, 710, 40));     // x=1170-1880

        // zona morta tra Seminterrato dx (x=640) e Garage sx (x=760)
        Wall(new Rect2(640, 1140, 120, 540));     // x=640-760, y=1140-1680

        // Garage walls
        Wall(new Rect2(760, 1140, 40,  400));     // Garage left
        Wall(new Rect2(1400,1140, 40,  400));     // Garage right
        Wall(new Rect2(800, 1540, 600, 40));      // Garage bottom

        WallCracks(new Vector2(640f,  500f), false); WallCracks(new Vector2(1880f, 600f), false);
        WallCracks(new Vector2(800f, 1540f), true);  WallCracks(new Vector2(44f,   600f), false);
        WallCracks(new Vector2(1440f,  60f), false);

        LightPool(new Vector2(1080f,  790f), 200f, tint);
        LightPool(new Vector2(1080f, 1340f), 130f, tint);
        LightPool(new Vector2(1700f,  270f), 150f, tint);
        LightPool(new Vector2(300f,   280f), 130f, tint);
        LightPool(new Vector2(300f,   900f), 130f, tint);
        LightPool(new Vector2(300f,  1380f), 110f, tint);
    }

    // ── OSPEDALE ABBANDONATO (Hospital theme) ────────────────────────────────
    // reception centrale affiancata da reparto est, radiologia, chirurgia, morgue.
    private void DrawHospitalMap()
    {
        var fl   = GetFloorColors();
        var tint = GetAmbientTint();

        var ingresso   = new Rect2(680,  680, 560, 360);
        var repartoEst = new Rect2(1280,  40, 600, 1640);
        var radiologia = new Rect2(680,   40, 560,  600);
        var chirurgia  = new Rect2(40,    40, 600, 1640);
        var morgue     = new Rect2(680, 1080, 560,  600);

        Rect(ingresso,   fl[0]); Grid(ingresso,   48); CornerShadow(ingresso);
        Rect(repartoEst, fl[1]); Grid(repartoEst, 48); CornerShadow(repartoEst);
        Rect(radiologia, fl[2]); Grid(radiologia, 48); CornerShadow(radiologia);
        Rect(chirurgia,  fl[3]); Grid(chirurgia,  48); CornerShadow(chirurgia);
        Rect(morgue,     fl[4]); Grid(morgue,     48); CornerShadow(morgue);

        // Tile checkerboard in ingresso
        var tile = new Color(0.22f, 0.22f, 0.26f, 0.28f);
        for (float ty = 680f; ty < 1040f; ty += 60f)
        for (float tx = 680f; tx < 1240f; tx += 60f)
            if (((int)((tx - 680f) / 60f) + (int)((ty - 680f) / 60f)) % 2 == 0)
                Rect(new Rect2(tx, ty, 60f, 60f), tile, 0);

        // ── Ingresso (x:680-1240, y:680-1040) ─────────────────────────────────
        // 120px clearance: x_min=800, x_max=1120, y_min=800, y_max=920
        Barricade(new Vector2(900f, 760f)); Barricade(new Vector2(1100f, 960f));
        BrokenEquipmentDecor(new Rect2(692f, 700f, 60f, 40f));
        Crate(new Vector2(1060f, 880f));   // solid — clearance: 60px dx(1240-18-1060=162✓), 120px bottom
        WallSign(new Vector2(960f, 688f), "OSPEDALE ABBANDONATO", new Color(0.25f, 0.55f, 0.80f, 0.60f));
        Pipes(new Vector2(684f, 684f), new Vector2(1236f, 684f));

        // ── Reparto Est (x:1280-1880, y:40-1680) — 2 colonne letti con corridoio 400px libero
        var bed = new Color(0.20f, 0.20f, 0.26f);
        // Colonna sx x=1460 (180px dal muro sx), colonna dx x=1700 (180px dal muro dx)
        // Gap tra colonne: 1460-1700 = 240px libero; gap laterale sx: 1460-1280=180px; dx: 1880-1760=120px
        for (float by = 200f; by < 1500f; by += 220f)
        {
            Blocker(new Rect2(1460f, by, 100f, 45f), bed, 2); // letto sx — solid, clearance 180px da muro sx
            Rect(new Rect2(1460f, by, 100f, 5f), new Color(0.35f, 0.30f, 0.40f, 0.55f), 4);
            Blocker(new Rect2(1700f, by, 100f, 45f), bed, 2); // letto dx — solid, clearance 80px da muro dx
            Rect(new Rect2(1700f, by, 100f, 5f), new Color(0.35f, 0.30f, 0.40f, 0.55f), 4);
        }
        Locker(new Vector2(1580f, 1560f)); // solid — clearance 286px sx, 300px dx, 102px bottom
        ToxicBarrel(new Vector2(1600f, 600f)); // solid — clearance 306px sx, 266px dx
        BrokenEquipment(new Rect2(1500f, 1200f, 60f, 40f)); // solid — clearance 206px sx, 320px dx
        Pipes(new Vector2(1876f, 44f), new Vector2(1876f, 1676f));
        WallLabel(new Vector2(1292f, 48f), "REPARTO EST", new Color(0.25f, 0.50f, 0.70f, 0.50f));
        FireBarrel(new Vector2(1580f, 860f)); // solid — clearance 286px sx, 280px dx
        LightPool(new Vector2(1580f, 860f), 90f, new Color(1f, 0.55f, 0.05f, 0.10f));

        // ── Radiologia (x:680-1240, y:40-640) ──────────────────────────────
        // 120px clearance: x_min=800, x_max=1120, y_min=160, y_max=520
        LabTable(new Rect2(800f, 180f, 140f, 50f)); // solid — clearance 120px sx, 140px top ✓
        Computer(new Rect2(810f, 152f, 100f, 28f));
        LabTable(new Rect2(1000f, 180f, 140f, 50f)); // solid — clearance 100px dx ✓
        Locker(new Vector2(840f, 430f));   // solid — clearance 148px sx, 172px bottom
        Locker(new Vector2(1100f, 340f));  // solid — clearance 128px dx, 284px top
        BrokenEquipment(new Rect2(900f, 320f, 60f, 40f)); // solid — clearance 216px sx, 276px dx
        Pipes(new Vector2(684f, 44f), new Vector2(1236f, 44f));
        WallLabel(new Vector2(700f, 48f), "RADIOLOGIA", new Color(0.25f, 0.60f, 0.40f, 0.50f));
        FireBarrel(new Vector2(960f, 460f)); // solid — clearance 276px sx, 166px bottom
        LightPool(new Vector2(960f, 320f), 140f, tint);

        // ── Chirurgia (x:40-640, y:40-1680) ─────────────────────────────────
        // 120px clearance: x_min=160, x_max=520, y_min=160, y_max=1560
        LabTable(new Rect2(200f, 200f, 140f, 50f)); // solid — clearance 160px sx, 160px top ✓
        Computer(new Rect2(210f, 172f, 80f, 28f));
        LabTable(new Rect2(200f, 860f, 140f, 50f)); // solid — clearance 160px sx ✓
        LabTable(new Rect2(200f, 1300f, 140f, 50f)); // solid ✓
        Locker(new Vector2(460f, 200f));    // solid — clearance 168px dx, 160px top ✓
        Locker(new Vector2(460f, 1480f));   // solid — clearance 168px dx, 168px bottom ✓
        ToxicBarrel(new Vector2(360f, 500f)); // solid — clearance 316px sx, 302px dx ✓
        ToxicBarrel(new Vector2(240f, 1100f)); // solid — clearance 196px sx ✓
        Barricade(new Vector2(340f, 680f)); Rubble(new Vector2(440f, 1400f));
        Pipes(new Vector2(44f, 44f), new Vector2(44f, 1676f));
        WallLabel(new Vector2(52f, 48f), "CHIRURGIA", new Color(0.65f, 0.20f, 0.20f, 0.50f));
        FireBarrel(new Vector2(340f, 860f)); // solid — clearance 296px sx, 168px top ✓
        LightPool(new Vector2(340f, 860f), 130f, tint);
        LightPool(new Vector2(340f, 1400f), 120f, tint);

        // ── Morgue (x:680-1240, y:1080-1680) ───────────────────────────────
        // 120px clearance: x_min=800, x_max=1120, y_min=1200, y_max=1560
        var slab = new Color(0.15f, 0.14f, 0.18f);
        // Lastre solide al centro con corridoi laterali liberi
        Blocker(new Rect2(820f, 1220f, 120f, 50f), slab, 2); // lastra sx — clearance 140px sx ✓
        Blocker(new Rect2(1000f, 1220f, 120f, 50f), slab, 2); // lastra dx — clearance 120px dx ✓
        BrokenEquipmentDecor(new Rect2(692f, 1500f, 60f, 40f));
        ToxicBarrel(new Vector2(960f, 1430f)); // solid — clearance 276px sx, 226px dx, 232px bottom ✓
        Crate(new Vector2(820f, 1540f));       // solid — clearance 140px sx, 122px bottom ✓
        Pipes(new Vector2(684f, 1676f), new Vector2(1236f, 1676f));
        Puddle(new Vector2(900f, 1400f), 60f, 35f);
        WallLabel(new Vector2(700f, 1088f), "MORGUE", new Color(0.40f, 0.20f, 0.50f, 0.50f));
        FireBarrel(new Vector2(1060f, 1540f)); // solid — clearance 166px dx, 122px bottom ✓
        LightPool(new Vector2(960f, 1380f), 130f, tint);

        AddBlood(ingresso, 6); AddBlood(repartoEst, 8); AddBlood(radiologia, 5);
        AddBlood(chirurgia, 10); AddBlood(morgue, 12);

        WallCracks(new Vector2(684f, 44f), false);  WallCracks(new Vector2(1236f, 44f), false);
        WallCracks(new Vector2(44f, 500f), false);   WallCracks(new Vector2(1876f, 1200f), false);

        // ── Walls ────────────────────────────────────────────────────────────
        Wall(new Rect2(0,    0,    1920, 40));
        Wall(new Rect2(0,    1680, 1920, 40));
        Wall(new Rect2(0,    40,   40,  1640));
        Wall(new Rect2(1880, 40,   40,  1640));
        // Left column (x=640-680): between Chirurgia and centre column
        Wall(new Rect2(640, 40,  40, 710));   // y=40-750 (above Lab door, chamfer 30px)
        Wall(new Rect2(640, 1010, 40, 670));  // y=1010-1680 (below Lab door, chamfer 30px)
        // Right column (x=1240-1280): between centre column and Reparto Est
        Wall(new Rect2(1240, 40,  40, 710));  // y=40-750 (above East door, chamfer 30px)
        Wall(new Rect2(1240, 1010, 40, 670)); // y=1010-1680 (below East door, chamfer 30px)

        LightPool(new Vector2(960f,  860f), 110f, tint);
        LightPool(new Vector2(1580f, 340f), 150f, tint);
        LightPool(new Vector2(1580f,1340f), 150f, tint);
    }

    // ── FABBRICA IN ROVINA (Factory theme) ───────────────────────────────────
    // capannone ampio (spawn) + 3 stanze nord bloccate + 1 stanza sud bloccata.
    private void DrawFactoryMap()
    {
        var fl   = GetFloorColors();
        var tint = GetAmbientTint();

        var capannone = new Rect2(40,  680, 1840,  640);
        var magazzino = new Rect2(40,   40,  560,  600);
        var forni     = new Rect2(640,  40,  640,  600);
        var officina  = new Rect2(1320, 40,  560,  600);
        var deposito  = new Rect2(40, 1360, 1840,  320);

        Rect(capannone, fl[0]); Grid(capannone, 64); CornerShadow(capannone);
        Rect(magazzino, fl[1]); Grid(magazzino, 48); CornerShadow(magazzino);
        Rect(forni,     fl[2]); Grid(forni,     48); CornerShadow(forni);
        Rect(officina,  fl[3]); Grid(officina,  48); CornerShadow(officina);
        Rect(deposito,  fl[4]); Grid(deposito,  48); CornerShadow(deposito);

        // Floor stripe: factory danger lines
        for (float lx = 100f; lx < 1800f; lx += 160f)
            Rect(new Rect2(lx, 685f, 80f, 5f), new Color(0.42f, 0.28f, 0.05f, 0.35f), 0);

        // ── Capannone (x:40-1880, y:680-1320) ───────────────────────────────
        // 120px clearance: x_min=160, x_max=1760, y_min=800, y_max=1200
        // Cars solid — cluster centrale con passaggi su tutti i lati
        Car(new Rect2(1530f, 1180f, 150f, 60f)); // solid — clearance 200px dx ✓
        Crate(new Vector2(600f, 900f));   // solid — clearance 546px sx, 200px top ✓
        Crate(new Vector2(960f, 1000f));  // solid — cluster centro
        Crate(new Vector2(960f, 1100f));  // solid — cluster centro
        Crate(new Vector2(1300f, 900f));  // solid — clearance 546px dx ✓
        ToxicBarrel(new Vector2(280f, 1160f)); // solid — clearance 226px sx, 142px bottom ✓
        ToxicBarrel(new Vector2(1640f, 860f)); // solid — clearance 226px dx ✓ — spostato da y=760 (dist 107px da DoorFactLab)
        FireBarrel(new Vector2(600f, 1100f)); // solid — clearance 546px sx, 202px bottom ✓
        LightPool(new Vector2(600f, 1100f), 80f, new Color(1f, 0.55f, 0.05f, 0.10f));
        FireBarrel(new Vector2(1320f, 860f)); // solid — clearance 526px dx ✓
        LightPool(new Vector2(1320f, 860f), 80f, new Color(1f, 0.55f, 0.05f, 0.10f));
        Barricade(new Vector2(960f, 780f)); Barricade(new Vector2(960f, 1200f));
        Sandbags(new Vector2(350f, 900f)); Sandbags(new Vector2(1550f, 1150f));
        Rubble(new Vector2(800f, 1250f)); Rubble(new Vector2(1100f, 720f));
        Pipes(new Vector2(44f, 684f), new Vector2(1876f, 684f));
        WallSign(new Vector2(600f, 688f), "FABBRICA IN ROVINA", new Color(0.65f, 0.45f, 0.20f, 0.60f));
        WallLabel(new Vector2(44f, 692f), "CAPANNONE", new Color(0.60f, 0.40f, 0.15f, 0.50f));

        // ── Magazzino (x:40-600, y:40-640) ─────────────────────────────────
        // 120px clearance: x_min=160, x_max=480, y_min=160, y_max=520
        Crate(new Vector2(200f, 220f));  // solid — clearance 160px sx, 184px top ✓
        Crate(new Vector2(400f, 380f));  // solid — clearance 362px sx, 200px dx, 214px top ✓
        Locker(new Vector2(440f, 200f)); // solid — clearance 148px dx, 184px top ✓
        Barricade(new Vector2(300f, 360f)); Rubble(new Vector2(200f, 500f));
        Pipes(new Vector2(44f, 44f), new Vector2(596f, 44f));
        WallLabel(new Vector2(52f, 48f), "MAGAZZINO", new Color(0.65f, 0.45f, 0.20f, 0.50f));
        FireBarrel(new Vector2(280f, 240f)); // solid — clearance 226px sx, 200px top ✓
        LightPool(new Vector2(280f, 320f), 120f, tint);

        // ── Forni (x:640-1280, y:40-640) ────────────────────────────────────
        // 120px clearance: x_min=760, x_max=1160, y_min=160, y_max=520
        var furnace = new Color(0.30f, 0.18f, 0.10f);
        // Forni solidi al centro — 150px dai muri top ✓
        Blocker(new Rect2(770f, 180f, 160f, 100f), furnace, 2); // forno sx — clearance 130px sx, 140px top ✓
        Rect(new Rect2(770f, 180f, 160f, 4f), new Color(1f, 0.60f, 0.10f, 0.50f), 4);
        Blocker(new Rect2(970f, 180f, 160f, 100f), furnace, 2); // forno dx — clearance 150px dx ✓
        Rect(new Rect2(970f, 180f, 160f, 4f), new Color(1f, 0.60f, 0.10f, 0.50f), 4);
        ToxicBarrel(new Vector2(900f, 460f)); // solid — clearance 256px sx, 256px dx, 162px bottom ✓
        Crate(new Vector2(800f, 380f));       // solid — clearance 148px sx ✓
        Rubble(new Vector2(1160f, 460f));
        Pipes(new Vector2(644f, 44f), new Vector2(1276f, 44f));
        WallLabel(new Vector2(652f, 48f), "FORNI", new Color(0.80f, 0.35f, 0.10f, 0.50f));
        FireBarrel(new Vector2(1060f, 400f)); // solid — clearance 196px dx, 222px bottom ✓
        LightPool(new Vector2(960f, 320f), 130f, tint);
        LightPool(new Vector2(850f, 220f), 60f, new Color(1f, 0.40f, 0.05f, 0.18f));

        // ── Officina (x:1320-1880, y:40-640) — 120px clearance from all walls ─
        LabTable(new Rect2(1460f, 200f, 160f, 50f));       // clearance 140px left ✓, 260px right ✓, 160px top ✓
        BrokenEquipment(new Rect2(1700f, 200f, 60f, 40f)); // clearance 120px right ✓
        Crate(new Vector2(1580f, 340f));                   // clearance 260px left ✓, 260px right ✓
        Locker(new Vector2(1460f, 460f));                  // clearance 128px left ✓, 162px bottom ✓
        Locker(new Vector2(1680f, 460f));                  // clearance 188px right ✓, 162px bottom ✓
        Barricade(new Vector2(1580f, 310f)); Rubble(new Vector2(1640f, 490f));
        Pipes(new Vector2(1324f, 44f), new Vector2(1876f, 44f));
        WallLabel(new Vector2(1332f, 48f), "OFFICINA", new Color(0.40f, 0.45f, 0.65f, 0.50f));
        LightPool(new Vector2(1580f, 300f), 130f, tint);

        // ── Deposito (x:40-1880, y:1360-1680) — 120px sides, 80px top/bottom ─
        Crate(new Vector2(260f, 1500f));      // clearance 202px left ✓, 142px top ✓
        Crate(new Vector2(340f, 1500f));      // clearance 264px left ✓
        ToxicBarrel(new Vector2(700f, 1500f)); // clearance 646px left ✓
        ToxicBarrel(new Vector2(1220f, 1500f)); // clearance 628px right ✓
        Crate(new Vector2(1560f, 1500f));     // clearance 304px right ✓
        Crate(new Vector2(1640f, 1500f));     // clearance 224px right ✓
        Pipes(new Vector2(44f, 1676f), new Vector2(1876f, 1676f));
        Rubble(new Vector2(500f, 1520f)); Rubble(new Vector2(1400f, 1520f));
        WallLabel(new Vector2(52f, 1368f), "DEPOSITO", new Color(0.30f, 0.30f, 0.45f, 0.50f));

        AddBlood(capannone, 8); AddBlood(magazzino, 4); AddBlood(forni, 5);
        AddBlood(officina, 4); AddBlood(deposito, 5);
        WallCracks(new Vector2(44f, 44f), false); WallCracks(new Vector2(1876f, 44f), false);
        WallCracks(new Vector2(600f, 44f), false); WallCracks(new Vector2(1280f, 44f), false);

        // ── Walls ─────────────────────────────────────────────────────────────
        Wall(new Rect2(0,    0,    1920, 40));
        Wall(new Rect2(0,    1680, 1920, 40));
        Wall(new Rect2(0,    40,   40,  1640));
        Wall(new Rect2(1880, 40,   40,  1640));
        // divisori tra stanze nord (x=600-640 e x=1280-1320)
        Wall(new Rect2(600,  40, 40, 600));  // between Magazzino and Forni
        Wall(new Rect2(1280, 40, 40, 600));  // between Forni and Officina
        // angoli tra i varchi porte a y=640-680
        Wall(new Rect2(600,  640, 40, 40));  // corner left of South door
        Wall(new Rect2(1280, 640, 40, 40));  // corner right of South door

        LightPool(new Vector2(300f,  1000f), 170f, tint);
        LightPool(new Vector2(960f,   860f), 200f, tint);
        LightPool(new Vector2(1600f, 1000f), 170f, tint);
    }

    // ── CHIESA GOTICA (Church theme) ─────────────────────────────────────────
    // Central nave (spawn) + 2 side chapels + altar/abside + crypt.
    private void DrawChurchMap()
    {
        var fl   = GetFloorColors();
        var tint = GetAmbientTint();

        var navata     = new Rect2(760, 440, 400, 840);
        var cappSin    = new Rect2(40,  560, 680, 600);
        var cappDes    = new Rect2(1200,560, 680, 600);
        var abside     = new Rect2(760,  40, 400, 360);
        var cripta     = new Rect2(760,1320, 400, 360);

        var darkCorner = new Color(0.02f, 0.02f, 0.03f);
        Rect(new Rect2(40,   40, 720, 520), darkCorner, -1);  // dead: top-left
        Rect(new Rect2(1200, 40, 680, 520), darkCorner, -1);  // dead: top-right
        Rect(new Rect2(40, 1200, 720, 480), darkCorner, -1);  // dead: bottom-left
        Rect(new Rect2(1200,1200,680, 480), darkCorner, -1);  // dead: bottom-right

        Rect(navata,  fl[0]); Grid(navata,  48); CornerShadow(navata);
        Rect(cappSin, fl[1]); Grid(cappSin, 48); CornerShadow(cappSin);
        Rect(cappDes, fl[2]); Grid(cappDes, 48); CornerShadow(cappDes);
        Rect(abside,  fl[3]); Grid(abside,  48); CornerShadow(abside);
        Rect(cripta,  fl[4]); Grid(cripta,  48); CornerShadow(cripta);

        // pavimento a lastre nella navata
        var flag = new Color(0.18f, 0.17f, 0.20f, 0.25f);
        for (float fy = 440f; fy < 1280f; fy += 80f)
        for (float fx = 760f; fx < 1160f; fx += 80f)
            if (((int)((fx - 760f) / 80f) + (int)((fy - 440f) / 80f)) % 2 == 0)
                Rect(new Rect2(fx, fy, 80f, 80f), flag, 0);

        // colonne gotiche lungo la navata
        var stone = new Color(0.22f, 0.20f, 0.25f);
        foreach (float py in new[] { 500f, 660f, 820f, 980f, 1140f })
        {
            Rect(new Rect2(762f, py, 20f, 60f), stone, 2);
            Rect(new Rect2(1138f, py, 20f, 60f), stone, 2);
            Rect(new Rect2(758f, py, 28f, 4f), new Color(0.38f, 0.32f, 0.42f, 0.55f), 5);
        }

        // ── Navata — spazio aperto per combattimento, 0 collisioni ───────────
        Sandbags(new Vector2(860f, 600f)); Barricade(new Vector2(1060f, 1100f));
        FireBarrel(new Vector2(960f, 860f), false);
        LightPool(new Vector2(960f, 860f), 70f, new Color(1f, 0.55f, 0.05f, 0.10f));
        Rubble(new Vector2(800f, 1200f)); Rubble(new Vector2(1100f, 500f));
        WallSign(new Vector2(960f, 448f), "CHIESA GOTICA", new Color(0.55f, 0.30f, 0.80f, 0.60f));
        Pipes(new Vector2(764f, 444f), new Vector2(764f, 1276f));
        // Navata: nessuna collisione — corridoio di combattimento libero

        // ── Cappella Sinistra ─────────────────────────────────────────────────
        var pew = new Color(0.24f, 0.18f, 0.12f);
        for (float py = 600f; py < 1120f; py += 120f)
        {
            Rect(new Rect2(80f, py, 200f, 28f), pew, 2);       // panca decorativa
            Rect(new Rect2(80f, py, 200f, 3f), new Color(0.38f, 0.28f, 0.16f, 0.55f), 4);
        }
        Crate(new Vector2(380f, 840f));       // clearance 322px left ✓, 322px right ✓, 262px top ✓, 302px bottom ✓
        ToxicBarrel(new Vector2(500f, 960f));  // clearance 446px left ✓, 206px right ✓, 184px bottom ✓
        Barricade(new Vector2(350f, 900f)); Rubble(new Vector2(150f, 1050f));
        WallLabel(new Vector2(52f, 568f), "CAPPELLA SIN.", new Color(0.50f, 0.25f, 0.75f, 0.50f));
        Pipes(new Vector2(44f, 564f), new Vector2(44f, 1156f));
        FireBarrel(new Vector2(480f, 760f));   // clearance 426px left ✓, 226px right ✓, 182px top ✓
        LightPool(new Vector2(400f, 760f), 80f, new Color(1f, 0.55f, 0.05f, 0.10f));

        // ── Cappella Destra ───────────────────────────────────────────────────
        for (float py = 600f; py < 1120f; py += 120f)
        {
            Rect(new Rect2(1540f, py, 200f, 28f), pew, 2);     // panca decorativa
            Rect(new Rect2(1540f, py, 200f, 3f), new Color(0.38f, 0.28f, 0.16f, 0.55f), 4);
        }
        Crate(new Vector2(1500f, 840f));      // clearance 282px left ✓, 362px right ✓, 262px top ✓, 302px bottom ✓
        ToxicBarrel(new Vector2(1380f, 960f)); // clearance 166px left ✓, 486px right ✓, 184px bottom ✓
        Barricade(new Vector2(1500f, 900f)); Rubble(new Vector2(1700f, 1050f));
        WallLabel(new Vector2(1212f, 568f), "CAPPELLA DES.", new Color(0.50f, 0.25f, 0.75f, 0.50f));
        Pipes(new Vector2(1876f, 564f), new Vector2(1876f, 1156f));
        FireBarrel(new Vector2(1380f, 760f));  // clearance 166px left ✓, 486px right ✓, 182px top ✓
        LightPool(new Vector2(1500f, 760f), 80f, new Color(1f, 0.55f, 0.05f, 0.10f));

        // ── Abside (altar) ───────────────────────────────────────────────────
        var altar = new Color(0.26f, 0.22f, 0.14f);
        Rect(new Rect2(840f, 160f, 240f, 80f), altar, 2);       // altare decorativo
        Rect(new Rect2(836f, 156f, 248f, 4f), new Color(0.70f, 0.55f, 0.20f, 0.55f), 4);
        Rect(new Rect2(780f, 60f, 30f, 300f), stone, 2); Rect(new Rect2(1110f, 60f, 30f, 300f), stone, 2);
        WallLabel(new Vector2(772f, 48f), "ABSIDE", new Color(0.70f, 0.55f, 0.20f, 0.50f));
        LightPool(new Vector2(960f, 200f), 120f, tint);
        LightPool(new Vector2(960f, 220f), 60f, new Color(0.90f, 0.80f, 0.20f, 0.20f));

        // ── Cripta ────────────────────────────────────────────────────────────
        var tomb = new Color(0.16f, 0.14f, 0.18f);
        for (float cx = 800f; cx < 1140f; cx += 200f)
            Rect(new Rect2(cx, 1340f, 120f, 50f), tomb, 2);    // tomba decorativa
        ToxicBarrel(new Vector2(1040f, 1540f));             // clearance 106px right ✓, 124px bottom ✓
        Crate(new Vector2(880f, 1540f));                    // clearance 102px left ✓, 122px bottom ✓
        Puddle(new Vector2(900f, 1500f), 55f, 32f);
        WallLabel(new Vector2(772f, 1328f), "CRIPTA", new Color(0.35f, 0.20f, 0.55f, 0.50f));
        Pipes(new Vector2(764f, 1324f), new Vector2(1156f, 1324f));
        LightPool(new Vector2(960f, 1500f), 110f, tint);

        AddBlood(navata, 6); AddBlood(cappSin, 7); AddBlood(cappDes, 7);
        AddBlood(abside, 4); AddBlood(cripta, 10);

        WallCracks(new Vector2(764f, 44f), false); WallCracks(new Vector2(1156f, 44f), false);
        WallCracks(new Vector2(44f, 800f), false);  WallCracks(new Vector2(1876f, 900f), false);

        // ── Walls ─────────────────────────────────────────────────────────────
        Wall(new Rect2(0,    0,    1920, 40));
        Wall(new Rect2(0,    1680, 1920, 40));
        Wall(new Rect2(0,    40,   40,  1640));
        Wall(new Rect2(1880, 40,   40,  1640));

        // Left column (x=720-760): bounds for chapels / dead zone / nave
        Wall(new Rect2(720,  40, 40, 520));   // y=40-560 (above Cappella Sin top)
        Wall(new Rect2(720, 560, 40,  90));   // y=560-650 (above East door, chamfer 30px)
        Wall(new Rect2(720,1030, 40, 130));   // y=1030-1160 (below East door, chamfer 30px)
        Wall(new Rect2(720,1160, 40, 520));   // y=1160-1680 (below Cappella Sin)
        // Right column (x=1160-1200)
        Wall(new Rect2(1160,  40, 40, 520));
        Wall(new Rect2(1160, 560, 40,  90));  // chamfer 30px
        Wall(new Rect2(1160,1030, 40, 130));  // chamfer 30px
        Wall(new Rect2(1160,1160, 40, 520));
        // Cappella Sin top/bottom caps
        Wall(new Rect2(40,  520, 680, 40));   // above Cappella Sin
        Wall(new Rect2(40, 1160, 680, 40));   // below Cappella Sin
        // Cappella Des top/bottom caps
        Wall(new Rect2(1200, 520, 680, 40));
        Wall(new Rect2(1200,1160, 680, 40));

        LightPool(new Vector2(960f,  860f), 160f, tint);
        LightPool(new Vector2(380f,  860f), 130f, tint);
        LightPool(new Vector2(1540f, 860f), 130f, tint);
    }

    // ── METROPOLITANA SOMMERSA (Subway theme) ─────────────────────────────────
    // Banchina (full-width platform, center) + Tunnel N. (top) + 3 rooms (bottom)
    private void DrawSubwayMap()
    {
        var flPlat   = new Color(0.07f, 0.08f, 0.11f);  // platform concrete
        var flTunnel = new Color(0.04f, 0.05f, 0.08f);  // dark tunnel
        var flSub    = new Color(0.06f, 0.06f, 0.09f);  // lower rooms
        var tileC    = new Color(0.12f, 0.13f, 0.18f);  // old tile accent
        var tint     = new Color(0.15f, 0.40f, 0.90f, 0.07f);
        var waterC   = new Color(0.02f, 0.06f, 0.14f, 0.90f);  // flooded area accent

        // Layout rects
        var banchina = new Rect2(40f,   600f, 1840f, 520f);   // center platform
        var tunnelN  = new Rect2(40f,    40f, 1840f, 520f);   // top tunnel
        var deposito = new Rect2(40f,  1160f,  560f, 520f);   // bottom-left
        var salaCtrl = new Rect2(640f, 1160f,  560f, 520f);   // bottom-center
        var galleria = new Rect2(1240f,1160f,  640f, 520f);   // bottom-right

        // Floors
        Rect(banchina, flPlat);   Grid(banchina, 56); CornerShadow(banchina);
        Rect(tunnelN,  flTunnel); Grid(tunnelN,  48); CornerShadow(tunnelN);
        Rect(deposito, flSub);    Grid(deposito, 44); CornerShadow(deposito);
        Rect(salaCtrl, flSub);    Grid(salaCtrl, 44); CornerShadow(salaCtrl);
        Rect(galleria, flSub);    Grid(galleria, 44); CornerShadow(galleria);

        // pozzanghere sulla banchina (sezioni allagate)
        Rect(new Rect2(160f, 640f,  240f, 80f), waterC, 1);
        Rect(new Rect2(1520f,920f,  200f, 60f), waterC, 1);
        Rect(new Rect2(800f, 680f,  180f, 50f), waterC, 1);

        // striscia piastrelle decorativa bordi banchina
        Rect(new Rect2(40f,  600f, 1840f, 8f), tileC, 1);
        Rect(new Rect2(40f, 1112f, 1840f, 8f), tileC, 1);

        // ── Banchina props (platform) ──────────────────────────────────────────
        // panchine
        Rect(new Rect2(100f,  650f, 180f, 36f), new Color(0.22f,0.22f,0.28f), 2);
        Rect(new Rect2(100f, 1020f, 180f, 36f), new Color(0.22f,0.22f,0.28f), 2);
        Rect(new Rect2(1640f, 650f, 180f, 36f), new Color(0.22f,0.22f,0.28f), 2);
        Rect(new Rect2(1640f,1020f, 180f, 36f), new Color(0.22f,0.22f,0.28f), 2);
        // tornelli
        Rect(new Rect2(700f, 610f, 40f, 56f), new Color(0.28f,0.35f,0.50f), 2);
        Rect(new Rect2(780f, 610f, 40f, 56f), new Color(0.28f,0.35f,0.50f), 2);
        Rect(new Rect2(1100f,610f, 40f, 56f), new Color(0.28f,0.35f,0.50f), 2);
        Rect(new Rect2(1180f,610f, 40f, 56f), new Color(0.28f,0.35f,0.50f), 2);
        // rottami chiosco — props solidi, 120px dai muri
        Crate(new Vector2(960f, 800f));
        Rubble(new Vector2(500f, 800f)); Rubble(new Vector2(1400f, 900f));
        FireBarrel(new Vector2(280f,  860f)); LightPool(new Vector2(280f,  860f), 90f, new Color(1f,0.6f,0.1f,0.12f));
        FireBarrel(new Vector2(1640f, 860f)); LightPool(new Vector2(1640f, 860f), 90f, new Color(1f,0.6f,0.1f,0.12f));
        Barricade(new Vector2(960f, 780f));
        Pipes(new Vector2(40f,600f),  new Vector2(40f, 1120f));
        Pipes(new Vector2(1880f,600f),new Vector2(1880f,1120f));
        WallSign(new Vector2(900f, 610f),  "BANCHINA",   new Color(0.30f,0.60f,1.00f,0.80f));
        WallCracks(new Vector2(200f, 620f), true); WallCracks(new Vector2(1700f, 620f), true);
        Crate(new Vector2(700f, 800f)); Crate(new Vector2(1200f, 800f));

        // ── Tunnel Nord props ──────────────────────────────────────────────────
        Pipes(new Vector2(40f,44f),   new Vector2(1876f,44f));
        Pipes(new Vector2(40f,280f),  new Vector2(1876f,280f));
        for (float tx = 120f; tx < 1800f; tx += 320f)
        {
            // Tunnel support pillars (visivi)
            Rect(new Rect2(tx, 80f, 30f, 420f), new Color(0.15f,0.15f,0.20f), 2);
            LightPool(new Vector2(tx+15f, 300f), 120f, tint);
        }
        ToxicBarrel(new Vector2(300f, 200f)); ToxicBarrel(new Vector2(1600f, 200f)); // clearance 246/266px left/right ✓, 142px top ✓
        Rubble(new Vector2(700f, 140f)); Rubble(new Vector2(1200f, 400f));
        Car(new Rect2(800f, 160f, 140f, 58f)); // clearance 120px top ✓, 760px left ✓, 940px right ✓
        Crate(new Vector2(1000f, 185f)); Crate(new Vector2(1040f, 185f)); // clearance 127px top ✓
        Barricade(new Vector2(500f, 320f)); Barricade(new Vector2(1380f, 420f));
        WallLabel(new Vector2(100f, 52f), "TUNNEL NORD", new Color(0.20f,0.45f,0.80f,0.55f));
        WallCracks(new Vector2(600f, 44f), true); WallCracks(new Vector2(1300f, 44f), true);
        ToxicBarrel(new Vector2(600f, 300f)); ToxicBarrel(new Vector2(1300f, 300f));

        // ── Deposito props ─────────────────────────────────────────────────────
        Locker(new Vector2(280f, 1500f));    // clearance 228px left ✓, 308px right ✓, 154px bottom ✓
        Crate(new Vector2(420f, 1420f));     // clearance 362px left ✓, 162px right ✓, 242px top/bottom ✓
        ToxicBarrel(new Vector2(180f, 1420f)); // clearance 126px left ✓, 406px right ✓
        WallLabel(new Vector2(80f, 1168f), "DEPOSITO", new Color(0.45f,0.30f,0.15f,0.60f));

        // ── Sala Controllo props ───────────────────────────────────────────────
        Computer(new Rect2(700f, 1192f, 80f,  30f));
        Computer(new Rect2(800f, 1192f, 80f,  30f));
        LabTable(new Rect2(780f, 1480f, 160f, 50f));  // clearance 140px left ✓, 320px top ✓, 150px bottom ✓
        Locker(new Vector2(1060f, 1420f));             // clearance 128px right ✓, 260px top ✓, 246px bottom ✓
        FireBarrel(new Vector2(960f, 1460f)); LightPool(new Vector2(960f, 1460f), 80f, new Color(0.2f,0.9f,0.4f,0.12f));
        WallLabel(new Vector2(680f,1168f), "SALA CTRL.", new Color(0.20f,0.55f,0.30f,0.60f));

        // ── Galleria props — 120px dai muri ─────────────────────────────────────
        // carcasse vagone (visivi)
        Rect(new Rect2(1280f,1220f, 240f, 80f), new Color(0.18f,0.10f,0.22f), 2);
        Rect(new Rect2(1560f,1220f, 240f, 80f), new Color(0.18f,0.10f,0.22f), 2);
        Rubble(new Vector2(1380f,1380f)); Rubble(new Vector2(1700f,1480f));
        ToxicBarrel(new Vector2(1400f, 1420f)); // clearance 146px left ✓, 466px right ✓, 242px top/bottom ✓
        FireBarrel(new Vector2(1720f, 1400f));  // clearance 146px right ✓, 222px top ✓, 264px bottom ✓
        Crate(new Vector2(1580f, 1520f));       // clearance 322px left ✓, 282px right ✓, 142px bottom ✓
        LightPool(new Vector2(1800f,1400f), 80f, new Color(0.9f,0.4f,0.1f,0.12f));
        Barricade(new Vector2(1560f,1400f));
        WallLabel(new Vector2(1280f,1168f), "GALLERIA", new Color(0.55f,0.20f,0.55f,0.60f));
        Pipes(new Vector2(1240f,1160f), new Vector2(1880f,1160f));

        // ── Illuminazione ambientale ────────────────────────────────────────
        LightPool(new Vector2(960f,  860f), 200f, tint);
        LightPool(new Vector2(300f,  860f), 130f, tint);
        LightPool(new Vector2(1620f, 860f), 130f, tint);
        LightPool(new Vector2(960f,  300f), 160f, tint);
        LightPool(new Vector2(300f,  1420f), 100f, tint);
        LightPool(new Vector2(960f,  1420f), 100f, tint);
        LightPool(new Vector2(1560f, 1420f), 100f, tint);

        AddBlood(banchina,5); AddBlood(tunnelN,5);
        AddBlood(deposito,3); AddBlood(salaCtrl,3); AddBlood(galleria,3);

        // ── Walls ─────────────────────────────────────────────────────────────
        Wall(new Rect2(0f,    0f,    1920f,  40f));   // top
        Wall(new Rect2(0f,   1680f,  1920f,  40f));   // bottom
        Wall(new Rect2(0f,    40f,    40f,  1640f));  // left
        Wall(new Rect2(1880f, 40f,    40f,  1640f));  // right

        // NOTA: y=560-600 e y=1120-1160 sono coperti dalle porte.
        // NON mettere Wall() lì — il BuildBlocker() della porta gestisce quei physics slot
        // e li rimuove quando viene aperta. Un Wall() nello stesso rect lascerebbe
        // un body fisico invisibile dopo l'apertura.

        // divisori verticali tra stanze basse — nessuna porta qui, posso mettere muri
        Wall(new Rect2(600f,  1160f,  40f,   520f));  // between Deposito & Sala Ctrl
        Wall(new Rect2(1200f, 1160f,  40f,   520f));  // between Sala Ctrl & Galleria
    }

    // ── Core helpers ─────────────────────────────────────────────────────────

    private void Rect(Rect2 r, Color c, int z = 0)
    {
        var rect = new ColorRect { Color = c, Size = r.Size, ZIndex = z };
        rect.Position = r.Position;
        AddChild(rect);
    }

    private void Wall(Rect2 r)
    {
        Rect(r, WallFill, 1);
        // linee mattoni orizzontali dentro il muro
        float bStep = 14f;
        for (float y = r.Position.Y + bStep; y < r.End.Y - 1f; y += bStep)
        {
            var ln = new ColorRect { Color = BrickLine, Size = new Vector2(r.Size.X, 1f), ZIndex = 2 };
            ln.Position = new Vector2(r.Position.X, y);
            AddChild(ln);
        }
        // bordo superiore luminoso
        var edge = new ColorRect { Color = WallTop, Size = new Vector2(r.Size.X, 3f), ZIndex = 2 };
        edge.Position = r.Position;
        AddChild(edge);
        // fisica
        var body = new StaticBody2D { CollisionLayer = 8, CollisionMask = 0 };
        body.Position = r.GetCenter();
        body.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = r.Size } });
        AddChild(body);
    }

    private void Blocker(Rect2 r, Color fill, int z = 2)
    {
        Rect(r, fill, z);
        var body = new StaticBody2D { CollisionLayer = 8, CollisionMask = 0 };
        body.Position = r.GetCenter();
        body.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = r.Size } });
        AddChild(body);
    }

    private void Grid(Rect2 room, float step)
    {
        for (float x = room.Position.X + step; x < room.End.X - 1; x += step)
        {
            var line = new ColorRect { Color = GridColor, Size = new Vector2(1, room.Size.Y), ZIndex = 0 };
            line.Position = new Vector2(x, room.Position.Y);
            AddChild(line);
        }
        for (float y = room.Position.Y + step; y < room.End.Y - 1; y += step)
        {
            var line = new ColorRect { Color = GridColor, Size = new Vector2(room.Size.X, 1), ZIndex = 0 };
            line.Position = new Vector2(room.Position.X, y);
            AddChild(line);
        }
    }

    // vignetta: ombre scure negli angoli per dare profondità
    private void CornerShadow(Rect2 room)
    {
        float depth = 80f;
        var c = new Color(0f, 0f, 0f, 0.28f);
        Rect(new Rect2(room.Position, new Vector2(depth, room.Size.Y)), c, 0);
        Rect(new Rect2(room.End.X - depth, room.Position.Y, depth, room.Size.Y), c, 0);
        Rect(new Rect2(room.Position, new Vector2(room.Size.X, depth)), c, 0);
        Rect(new Rect2(room.Position.X, room.End.Y - depth, room.Size.X, depth), c, 0);
    }

    // finta pozza di luce con cerchi sovrapposti semitrasparenti
    private void LightPool(Vector2 pos, float radius, Color tint)
    {
        for (int i = 4; i >= 1; i--)
        {
            float r = radius * i / 4f;
            float a = tint.A * (5f - i) * 0.4f;
            var poly = new Polygon2D { Color = new Color(tint.R, tint.G, tint.B, a), ZIndex = 0 };
            const int Pts = 28;
            var polygon = new Vector2[Pts];
            for (int j = 0; j < Pts; j++)
            {
                float angle = j * Mathf.Tau / Pts;
                polygon[j] = pos + new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
            }
            poly.Polygon = polygon;
            AddChild(poly);
        }
    }

    // linea orizzontale o verticale sul pavimento (segnaletiche, righe sicurezza)
    private void FloorStripe(Vector2 a, Vector2 b, Color c)
    {
        float w = a.Y == b.Y ? Mathf.Abs(b.X - a.X) : 4f;
        float h = a.X == b.X ? Mathf.Abs(b.Y - a.Y) : 4f;
        var ln = new ColorRect
        {
            Color = c,
            Size  = new Vector2(w, h),
            ZIndex = 0
        };
        ln.Position = new Vector2(Mathf.Min(a.X, b.X), Mathf.Min(a.Y, b.Y));
        AddChild(ln);
    }

    // tracce di pneumatico: due archi paralleli sottili
    private void TireTracks(Vector2 from, Vector2 to)
    {
        var c = new Color(0.07f, 0.07f, 0.07f, 0.40f);
        Vector2 d = (to - from).Normalized();
        Vector2 perp = new Vector2(-d.Y, d.X) * 8f;
        for (int lane = -1; lane <= 1; lane += 2)
        {
            var poly = new Polygon2D { Color = c, ZIndex = 0 };
            Vector2 off = perp * lane;
            float len   = (to - from).Length();
            poly.Polygon = new[]
            {
                from + off - d * 4f,
                from + off + d * 4f,
                to   + off + d * 4f,
                to   + off - d * 4f,
            };
            AddChild(poly);
        }
    }

    // pozzanghera (ellisse)
    private void Puddle(Vector2 pos, float rx, float ry)
    {
        var poly = new Polygon2D { Color = new Color(0.12f, 0.18f, 0.22f, 0.35f), ZIndex = 0 };
        const int Pts = 22;
        var verts = new Vector2[Pts];
        for (int i = 0; i < Pts; i++)
        {
            float a = i * Mathf.Tau / Pts;
            verts[i] = pos + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }
        poly.Polygon = verts;
        AddChild(poly);
        // riflesso lucido
        var sheen = new Polygon2D { Color = new Color(0.35f, 0.50f, 0.65f, 0.20f), ZIndex = 0 };
        sheen.Polygon = new[]
        {
            pos + new Vector2(-rx * 0.3f, -ry * 0.1f),
            pos + new Vector2( rx * 0.2f, -ry * 0.35f),
            pos + new Vector2( rx * 0.3f,  ry * 0.05f),
        };
        AddChild(sheen);
    }

    // crepe sui muri (solo visive)
    private void WallCracks(Vector2 origin, bool horizontal)
    {
        var c = new Color(0.08f, 0.08f, 0.10f, 0.55f);
        for (int i = 0; i < _rng.RandiRange(2, 4); i++)
        {
            float len = _rng.RandfRange(14f, 38f);
            float off = _rng.RandfRange(-12f, 12f);
            Vector2 p  = horizontal
                ? new Vector2(origin.X + off, origin.Y + 6f)
                : new Vector2(origin.X + 6f, origin.Y + off);
            Vector2 dir = horizontal
                ? new Vector2(_rng.RandfRange(0.3f, 1f), _rng.RandfRange(-0.5f, 0.5f)).Normalized()
                : new Vector2(_rng.RandfRange(-0.5f, 0.5f), _rng.RandfRange(0.3f, 1f)).Normalized();
            var ln = new ColorRect { Color = c, Size = new Vector2(Mathf.Max(1f, len * Mathf.Abs(dir.X)), Mathf.Max(1f, len * Mathf.Abs(dir.Y))), ZIndex = 2 };
            ln.Position = p;
            AddChild(ln);
        }
    }

    // etichetta testo su muro/pavimento
    private void WallLabel(Vector2 pos, string text, Color c)
    {
        // aggiungo direttamente un Label node
        var lbl = new Label
        {
            Text = text,
            ZIndex = 2,
        };
        lbl.AddThemeFontSizeOverride("font_size", 13);
        lbl.AddThemeColorOverride("font_color", c);
        lbl.Position = pos;
        AddChild(lbl);
    }

    // cartello/striscia colorata su muro
    private void WallSign(Vector2 pos, string text, Color c)
    {
        float w = text.Length * 8f + 20f;
        Rect(new Rect2(pos.X - w * 0.5f, pos.Y - 2f, w, 14f), new Color(c.R, c.G, c.B, 0.18f), 3);
        Rect(new Rect2(pos.X - w * 0.5f, pos.Y - 2f, w, 2f),  new Color(c.R, c.G, c.B, 0.60f), 4);
        var lbl = new Label { Text = text, ZIndex = 4 };
        lbl.AddThemeFontSizeOverride("font_size", 11);
        lbl.AddThemeColorOverride("font_color", new Color(c.R, c.G, c.B, c.A * 0.9f));
        lbl.Position = new Vector2(pos.X - w * 0.5f + 4f, pos.Y - 1f);
        AddChild(lbl);
    }

    private void AddBlood(Rect2 room, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float cx     = room.Position.X + _rng.RandfRange(60, room.Size.X - 60);
            float cy     = room.Position.Y + _rng.RandfRange(60, room.Size.Y - 60);
            float radius = _rng.RandfRange(10, 44);
            float alpha  = _rng.RandfRange(0.22f, 0.52f);

            var blob    = new Polygon2D { Color = new Color(0.32f, 0f, 0f, alpha), ZIndex = 0 };
            int pts     = _rng.RandiRange(6, 11);
            var polygon = new Vector2[pts];
            for (int j = 0; j < pts; j++)
            {
                float angle = j * Mathf.Tau / pts;
                float r     = radius * _rng.RandfRange(0.6f, 1.4f);
                polygon[j]  = new Vector2(cx + r * Mathf.Cos(angle), cy + r * Mathf.Sin(angle));
            }
            blob.Polygon = polygon;
            AddChild(blob);

            // gocce satellite
            for (int s = 0; s < _rng.RandiRange(1, 4); s++)
            {
                float sx = cx + _rng.RandfRange(-55, 55);
                float sy = cy + _rng.RandfRange(-55, 55);
                float sr = radius * _rng.RandfRange(0.15f, 0.45f);
                var dot  = new Polygon2D
                {
                    Color   = new Color(0.28f, 0f, 0f, alpha * 0.7f),
                    ZIndex  = 0,
                    Polygon = new[] {
                        new Vector2(sx, sy-sr), new Vector2(sx+sr, sy),
                        new Vector2(sx, sy+sr), new Vector2(sx-sr, sy)
                    }
                };
                AddChild(dot);
            }

            // strisciata occasionale
            if (_rng.Randf() < 0.35f)
            {
                float ang = _rng.RandfRange(0f, Mathf.Tau);
                float len = _rng.RandfRange(40f, 100f);
                float sw  = _rng.RandfRange(3f, 7f);
                var streak = new Polygon2D { Color = new Color(0.28f, 0f, 0f, alpha * 0.6f), ZIndex = 0 };
                Vector2 dir = new(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 perp = new(-dir.Y * sw * 0.5f, dir.X * sw * 0.5f);
                streak.Polygon = new[]
                {
                    new Vector2(cx, cy) + perp,
                    new Vector2(cx, cy) - perp,
                    new Vector2(cx + dir.X * len, cy + dir.Y * len),
                };
                AddChild(streak);
            }
        }
    }

    // ── Prop helpers ──────────────────────────────────────────────────────────

    private void Car(Rect2 r, bool solid = true)
    {
        if (solid) Blocker(r, new Color(0.16f, 0.14f, 0.11f));
        else        Rect(r,   new Color(0.16f, 0.14f, 0.11f), 2);
        // ruggine/bruciatura
        Rect(new Rect2(r.Position + new Vector2(4f, 4f), r.Size - new Vector2(8f, 8f)),
             new Color(0.28f, 0.12f, 0.04f, 0.55f), 3);
        // parabrezza
        Rect(new Rect2(r.Position.X + 12f, r.Position.Y + 7f, r.Size.X * 0.40f, r.Size.Y - 14f),
             new Color(0.10f, 0.15f, 0.17f, 0.90f), 3);
        // lunotto
        Rect(new Rect2(r.End.X - 12f - r.Size.X * 0.22f, r.Position.Y + 7f, r.Size.X * 0.22f, r.Size.Y - 14f),
             new Color(0.10f, 0.14f, 0.15f, 0.85f), 3);
        // riflesso tetto
        Rect(new Rect2(r.Position, new Vector2(r.Size.X, 3f)), new Color(0.45f, 0.40f, 0.34f, 0.50f), 4);
        // ruote
        var wheelC = new Color(0.08f, 0.08f, 0.08f, 0.9f);
        Rect(new Rect2(r.Position.X + 6f,         r.End.Y - 3f, 20f, 5f), wheelC, 4);
        Rect(new Rect2(r.End.X - 26f,             r.End.Y - 3f, 20f, 5f), wheelC, 4);
    }

    private void FireBarrel(Vector2 pos, bool solid = true)
    {
        var _fbr = new Rect2(pos.X - 14f, pos.Y - 18f, 28f, 34f);
        if (solid) Blocker(_fbr, new Color(0.25f, 0.18f, 0.12f));
        else        Rect(_fbr,   new Color(0.25f, 0.18f, 0.12f), 2);
        // fasce barile
        Rect(new Rect2(pos.X - 14f, pos.Y - 10f, 28f, 3f), new Color(0.40f, 0.34f, 0.28f, 0.60f), 3);
        Rect(new Rect2(pos.X - 14f, pos.Y + 4f,  28f, 3f), new Color(0.40f, 0.34f, 0.28f, 0.60f), 3);
        // strati fiamma
        Rect(new Rect2(pos.X - 16f, pos.Y - 32f, 32f, 28f), new Color(0.85f, 0.32f, 0.04f, 0.55f), 3);
        Rect(new Rect2(pos.X - 10f, pos.Y - 38f, 20f, 20f), new Color(1.00f, 0.68f, 0.14f, 0.62f), 4);
        Rect(new Rect2(pos.X -  6f, pos.Y - 44f, 12f, 14f), new Color(1.00f, 0.92f, 0.58f, 0.55f), 5);
        // bruciatura pavimento
        Rect(new Rect2(pos.X - 22f, pos.Y + 6f,  44f, 26f), new Color(0.80f, 0.28f, 0.02f, 0.18f), 1);
        Rect(new Rect2(pos.X - 8f,  pos.Y - 6f,  16f, 10f), new Color(0.70f, 0.70f, 0.30f, 0.12f), 1);
        // luce fuoco dinamica
        AddPointLight(pos + new Vector2(0f, -20f), new Color(1.0f, 0.55f, 0.08f), 2.2f, 1.2f);
    }

    private void Barricade(Vector2 center)
    {
        var wood = new Color(0.38f, 0.26f, 0.13f);
        var woodDark = new Color(0.28f, 0.18f, 0.08f);
        for (int i = 0; i < 3; i++)
        {
            Rect(new Rect2(center.X - 36f, center.Y - 8f + i * 12f, 72f, 9f), wood, 2);
            Rect(new Rect2(center.X - 36f, center.Y - 8f + i * 12f, 72f, 2f), woodDark, 3);
        }
        // chiodi + supporti
        Rect(new Rect2(center.X - 24f, center.Y - 8f, 5f, 40f), new Color(0.55f, 0.55f, 0.58f, 0.75f), 3);
        Rect(new Rect2(center.X + 19f, center.Y - 8f, 5f, 40f), new Color(0.55f, 0.55f, 0.58f, 0.75f), 3);
    }

    private void Crate(Vector2 pos, bool solid = true)
    {
        var _cr = new Rect2(pos.X - 18f, pos.Y - 18f, 36f, 36f);
        if (solid) Blocker(_cr, new Color(0.32f, 0.22f, 0.10f));
        else        Rect(_cr,   new Color(0.32f, 0.22f, 0.10f), 2);
        // listelli
        for (int i = 0; i < 3; i++)
            Rect(new Rect2(pos.X - 18f, pos.Y - 14f + i * 10f, 36f, 2f), new Color(0.20f, 0.13f, 0.06f, 0.75f), 3);
        // giunti angolari
        Rect(new Rect2(pos.X - 18f, pos.Y - 18f, 5f, 36f), new Color(0.22f, 0.14f, 0.07f, 0.6f), 3);
        Rect(new Rect2(pos.X + 13f,  pos.Y - 18f, 5f, 36f), new Color(0.22f, 0.14f, 0.07f, 0.6f), 3);
        // riflesso superiore
        Rect(new Rect2(pos.X - 18f, pos.Y - 18f, 36f, 3f), new Color(0.50f, 0.35f, 0.18f, 0.45f), 4);
    }

    private void Rubble(Vector2 pos)
    {
        float[] sizes = { 14f, 10f, 8f, 6f, 5f };
        float[] offX  = { 0f, 14f, -10f, 20f, -5f };
        float[] offY  = { 0f, 6f,  12f,  -4f, -8f };
        for (int i = 0; i < sizes.Length; i++)
        {
            float s = sizes[i];
            var rub = new Polygon2D { Color = new Color(0.20f, 0.20f, 0.22f, 0.80f), ZIndex = 2 };
            float px = pos.X + offX[i], py = pos.Y + offY[i];
            rub.Polygon = new[]
            {
                new Vector2(px, py - s * 0.6f),
                new Vector2(px + s, py),
                new Vector2(px + s * 0.6f, py + s * 0.5f),
                new Vector2(px - s * 0.3f, py + s * 0.4f),
                new Vector2(px - s, py - s * 0.2f),
            };
            AddChild(rub);
        }
    }

    private void LampPost(Vector2 base_)
    {
        // palo
        Rect(new Rect2(base_.X - 3f, base_.Y, 6f, 36f), new Color(0.35f, 0.35f, 0.38f, 0.85f), 3);
        // Arm
        Rect(new Rect2(base_.X - 3f, base_.Y + 8f, 20f, 4f), new Color(0.30f, 0.30f, 0.33f, 0.85f), 3);
        // testa lampione
        Rect(new Rect2(base_.X + 14f, base_.Y + 4f, 14f, 12f), new Color(0.65f, 0.62f, 0.40f, 0.80f), 4);
        // alone caldo sul muro
        Rect(new Rect2(base_.X, base_.Y + 8f, 28f, 6f), new Color(0.80f, 0.75f, 0.45f, 0.18f), 2);
        // luce lampione dinamica
        AddPointLight(base_ + new Vector2(21f, 10f), new Color(0.90f, 0.88f, 0.65f), 2.8f, 0.9f);
    }

    private void LabTable(Rect2 r, bool solid = true)
    {
        if (solid) Blocker(r, new Color(0.18f, 0.22f, 0.20f));
        else        Rect(r,   new Color(0.18f, 0.22f, 0.20f), 2);
        Rect(new Rect2(r.Position + new Vector2(3f, 3f), r.Size - new Vector2(6f, 6f)),
             new Color(0.26f, 0.32f, 0.28f, 0.85f), 3);
        Rect(new Rect2(r.Position, new Vector2(r.Size.X, 3f)), new Color(0.38f, 0.68f, 0.42f, 0.38f), 4);
        // gambe tavolo agli angoli
        Rect(new Rect2(r.Position.X + 2f, r.End.Y - 6f, 5f, 6f), new Color(0.15f, 0.18f, 0.16f, 0.85f), 3);
        Rect(new Rect2(r.End.X - 7f,       r.End.Y - 6f, 5f, 6f), new Color(0.15f, 0.18f, 0.16f, 0.85f), 3);
    }

    private void Computer(Rect2 r)
    {
        // base monitor
        Rect(r, new Color(0.14f, 0.18f, 0.16f, 0.90f), 4);
        // bagliore schermo (spento/rotto)
        Rect(new Rect2(r.Position + new Vector2(3f, 3f), r.Size - new Vector2(6f, 8f)),
             new Color(0.05f, 0.35f, 0.20f, 0.60f), 5);
        // scanline sullo schermo
        Rect(new Rect2(r.Position.X + 3f, r.Position.Y + r.Size.Y * 0.4f, r.Size.X - 6f, 2f),
             new Color(0.10f, 0.55f, 0.30f, 0.45f), 6);
    }

    private void ToxicBarrel(Vector2 pos, bool solid = true)
    {
        var _tbr = new Rect2(pos.X - 14f, pos.Y - 18f, 28f, 34f);
        if (solid) Blocker(_tbr, new Color(0.18f, 0.26f, 0.12f));
        else        Rect(_tbr,   new Color(0.18f, 0.26f, 0.12f), 2);
        // striscia pericolo
        Rect(new Rect2(pos.X - 14f, pos.Y - 4f, 28f, 7f), new Color(0.50f, 0.90f, 0.15f, 0.55f), 3);
        // gocciolamento liquido
        Rect(new Rect2(pos.X - 2f,  pos.Y + 14f, 4f, 8f), new Color(0.40f, 0.85f, 0.10f, 0.50f), 4);
        // alone pavimento
        Rect(new Rect2(pos.X - 18f, pos.Y + 10f, 36f, 18f), new Color(0.28f, 0.78f, 0.05f, 0.14f), 1);
    }

    private void BrokenEquipment(Rect2 r, bool solid = true)
    {
        if (solid) Blocker(r, new Color(0.20f, 0.20f, 0.24f));
        else        Rect(r,   new Color(0.20f, 0.20f, 0.24f), 2);
        Rect(new Rect2(r.Position + new Vector2(4f, 4f), new Vector2(r.Size.X - 8f, 8f)),
             new Color(0.50f, 0.50f, 0.56f, 0.55f), 3);
        // bagliore scintilla
        Rect(new Rect2(r.Position.X + r.Size.X * 0.65f - 6f, r.Position.Y - 8f, 12f, 12f),
             new Color(1f, 0.92f, 0.20f, 0.50f), 4);
        Rect(new Rect2(r.Position.X + r.Size.X * 0.65f - 2f, r.Position.Y - 14f, 4f, 8f),
             new Color(1f, 0.78f, 0.10f, 0.40f), 5);
    }

    // varianti solo visive (senza collisione) — per props troppo vicini ai muri
    private void CrateDecor(Vector2 pos)
    {
        Rect(new Rect2(pos.X - 18f, pos.Y - 18f, 36f, 36f), new Color(0.32f, 0.22f, 0.10f), 2);
        for (int i = 0; i < 3; i++)
            Rect(new Rect2(pos.X - 18f, pos.Y - 14f + i * 10f, 36f, 2f), new Color(0.20f, 0.13f, 0.06f, 0.75f), 3);
        Rect(new Rect2(pos.X - 18f, pos.Y - 18f, 5f, 36f), new Color(0.22f, 0.14f, 0.07f, 0.6f), 3);
        Rect(new Rect2(pos.X + 13f, pos.Y - 18f, 5f, 36f), new Color(0.22f, 0.14f, 0.07f, 0.6f), 3);
        Rect(new Rect2(pos.X - 18f, pos.Y - 18f, 36f, 3f), new Color(0.50f, 0.35f, 0.18f, 0.45f), 4);
    }

    private void BrokenEquipmentDecor(Rect2 r)
    {
        Rect(r, new Color(0.20f, 0.20f, 0.24f), 2);
        Rect(new Rect2(r.Position + new Vector2(4f, 4f), new Vector2(r.Size.X - 8f, 8f)),
             new Color(0.50f, 0.50f, 0.56f, 0.55f), 3);
        Rect(new Rect2(r.Position.X + r.Size.X * 0.65f - 6f, r.Position.Y - 8f, 12f, 12f),
             new Color(1f, 0.92f, 0.20f, 0.50f), 4);
        Rect(new Rect2(r.Position.X + r.Size.X * 0.65f - 2f, r.Position.Y - 14f, 4f, 8f),
             new Color(1f, 0.78f, 0.10f, 0.40f), 5);
    }

    private void Locker(Vector2 pos, bool solid = true)
    {
        var _lkr = new Rect2(pos.X - 12f, pos.Y - 28f, 24f, 46f);
        if (solid) Blocker(_lkr, new Color(0.18f, 0.22f, 0.24f));
        else        Rect(_lkr,   new Color(0.18f, 0.22f, 0.24f), 2);
        Rect(new Rect2(pos.X - 10f, pos.Y - 26f, 20f, 42f), new Color(0.22f, 0.26f, 0.28f, 0.85f), 3);
        for (int i = 0; i < 3; i++)
            Rect(new Rect2(pos.X - 8f, pos.Y - 18f + i * 10f, 16f, 2f), new Color(0.12f, 0.14f, 0.17f, 0.75f), 4);
        Rect(new Rect2(pos.X + 5f, pos.Y - 5f, 3f, 8f), new Color(0.42f, 0.44f, 0.46f, 0.80f), 4);
        Rect(new Rect2(pos.X - 12f, pos.Y - 28f, 24f, 2.5f), new Color(0.32f, 0.38f, 0.40f, 0.60f), 4);
    }

    private void Sandbags(Vector2 center)
    {
        var sand = new Color(0.44f, 0.36f, 0.20f);
        var dark = new Color(0.30f, 0.24f, 0.12f);
        // fila sotto (3 sacchi)
        for (int i = 0; i < 3; i++)
        {
            float x = center.X - 33f + i * 22f;
            Rect(new Rect2(x, center.Y - 4f, 20f, 12f), sand, 2);
            Rect(new Rect2(x, center.Y - 4f, 20f, 3f), dark, 3);
        }
        // fila sopra (2 sacchi, sfalsati)
        for (int i = 0; i < 2; i++)
        {
            float x = center.X - 22f + i * 22f;
            Rect(new Rect2(x, center.Y - 16f, 20f, 12f), sand, 2);
            Rect(new Rect2(x, center.Y - 16f, 20f, 3f), dark, 3);
        }
    }

    private void Pipes(Vector2 start, Vector2 end)
    {
        bool horiz = Mathf.Abs(end.Y - start.Y) < 1f;
        float w  = horiz ? Mathf.Abs(end.X - start.X) : 8f;
        float h  = horiz ? 8f : Mathf.Abs(end.Y - start.Y);
        var  pos = new Vector2(Mathf.Min(start.X, end.X), Mathf.Min(start.Y, end.Y));
        Rect(new Rect2(pos, new Vector2(w, h)), new Color(0.28f, 0.35f, 0.30f, 0.75f), 3);
        Rect(new Rect2(pos, new Vector2(w, 2f)), new Color(0.45f, 0.52f, 0.48f, 0.55f), 4);
        // bulloni ogni 40px
        float step = 40f;
        for (float d = step; d < (horiz ? w : h) - step * 0.5f; d += step)
        {
            var bpos = horiz
                ? new Rect2(pos.X + d - 3f, pos.Y - 1f, 6f, 10f)
                : new Rect2(pos.X - 1f, pos.Y + d - 3f, 10f, 6f);
            Rect(bpos, new Color(0.40f, 0.48f, 0.43f, 0.80f), 4);
        }
    }

    // ── Theme helpers ─────────────────────────────────────────────────────────

    private Color[] GetFloorColors() => CurrentTheme switch
    {
        MapTheme.Hospital => new[] {   // Ospedale Abbandonato
            new Color(0.13f, 0.13f, 0.15f),  // Ingresso: pale tile
            new Color(0.11f, 0.11f, 0.14f),  // Reparto Est: gray ward
            new Color(0.12f, 0.13f, 0.16f),  // Radiologia: cool blue-gray
            new Color(0.10f, 0.10f, 0.12f),  // Chirurgia: dark surgical
            new Color(0.08f, 0.06f, 0.10f),  // Morgue: dark purple-gray
        },
        MapTheme.Factory => new[] {    // Fabbrica in Rovina
            new Color(0.09f, 0.08f, 0.07f),  // Capannone: dark concrete
            new Color(0.08f, 0.07f, 0.06f),  // Magazzino: worn concrete
            new Color(0.10f, 0.07f, 0.05f),  // Forni: scorched
            new Color(0.08f, 0.08f, 0.07f),  // Officina: metal floor
            new Color(0.07f, 0.07f, 0.06f),  // Deposito: dark storage
        },
        MapTheme.Church => new[] {     // Chiesa Gotica
            new Color(0.11f, 0.10f, 0.12f),  // Navata: old stone
            new Color(0.09f, 0.08f, 0.11f),  // Cappella Sin: dark stone
            new Color(0.09f, 0.08f, 0.11f),  // Cappella Des: dark stone
            new Color(0.08f, 0.07f, 0.10f),  // Abside: very dark
            new Color(0.05f, 0.04f, 0.07f),  // Cripta: near-black
        },
        MapTheme.Subway => new[] {     // Metropolitana Sommersa
            new Color(0.09f, 0.09f, 0.11f),  // Banchina: concrete platform
            new Color(0.05f, 0.05f, 0.07f),  // Tunnel N: dark tunnel
            new Color(0.07f, 0.08f, 0.10f),  // Deposito: storage
            new Color(0.08f, 0.09f, 0.11f),  // Sala Ctrl: control room
            new Color(0.05f, 0.06f, 0.08f),  // Galleria: deep gallery
        },
        _ => new[] {  // Sobborgo Distrutto: concrete, asphalt, tile, overgrown, damp
            new Color(0.09f, 0.09f, 0.10f), new Color(0.08f, 0.09f, 0.08f),
            new Color(0.11f, 0.10f, 0.09f), new Color(0.07f, 0.08f, 0.07f),
            new Color(0.06f, 0.07f, 0.08f) },
    };

    private string[] GetRoomNames() => CurrentTheme switch
    {
        MapTheme.Hospital => new[] { "Ingresso",  "Reparto Est", "Radiologia", "Chirurgia",   "Morgue" },
        MapTheme.Factory  => new[] { "Capannone", "Magazzino",   "Forni",      "Officina",    "Deposito" },
        MapTheme.Church   => new[] { "Navata",    "Capp.Sinistra","Capp.Destra","Abside",     "Cripta" },
        MapTheme.Subway   => new[] { "Banchina",  "Tunnel N.",   "Deposito",   "Sala Ctrl.",  "Galleria" },
        _                 => new[] { "Garage",    "Strada",      "Casa",       "Cortile",     "Seminterrato" },
    };

    private Color GetAmbientTint() => CurrentTheme switch
    {
        MapTheme.Hospital => new Color(0.15f, 0.80f, 0.40f, 0.07f),  // sickly green
        MapTheme.Factory  => new Color(0.90f, 0.45f, 0.10f, 0.07f),  // fire orange
        MapTheme.Church   => new Color(0.50f, 0.25f, 0.80f, 0.07f),  // gothic violet
        MapTheme.Subway   => new Color(0.10f, 0.45f, 0.90f, 0.07f),  // cold blue
        _                 => new Color(0.50f, 0.55f, 0.40f, 0.07f),  // suburb: warm grey-green
    };

    // cerchio pieno sul pavimento con Polygon2D
    private void DrawCircleOnFloor(Vector2 center, float radius, Color color)
    {
        var poly = new Polygon2D { Color = color, ZIndex = 1 };
        const int Pts = 48;
        var verts = new Vector2[Pts];
        for (int i = 0; i < Pts; i++)
        {
            float a = i * Mathf.Tau / Pts;
            verts[i] = center + new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
        }
        poly.Polygon = verts;
        AddChild(poly);
    }

    // formazione cristallo stanza PaP (3 punte)
    private void Crystal(Vector2 pos)
    {
        var col  = new Color(0.70f, 0.35f, 1.00f, 0.75f);
        var glow = new Color(0.55f, 0.10f, 0.95f, 0.30f);

        // punte come triangoli
        float[] heights = { 40f, 28f, 22f };
        float[] offX    = {  0f, 14f, -12f };
        float[] widths  = {  8f,  6f,  5f };
        for (int i = 0; i < 3; i++)
        {
            float h = heights[i], w = widths[i];
            float x = pos.X + offX[i];
            var spike = new Polygon2D { Color = col, ZIndex = 2 };
            spike.Polygon = new[]
            {
                new Vector2(x, pos.Y - h),
                new Vector2(x - w, pos.Y),
                new Vector2(x + w, pos.Y),
            };
            AddChild(spike);
            // bordo luminoso
            var hi = new Polygon2D { Color = new Color(0.88f, 0.72f, 1.00f, 0.55f), ZIndex = 3 };
            hi.Polygon = new[]
            {
                new Vector2(x, pos.Y - h),
                new Vector2(x - w, pos.Y),
                new Vector2(x - w * 0.4f, pos.Y),
            };
            AddChild(hi);
        }
        // pozza luminosa sotto
        LightPool(pos, 32f, glow);
    }
}
