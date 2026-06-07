# MapLayoutData.gd
# Level-design data for 5 zombie-survival maps.
#
# USAGE (attach to any Node in your scene):
#
#   const MapLayouts = preload("res://MapLayoutData.gd")
#
#   func _ready() -> void:
#       for layout in MapLayouts.all_layouts():
#           print(layout.display_name)
#           # Player spawn
#           var ps := Marker2D.new()
#           ps.name = "PlayerSpawn"
#           ps.position = layout.player_spawn
#           add_child(ps)
#           # Zombie spawners
#           for i in layout.zombie_spawners.size():
#               var sp := Marker2D.new()
#               sp.name = "ZombieSpawner_%d" % i
#               sp.position = layout.zombie_spawners[i]
#               add_child(sp)
#           # Choke points (visual Area2D)
#           for cp in layout.choke_points:
#               var area := Area2D.new()
#               area.name = cp["label"]
#               area.position = cp["pos"]
#               var col := CollisionShape2D.new()
#               col.shape = RectangleShape2D.new()
#               col.shape.size = cp["size"]
#               area.add_child(col)
#               add_child(area)
#           # Safe zones (Area2D from Rect2)
#           for sz in layout.safe_zones:
#               var area := Area2D.new()
#               area.name = sz["label"]
#               var r: Rect2 = sz["rect"]
#               area.position = r.position + r.size * 0.5
#               var col := CollisionShape2D.new()
#               col.shape = RectangleShape2D.new()
#               col.shape.size = r.size
#               area.add_child(col)
#               add_child(area)
#
# All coordinates are in world-space units — same 1920 × 1720 grid used by
# the rest of this project (GameMap.cs, MiniMap.cs, etc.).
# ─────────────────────────────────────────────────────────────────────────────

class_name MapLayoutData
extends Resource

## Internal identifier (lowercase, no spaces)
@export var id: String = ""
## Human-readable name shown in UI
@export var display_name: String = ""

## Where the player spawns at game start
@export var player_spawn: Vector2 = Vector2.ZERO

## Zombie spawner positions — Marker2D nodes, WaveManager picks from them
@export var zombie_spawners: Array[Vector2] = []

## Choke points: narrow passages / door frames / bottlenecks.
## Each entry: { "pos": Vector2, "size": Vector2, "label": String }
## "size" is the approximate traversable opening (width × height).
@export var choke_points: Array[Dictionary] = []

## Safe / kite zones: wide areas where the player can regroup.
## Each entry: { "rect": Rect2, "label": String }
@export var safe_zones: Array[Dictionary] = []

## Terrain that slows movement (water, mud) — Rect2 world-space bounds.
## Apply a SpeedModifier when the player's centre is inside one.
@export var slow_zones: Array[Rect2] = []

## Impassable obstacle clusters (tree groves, rubble piles, wrecked vehicles).
## Approximate bounding Rect2 — place StaticBody2D / CollisionShape2D here.
@export var obstacle_clusters: Array[Rect2] = []


# ── Static factory — returns all 5 layouts ───────────────────────────────────
static func all_layouts() -> Array[MapLayoutData]:
	return [_bunker(), _mall(), _swamp(), _asylum(), _highway()]


# ─────────────────────────────────────────────────────────────────────────────
#  MAP 1 — Il Bunker Sotterraneo
#
#  Geometry (H-shape, 1920 × 1720 world):
#
#   [TL 400×400]──corr(120)──[ctrl 400×280]──corr(120)──[TR 400×400]
#        │                                                     │
#    left corr (120 wide)                            right corr (120 wide)
#        │                                                     │
#   [BL 400×400]──corr(120)──[ctrl   ↑   ]──corr(120)──[BR 400×400]
#
#  Rooms:
#    TL  Rect2(  40,  40, 400, 400)
#    TR  Rect2(1480,  40, 400, 400)
#    BL  Rect2(  40,1280, 400, 400)
#    BR  Rect2(1480,1280, 400, 400)
#    Control room  Rect2( 760, 720, 400, 280)
#  Corridors:
#    Left vert   Rect2( 160, 440, 120, 840)
#    Right vert  Rect2(1640, 440, 120, 840)
#    Top horiz   Rect2( 440, 160, 1040, 120)
#    Bot horiz   Rect2( 440,1440, 1040, 120)
#    Centre H    Rect2( 440, 800, 1040, 120)
# ─────────────────────────────────────────────────────────────────────────────
static func _bunker() -> MapLayoutData:
	var m := MapLayoutData.new()
	m.id           = "bunker_sotterraneo"
	m.display_name = "Il Bunker Sotterraneo"

	# ── Player Spawn ──────────────────────────────────────────────────────────
	# Exact centre of the control room (H cross-intersection)
	m.player_spawn = Vector2(960, 860)

	# ── Zombie Spawners ───────────────────────────────────────────────────────
	# 4 dead-end ventilation shafts — one per corner room
	m.zombie_spawners = [
		Vector2( 240,  80),   # TL north vent
		Vector2(1680,  80),   # TR north vent
		Vector2( 240,1640),   # BL south vent
		Vector2(1680,1640),   # BR south vent
	]

	# ── Choke Points ──────────────────────────────────────────────────────────
	# Door frames at corridor-to-room junctions + cave-in debris at H-centre
	m.choke_points = [
		{ "pos": Vector2( 440,  220), "size": Vector2(120,  40), "label": "Porta Accesso TL"            },
		{ "pos": Vector2(1480,  220), "size": Vector2(120,  40), "label": "Porta Accesso TR"            },
		{ "pos": Vector2( 440, 1500), "size": Vector2(120,  40), "label": "Porta Accesso BL"            },
		{ "pos": Vector2(1480, 1500), "size": Vector2(120,  40), "label": "Porta Accesso BR"            },
		{ "pos": Vector2( 440,  860), "size": Vector2(120,  40), "label": "Ingresso Corridoio Centrale Sx" },
		{ "pos": Vector2(1480,  860), "size": Vector2(120,  40), "label": "Ingresso Corridoio Centrale Dx" },
		{ "pos": Vector2( 800,  860), "size": Vector2( 80,  80), "label": "Franamento Centrale Sx (detriti)"  },
		{ "pos": Vector2(1080,  860), "size": Vector2( 80,  80), "label": "Franamento Centrale Dx (detriti)"  },
	]

	# ── Safe Zones ────────────────────────────────────────────────────────────
	# Control room: wide, but 4 corridor openings make it hard to hold
	m.safe_zones = [
		{ "rect": Rect2(760, 720, 400, 280), "label": "Sala di Controllo (4 ingressi esposti)" },
	]

	return m


# ─────────────────────────────────────────────────────────────────────────────
#  MAP 2 — Il Centro Commerciale Abbandonato
#
#  Geometry:
#    Central atrium  Rect2( 480,  440,  960, 840)   ← wide kite area
#    8 perimeter shops (each ~380×360 or ~380×840):
#      NW  Rect2(  40,  40,  380, 360)
#      N   Rect2( 480,  40,  960, 360)   (main north facade)
#      NE  Rect2(1480,  40,  380, 360)
#      W   Rect2(  40, 440,  380, 840)
#      E   Rect2(1480, 440,  380, 840)
#      SW  Rect2(  40,1320,  380, 360)
#      S   Rect2( 480,1320,  960, 360)   (main south entrance — destroyed)
#      SE  Rect2(1480,1320,  380, 360)
#    Mezzanine (upper balcony, dead end):
#      Rect2( 680, 520,  560, 160)   accessible only via escalators
# ─────────────────────────────────────────────────────────────────────────────
static func _mall() -> MapLayoutData:
	var m := MapLayoutData.new()
	m.id           = "centro_commerciale"
	m.display_name = "Il Centro Commerciale Abbandonato"

	# ── Player Spawn ──────────────────────────────────────────────────────────
	# Inside the barricaded NW shop — furthest from the main entrances
	m.player_spawn = Vector2(200, 200)

	# ── Zombie Spawners ───────────────────────────────────────────────────────
	# 6 points: broken shop windows on 3 sides + main south entrance
	m.zombie_spawners = [
		Vector2( 960,  60),   # North facade — skylight collapse
		Vector2(1840,  200),  # NE shop — shattered display window
		Vector2(1840,  860),  # E shop  — loading bay breach
		Vector2(1840, 1520),  # SE shop — emergency exit forced
		Vector2( 960, 1660),  # South main entrance — doors destroyed
		Vector2(  60, 1520),  # SW shop — back wall breach
	]

	# ── Choke Points ──────────────────────────────────────────────────────────
	# Half-lowered shutters at each shop mouth + escalator bottlenecks
	m.choke_points = [
		{ "pos": Vector2( 480,  420), "size": Vector2(200, 40), "label": "Saracinesca NW → Atrio"  },
		{ "pos": Vector2( 960,  420), "size": Vector2(200, 40), "label": "Saracinesca N  → Atrio"  },
		{ "pos": Vector2(1440,  420), "size": Vector2(200, 40), "label": "Saracinesca NE → Atrio"  },
		{ "pos": Vector2(1460,  860), "size": Vector2( 40,200), "label": "Saracinesca E  → Atrio"  },
		{ "pos": Vector2( 460,  860), "size": Vector2( 40,200), "label": "Saracinesca W  → Atrio"  },
		{ "pos": Vector2( 480, 1300), "size": Vector2(200, 40), "label": "Saracinesca SW → Atrio"  },
		{ "pos": Vector2( 960, 1300), "size": Vector2(200, 40), "label": "Saracinesca S  → Atrio"  },
		{ "pos": Vector2(1440, 1300), "size": Vector2(200, 40), "label": "Saracinesca SE → Atrio"  },
		{ "pos": Vector2( 720,  860), "size": Vector2( 80,200), "label": "Scale Mobili Sx (mezzanino cieco)" },
		{ "pos": Vector2(1200,  860), "size": Vector2( 80,200), "label": "Scale Mobili Dx (mezzanino cieco)" },
	]

	# ── Safe Zones ────────────────────────────────────────────────────────────
	m.safe_zones = [
		{ "rect": Rect2( 480,  440, 960, 840), "label": "Atrio Centrale (spazio kite, zombies da ogni lato)" },
		{ "rect": Rect2(  40,   40, 380, 360), "label": "Negozio NW Barricato (start, limitato)"             },
	]

	return m


# ─────────────────────────────────────────────────────────────────────────────
#  MAP 3 — La Palude Nebbiosa
#
#  Geometry (organic — no strict grid):
#    Palafitta (raised start platform) Rect2( 760,  40, 400, 240)
#    Central dry clearing              Rect2( 640, 660, 640, 480)
#    4 dry islands connected by bridges:
#      Island NW  Rect2(  40, 300, 560, 380)
#      Island NE  Rect2(1320, 300, 560, 380)
#      Island SW  Rect2(  40, 960, 480, 540)
#      Island SE  Rect2(1400, 960, 480, 540)
#    Slow water / deep mud fills the rest (~40% of map area)
#    Tree clusters at island edges (impassable, force narrow paths)
# ─────────────────────────────────────────────────────────────────────────────
static func _swamp() -> MapLayoutData:
	var m := MapLayoutData.new()
	m.id           = "palude_nebbiosa"
	m.display_name = "La Palude Nebbiosa"

	# ── Player Spawn ──────────────────────────────────────────────────────────
	# Centre of the raised wooden platform — north of the map
	m.player_spawn = Vector2(960, 160)

	# ── Zombie Spawners ───────────────────────────────────────────────────────
	# 5 mud-emergence points around the perimeter
	m.zombie_spawners = [
		Vector2(  80,  400),  # W edge — from deep mud
		Vector2(1840,  300),  # NE edge
		Vector2(1840, 1300),  # SE edge
		Vector2( 400, 1640),  # SW mud field
		Vector2(1500, 1640),  # S edge mud
	]

	# ── Choke Points ──────────────────────────────────────────────────────────
	# Narrow wooden bridges + tight passages between ancient tree trunks
	m.choke_points = [
		{ "pos": Vector2( 680,  340), "size": Vector2( 80, 160), "label": "Ponte Legno NW"            },
		{ "pos": Vector2(1240,  340), "size": Vector2( 80, 160), "label": "Ponte Legno NE"            },
		{ "pos": Vector2( 480,  820), "size": Vector2( 80, 160), "label": "Ponte Legno W"             },
		{ "pos": Vector2(1460,  820), "size": Vector2( 80, 160), "label": "Ponte Legno E"             },
		{ "pos": Vector2( 340,  700), "size": Vector2( 60, 100), "label": "Passaggio Alberi NW"       },
		{ "pos": Vector2(1580,  700), "size": Vector2( 60, 100), "label": "Passaggio Alberi NE"       },
		{ "pos": Vector2( 580, 1180), "size": Vector2( 60, 100), "label": "Passaggio Alberi SW"       },
		{ "pos": Vector2(1360, 1180), "size": Vector2( 60, 100), "label": "Passaggio Alberi SE"       },
		{ "pos": Vector2( 840,  280), "size": Vector2( 80,  40), "label": "Accesso Palafitta (scaletta)" },
	]

	# ── Safe Zones ────────────────────────────────────────────────────────────
	m.safe_zones = [
		{ "rect": Rect2( 760,  40, 400, 240), "label": "Palafitta Nord (rialzata, start)"                 },
		{ "rect": Rect2( 640, 660, 640, 480), "label": "Radura Centrale Asciutta (kite libero, no cover)" },
	]

	# ── Slow Zones (deep water / mud) ─────────────────────────────────────────
	m.slow_zones = [
		Rect2(  40,  280, 620, 360),  # NW water
		Rect2(1260,  280, 620, 360),  # NE water
		Rect2(  40,  820, 400, 600),  # W mud channel
		Rect2(1480,  820, 400, 600),  # E mud channel
		Rect2( 360, 1160, 380, 520),  # SW deep pool
		Rect2(1180, 1160, 380, 520),  # SE deep pool
		Rect2( 760,  840, 400, 260),  # Central marsh (centre of safe zone)
	]

	# ── Obstacle Clusters (tree groups — impassable) ─────────────────────────
	m.obstacle_clusters = [
		Rect2( 180,  500, 160, 200),  # NW grove
		Rect2(1580,  500, 160, 200),  # NE grove
		Rect2( 100,  960, 200, 180),  # W dense forest
		Rect2(1620,  960, 200, 180),  # E dense forest
		Rect2( 420, 1320, 140, 140),  # SW cluster
		Rect2(1360, 1320, 140, 140),  # SE cluster
	]

	return m


# ─────────────────────────────────────────────────────────────────────────────
#  MAP 4 — L'Ospedale Psichiatrico
#
#  Geometry (maze/grid):
#    Reception         Rect2(  40,  760, 360, 200)   ← player start
#    Central corridor  Rect2(  40,  820,1840,  80)   ← spine of the map
#    Patient rooms N   3 rooms above the corridor, each ~460×700
#      N1  Rect2(  40,  40, 440, 740)
#      N2  Rect2( 520,  40, 440, 740)
#      N3  Rect2(1000,  40, 440, 740)
#    Patient rooms S   3 rooms below the corridor, each ~460×600
#      S1  Rect2(  40,  940, 440, 680)
#      S2  Rect2( 520,  940, 440, 680)
#      S3  Rect2(1000,  940, 440, 680)
#    Chapel            Rect2(1480,  280, 400, 480)   ← safe zone E-top
#    Rec Room          Rect2(1480,  960, 400, 480)   ← safe zone E-bottom
#    Morgue            Rect2(1480, 1480, 400, 200)   ← zombie spawner
# ─────────────────────────────────────────────────────────────────────────────
static func _asylum() -> MapLayoutData:
	var m := MapLayoutData.new()
	m.id           = "ospedale_psichiatrico"
	m.display_name = "L'Ospedale Psichiatrico"

	# ── Player Spawn ──────────────────────────────────────────────────────────
	# Reception / accettazione — western end of the central corridor
	m.player_spawn = Vector2(160, 860)

	# ── Zombie Spawners ───────────────────────────────────────────────────────
	# 6 points: 3 patient room windows top, 2 bottom, 1 morgue
	m.zombie_spawners = [
		Vector2( 260,  60),   # Patient N1 — north window bars collapse
		Vector2( 740,  60),   # Patient N2 — north window
		Vector2(1220,  60),   # Patient N3 — north window
		Vector2( 260, 1660),  # Patient S1 — south window breach
		Vector2( 740, 1660),  # Patient S2 — south window breach
		Vector2(1680, 1580),  # Morgue — refrigerator door forced open
	]

	# ── Choke Points ──────────────────────────────────────────────────────────
	# Door frames along the corridor + debris pile at mid-corridor
	m.choke_points = [
		{ "pos": Vector2( 480,  820), "size": Vector2(40,  80), "label": "Porta N1 → Corridoio"              },
		{ "pos": Vector2( 480,  900), "size": Vector2(40,  80), "label": "Porta S1 → Corridoio"              },
		{ "pos": Vector2( 960,  820), "size": Vector2(40,  80), "label": "Porta N2 → Corridoio"              },
		{ "pos": Vector2( 960,  900), "size": Vector2(40,  80), "label": "Porta S2 → Corridoio"              },
		{ "pos": Vector2(1440,  820), "size": Vector2(40,  80), "label": "Porta N3 → Corridoio"              },
		{ "pos": Vector2(1440,  900), "size": Vector2(40,  80), "label": "Porta S3 → Corridoio"              },
		{ "pos": Vector2( 640,  820), "size": Vector2(120, 80), "label": "Accumulo Lettighe e Detriti"       },
		{ "pos": Vector2(1460,  820), "size": Vector2(40,  80), "label": "Porta Cappella (E-top)"            },
		{ "pos": Vector2(1460,  980), "size": Vector2(40,  80), "label": "Porta Sala Ricreativa (E-bottom)"  },
		{ "pos": Vector2(1460, 1480), "size": Vector2(40,  80), "label": "Porta Obitorio"                    },
	]

	# ── Safe Zones ────────────────────────────────────────────────────────────
	# Chapel and Rec Room: wide, very few exits — hard to reach but defensible
	m.safe_zones = [
		{ "rect": Rect2(1480,  280, 400, 480), "label": "Cappella (ampia, 1 sola uscita)"         },
		{ "rect": Rect2(1480,  960, 400, 480), "label": "Sala Ricreativa (ampia, 1 sola uscita)"  },
	]

	return m


# ─────────────────────────────────────────────────────────────────────────────
#  MAP 5 — La Base Militare Autostradale
#
#  Geometry (horizontal linear):
#    Road (3 lanes)    Rect2(  40,  640,1840, 440)  ← main play area
#    North flank       Rect2(  40,   40,1840, 560)  ← wire fence + tents
#    South flank       Rect2(  40, 1120,1840, 560)  ← wire fence + tents
#    Checkpoints (vertical jersey barriers + gaps):
#      CP1  x ≈ 460   gap at y=820 (width 80)
#      CP2  x ≈ 960   gap at y=820 (width 80)
#      CP3  x ≈ 1580  gap at y=820 (width 80)  ← last fortified outpost
#    Tent camp NE  Rect2(1300,  80, 540, 480)
#    Tent camp SE  Rect2(1300,1160, 540, 480)
# ─────────────────────────────────────────────────────────────────────────────
static func _highway() -> MapLayoutData:
	var m := MapLayoutData.new()
	m.id           = "base_militare"
	m.display_name = "La Base Militare Autostradale"

	# ── Player Spawn ──────────────────────────────────────────────────────────
	# Behind the first roadblock — far west, inside the road area
	m.player_spawn = Vector2(200, 860)

	# ── Zombie Spawners ───────────────────────────────────────────────────────
	# 5 points: wire-fence breaches (N+S mid) + tent camps (NE+SE) + east end
	m.zombie_spawners = [
		Vector2( 960,   80),  # North wire fence breach — mid
		Vector2( 960, 1640),  # South wire fence breach — mid
		Vector2(1600,  200),  # NE tent camp
		Vector2(1600, 1520),  # SE tent camp
		Vector2(1880,  860),  # East end — horde breakthrough
	]

	# ── Choke Points ──────────────────────────────────────────────────────────
	# Jersey barrier gaps (~80 wide) + narrow passages through vehicle wrecks
	m.choke_points = [
		{ "pos": Vector2( 460,  820), "size": Vector2( 80,  80), "label": "Varco Jersey CP1"                      },
		{ "pos": Vector2( 700,  820), "size": Vector2( 60,  80), "label": "Passaggio Rottami Camion"              },
		{ "pos": Vector2( 960,  820), "size": Vector2( 80,  80), "label": "Varco Jersey CP2"                      },
		{ "pos": Vector2(1260,  820), "size": Vector2( 80,  80), "label": "Varco Container Militare"              },
		{ "pos": Vector2(1580,  820), "size": Vector2( 80,  80), "label": "Varco Blindato CP3 (ultimo avamposto)" },
		{ "pos": Vector2( 960,  640), "size": Vector2(960,  40), "label": "Recinzione Filo Spinato Nord"          },
		{ "pos": Vector2( 960, 1080), "size": Vector2(960,  40), "label": "Recinzione Filo Spinato Sud"           },
	]

	# ── Safe Zones ────────────────────────────────────────────────────────────
	# First blockade (start, covered) + last outpost (death trap if breached)
	m.safe_zones = [
		{ "rect": Rect2(  40,  640, 400, 440), "label": "Primo Blocco Stradale (start, coperto)"              },
		{ "rect": Rect2(1600,  640, 280, 440), "label": "Ultimo Avamposto (trappola mortale se violato)"       },
	]

	# ── Obstacle Clusters (wrecked vehicles, containers, jersey barriers) ─────
	m.obstacle_clusters = [
		Rect2( 420,  640, 120,  80),  # Truck wreck #1 — north lane
		Rect2( 600,  680,  80, 140),  # Container A — mid
		Rect2( 880,  660, 140,  80),  # Jersey barrier block 2 — north
		Rect2(1200,  660, 120,  80),  # APC wreck — north lane
		Rect2(1380,  700,  80, 140),  # Container B — mid
		Rect2( 420,  980, 120,  80),  # Truck wreck #1 — south lane mirror
		Rect2( 880,  980, 140,  80),  # Jersey barrier block 2 — south
		Rect2(1200,  980, 120,  80),  # Jersey south
	]

	return m
