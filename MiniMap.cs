using Godot;

// minimappa — mostra stanze, posizione player e stato porte
public partial class MiniMap : Control
{
    // ── Stato stanze sbloccate — serve solo per il tema Bunker ──────────────
    private static bool _room2Unlocked = false;
    private static bool _room3Unlocked = false;
    private static bool _room4Unlocked = false;
    private static bool _room5Unlocked = false;

    public static void OnRoomUnlocked(string doorName)
    {
        if (doorName.Contains("East"))                   _room2Unlocked = true;
        if (doorName.Contains("South"))                  _room3Unlocked = true;
        if (doorName.Contains("Lab"))                    _room4Unlocked = true;
        if (doorName.Contains("R5") || doorName.Contains("Armory")) _room5Unlocked = true;
    }

    // reset — i campi statici sopravvivono al cambio scena
    public static void ResetRoomState()
    {
        _room2Unlocked = false;
        _room3Unlocked = false;
        _room4Unlocked = false;
        _room5Unlocked = false;
    }

    // ── Scale: world 1920 × 1720 → minimap 220 × 198 (1:1 aspect ratio) ─────
    private const float W  = 220f;
    private const float H  = 198f;   // 220 * (1720 / 1920) ≈ 197.9
    private const float Sx = W / 1920f;
    private const float Sy = H / 1720f;

    private Player _player;

    // ── Colors ────────────────────────────────────────────────────────────────
    private static readonly Color BgColor      = new(0.04f, 0.04f, 0.05f, 0.90f);
    private static readonly Color BorderColor  = new(0.38f, 0.38f, 0.44f, 1f);
    private static readonly Color LockedColor  = new(0.06f, 0.06f, 0.08f, 1f);
    private static readonly Color WallColor    = new(0.24f, 0.24f, 0.28f, 1f);
    private static readonly Color PlayerColor  = new(0.30f, 0.60f, 1.00f, 1f);
    private static readonly Color DoorLocked   = new(0.70f, 0.60f, 0.20f, 0.90f);
    private static readonly Color DoorOpen     = new(0.20f, 0.85f, 0.20f, 0.70f);
    private static readonly Color ZombieDot    = new(0.90f, 0.15f, 0.15f, 0.85f);
    private static readonly Color BoxIcon      = new(0.85f, 0.70f, 0.10f, 0.90f);
    private static readonly Color PerkIcon     = new(0.20f, 0.80f, 0.90f, 0.90f);
    private static readonly Color WallWpnIcon  = new(0.60f, 0.60f, 0.70f, 0.85f);

    // ── Room colors per theme ─────────────────────────────────────────────────
    // [0]=start/room1, [1]=room2, [2]=room3, [3]=room4, [4]=room5
    private static readonly Color[] BunkerColors = {   // Bunker Sotterraneo
        new(0.18f, 0.18f, 0.22f), new(0.12f, 0.18f, 0.18f),
        new(0.18f, 0.12f, 0.12f), new(0.10f, 0.18f, 0.12f), new(0.12f, 0.14f, 0.22f) };
    private static readonly Color[] HospitalColors = {  // Ospedale Abbandonato
        new(0.13f, 0.13f, 0.18f), new(0.11f, 0.12f, 0.16f),
        new(0.11f, 0.12f, 0.16f), new(0.11f, 0.12f, 0.16f), new(0.11f, 0.12f, 0.16f) };
    private static readonly Color[] FactoryColors  = {  // Fabbrica in Rovina
        new(0.07f, 0.10f, 0.07f), new(0.10f, 0.11f, 0.08f), new(0.10f, 0.11f, 0.08f),
        new(0.07f, 0.10f, 0.07f), new(0.07f, 0.10f, 0.07f) };
    private static readonly Color[] ChurchColors   = {  // Chiesa Gotica
        new(0.10f, 0.09f, 0.12f), new(0.08f, 0.07f, 0.10f), new(0.08f, 0.07f, 0.10f),
        new(0.10f, 0.09f, 0.12f), new(0.08f, 0.07f, 0.10f) };
    private static readonly Color[] SubwayColors   = {  // Metropolitana Sommersa
        new(0.08f, 0.09f, 0.12f), new(0.06f, 0.07f, 0.10f),
        new(0.06f, 0.07f, 0.10f), new(0.06f, 0.07f, 0.10f), new(0.06f, 0.07f, 0.10f) };

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(W, H);
        CallDeferred(MethodName.FindPlayer);
    }

    private void FindPlayer()
        => _player = GetTree().GetFirstNodeInGroup("player") as Player;

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        DrawRect(new Rect2(0, 0, W, H), BgColor);
        DrawRect(new Rect2(0, 0, W, H), BorderColor, false, 1.5f);

        switch (GameMap.CurrentTheme)
        {
            case GameMap.MapTheme.Hospital: DrawHospital(); break;
            case GameMap.MapTheme.Factory:  DrawFactory();  break;
            case GameMap.MapTheme.Church:   DrawChurch();   break;
            case GameMap.MapTheme.Subway:   DrawSubway();   break;
            default:                        DrawBunker();   break;
        }

        DrawInterestPoints();
        DrawZombieDots();

        // ── Indicatore player (triangolo puntato nella direzione di mira) ──
        if (_player != null && IsInstanceValid(_player))
        {
            if (GameManager.PlayerInPaPRoom)
            {
                // player nella stanza PaP fuori mappa — segnaposto viola in alto a destra
                Vector2 papMarker = new Vector2(W - 14f, 14f);
                DrawCircle(papMarker, 7f, new Color(0.6f, 0.2f, 0.9f));
                DrawString(ThemeDB.FallbackFont, papMarker + new Vector2(-8f, 14f),
                           Loc.Get("pap_marker"), HorizontalAlignment.Left, -1, 9, Colors.White);
            }
            else
            {
                var  p    = WorldToMap(_player.GlobalPosition);
                float rot  = _player.GlobalRotation;
                // triangolo nella direzione di mira
                Vector2 fwd  = Vector2.Right.Rotated(rot);
                Vector2 perp = fwd.Rotated(Mathf.Pi / 2f);
                DrawPolygon(new[]
                {
                    p + fwd  * 6f,
                    p - fwd  * 3f + perp * 3.5f,
                    p - fwd  * 3f - perp * 3.5f,
                }, new[] { PlayerColor, PlayerColor, PlayerColor });
            }
        }

        DrawString(ThemeDB.FallbackFont, new Vector2(4f, 10f), Loc.Get("map_label"),
            HorizontalAlignment.Left, -1, 9, new Color(0.50f, 0.50f, 0.55f, 0.80f));
    }

    // ── Icone punti di interesse ────────────────────────────────────────

    private void DrawInterestPoints()
    {
        // Mystery Box — icona "?"
        foreach (var node in GetTree().GetNodesInGroup("mystery_box"))
        {
            if (node is Node2D n && IsInstanceValid(n))
            {
                var p = WorldToMap(n.GlobalPosition);
                DrawString(ThemeDB.FallbackFont, p - new Vector2(4f, -4f), "?",
                    HorizontalAlignment.Left, -1, 9, BoxIcon);
            }
        }
        // macchine perk
        foreach (var node in GetTree().GetNodesInGroup("perk_machine"))
        {
            if (node is Node2D n && IsInstanceValid(n))
            {
                var p = WorldToMap(n.GlobalPosition);
                DrawCircle(p, 2.5f, PerkIcon);
            }
        }
        // armi a muro
        foreach (var node in GetTree().GetNodesInGroup("wall_weapon"))
        {
            if (node is Node2D n && IsInstanceValid(n))
            {
                var p = WorldToMap(n.GlobalPosition);
                DrawRect(new Rect2(p.X - 2f, p.Y - 2f, 4f, 4f), WallWpnIcon);
            }
        }
    }

    // ── Puntini zombie ────────────────────────────────────────────────────

    private void DrawZombieDots()
    {
        foreach (var node in GetTree().GetNodesInGroup("zombie"))
        {
            if (node is Node2D n && IsInstanceValid(n))
            {
                var p = WorldToMap(n.GlobalPosition);
                DrawCircle(p, 2.2f, ZombieDot);
            }
        }
    }

    // ── Sobborgo Distrutto layout (Bunker theme) ─────────────────────────────
    private void DrawBunker()
    {
        var c    = BunkerColors;
        var dark = new Color(0.02f, 0.02f, 0.03f);

        // zone morte (aree fuori dalle stanze)
        DrawRect(ScaleRect(new Rect2(640,   40,  840, 520)), dark);  // top middle
        DrawRect(ScaleRect(new Rect2(600, 1120,  160, 560)), dark);  // left of Garage
        DrawRect(ScaleRect(new Rect2(1160, 1120, 720, 560)), dark);  // right of Garage
        DrawRect(ScaleRect(new Rect2(760,  1440, 400, 240)), dark);  // below Garage
        DrawRect(ScaleRect(new Rect2(40,   1520, 560, 160)), dark);  // below Seminterrato

        // riempimento stanze
        FillRoom(GameMap.Room1, c[0]);                                      // Garage (spawn)
        FillRoom(GameMap.Room2, _room2Unlocked ? c[1] : LockedColor);       // Strada
        FillRoom(GameMap.Room3, _room3Unlocked ? c[2] : LockedColor);       // Casa
        FillRoom(GameMap.Room4, _room4Unlocked ? c[3] : LockedColor);       // Cortile
        FillRoom(GameMap.Room5, _room5Unlocked ? c[4] : LockedColor);       // Seminterrato

        OutlineRoom(GameMap.Room1);
        OutlineRoom(GameMap.Room2);
        OutlineRoom(GameMap.Room3);
        OutlineRoom(GameMap.Room4);
        OutlineRoom(GameMap.Room5);

        // indicatori porte (coordinate mondo)
        DrawDoor(new Rect2(800,  1120, 280,  40), _room2Unlocked);  // Garage→Strada
        DrawDoor(new Rect2(1500,  520, 340,  40), _room3Unlocked);  // Strada→Casa
        DrawDoor(new Rect2(600,   680,  40, 200), _room4Unlocked);  // Strada→Cortile
        DrawDoor(new Rect2(100,  1120, 400,  40), _room5Unlocked);  // Cortile→Semi
    }

    // ── Ospedale Abbandonato layout (Hospital theme) ─────────────────────────
    private void DrawHospital()
    {
        var c = HospitalColors;
        // Ingresso (center, always open)
        FillRoom(new Rect2(640, 680, 640, 360),  c[0]);
        // Reparto Est — right column
        FillRoom(new Rect2(1280, 40, 600, 1640), _room2Unlocked ? c[1] : LockedColor);
        // Radiologia — top-center
        FillRoom(new Rect2(640,  40, 600,  600), _room3Unlocked ? c[2] : LockedColor);
        // Chirurgia — left column
        FillRoom(new Rect2(40,   40, 560, 1640), _room4Unlocked ? c[3] : LockedColor);
        // Morgue — bottom-center
        FillRoom(new Rect2(640,1080, 600,  600), _room5Unlocked ? c[4] : LockedColor);
        OutlineRoom(new Rect2(640,  680, 640,  360));
        OutlineRoom(new Rect2(1280,  40, 600, 1640));
        OutlineRoom(new Rect2(640,   40, 600,  600));
        OutlineRoom(new Rect2(40,    40, 560, 1640));
        OutlineRoom(new Rect2(640, 1080, 600,  600));
        DrawDoor(new Rect2(1240, 780,  40, 200), _room2Unlocked);   // East door
        DrawDoor(new Rect2(680,  640, 560,  40), _room3Unlocked);   // South (Radiologia) door
        DrawDoor(new Rect2(600,  780,  40, 200), _room4Unlocked);   // Lab (Chirurgia) door
        DrawDoor(new Rect2(680, 1040, 560,  40), _room5Unlocked);   // R5 (Morgue) door
    }

    // ── Fabbrica in Rovina layout (Factory theme) ─────────────────────────────
    private void DrawFactory()
    {
        var c = FactoryColors;
        // Capannone (bottom, always open — full width)
        FillRoom(new Rect2(40,  680, 1840, 640),  c[0]);
        // 3 north rooms
        FillRoom(new Rect2(40,   40,  560,  600), _room2Unlocked ? c[1] : LockedColor);  // Magazzino
        FillRoom(new Rect2(640,  40,  640,  600), _room3Unlocked ? c[2] : LockedColor);  // Forni
        FillRoom(new Rect2(1320, 40,  560,  600), _room4Unlocked ? c[3] : LockedColor);  // Officina
        // Deposito — bottom strip (below capannone)
        FillRoom(new Rect2(40, 1360, 1840,  320), _room5Unlocked ? c[4] : LockedColor);
        OutlineRoom(new Rect2(40,   680, 1840,  640));
        OutlineRoom(new Rect2(40,    40,  560,  600));
        OutlineRoom(new Rect2(640,   40,  640,  600));
        OutlineRoom(new Rect2(1320,  40,  560,  600));
        OutlineRoom(new Rect2(40,  1360, 1840,  320));
        DrawDoor(new Rect2(40,  640,  560, 40), _room2Unlocked);   // Magazzino door
        DrawDoor(new Rect2(640, 640,  640, 40), _room3Unlocked);   // Forni door
        DrawDoor(new Rect2(1320,640,  560, 40), _room4Unlocked);   // Officina door
        DrawDoor(new Rect2(40, 1320, 1840, 40), _room5Unlocked);   // Deposito door
    }

    // ── Chiesa Gotica layout (Church theme) ───────────────────────────────────
    private void DrawChurch()
    {
        var c    = ChurchColors;
        var dead = new Color(0.02f, 0.02f, 0.03f);  // dead-zone corners
        // Dead zone corners
        DrawRect(ScaleRect(new Rect2(40,   40,  720, 520)), dead);
        DrawRect(ScaleRect(new Rect2(1200, 40,  680, 520)), dead);
        DrawRect(ScaleRect(new Rect2(40, 1280,  720, 400)), dead);
        DrawRect(ScaleRect(new Rect2(1200,1280, 680, 400)), dead);
        // Navata (center, always open)
        FillRoom(new Rect2(760,  440, 400, 840),  c[0]);
        // Cappella Sin — left
        FillRoom(new Rect2(40,   560, 680, 600), _room2Unlocked ? c[1] : LockedColor);
        // Cappella Des — right
        FillRoom(new Rect2(1200, 560, 680, 600), _room3Unlocked ? c[2] : LockedColor);
        // Abside — top
        FillRoom(new Rect2(760,   40, 400, 360), _room4Unlocked ? c[3] : LockedColor);
        // Cripta — bottom
        FillRoom(new Rect2(760, 1320, 400, 360), _room5Unlocked ? c[4] : LockedColor);
        OutlineRoom(new Rect2(760,  440, 400, 840));
        OutlineRoom(new Rect2(40,   560, 680, 600));
        OutlineRoom(new Rect2(1200, 560, 680, 600));
        OutlineRoom(new Rect2(760,   40, 400, 360));
        OutlineRoom(new Rect2(760, 1320, 400, 360));
        DrawDoor(new Rect2(720,  680,  40, 320), _room2Unlocked);   // East → Capp. Sin
        DrawDoor(new Rect2(1160, 680,  40, 320), _room3Unlocked);   // South → Capp. Des
        DrawDoor(new Rect2(760,  400, 400,  40), _room4Unlocked);   // Lab → Abside
        DrawDoor(new Rect2(760, 1280, 400,  40), _room5Unlocked);   // R5 → Cripta
    }

    // ── Metropolitana Sommersa layout (Subway theme) ──────────────────────────
    private void DrawSubway()
    {
        var c = SubwayColors;
        // Banchina (center platform, always open)
        FillRoom(new Rect2(40,  600, 1840, 520),  c[0]);
        // Tunnel N. (top, locked)
        FillRoom(new Rect2(40,   40, 1840, 520), _room2Unlocked ? c[1] : LockedColor);
        // 3 lower rooms (locked)
        FillRoom(new Rect2(40,  1160,  560, 520), _room3Unlocked ? c[2] : LockedColor);  // Deposito
        FillRoom(new Rect2(640, 1160,  560, 520), _room4Unlocked ? c[3] : LockedColor);  // Sala Ctrl
        FillRoom(new Rect2(1240,1160,  640, 520), _room5Unlocked ? c[4] : LockedColor);  // Galleria
        OutlineRoom(new Rect2(40,   600, 1840, 520));
        OutlineRoom(new Rect2(40,    40, 1840, 520));
        OutlineRoom(new Rect2(40,  1160,  560, 520));
        OutlineRoom(new Rect2(640, 1160,  560, 520));
        OutlineRoom(new Rect2(1240,1160,  640, 520));
        DrawDoor(new Rect2(40,  560, 1840,  40), _room2Unlocked);   // Tunnel N. door (full-width top)
        DrawDoor(new Rect2(40, 1120,  560,  40), _room3Unlocked);   // Deposito door
        DrawDoor(new Rect2(640,1120,  560,  40), _room4Unlocked);   // Sala Ctrl door
        DrawDoor(new Rect2(1240,1120, 640,  40), _room5Unlocked);   // Galleria door
    }

    // ── Draw helpers ──────────────────────────────────────────────────────────

    private void FillRoom(Rect2 room, Color color)
        => DrawRect(ScaleRect(room), color);

    private void OutlineRoom(Rect2 room)
        => DrawRect(ScaleRect(room), BorderColor, false, 1f);

    private void DrawDoor(Rect2 worldRect, bool open)
    {
        var r = ScaleRect(worldRect);
        // ingrandisco un po' sennò non si vede nella minimappa
        r = r.Grow(1.5f);
        DrawRect(r, open ? DoorOpen : DoorLocked);
    }

    private Vector2 WorldToMap(Vector2 w) => new(w.X * Sx, w.Y * Sy);
    private Rect2   ScaleRect(Rect2 r)    => new(WorldToMap(r.Position), WorldToMap(r.Size));
}
