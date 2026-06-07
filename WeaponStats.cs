using Godot;

// dati arma — tutte le definizioni stanno qui
public struct WeaponStats
{
    public string Name;
    public int    Damage;
    public float  FireRate;   // seconds between shots
    public int    MagSize;
    public int    Reserve;
    public float  ReloadTime;
    public int    Pellets;    // shotgun = multiple, others = 1
    public float  Spread;     // spread angle per pellet (shotgun/burst)

    // ── Wall-purchasable weapons ──────────────────────────────────────────────

    public static readonly WeaponStats Pistol = new()
    {
        Name = "Pistol", Damage = 50, FireRate = 0.35f,
        MagSize = 8, Reserve = 48, ReloadTime = 2.0f,
        Pellets = 1, Spread = 0f
    };

    public static readonly WeaponStats MP5 = new()
    {
        Name = "MP5", Damage = 22, FireRate = 0.09f,
        MagSize = 30, Reserve = 120, ReloadTime = 1.8f,
        Pellets = 1, Spread = 0f
    };

    public static readonly WeaponStats Shotgun = new()
    {
        Name = "Shotgun", Damage = 38, FireRate = 0.85f,
        MagSize = 6, Reserve = 36, ReloadTime = 3.0f,
        Pellets = 6, Spread = Mathf.DegToRad(7f)
    };

    // ── Mystery Box – exclusive weapons (COD Zombies inspired) ────────────────

    public static readonly WeaponStats AK47 = new()
    {
        Name = "AK-47", Damage = 55, FireRate = 0.14f,
        MagSize = 30, Reserve = 90, ReloadTime = 2.2f,
        Pellets = 1, Spread = 0f
    };

    public static readonly WeaponStats M16 = new()
    {
        // 3-round burst — simulated by 3 pellets with near-zero spread
        Name = "M16", Damage = 70, FireRate = 0.55f,
        MagSize = 30, Reserve = 90, ReloadTime = 2.2f,
        Pellets = 3, Spread = Mathf.DegToRad(0.6f)
    };

    public static readonly WeaponStats PPSH41 = new()
    {
        Name = "PPSH-41", Damage = 16, FireRate = 0.055f,
        MagSize = 71, Reserve = 284, ReloadTime = 2.4f,
        Pellets = 1, Spread = 0f
    };

    public static readonly WeaponStats M1919 = new()
    {
        Name = "M1919", Damage = 75, FireRate = 0.19f,
        MagSize = 125, Reserve = 250, ReloadTime = 5.0f,
        Pellets = 1, Spread = 0f
    };

    public static readonly WeaponStats Python = new()
    {
        Name = "Python", Damage = 160, FireRate = 0.50f,
        MagSize = 6, Reserve = 36, ReloadTime = 2.8f,
        Pellets = 1, Spread = 0f
    };

    public static readonly WeaponStats Thundergun = new()
    {
        // Iconic COD Zombies wonder weapon — massive damage, tiny mag
        Name = "Thundergun", Damage = 600, FireRate = 1.4f,
        MagSize = 3, Reserve = 12, ReloadTime = 3.5f,
        Pellets = 8, Spread = Mathf.DegToRad(18f)
    };

    public static readonly WeaponStats Crossbow = new()
    {
        // High single-shot damage, very slow
        Name = "Crossbow", Damage = 450, FireRate = 2.2f,
        MagSize = 1, Reserve = 15, ReloadTime = 2.6f,
        Pellets = 1, Spread = 0f
    };

    public static readonly WeaponStats Commando = new()
    {
        Name = "Commando", Damage = 62, FireRate = 0.10f,
        MagSize = 30, Reserve = 120, ReloadTime = 2.0f,
        Pellets = 1, Spread = 0f
    };

    public static readonly WeaponStats RPD = new()
    {
        Name = "RPD", Damage = 58, FireRate = 0.16f,
        MagSize = 100, Reserve = 300, ReloadTime = 5.2f,
        Pellets = 1, Spread = 0f
    };

    public static readonly WeaponStats RayGun = new()
    {
        Name = "Ray Gun", Damage = 220, FireRate = 0.48f,
        MagSize = 20, Reserve = 40, ReloadTime = 2.5f,
        Pellets = 1, Spread = 0f
    };

    // armi disponibili solo dalla mystery box
    public static readonly WeaponStats[] MysteryPool =
    {
        AK47, M16, PPSH41, M1919, Python,
        Thundergun, Crossbow, Commando, RPD, RayGun
    };

    // ── Pack-a-Punch ──────────────────────────────────────────────────────────

    // versione potenziata: nome†, 2.5× danno, 2× munizioni, 25% più veloce
    public WeaponStats PackAPunch() => new()
    {
        Name       = Name + "†",
        Damage     = (int)(Damage * 2.5f),
        FireRate   = FireRate   * 0.75f,
        MagSize    = MagSize    * 2,
        Reserve    = Reserve    * 2,
        ReloadTime = ReloadTime * 0.80f,
        Pellets    = Pellets,
        Spread     = Spread,
    };
}
