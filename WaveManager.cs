// gestisce le ondate — scaling HP/velocità/danno e spawn varianti
using Godot;

public partial class WaveManager : Node
{
    public static WaveManager Instance { get; private set; }

    [Export] public PackedScene ZombieScene;
    [Export] public PackedScene ZombieTankScene;
    [Export] public float TimeBetweenWaves = 10f;
    [Export] public float SpawnInterval    = 1.5f;

    // ── Wave scaling ──────────────────────────────────────────────────────────
    private const int   WaveBaseCount       = 3;    // zombies on round 1
    private const int   WaveCountStep       = 2;    // added per round
    private const int   WaveMaxCount        = 24;   // hard cap
    private const int   MusicFranticRound   = 15;   // round where frantic music kicks in
    private const int   ThiefMinRound       = 10;
    private const int   NapalmMinRound      = 8;
    private const int   CrawlerMinRound     = 5;
    private const float ThiefSpawnChance    = 0.03f;
    private const float NapalmSpawnChance   = 0.08f;
    private const float CrawlerSpawnChance  = 0.10f;
    private const float BruteVariantChance  = 0.15f;
    private const float RunnerVariantChance = 0.20f;

    [Signal] public delegate void WaveStartedEventHandler(int wave);
    [Signal] public delegate void WaveCompletedEventHandler(int wave);
    // segnale per aggiornare il contatore zombie nell'HUD
    [Signal] public delegate void ZombieCountChangedEventHandler(int remaining);

    public int CurrentWave { get; private set; } = 0;

    private int   _zombiesAlive       = 0;
    private int   _zombiesLeftToSpawn = 0;
    private Timer _spawnTimer;
    private Timer _interWaveTimer;
    private RandomNumberGenerator _rng = new();

    // Difficulty multipliers
    private float DiffMult => GameManager.Instance?.CurrentDifficulty switch
    {
        GameManager.Difficulty.Easy => 0.65f,
        GameManager.Difficulty.Hard => 1.5f,
        _ => 1.0f
    };

    public override void _Ready()
    {
        Instance = this;

        _spawnTimer = new Timer { WaitTime = SpawnInterval };
        _spawnTimer.Timeout += SpawnNextZombie;
        AddChild(_spawnTimer);

        _interWaveTimer = new Timer { OneShot = true, WaitTime = TimeBetweenWaves };
        _interWaveTimer.Timeout += StartNextWave;
        AddChild(_interWaveTimer);

        var init = new Timer { OneShot = true, WaitTime = 5f };
        init.Timeout += () => { StartNextWave(); init.QueueFree(); };
        AddChild(init);
        init.Start();

        // PaPRoom — off-map Pack-a-Punch room accessible via portal teleport
        var papRoom = new PaPRoom();
        AddChild(papRoom);

        // Cinematic interlude
        var interlude = new RoundInterlude();
        GetTree().CurrentScene.CallDeferred(Node.MethodName.AddChild, interlude);

        // Narrator system
        var narrator = new NarratorSystem();
        GetTree().CurrentScene.CallDeferred(Node.MethodName.AddChild, narrator);

        // Start ambient game music once the scene is ready
        CallDeferred(MethodName.StartGameMusic);
    }

    private void StartGameMusic()
    {
        // precarico tutti gli sfx in cache così non lagga al primo colpo
        AudioManager.Instance?.PreloadAll(new[]
        {
            "res://audio/zombie_groan_1.mp3",
            "res://audio/zombie_groan_2.mp3",
            "res://audio/zombie_groan_3.mp3",
            "res://audio/zombie_death.mp3",
            "res://audio/sfx_pistol.mp3",
            "res://audio/sfx_rifle.mp3",
            "res://audio/sfx_shotgun.wav",
            "res://audio/sfx_raygun.wav",
            "res://audio/sfx_reload.mp3",
            "res://audio/sfx_weapon_switch.wav",
            "res://audio/sfx_explosion.wav",
        });

        // Start ambient music for rounds 1-14 (frantic kicks in at round 15)
        AudioManager.Instance?.PlayMusic("res://audio/game_music.mp3", -8f);
    }

    // ── Wave control ─────────────────────────────────────────────────────────

    public void StartNextWave()
    {
        CurrentWave++;

        // Show map name title card on the first round
        if (CurrentWave == 1)
            HUD.Instance?.ShowMapTitle(GameMap.CurrentMapName);

        // Reset per-round counters for special variants
        ZombiePentagonThief.ResetRoundCount();

        if (CurrentWave == MusicFranticRound)
            AudioManager.Instance?.PlayMusic("res://audio/game_music_frantic.mp3", -8f);

        int zombieCap = CurrentWave <= 10
            ? 24
            : Mathf.Min(24 + (CurrentWave - 10) * 2, 40);
        int total           = Mathf.Min(WaveBaseCount + (CurrentWave - 1) * WaveCountStep, zombieCap);
        _zombiesLeftToSpawn = total;
        _zombiesAlive       = total;

        float spawnInterval = CurrentWave <= 10
            ? Mathf.Max(2f - CurrentWave * 0.1f, 1f)
            : Mathf.Max(1f - (CurrentWave - 10) * 0.05f, 0.4f);
        _spawnTimer.WaitTime = spawnInterval;

        GameManager.Instance?.SetRound(CurrentWave);
        EmitSignal(SignalName.WaveStarted, CurrentWave);
        EmitSignal(SignalName.ZombieCountChanged, _zombiesAlive);
        _spawnTimer.Start();
    }

    private void SpawnNextZombie()
    {
        if (_zombiesLeftToSpawn <= 0) { _spawnTimer.Stop(); return; }
        _zombiesLeftToSpawn--;
        SpawnZombie();
        if (_zombiesLeftToSpawn <= 0) _spawnTimer.Stop();
    }

    private void SpawnZombie()
    {
        // Only use spawn_point nodes (unlocked rooms)
        var spawnPoints = GetTree().GetNodesInGroup("spawn_point");
        if (spawnPoints.Count == 0)
        {
            // nessun punto di spawn — conto questo zombie come morto per far avanzare il round
            _zombiesAlive = Mathf.Max(0, _zombiesAlive - 1);
            if (_zombiesAlive == 0 && _zombiesLeftToSpawn == 0)
            {
                EmitSignal(SignalName.WaveCompleted, CurrentWave);
                _interWaveTimer.WaitTime = TimeBetweenWaves;
                _interWaveTimer.Start();
            }
            return;
        }

        var spawnNode = spawnPoints[_rng.RandiRange(0, spawnPoints.Count - 1)] as Node2D;
        if (spawnNode == null) return;

        float mult = DiffMult;
        float roll = _rng.Randf();
        Vector2 jitter = new(_rng.RandfRange(-20, 20), _rng.RandfRange(-20, 20));

        // ── Special variant spawning ─────────────────────────────────────────
        if (CurrentWave >= ThiefMinRound && ZombiePentagonThief.ActiveThisRound < 1 && roll < ThiefSpawnChance)
        {
            var thief = new ZombiePentagonThief();
            ApplyTemplate(thief, TmplThief, CurrentWave, mult);
            GetTree().CurrentScene.AddChild(thief);
            thief.GlobalPosition = spawnNode.GlobalPosition + jitter;
            return;
        }

        if (CurrentWave >= NapalmMinRound && roll < NapalmSpawnChance)
        {
            var napalm = new ZombieNapalm();
            ApplyTemplate(napalm, TmplNapalm, CurrentWave, mult);
            GetTree().CurrentScene.AddChild(napalm);
            napalm.GlobalPosition = spawnNode.GlobalPosition + jitter;
            return;
        }

        if (CurrentWave >= CrawlerMinRound && roll < CrawlerSpawnChance)
        {
            var crawler = new ZombieCrawler();
            ApplyTemplate(crawler, TmplCrawler, CurrentWave, mult);
            GetTree().CurrentScene.AddChild(crawler);
            crawler.GlobalPosition = spawnNode.GlobalPosition + jitter;
            return;
        }

        // ── Standard zombie variants ─────────────────────────────────────────
        if (ZombieScene == null) return;
        var zombie = ZombieScene.Instantiate<Zombie>();

        Zombie.ZombieVariant variant = Zombie.ZombieVariant.Standard;
        if (CurrentWave >= ThiefMinRound && roll < BruteVariantChance)
            variant = Zombie.ZombieVariant.Brute;
        else if (CurrentWave >= ThiefMinRound && roll < BruteVariantChance + RunnerVariantChance)
            variant = Zombie.ZombieVariant.Runner;
        else if (CurrentWave >= CrawlerMinRound && roll < RunnerVariantChance)
            variant = Zombie.ZombieVariant.Runner;

        zombie.Variant = variant;

        var tmpl = variant switch
        {
            Zombie.ZombieVariant.Runner => TmplRunner,
            Zombie.ZombieVariant.Brute  => TmplBrute,
            _                           => TmplStd,
        };
        ApplyTemplate(zombie, tmpl, CurrentWave, mult);

        GetTree().CurrentScene.AddChild(zombie);
        zombie.GlobalPosition = spawnNode.GlobalPosition + jitter;
    }

    // ── Scaling formulas ─────────────────────────────────────────────────────
    // HP: lineare fino a round 10, poi esponenziale
    private static float ScaleHp(float baseHp, int r)
    {
        if (r <= 10)
            return baseHp * (1f + (r - 1) * 0.15f);
        return baseHp * (2.35f * Mathf.Pow(1.12f, r - 10));
    }

    // ── Zombie stat templates ─────────────────────────────────────────────────
    private readonly struct ZombieTemplate
    {
        public readonly float BaseHp;
        public readonly float BaseSpd;
        public readonly float MaxSpd;
        public readonly int   BaseDmg;
        public readonly int   MaxDmg;
        public readonly float Cooldown;   // 0 = don't override
        public readonly bool  ScaleSpd;   // true = multiply speed by difficulty mult

        public ZombieTemplate(float hp, float spd, float maxSpd, int dmg, int maxDmg,
                               float cd = 0f, bool scaleSpd = false)
        {
            BaseHp = hp; BaseSpd = spd; MaxSpd = maxSpd;
            BaseDmg = dmg; MaxDmg = maxDmg; Cooldown = cd; ScaleSpd = scaleSpd;
        }
    }

    private static readonly ZombieTemplate TmplThief   = new(120f, 95f, 190f,  5, 45);
    private static readonly ZombieTemplate TmplNapalm  = new(200f, 50f, 105f, 12, 60);
    private static readonly ZombieTemplate TmplCrawler = new( 50f, 28f,  62f,  6, 36);
    private static readonly ZombieTemplate TmplRunner  = new( 80f, 85f, 170f,  4, 12, 0.6f, scaleSpd: true);
    private static readonly ZombieTemplate TmplBrute   = new(380f, 34f,  68f, 18, 54, 1.6f);
    private static readonly ZombieTemplate TmplStd     = new(100f, 42f,  84f,  6, 18, 0f,   scaleSpd: true);

    private static void ApplyTemplate(Zombie z, in ZombieTemplate t, int r, float mult)
    {
        z.MaxHealth = (int)(ScaleHp(t.BaseHp, r) * mult);

        float speedMult = r <= 10
            ? 1f + 0.05f * r
            : 1f + 0.05f * 10f + 0.08f * (r - 10);
        z.Speed = Mathf.Min(t.BaseSpd * speedMult, t.MaxSpd * 1.5f) * (t.ScaleSpd ? mult : 1f);

        z.Damage = r <= 10
            ? Mathf.Min(t.BaseDmg + 2 * r, t.MaxDmg)
            : t.BaseDmg + 2 * r;   // nessun cap dopo round 10

        if (t.Cooldown > 0f) z.AttackCooldown = t.Cooldown;
    }

    // ── Called by Zombie.Die() ────────────────────────────────────────────────

    public void OnZombieDied()
    {
        _zombiesAlive = Mathf.Max(0, _zombiesAlive - 1);
        EmitSignal(SignalName.ZombieCountChanged, _zombiesAlive);
        if (_zombiesAlive == 0 && _zombiesLeftToSpawn == 0)
        {
            EmitSignal(SignalName.WaveCompleted, CurrentWave);
            _interWaveTimer.WaitTime = TimeBetweenWaves;
            // differito: siamo dentro una callback della physics
            Callable.From(() => { if (IsInstanceValid(_interWaveTimer)) _interWaveTimer.Start(); }).CallDeferred();
        }
    }
}
