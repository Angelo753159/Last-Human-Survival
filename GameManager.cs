// Last Human — singleton principale, gestisce punti/round/power-up
using Godot;

public enum DamageType { Bullet, Headshot, Knife, Grenade, Fire }

public partial class GameManager : Node
{
    public enum Difficulty { Easy, Normal, Hard }

    // ── Point constants ──────────────────────────────────────────────────
    public const int PtsHit            = 10;
    public const int PtsHeadshotBonus  = 30;
    public const int PtsKillStd        = 50;
    public const int PtsKillRunner     = 60;
    public const int PtsKillBrute      = 150;
    public const int PtsKillKnife      = 130;
    public const int PtsKillGrenade    = 50;
    public const int PtsBruteDamage    = 10;  // per colpo su Brute
    private const float ComboWindowSec = 2f;

    public static GameManager Instance { get; private set; }

    // ── Signals ───────────────────────────────────────────────────────────────

    [Signal] public delegate void PointsChangedEventHandler(int points);
    [Signal] public delegate void PointsAddedEventHandler(int amount);
    [Signal] public delegate void RoundChangedEventHandler(int round);
    [Signal] public delegate void GameOverEventHandler();
    [Signal] public delegate void PowerUpActivatedEventHandler(string powerUpName, float duration);
    [Signal] public delegate void PowerUpExpiredEventHandler(string powerUpName);
    [Signal] public delegate void PaPPortalActivatedEventHandler();
    [Signal] public delegate void ScoreAddedEventHandler(int amount, int damageType);
    [Signal] public delegate void ComboActivatedEventHandler();

    // ── State ─────────────────────────────────────────────────────────────────

    public int        Points            { get; private set; } = 0;
    public int        Round             { get; private set; } = 0;
    public int        ZombieKills       { get; private set; } = 0;
    public Difficulty CurrentDifficulty { get; set; }         = Difficulty.Normal;

    public static bool LastGameWasRecord { get; private set; } = false;

    // se true gli zombie si fermano (player è nella stanza PaP)
    public static bool PlayerInPaPRoom { get; set; } = false;

    // ── Pack-a-Punch switches ─────────────────────────────────────────────────
    private bool[] _papSwitches = new bool[3];
    public bool AllSwitchesActivated   => _papSwitches[0] && _papSwitches[1] && _papSwitches[2];
    public int  SwitchesActivatedCount => (_papSwitches[0] ? 1 : 0) + (_papSwitches[1] ? 1 : 0) + (_papSwitches[2] ? 1 : 0);

    // ── Power-ups ─────────────────────────────────────────────────────────────

    public bool InstaKillActive    { get; private set; } = false;
    public bool DoublePointsActive { get; private set; } = false;

    public float InstaKillTimeLeft    => InstaKillActive    ? (float)_instaKillTimer.TimeLeft    : 0f;
    public float DoublePointsTimeLeft => DoublePointsActive ? (float)_doublePointsTimer.TimeLeft : 0f;

    private Timer _instaKillTimer;
    private Timer _doublePointsTimer;

    // ── Combo state ──────────────────────────────────────────────────────
    private double _lastKillTimeSec = -9999.0;

    // ── Ready ─────────────────────────────────────────────────────────────────

    public override void _Ready()
    {
        Instance = this;

        // ProcessMode.Always: i timer continuano anche in pausa
        // sennò mettendo pausa durante InstaKill il player guadagna secondi gratis
        _instaKillTimer = new Timer { OneShot = true, ProcessMode = ProcessModeEnum.Always };
        _instaKillTimer.Timeout += () =>
        {
            InstaKillActive = false;
            EmitSignal(SignalName.PowerUpExpired, "INSTA-KILL");
        };
        AddChild(_instaKillTimer);

        _doublePointsTimer = new Timer { OneShot = true, ProcessMode = ProcessModeEnum.Always };
        _doublePointsTimer.Timeout += () =>
        {
            DoublePointsActive = false;
            EmitSignal(SignalName.PowerUpExpired, "2x POINTS");
        };
        AddChild(_doublePointsTimer);
    }

    // ── Pausa automatica quando l'app va in background ─────────────────────────

    public override void _Notification(int what)
    {
        // pausa automatica quando l'app va in background (telefonata, tasto home ecc.)
        // controllo IsInstanceValid: la notifica può arrivare durante il teardown della scena
        // dopo game over, quando HUD.Instance punta a un nodo già liberato
        if (what == (int)MainLoop.NotificationApplicationFocusOut
            && HUD.Instance != null
            && IsInstanceValid(HUD.Instance)
            && !GetTree().Paused)
            HUD.Instance.ShowPauseMenu();
    }

    // ── Points ────────────────────────────────────────────────────────────────

    public void AddPoints(int amount)
    {
        int actual = DoublePointsActive ? amount * 2 : amount;
        Points     = Mathf.Max(0, Points + actual);
        EmitSignal(SignalName.PointsChanged, Points);
        EmitSignal(SignalName.PointsAdded, actual);
    }

    public bool SpendPoints(int amount)
    {
        if (Points < amount) return false;
        Points -= amount;
        EmitSignal(SignalName.PointsChanged, Points);
        return true;
    }

    public void SetRound(int round)
    {
        Round = round;
        EmitSignal(SignalName.RoundChanged, Round);
    }

    public void OnZombieKilled()
    {
        ZombieKills++;
    }

    public void TriggerGameOver()
    {
        // salvo record per la schermata game over
        bool saved = false;
        if (Round  > Settings.BestRound)  { Settings.BestRound  = Round;  saved = true; }
        if (Points > Settings.BestPoints) { Settings.BestPoints = Points; saved = true; }
        if (saved) Settings.Save();

        // invio alla classifica — setta il flag record letto da HUD.ShowGameOver()
        LastGameWasRecord = Leaderboard.Submit(Round, Points, ZombieKills);

        EmitSignal(SignalName.GameOver);
    }

    public void ActivatePaPSwitch(int id)
    {
        if (id < 0 || id >= 3 || _papSwitches[id]) return;
        _papSwitches[id] = true;
        if (AllSwitchesActivated)
            EmitSignal(SignalName.PaPPortalActivated);
    }

    // ── Power-up activations ──────────────────────────────────────────────────

    public void ActivateInstaKill(float duration = 30f)
    {
        InstaKillActive          = true;
        _instaKillTimer.WaitTime = duration;
        _instaKillTimer.Start();
        EmitSignal(SignalName.PowerUpActivated, "INSTA-KILL", duration);
    }

    public void ActivateDoublePoints(float duration = 30f)
    {
        DoublePointsActive          = true;
        _doublePointsTimer.WaitTime = duration;
        _doublePointsTimer.Start();
        EmitSignal(SignalName.PowerUpActivated, "2x POINTS", duration);
    }

    public void TriggerNuke()
    {
        var snapshot = new Godot.Collections.Array<Node>(GetTree().GetNodesInGroup("zombie"));
        foreach (var node in snapshot)
            if (node is Zombie z && IsInstanceValid(z))
                z.TakeDamage(999999);

        EmitSignal(SignalName.PowerUpActivated, "NUKE", 0f);

        // camera shake della nuke — delego al player
        if (GetTree().GetFirstNodeInGroup("player") is Player p)
            p.TriggerCameraShake(22f, 0.55f);
    }

    // ── Detailed scoring ────────────────────────────────────────────────

    // punti per hit/headshot (non kill)
    public void AddScore(int amount, DamageType type)
    {
        int actual = DoublePointsActive ? amount * 2 : amount;
        Points = Mathf.Max(0, Points + actual);
        EmitSignal(SignalName.PointsChanged, Points);
        EmitSignal(SignalName.PointsAdded, actual);
        EmitSignal(SignalName.ScoreAdded, actual, (int)type);
    }

    // punti per kill — combo se uccidi 2 zombie entro 2 secondi
    public void AddKillPoints(Zombie.ZombieVariant variant, DamageType killType)
    {
        int pts = killType switch
        {
            DamageType.Knife   => PtsKillKnife,
            DamageType.Grenade => PtsKillGrenade,
            _ => variant switch
            {
                Zombie.ZombieVariant.Runner => PtsKillRunner,
                Zombie.ZombieVariant.Brute  => PtsKillBrute,
                _                           => PtsKillStd,
            }
        };

        double now = Time.GetTicksMsec() / 1000.0;
        bool isCombo = (now - _lastKillTimeSec) <= ComboWindowSec;
        _lastKillTimeSec = now;

        if (isCombo)
        {
            pts *= 2;
            EmitSignal(SignalName.ComboActivated);
        }

        int actual = DoublePointsActive ? pts * 2 : pts;
        Points = Mathf.Max(0, Points + actual);
        EmitSignal(SignalName.PointsChanged, Points);
        EmitSignal(SignalName.PointsAdded, actual);
        EmitSignal(SignalName.ScoreAdded, actual, (int)killType);
    }

    // ── New game reset ────────────────────────────────────────────────────────

    // reset tutto — da chiamare prima di caricare main.tscn
    public void ResetGame()
    {
        Points             = 0;
        Round              = 0;
        ZombieKills        = 0;
        InstaKillActive    = false;
        DoublePointsActive = false;
        _papSwitches       = new bool[3];
        _instaKillTimer?.Stop();
        _doublePointsTimer?.Stop();
        _lastKillTimeSec  = -9999.0;
        LastGameWasRecord = false;
        PlayerInPaPRoom   = false;
        MiniMap.ResetRoomState();   // static fields don't auto-reset on scene switch
        GameMap.PickRandomTheme();  // new map theme each game, no consecutive repeat
        EmitSignal(SignalName.PointsChanged, Points);
    }
}
