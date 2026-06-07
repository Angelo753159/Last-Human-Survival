using Godot;

// zombie ladro — ruba l'arma secondaria, max 1 per round, dal round 10
public partial class ZombiePentagonThief : Zombie
{
    // ── Round limiting ────────────────────────────────────────────────────────
    public static int  ActiveThisRound  { get; private set; } = 0;
    public static void ResetRoundCount() => ActiveThisRound  = 0;

    [Export] public float TheftRange      = 65f;   // pixels — must be this close to steal
    [Export] public float TheftDuration   = 10f;   // seconds weapon is held

    // Stolen weapon data
    private bool        _hasStolen   = false;
    private WeaponStats _stolenStats;
    private int         _stolenAmmo;
    private int         _stolenReserve;
    private Timer       _returnTimer;

    public ZombiePentagonThief()
    {
        Speed          = 115f;
        MaxHealth      = 220;
        Damage         = 8;
        AttackCooldown = 1.5f;
        Variant        = ZombieVariant.Standard;
    }

    public override void _Ready()
    {
        var col = new CollisionShape2D();
        col.Shape = new CircleShape2D { Radius = 16f };
        AddChild(col);

        base._Ready();

        ActiveThisRound++;
        Modulate = new Color(0.20f, 0.85f, 0.90f, 1f);

        _returnTimer = new Timer { WaitTime = TheftDuration, OneShot = true };
        _returnTimer.Timeout += ReturnWeapon;
        AddChild(_returnTimer);
    }

    public override void _Draw()
    {
        // Body — cyan pentagon-ish shape using a circle
        DrawCircle(Vector2.Zero, 18f, new Color(0.04f, 0.55f, 0.65f));
        DrawCircle(Vector2.Zero, 18f, new Color(0.10f, 0.80f, 0.90f), false, 2.5f);
        DrawCircle(new Vector2(14f, 0f), 9f, new Color(0.06f, 0.65f, 0.75f)); // head

        // Stolen-weapon indicator (bright pulse when holding a weapon)
        if (_hasStolen)
        {
            float p = 0.6f + 0.4f * Mathf.Sin((float)Time.GetTicksMsec() * 0.008f);
            DrawCircle(Vector2.Zero, 26f, new Color(1f, 0.90f, 0.05f, 0.30f * p));
        }

        base._Draw();
    }

    // ── Approach & steal ──────────────────────────────────────────────────────

    protected override void SpecialPhysicsUpdate(double delta)
    {
        QueueRedraw(); // keep stolen-weapon pulse animation alive
        if (_hasStolen || _player == null || !IsInstanceValid(_player)) return;
        if (_player.GlobalPosition.DistanceTo(GlobalPosition) > TheftRange)    return;

        TrySteal();
    }

    private void TrySteal()
    {
        if (!_player.TryStealSecondaryWeapon(out _stolenStats, out _stolenAmmo, out _stolenReserve))
            return; // player had no secondary

        _hasStolen = true;
        _returnTimer.Start();

        // Flash HUD notification (floating banner)
        HUD.Instance?.ShowMapTitle("LADRO ha rubato l'arma! (10s)");
        AudioManager.Instance?.PlaySfx("res://audio/sfx_weapon_switch.wav", 2f, 0.55f);
    }

    // ── Return ────────────────────────────────────────────────────────────────

    private void ReturnWeapon()
    {
        if (!_hasStolen) return;
        _hasStolen = false;

        if (_player != null && IsInstanceValid(_player))
        {
            _player.RestoreSecondaryWeapon(_stolenStats, _stolenAmmo, _stolenReserve);
            HUD.Instance?.ShowMapTitle("Arma restituita!");
        }

        // Thief continues chasing after returning the weapon — no flee behavior
    }

    // ── Death ─────────────────────────────────────────────────────────────────

    protected override void OnDieExtra()
    {
        ActiveThisRound = Mathf.Max(0, ActiveThisRound - 1);
        _returnTimer?.Stop();

        // Return weapon if still holding it
        if (_hasStolen && _player != null && IsInstanceValid(_player))
            _player.RestoreSecondaryWeapon(_stolenStats, _stolenAmmo, _stolenReserve);
    }
}
