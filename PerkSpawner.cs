// spawna le 4 perk machine in posizioni fisse, shuffle dei perk ogni partita
using Godot;

public partial class PerkSpawner : Node2D
{
    // Fixed positions — one per perk slot (4 slots, spread across non-spawn rooms)
    // Layout: [Jugger, SpeedCola, DoubleTap, StaminUp] positions (shuffled at runtime)

    // SOBBORGO: Garage · Strada · Casa · Cortile
    private static readonly Vector2[] _subPos =
    {
        new(840f,  1380f),  // Garage
        new(720f,   680f),  // Strada
        new(1800f,  420f),  // Casa
        new(480f,   420f),  // Cortile
    };

    // OSPEDALE: Reparto Est · Radiologia · Chirurgia · Morgue
    private static readonly Vector2[] _hospPos =
    {
        new(1360f,  200f),  // Reparto Est
        new(700f,   200f),  // Radiologia
        new(100f,  1200f),  // Chirurgia
        new(900f,  1380f),  // Morgue
    };

    // FABBRICA: Magazzino · Forni · Officina · Deposito
    private static readonly Vector2[] _factPos =
    {
        new(120f,   200f),  // Magazzino
        new(1160f,  200f),  // Forni
        new(1780f,  200f),  // Officina
        new(960f,  1500f),  // Deposito
    };

    // CHIESA: Cappella Sin · Cappella Des · Abside · Cripta
    private static readonly Vector2[] _churchPos =
    {
        new(120f,   760f),  // Cappella Sin
        new(1820f,  760f),  // Cappella Des
        new(960f,   160f),  // Abside
        new(960f,  1500f),  // Cripta
    };

    // METRO: Tunnel N. · Deposito · Sala Ctrl · Galleria
    private static readonly Vector2[] _metroPos =
    {
        new(1700f,  300f),  // Tunnel N.
        new(300f,  1580f),  // Deposito
        new(920f,  1420f),  // Sala Ctrl
        new(1560f, 1420f),  // Galleria
    };

    private static readonly PerkType[] _allPerks =
    {
        PerkType.Juggernog, PerkType.SpeedCola, PerkType.DoubleTap, PerkType.StaminUp
    };

    public override void _Ready() => CallDeferred(MethodName.Spawn);

    private void Spawn()
    {
        var positions = GameMap.CurrentTheme switch
        {
            GameMap.MapTheme.Hospital => _hospPos,
            GameMap.MapTheme.Factory  => _factPos,
            GameMap.MapTheme.Church   => _churchPos,
            GameMap.MapTheme.Subway   => _metroPos,
            _                         => _subPos,
        };

        var rng = new RandomNumberGenerator();
        rng.Randomize();

        // Shuffle which perk type goes to which slot
        var perks = (PerkType[])_allPerks.Clone();
        for (int i = perks.Length - 1; i > 0; i--)
        {
            int j = rng.RandiRange(0, i);
            (perks[i], perks[j]) = (perks[j], perks[i]);
        }

        var scene = GetTree().CurrentScene;
        for (int slot = 0; slot < 4; slot++)
        {
            var machine = new PerkMachine
            {
                Perk           = perks[slot],
                Cost           = CostFor(perks[slot]),
                GlobalPosition = positions[slot],
                CollisionLayer = 0,
                CollisionMask  = 1,
                Monitoring     = true,
                Monitorable    = false,
            };
            machine.AddChild(new CollisionShape2D
            {
                Shape = new RectangleShape2D { Size = new Vector2(90f, 130f) }
            });
            scene.AddChild(machine);
        }

        QueueFree();
    }

    private static int CostFor(PerkType p) => p switch
    {
        PerkType.Juggernog => 2500,
        PerkType.SpeedCola => 3000,
        PerkType.DoubleTap => 2000,
        PerkType.StaminUp  => 2000,
        _                  => 2500,
    };
}
