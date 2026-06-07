using Godot;

public enum PerkType { Juggernog, SpeedCola, DoubleTap, StaminUp }

// distributore perk — arte procedurale con effetto shimmer
public partial class PerkMachine : Area2D
{
    [Export] public PerkType Perk = PerkType.Juggernog;
    [Export] public int      Cost = 2500;

    private bool  _sold     = false;
    private float _shimmerT = 0f;

    // ── Perk data table ───────────────────────────────────────────────────────

    private readonly struct PerkData
    {
        public readonly string Name;
        public readonly string Subtitle;
        public readonly Color  Col;
        public readonly string Letter;
        public PerkData(string name, string subtitle, Color col, string letter)
        { Name = name; Subtitle = subtitle; Col = col; Letter = letter; }
    }

    // Array indexed by (int)PerkType — order must match the enum declaration.
    private static readonly PerkData[] _perkTable =
    {
        /* Juggernog   */ new("juggernog",    "max_health",    new Color(0.88f, 0.10f, 0.10f), "J"),
        /* SpeedCola   */ new("speed_cola",   "fast_reload",   new Color(0.08f, 0.52f, 0.92f), "S"),
        /* DoubleTap   */ new("double_tap",   "fire_rate",     new Color(0.92f, 0.60f, 0.05f), "D"),
        /* StaminUp    */ new("stamin_up",    "move_speed",    new Color(0.10f, 0.80f, 0.22f), "U"),
    };
    private static readonly PerkData _fallbackPerk = new("Perk", "", Colors.Gray, "?");

    private static PerkData DataFor(PerkType p)
    {
        int i = (int)p;
        return (i >= 0 && i < _perkTable.Length) ? _perkTable[i] : _fallbackPerk;
    }

    public static string  NameFor(PerkType p)      => Loc.Get(DataFor(p).Name);
    private static string SubtitleFor(PerkType p)  => Loc.Get(DataFor(p).Subtitle);
    private static Color  ColorFor(PerkType p)      => DataFor(p).Col;
    private static string LetterFor(PerkType p)     => DataFor(p).Letter;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
        BodyExited  += OnBodyExited;
    }

    public override void _Process(double delta)
    {
        _shimmerT += (float)delta * 1.3f;
        QueueRedraw();
    }

    // ── Interaction ───────────────────────────────────────────────────────────

    private void OnBodyEntered(Node2D body)
    {
        if (body is not Player || _sold) return;
        HUD.Instance?.ShowInteractPrompt($"{NameFor(Perk)}  [{Cost}$]", Buy, this);
    }

    private void OnBodyExited(Node2D body)
    {
        if (body is Player)
            HUD.Instance?.HideInteractPrompt(this);
    }

    private void Buy()
    {
        if (_sold || GameManager.Instance?.SpendPoints(Cost) != true) return;
        _sold = true;
        HUD.Instance?.HideInteractPrompt(this);
        (GetTree().GetFirstNodeInGroup("player") as Player)?.ApplyPerk(Perk);
        // Jingle: high-pitch weapon-switch click as a "ding" — no dedicated audio file needed
        AudioManager.Instance?.PlaySfx("res://audio/sfx_weapon_switch.wav", 5f, 1.45f);
    }

    // ── Draw ──────────────────────────────────────────────────────────────────

    public override void _Draw()
    {
        Color col   = ColorFor(Perk);
        Color dim   = col.Darkened(_sold ? 0.65f : 0.28f);
        Color lite  = col.Lightened(0.32f);
        float alpha = _sold ? 0.50f : 1.0f;

        // Drop shadow
        DrawRect(new Rect2(-22f, -68f, 48f, 98f), new Color(0f, 0f, 0f, 0.28f));

        // Cabinet body
        DrawRect(new Rect2(-24f, -70f, 48f, 96f), new Color(0.07f, 0.07f, 0.09f));

        // Side 3D highlights
        DrawRect(new Rect2(-24f, -70f, 3f, 96f), new Color(col.R * 0.35f, col.G * 0.35f, col.B * 0.35f, 0.55f * alpha));
        DrawRect(new Rect2( 21f, -70f, 3f, 96f), new Color(0.03f, 0.03f, 0.04f, 0.85f));

        // Top colored panel
        DrawRect(new Rect2(-24f, -70f, 48f, 24f), new Color(col.R, col.G, col.B, alpha));
        DrawRect(new Rect2(-24f, -70f, 48f, 4f),  new Color(lite.R, lite.G, lite.B, 0.75f * alpha));
        DrawRect(new Rect2(-24f, -47f, 48f, 2f),  new Color(dim.R, dim.G, dim.B, alpha));

        // Perk name on top panel
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, -50f), NameFor(Perk).ToUpper(),
            HorizontalAlignment.Center, 56f, 8, new Color(1f, 1f, 1f, 0.95f * alpha));

        // Glass panel background
        DrawRect(new Rect2(-20f, -45f, 40f, 50f), new Color(0.10f, 0.12f, 0.16f, 0.95f));
        DrawRect(new Rect2(-20f, -45f, 40f, 50f), new Color(dim.R, dim.G, dim.B, 0.85f * alpha), false, 1.5f);

        if (!_sold)
        {
            // Shimmer
            float shimX = (Mathf.Sin(_shimmerT) * 0.5f + 0.5f) * 32f - 18f;
            DrawRect(new Rect2(shimX, -45f, 5f, 50f), new Color(1f, 1f, 1f, 0.035f));

            // Drink can
            DrawDrinkCan(col, dim, lite);

            // Perk letter (large, centered in lower half of glass)
            DrawString(ThemeDB.FallbackFont, new Vector2(0f, -12f), LetterFor(Perk),
                HorizontalAlignment.Center, 40f, 22, new Color(col.R, col.G, col.B, 0.80f));
        }
        else
        {
            // Sold overlay
            DrawRect(new Rect2(-18f, -43f, 36f, 46f), new Color(0f, 0f, 0f, 0.55f));
            DrawString(ThemeDB.FallbackFont, new Vector2(0f, -20f), Loc.Get("owned"),
                HorizontalAlignment.Center, 40f, 11, new Color(0.25f, 0.92f, 0.25f, 0.90f));
        }

        // Subtitle strip
        DrawRect(new Rect2(-20f, 5f, 40f, 12f), new Color(col.R, col.G, col.B, 0.18f * alpha));
        DrawString(ThemeDB.FallbackFont, new Vector2(0f, 14f), SubtitleFor(Perk),
            HorizontalAlignment.Center, 40f, 8, new Color(col.R, col.G, col.B, 0.72f * alpha));

        // Coin slot
        DrawRect(new Rect2(-8f, 18f, 16f, 4f), new Color(0.22f, 0.20f, 0.16f));
        DrawRect(new Rect2(-4f, 19f, 8f,  2f), new Color(0.08f, 0.08f, 0.09f));

        // Two buttons
        DrawRect(new Rect2(-18f, 24f, 14f, 8f), new Color(col.R, col.G, col.B, 0.75f * alpha));
        DrawRect(new Rect2(  4f, 24f, 14f, 8f), new Color(0.28f, 0.28f, 0.30f));
        DrawRect(new Rect2(-18f, 24f, 14f, 8f), new Color(lite.R, lite.G, lite.B, 0.45f * alpha), false, 1f);
        DrawRect(new Rect2(  4f, 24f, 14f, 8f), new Color(0.50f, 0.50f, 0.52f, 0.6f), false, 1f);

        // Price
        if (!_sold)
            DrawString(ThemeDB.FallbackFont, new Vector2(0f, 50f), $"${Cost}",
                HorizontalAlignment.Center, 48f, 9, new Color(0.85f, 0.85f, 0.82f, 0.88f));

        // Cabinet outline
        DrawRect(new Rect2(-24f, -70f, 48f, 96f), new Color(0f, 0f, 0f, 0.55f), false, 1.5f);
    }

    private void DrawDrinkCan(Color col, Color dim, Color lite)
    {
        // Can body
        DrawRect(new Rect2(-7f, -42f, 14f, 28f), new Color(col.R, col.G, col.B, 0.88f));
        // Left highlight
        DrawRect(new Rect2(-7f, -42f, 4f,  28f), new Color(lite.R, lite.G, lite.B, 0.40f));
        // Top dome
        DrawRect(new Rect2(-5f, -46f, 10f, 5f), new Color(col.R, col.G, col.B, 0.72f));
        DrawRect(new Rect2(-3f, -49f, 6f,  4f), new Color(lite.R, lite.G, lite.B, 0.60f));
        // Pull tab
        DrawRect(new Rect2(-1f, -51f, 2f, 4f), new Color(0.72f, 0.68f, 0.60f, 0.90f));
        // Label bands
        DrawRect(new Rect2(-7f, -35f, 14f, 12f), new Color(1f, 1f, 1f, 0.13f));
        DrawRect(new Rect2(-7f, -36f, 14f, 3f),  new Color(lite.R, lite.G, lite.B, 0.52f));
        DrawRect(new Rect2(-7f, -24f, 14f, 3f),  new Color(lite.R, lite.G, lite.B, 0.52f));
        // Can bottom
        DrawRect(new Rect2(-6f, -14f, 12f, 3f), new Color(dim.R, dim.G, dim.B, 0.72f));
    }
}
