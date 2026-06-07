// Last Human — player controller
// twin-stick, armi, perk, down system, granate
// TODO: questo file è diventato troppo lungo, andrebbe splittato
using Godot;

public partial class Player : CharacterBody2D
{
	[Export] public float Speed         = 200f;
	[Export] public float KnifeRangeExp = 110f;  // pixels
	[Export] public int   KnifeDmgExp   = 100;
	[Export] public float RegenDelayExp = 6f;    // seconds after last hit before regen starts
	[Export] public float RegenRateExp  = 8f;    // HP per second

	[Signal] public delegate void HealthChangedEventHandler(int health, int maxHealth);
	[Signal] public delegate void AmmoChangedEventHandler(int current, int reserve, string weaponName);
	[Signal] public delegate void SecondaryWeaponChangedEventHandler(string name, int ammo, int reserve);
	[Signal] public delegate void PlayerDiedEventHandler();

	public int Health    { get; private set; }
	public int MaxHealth { get; private set; } = 100;

	// ── Perks ────────────────────────────────────────────────────────────────
	public bool HasJuggernog   { get; private set; }
	public bool HasSpeedCola   { get; private set; }
	public bool HasDoubleTap   { get; private set; }
	public bool HasStaminUp    { get; private set; }

	private WeaponStats  _weapon  = WeaponStats.Pistol;
	private int          _currentAmmo;
	private int          _reserveAmmo;

	// Secondary weapon slot
	private WeaponStats? _holsteredWeapon;
	private int          _holsteredAmmo;
	private int          _holsteredReserve;
	private bool        _canShoot    = true;
	private bool        _isReloading = false;
	private bool        _canKnife    = true;
	private Timer       _fireTimer;
	private Timer       _reloadTimer;
	private Timer       _knifeTimer;

	// ── Health regen ──────────────────────────────────────────────────────────
	private Timer _regenDelayTimer;
	private bool        _regenActive = false;
	private float       _regenAccum  = 0f;
	private PackedScene _bulletScene;
	private Marker2D    _gunPoint;

	// KnifeRange and KnifeDamage now come from [Export] fields KnifeRangeExp / KnifeDmgExp

	// ── Grenades ──────────────────────────────────────────────────────────────
	private int         _grenadeCount    = 3;
	private const int   MaxGrenades      = 3;
	private PackedScene _grenadeScene;
	private bool        _canThrowGrenade = true;
	private Timer       _grenadeTimer;

	// Twin-stick (mobile)
	private Vector2 _aimDirection   = Vector2.Zero;
	private bool    _aimStickActive = false;

	// Mobile button references (for disconnect in _ExitTree)
	private Button _knifeBtnRef;
	private Button _reloadBtnRef;
	private Button _swapBtnRef;
	private Button _grenadeBtnRef;

	// Camera / room tracking
	private Camera2D    _camera;
	private int         _currentRoom = 1;

	// Pack-a-Punch room teleport
	private Vector2 _papReturnPos;

	// Dynamic lights
	private PointLight2D _playerLight;
	private PointLight2D _muzzleLight;

	public override void _Ready()
	{
		Health = MaxHealth;
		AddToGroup("player");

		_bulletScene = GD.Load<PackedScene>("res://bullet.tscn");
		_gunPoint    = GetNode<Marker2D>("GunPoint");

		_fireTimer = new Timer { WaitTime = _weapon.FireRate, OneShot = true };
		_fireTimer.Timeout += () => _canShoot = true;
		AddChild(_fireTimer);

		_reloadTimer = new Timer { WaitTime = _weapon.ReloadTime, OneShot = true };
		_reloadTimer.Timeout += FinishReload;
		AddChild(_reloadTimer);

		_knifeTimer = new Timer { WaitTime = 0.8f, OneShot = true };
		_knifeTimer.Timeout += () => _canKnife = true;
		AddChild(_knifeTimer);

		_grenadeScene = GD.Load<PackedScene>("res://grenade.tscn");
		_grenadeTimer = new Timer { WaitTime = 0.7f, OneShot = true };
		_grenadeTimer.Timeout += () => _canThrowGrenade = true;
		AddChild(_grenadeTimer);

		_regenDelayTimer = new Timer { WaitTime = RegenDelayExp, OneShot = true };
		_regenDelayTimer.Timeout += () => _regenActive = true;
		AddChild(_regenDelayTimer);

		_camera = GetNode<Camera2D>("Camera2D");
		UpdateCameraLimits(1);

		// ── Dynamic lighting ─────────────────────────────────────────────────
		var lightTex = CreateLightTexture();
		_playerLight = new PointLight2D
		{
			Texture      = lightTex,
			TextureScale = 5.5f,
			Energy       = 1.2f,
			Color        = new Color(0.92f, 0.88f, 0.78f),
		};
		AddChild(_playerLight);

		_muzzleLight = new PointLight2D
		{
			Texture      = lightTex,
			TextureScale = 1.8f,
			Energy       = 0f,
			Color        = new Color(1f, 0.90f, 0.55f),
		};
		AddChild(_muzzleLight);

		EquipWeapon(WeaponStats.Pistol);
		CallDeferred(MethodName.ConnectAimJoystick);
		CallDeferred(MethodName.ConnectButtons);
	}

	private static Texture2D CreateLightTexture(int size = 128)
	{
		var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
		float c = size * 0.5f;
		for (int y = 0; y < size; y++)
		for (int x = 0; x < size; x++)
		{
			float d = new Vector2(x - c, y - c).Length() / c;
			float a = Mathf.Pow(Mathf.Clamp(1f - d, 0f, 1f), 1.6f);
			img.SetPixel(x, y, new Color(1f, 1f, 1f, a));
		}
		return ImageTexture.CreateFromImage(img);
	}

	// ── Weapon ───────────────────────────────────────────────────────────────

	// ── Two-slot weapon system ────────────────────────────────────────────────

	public void EquipWeapon(WeaponStats stats)
	{
		// Pack-a-Punch: upgrade primary in-place, keep ammo counts
		if (stats.Name == _weapon.Name + "†")
		{
			_weapon = stats;
			_canShoot = true;
			_fireTimer.Stop();
			_reloadTimer.Stop();
			_fireTimer.WaitTime   = HasDoubleTap ? stats.FireRate   * 0.5f : stats.FireRate;
			_reloadTimer.WaitTime = HasSpeedCola ? stats.ReloadTime * 0.5f : stats.ReloadTime;
			EmitSignal(SignalName.AmmoChanged, _currentAmmo, _reserveAmmo, _weapon.Name);
			return;
		}

		// Refill primary: weapon already in hand
		if (_weapon.Name == stats.Name)
		{
			_currentAmmo = stats.MagSize;
			_reserveAmmo = stats.Reserve;
			_isReloading = false;
			_reloadTimer.Stop();
			EmitSignal(SignalName.AmmoChanged, _currentAmmo, _reserveAmmo, _weapon.Name);
			return;
		}

		// Refill secondary: weapon in holster
		if (_holsteredWeapon?.Name == stats.Name)
		{
			_holsteredAmmo    = stats.MagSize;
			_holsteredReserve = stats.Reserve;
			EmitSecondaryChanged();
			return;
		}

		// New weapon: holster current primary, equip the new one
		_holsteredWeapon  = _weapon;
		_holsteredAmmo    = _currentAmmo;
		_holsteredReserve = _reserveAmmo;

		_weapon      = stats;
		_currentAmmo = stats.MagSize;
		_reserveAmmo = stats.Reserve;
		_isReloading = false;
		_canShoot    = true;
		_fireTimer.Stop();
		_reloadTimer.Stop();
		_fireTimer.WaitTime   = HasDoubleTap ? stats.FireRate   * 0.5f : stats.FireRate;
		_reloadTimer.WaitTime = HasSpeedCola ? stats.ReloadTime * 0.5f : stats.ReloadTime;

		EmitSignal(SignalName.AmmoChanged, _currentAmmo, _reserveAmmo, _weapon.Name);
		EmitSecondaryChanged();
	}

	// scambia arma primaria/secondaria
	public void SwitchWeapon()
	{
		if (_holsteredWeapon == null) return;

		(var sw, int sa, int sr) = (_holsteredWeapon.Value, _holsteredAmmo, _holsteredReserve);

		_holsteredWeapon  = _weapon;
		_holsteredAmmo    = _currentAmmo;
		_holsteredReserve = _reserveAmmo;

		_weapon      = sw;
		_currentAmmo = sa;
		_reserveAmmo = sr;
		_isReloading = false;
		_canShoot    = true;
		_fireTimer.Stop();
		_reloadTimer.Stop();
		_fireTimer.WaitTime   = HasDoubleTap ? _weapon.FireRate   * 0.5f : _weapon.FireRate;
		_reloadTimer.WaitTime = HasSpeedCola ? _weapon.ReloadTime * 0.5f : _weapon.ReloadTime;

		EmitSignal(SignalName.AmmoChanged, _currentAmmo, _reserveAmmo, _weapon.Name);
		EmitSecondaryChanged();
		AudioManager.Instance?.PlaySfx("res://audio/sfx_weapon_switch.wav", -8f);
	}

	private void EmitSecondaryChanged()
	{
		if (_holsteredWeapon == null)
			EmitSignal(SignalName.SecondaryWeaponChanged, "", 0, 0);
		else
			EmitSignal(SignalName.SecondaryWeaponChanged, _holsteredWeapon.Value.Name, _holsteredAmmo, _holsteredReserve);
	}

	// ── Joystick ──────────────────────────────────────────────────────────────

	private void ConnectAimJoystick()
	{
		var nodes = GetTree().GetNodesInGroup("aim_joystick");
		if (nodes.Count > 0)
			nodes[0].Connect("direction_changed", new Callable(this, MethodName.OnAimDirectionChanged));
	}

	private void OnAimDirectionChanged(Vector2 dir)
	{
		_aimDirection   = dir;
		_aimStickActive = dir.LengthSquared() > 0.01f;
	}

	private void ConnectButtons()
	{
		if (GetTree().Root.FindChild("KnifeButton",   true, false) is Button kb)
		{ _knifeBtnRef   = kb; kb.Pressed += TriggerKnife;   }
		if (GetTree().Root.FindChild("ReloadButton",  true, false) is Button rb)
		{ _reloadBtnRef  = rb; rb.Pressed += TriggerReload;  }
		if (GetTree().Root.FindChild("SwapButton",    true, false) is Button sb)
		{ _swapBtnRef    = sb; sb.Pressed += SwitchWeapon;   }
		if (GetTree().Root.FindChild("GrenadeButton", true, false) is Button gb)
		{ _grenadeBtnRef = gb; gb.Pressed += ThrowGrenade;   }
	}

	public override void _ExitTree()
	{
		if (_knifeBtnRef   != null && IsInstanceValid(_knifeBtnRef))   _knifeBtnRef.Pressed   -= TriggerKnife;
		if (_reloadBtnRef  != null && IsInstanceValid(_reloadBtnRef))  _reloadBtnRef.Pressed  -= TriggerReload;
		if (_swapBtnRef    != null && IsInstanceValid(_swapBtnRef))    _swapBtnRef.Pressed    -= SwitchWeapon;
		if (_grenadeBtnRef != null && IsInstanceValid(_grenadeBtnRef)) _grenadeBtnRef.Pressed -= ThrowGrenade;
	}

	// ── Loop ─────────────────────────────────────────────────────────────────

	public override void _Process(double delta)
	{
		int room = GetCurrentRoom();
		if (room != _currentRoom)
		{
			_currentRoom = room;
			UpdateCameraLimits(room);
		}

		// Death Machine HUD timer
		if (_deathMachineActive && _deathMachineHud != null && IsInstanceValid(_deathMachineHud)
		    && _deathMachineTimer != null && IsInstanceValid(_deathMachineTimer))
		{
			float left = (float)_deathMachineTimer.TimeLeft;
			int   bars = (int)(left / 30f * 20f); // 20 chars = full bar
			_deathMachineHud.Text = Loc.Fmt("dm_hud", new string('|', Mathf.Max(1, bars)), $"{left:0}");
		}

		if (!_regenActive || Health >= MaxHealth) return;

		_regenAccum += RegenRateExp * (float)delta;
		if (_regenAccum < 1f) return;

		int gain    = (int)_regenAccum;
		_regenAccum -= gain;
		Health       = Mathf.Min(MaxHealth, Health + gain);
		EmitSignal(SignalName.HealthChanged, Health, MaxHealth);
		if (Health >= MaxHealth) _regenActive = false;
	}

	public override void _PhysicsProcess(double delta)
	{
		HandleMovement();
		HandleAimAndShoot();
	}

	private void HandleMovement()
	{
		Vector2 dir = new Vector2(
			Input.GetAxis("ui_left", "ui_right"),
			Input.GetAxis("ui_up",   "ui_down")
		).Normalized();
		Velocity = dir * Speed;
		MoveAndSlide();

		// On mobile: rotate toward movement direction when the right stick is not active
		if (OS.HasFeature("mobile") && !_aimStickActive && dir != Vector2.Zero)
			Rotation = dir.Angle();
	}

	private void HandleAimAndShoot()
	{

		if (_aimStickActive)
		{
			Rotation = _aimDirection.Angle();
			if (_canShoot && !_isReloading) Shoot();
		}
	}

	// ── Perks ─────────────────────────────────────────────────────────────────

	public void ApplyPerk(PerkType perk)
	{
		switch (perk)
		{
			case PerkType.Juggernog:
				if (HasJuggernog) return;
				HasJuggernog = true;
				MaxHealth    = 250;
				Health       = Mathf.Min(Health + 150, MaxHealth);
				EmitSignal(SignalName.HealthChanged, Health, MaxHealth);
				break;
			case PerkType.SpeedCola:
				if (HasSpeedCola) return;
				HasSpeedCola          = true;
				_reloadTimer.WaitTime = _weapon.ReloadTime * 0.5f;
				break;
			case PerkType.DoubleTap:
				if (HasDoubleTap) return;
				HasDoubleTap        = true;
				_fireTimer.WaitTime = _weapon.FireRate * 0.5f;
				break;
			case PerkType.StaminUp:
				if (HasStaminUp) return;
				HasStaminUp = true;
				Speed      *= 1.35f;
				break;
		}
		HUD.Instance?.UpdatePerks(this);
	}

	// ── Weapon slot read-only access (used by MysteryBox) ───────────────────

	public string ActiveWeaponName    => _weapon.Name;
	public string HolsteredWeaponName => _holsteredWeapon?.Name ?? "";

	// sostituisce solo l'arma attiva
	public void EquipInActiveSlot(WeaponStats stats)
	{
		_weapon      = stats;
		_currentAmmo = stats.MagSize;
		_reserveAmmo = stats.Reserve;
		_isReloading = false;
		_canShoot    = true;
		_fireTimer.Stop();
		_reloadTimer.Stop();
		_fireTimer.WaitTime   = HasDoubleTap ? stats.FireRate   * 0.5f : stats.FireRate;
		_reloadTimer.WaitTime = HasSpeedCola ? stats.ReloadTime * 0.5f : stats.ReloadTime;
		EmitSignal(SignalName.AmmoChanged, _currentAmmo, _reserveAmmo, _weapon.Name);
	}

	// metti arma nello slot secondario
	public void EquipInHolsterSlot(WeaponStats stats)
	{
		_holsteredWeapon  = stats;
		_holsteredAmmo    = stats.MagSize;
		_holsteredReserve = stats.Reserve;
		EmitSecondaryChanged();
	}

	// ── Pack-a-Punch ──────────────────────────────────────────────────────────

	public bool IsWeaponPaPd() => _weapon.Name.EndsWith("†");

	public void PackAPunchWeapon()
	{
		if (IsWeaponPaPd()) return;
		EquipWeapon(_weapon.PackAPunch());
	}

	// ── Ammo refill (Max Ammo power-up) ──────────────────────────────────────

	public void RefillAmmo()
	{
		// Refill primary
		_currentAmmo = _weapon.MagSize;
		_reserveAmmo = _weapon.Reserve;
		_isReloading = false;
		_reloadTimer.Stop();
		EmitSignal(SignalName.AmmoChanged, _currentAmmo, _reserveAmmo, _weapon.Name);

		// Refill holstered weapon
		if (_holsteredWeapon != null)
		{
			_holsteredAmmo    = _holsteredWeapon.Value.MagSize;
			_holsteredReserve = _holsteredWeapon.Value.Reserve;
			EmitSecondaryChanged();
		}

		RefillGrenades();
	}

	// ── Grenades ──────────────────────────────────────────────────────────────

	public void ThrowGrenade()
	{
		if (!_canThrowGrenade || _grenadeCount <= 0 || _grenadeScene == null) return;

		_grenadeCount--;
		_canThrowGrenade = false;
		_grenadeTimer.Start();
		HUD.Instance?.UpdateGrenades(_grenadeCount);

		var grenade = _grenadeScene.Instantiate<Grenade>();
		GetTree().CurrentScene.AddChild(grenade);
		grenade.GlobalPosition = _gunPoint.GlobalPosition;

		// Aim toward mouse (desktop) or forward (mobile)
		Vector2 dir = OS.HasFeature("mobile")
			? new Vector2(Mathf.Cos(Rotation), Mathf.Sin(Rotation))
			: (GetGlobalMousePosition() - _gunPoint.GlobalPosition).Normalized();

		grenade.Launch(dir);
	}

	public void RefillGrenades()
	{
		_grenadeCount = MaxGrenades;
		HUD.Instance?.UpdateGrenades(_grenadeCount);
	}

	public string GetWeaponName() => _weapon.Name;

	// ── Pentagon Thief weapon-theft API ──────────────────────────────────────

	// usato dal Pentagon Thief per rubare l'arma secondaria
	public bool TryStealSecondaryWeapon(out WeaponStats stats, out int ammo, out int reserve)
	{
		if (_holsteredWeapon == null)
		{
			stats  = default;
			ammo   = 0;
			reserve = 0;
			return false;
		}
		stats   = _holsteredWeapon.Value;
		ammo    = _holsteredAmmo;
		reserve = _holsteredReserve;

		_holsteredWeapon  = null;
		_holsteredAmmo    = 0;
		_holsteredReserve = 0;
		EmitSecondaryChanged();
		return true;
	}

	// restituisce l'arma rubata
	public void RestoreSecondaryWeapon(WeaponStats stats, int ammo, int reserve)
	{
		_holsteredWeapon  = stats;
		_holsteredAmmo    = ammo;
		_holsteredReserve = reserve;
		EmitSecondaryChanged();
	}

	// ── Knife ─────────────────────────────────────────────────────────────────

	public void TriggerKnife()
	{
		if (!_canKnife) return;
		_canKnife = false;
		_knifeTimer.Start();

		foreach (var node in GetTree().GetNodesInGroup("zombie"))
			if (node is Zombie z
				&& z.GlobalPosition.DistanceTo(GlobalPosition) < KnifeRangeExp
				&& !WallBetween(GlobalPosition, z.GlobalPosition))
				z.TakeDamage(KnifeDmgExp, DamageType.Knife);
	}

	// ── Camera room tracking ─────────────────────────────────────────────────

	// teletrasporto nella stanza PaP
	public void TeleportToPaP()
	{
		_papReturnPos = GlobalPosition;
		GlobalPosition = PaPRoom.PlayerEntry;
		GameManager.PlayerInPaPRoom = true;
		_currentRoom = 6;
		UpdateCameraLimits(6);
	}

	// ritorno dalla stanza PaP
	public void ReturnFromPaP()
	{
		GlobalPosition = _papReturnPos;
		GameManager.PlayerInPaPRoom = false;
		// _Process will detect room change on the next tick and snap camera limits
	}

	private int GetCurrentRoom()
	{
		var pos = GlobalPosition;
		if (GameMap.PaPRoomBounds.HasPoint(pos)) return 6;
		// Non-Bunker themes have no room subdivision — full map, camera room stays 1
		if (GameMap.CurrentTheme != GameMap.MapTheme.Bunker) return 1;
		if (GameMap.Room5.HasPoint(pos)) return 5;
		if (GameMap.Room4.HasPoint(pos)) return 4;
		if (GameMap.Room3.HasPoint(pos)) return 3;
		if (GameMap.Room2.HasPoint(pos)) return 2;
		if (GameMap.Room1.HasPoint(pos)) return 1;
		return _currentRoom; // inside a door gap — keep current room, no camera snap
	}

	private void UpdateCameraLimits(int room)
	{
		if (room == 6)
		{
			_camera.LimitLeft   = (int)GameMap.PaPRoomBounds.Position.X;
			_camera.LimitTop    = (int)GameMap.PaPRoomBounds.Position.Y;
			_camera.LimitRight  = (int)GameMap.PaPRoomBounds.End.X;
			_camera.LimitBottom = (int)GameMap.PaPRoomBounds.End.Y;
			return;
		}
		if (GameMap.CurrentTheme != GameMap.MapTheme.Bunker)
		{
			_camera.LimitLeft   = 0;
			_camera.LimitTop    = 0;
			_camera.LimitRight  = 1920;
			_camera.LimitBottom = 1720;
			return;
		}
		Rect2 r = room switch
		{
			2 => GameMap.Room2,
			3 => GameMap.Room3,
			4 => GameMap.Room4,
			5 => GameMap.Room5,
			_ => GameMap.Room1,
		};
		_camera.LimitLeft   = (int)r.Position.X;
		_camera.LimitTop    = (int)r.Position.Y;
		_camera.LimitRight  = (int)r.End.X;
		_camera.LimitBottom = (int)r.End.Y;
	}

	// ── Death Machine ───────────────────────────────────────────────────

	private const float DeathMachineDmgPerShot = 200f;
	private const float DeathMachineFireRate   = 0.05f;  // 20/sec
	private bool  _deathMachineActive = false;
	private Timer _deathMachineTimer;
	private Label _deathMachineHud;

	public void ActivateDeathMachine(float duration)
	{
		_deathMachineActive = true;

		// HUD yellow timer bar label (simple text bar)
		if (_deathMachineHud == null)
		{
			_deathMachineHud = new Label { ZIndex = 190 };
			_deathMachineHud.AddThemeFontSizeOverride("font_size", 18);
			_deathMachineHud.AddThemeColorOverride("font_color", new Color(1f, 0.75f, 0f));
			_deathMachineHud.Position = new Vector2(16f, 90f);
			HUD.Instance?.AddChild(_deathMachineHud);
		}

		_deathMachineTimer?.Stop();
		_deathMachineTimer?.QueueFree();
		_deathMachineTimer = new Timer { WaitTime = duration, OneShot = true };
		_deathMachineTimer.Timeout += () => { if (IsInstanceValid(this)) DeactivateDeathMachine(); };
		AddChild(_deathMachineTimer);
		_deathMachineTimer.Start();

		_fireTimer.WaitTime = DeathMachineFireRate;
		AudioManager.Instance?.PlaySfx("res://audio/sfx_pistol.mp3", 2f, 0.5f);
	}

	private void DeactivateDeathMachine()
	{
		_deathMachineActive = false;
		_fireTimer.WaitTime = HasDoubleTap ? _weapon.FireRate * 0.5f : _weapon.FireRate;
		if (_deathMachineHud != null && IsInstanceValid(_deathMachineHud))
		{
			_deathMachineHud.QueueFree();
			_deathMachineHud = null;
		}
	}

	// ── Haptic feedback ──────────────────────────────────────────────────────

	private static void Vibrate(int ms)
	{
		if (OS.HasFeature("mobile")) Input.VibrateHandheld(ms);
	}

	// ── Wall occlusion check ─────────────────────────────────────────────────

	private bool WallBetween(Vector2 from, Vector2 to)
	{
		var space = GetWorld2D().DirectSpaceState;
		var query = PhysicsRayQueryParameters2D.Create(from, to, 8u);
		query.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
		return space.IntersectRay(query).Count > 0;
	}

	// ── Reload (public for mobile button) ───────────────────────────────────

	public void TriggerReload() => StartReload();

	// ── Shoot ─────────────────────────────────────────────────────────────────

	private void PlayShootSound()
	{
		bool isPaP = _weapon.Name.EndsWith("†");
		string n   = _weapon.Name.TrimEnd('†');
		string path = n switch
		{
			"Pistol"  => "res://audio/sfx_pistol.mp3",
			"MP5"     => "res://audio/sfx_rifle.mp3",
			"AK-47"   => "res://audio/sfx_rifle.mp3",
			"Shotgun" => "res://audio/sfx_shotgun.wav",
			"Ray Gun" => "res://audio/sfx_raygun.wav",
			_         => "res://audio/sfx_pistol.mp3",
		};
		// PaP weapons: louder + deeper pitch = heavier, more powerful feel
		float vol   = isPaP ? -2f  : -6f;
		float pitch = isPaP ? (float)GD.RandRange(0.75, 0.85) : (float)GD.RandRange(0.97, 1.03);
		AudioManager.Instance?.PlaySfx(path, vol, pitch);
	}

	private void Shoot()
	{
		// Death Machine: infinite ammo, 200 dmg, no spread, no reload
		if (_deathMachineActive)
		{
			_canShoot = false;
			_fireTimer.Start();
			AudioManager.Instance?.PlaySfx("res://audio/sfx_rifle.mp3", -2f, (float)GD.RandRange(0.92, 1.08));
			Vibrate(6);
			var dmBullet = _bulletScene.Instantiate<Bullet>();
			dmBullet.Rotation   = GlobalRotation;
			dmBullet.Position   = _gunPoint.GlobalPosition;
			GetTree().CurrentScene.AddChild(dmBullet);
			dmBullet.Damage     = (int)DeathMachineDmgPerShot;
			dmBullet.IsUpgraded = true;
			return;
		}

		if (_currentAmmo <= 0) { if (!_isReloading) StartReload(); return; }

		_currentAmmo--;
		_canShoot = false;
		_fireTimer.Start();
		PlayShootSound();
		Vibrate(8);

		// Muzzle flash — purple for PaP weapons, warm yellow for standard
		if (_muzzleLight != null)
		{
			bool isPaP = _weapon.Name.EndsWith("†");
			_muzzleLight.Color    = isPaP
				? new Color(0.70f, 0.20f, 1.00f)   // violet for upgraded
				: new Color(1.00f, 0.90f, 0.55f);   // warm yellow for standard
			_muzzleLight.Position = new Vector2(Mathf.Cos(GlobalRotation), Mathf.Sin(GlobalRotation)) * 30f;
			_muzzleLight.Energy   = 2.5f;
			var ft = CreateTween();
			ft.TweenProperty(_muzzleLight, "energy", 0f, 0.08f);
		}

		for (int i = 0; i < _weapon.Pellets; i++)
		{
			float spread = 0f;
			if (_weapon.Pellets > 1)
				spread = (i - _weapon.Pellets / 2) * _weapon.Spread;

			var bullet = _bulletScene.Instantiate<Bullet>();

			// ⚠ Both Rotation AND Position BEFORE AddChild — Bullet._Ready() reads both
			bullet.Rotation = GlobalRotation + spread;
			bullet.Position = _gunPoint.GlobalPosition; // parent is scene root at (0,0) so Position == GlobalPosition
			GetTree().CurrentScene.AddChild(bullet);
			bullet.Damage     = _weapon.Damage;
			bullet.IsUpgraded = _weapon.Name.EndsWith("†");
		}

		EmitSignal(SignalName.AmmoChanged, _currentAmmo, _reserveAmmo, _weapon.Name);
		if (_currentAmmo == 0 && _reserveAmmo > 0) StartReload();
	}

	// ── Reload ────────────────────────────────────────────────────────────────

	private void StartReload()
	{
		if (_isReloading || _currentAmmo == _weapon.MagSize || _reserveAmmo <= 0) return;
		_isReloading = true;
		_reloadTimer.Start();
		AudioManager.Instance?.PlaySfx("res://audio/sfx_reload.mp3", -8f);
		EmitSignal(SignalName.AmmoChanged, _currentAmmo, _reserveAmmo, _weapon.Name);
	}

	private void FinishReload()
	{
		int needed    = _weapon.MagSize - _currentAmmo;
		int available = Mathf.Min(needed, _reserveAmmo);
		_currentAmmo  += available;
		_reserveAmmo  -= available;
		_isReloading   = false;
		EmitSignal(SignalName.AmmoChanged, _currentAmmo, _reserveAmmo, _weapon.Name);
	}

	// ── Damage ────────────────────────────────────────────────────────────────

	public void TakeDamage(int amount)
	{
		if (_isDead) return;

		// Stop regen, restart the delay timer on every hit
		_regenActive = false;
		_regenAccum  = 0f;
		_regenDelayTimer.Start();

		Health = Mathf.Max(0, Health - amount);
		EmitSignal(SignalName.HealthChanged, Health, MaxHealth);
		HUD.Instance?.ShowDamageFlash();
		Vibrate(22);
		TriggerCameraShake(10f, 0.25f);

		if (Health <= 0 && !_isDead)
		{
			_isDead = true;
			SetProcess(false);
			SetPhysicsProcess(false);
			_fireTimer?.Stop();
			_reloadTimer?.Stop();
			_regenDelayTimer?.Stop();
			_grenadeTimer?.Stop();
			_knifeTimer?.Stop();
			EmitSignal(SignalName.PlayerDied);
			GameManager.Instance?.TriggerGameOver();
			QueueFree();
			return;
		}
	}

	// ── Camera shake ─────────────────────────────────────────────────────────

	// pubblico per il nuke
	public void TriggerCameraShake(float intensity, float duration)
	{
		var tween = CreateTween();
		int steps = 8;
		float stepTime = duration / steps;
		for (int i = 0; i < steps; i++)
		{
			float ox = (float)GD.RandRange(-intensity, intensity);
			float oy = (float)GD.RandRange(-intensity, intensity);
			// Decay toward zero over the shake
			float decay = 1f - (float)i / steps;
			tween.TweenProperty(_camera, "offset", new Vector2(ox * decay, oy * decay), stepTime);
		}
		tween.TweenProperty(_camera, "offset", Vector2.Zero, stepTime * 0.5f);
	}

	private bool _isDead = false;
}
