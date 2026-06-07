using Godot;

// barricata alla finestra — 4 assi, gli zombie la rompono, il player la ripara
public partial class Barricade : Node2D
{
    // ── Constants ─────────────────────────────────────────────────────────────
    private const int   PlankCount           = 4;
    private const int   PlankMaxHp           = 30;
    private const float RepairInterval       = 0.35f;  // s between each plank repair
    private const int   RepairPoints         = 10;     // GameManager pts per plank
    private const float BarricadeW           = 80f;
    private const float BarricadeH           = 14f;
    private const float TriggerW             = 160f;
    private const float TriggerH             = 100f;

    // ── State ─────────────────────────────────────────────────────────────────
    private readonly int[] _plankHp = new int[PlankCount];
    private float          _repairCooldown  = 0f;
    private bool           _playerNear      = false;
    private StaticBody2D   _blocker;
    private Area2D         _trigger;

    public bool IsFullyBroken
    {
        get {
            for (int i = 0; i < PlankCount; i++)
                if (_plankHp[i] > 0) return false;
            return true;
        }
    }

    // ── Init ──────────────────────────────────────────────────────────────────

    public override void _Ready()
    {
        AddToGroup("barricade");
        for (int i = 0; i < PlankCount; i++) _plankHp[i] = PlankMaxHp;

        // blocco fisico (layer muri 8)
        _blocker = new StaticBody2D { CollisionLayer = 8, CollisionMask = 0 };
        _blocker.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(BarricadeW, 28f) }
        });
        AddChild(_blocker);

        // trigger prossimità — solo layer player
        _trigger = new Area2D { CollisionLayer = 0, CollisionMask = 1, Monitoring = true };
        _trigger.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(TriggerW, TriggerH) }
        });
        AddChild(_trigger);
        _trigger.BodyEntered += OnPlayerEnter;
        _trigger.BodyExited  += OnPlayerExit;
    }

    // ── Process ───────────────────────────────────────────────────────────────

    public override void _Process(double delta)
    {
        if (_repairCooldown > 0f)
        {
            _repairCooldown -= (float)delta;
            if (_repairCooldown <= 0f && _playerNear && NeedsRepair())
                HUD.Instance?.ShowInteractPrompt(Loc.Get("repair"), TryRepair, this);
        }
        QueueRedraw();
    }

    // ── Player interaction ────────────────────────────────────────────────────

    private void OnPlayerEnter(Node2D body)
    {
        if (body is not Player) return;
        _playerNear = true;
        if (NeedsRepair())
            HUD.Instance?.ShowInteractPrompt(Loc.Get("repair"), TryRepair, this);
    }

    private void OnPlayerExit(Node2D body)
    {
        if (body is not Player) return;
        _playerNear = false;
        HUD.Instance?.HideInteractPrompt(this);
    }

    private bool NeedsRepair()
    {
        for (int i = 0; i < PlankCount; i++)
            if (_plankHp[i] < PlankMaxHp) return true;
        return false;
    }

    public void TryRepair()
    {
        if (_repairCooldown > 0f) return;
        for (int i = 0; i < PlankCount; i++)
        {
            if (_plankHp[i] < PlankMaxHp)
            {
                _plankHp[i] = PlankMaxHp;
                _repairCooldown = RepairInterval;
                GameManager.Instance?.AddScore(RepairPoints, DamageType.Bullet);
                AudioManager.Instance?.PlaySfx("res://audio/sfx_reload.mp3", -14f, 1.4f);

                // riabilito il blocco — almeno un'asse è integra
                if (_blocker != null && IsInstanceValid(_blocker))
                    _blocker.CollisionLayer = 8;

                QueueRedraw();
                HUD.Instance?.HideInteractPrompt(this);  // re-check next frame in _Process
                return;
            }
        }
    }

    // ── Called by zombies ─────────────────────────────────────────────────────

    // ritorna true se la barricata è completamente rotta dopo il colpo
    public bool TakeBarricadeDamage(int dmg)
    {
        // colpisco l'asse più in alto ancora integra
        for (int i = PlankCount - 1; i >= 0; i--)
        {
            if (_plankHp[i] > 0)
            {
                _plankHp[i] -= dmg;
                if (_plankHp[i] <= 0)
                {
                    _plankHp[i] = 0;
                    AudioManager.Instance?.PlaySfx("res://audio/sfx_explosion.wav", -22f, 2.0f);
                }
                QueueRedraw();
                if (IsFullyBroken)
                {
                    if (_blocker != null && IsInstanceValid(_blocker))
                        _blocker.CollisionLayer = 0; // zombies can now pass
                    return true;
                }
                return false;
            }
        }
        return true; // already broken
    }

    // ── Draw ──────────────────────────────────────────────────────────────────

    public override void _Draw()
    {
        float plankW = (BarricadeW - (PlankCount - 1) * 2f) / PlankCount;
        float startX = -BarricadeW / 2f;

        for (int i = 0; i < PlankCount; i++)
        {
            float pct = _plankHp[i] / (float)PlankMaxHp;
            float x   = startX + i * (plankW + 2f);

            Color fill = pct >= 1f
                ? new Color(0.55f, 0.38f, 0.18f)
                : pct >= 0.5f
                    ? new Color(0.42f, 0.26f, 0.10f)
                    : pct > 0f
                        ? new Color(0.28f, 0.15f, 0.06f)
                        : new Color(0.10f, 0.06f, 0.02f, 0.30f);

            DrawRect(new Rect2(x, -BarricadeH / 2f, plankW, BarricadeH), fill);
            if (pct > 0f)
            {
                // venatura legno
                DrawRect(new Rect2(x, -BarricadeH / 2f, plankW, 3f),
                    fill.Lightened(0.3f));
                // bordo
                DrawRect(new Rect2(x, -BarricadeH / 2f, plankW, BarricadeH),
                    new Color(0.7f, 0.55f, 0.3f, 0.5f), false, 1f);
            }
        }
    }
}
