// localizzazione EN/IT — tutte le stringhe visibili del gioco
using System.Collections.Generic;

public static class Loc
{
    public enum Lang { EN, IT }
    public static Lang Current = Lang.EN;

    public static string Get(string key) =>
        Current == Lang.IT && _it.TryGetValue(key, out var it) ? it
        : _en.TryGetValue(key, out var en) ? en : key;

    // format con argomenti
    public static string Fmt(string key, params object[] args) =>
        string.Format(Get(key), args);

    // ── English (default) ────────────────────────────────────────────────────
    private static readonly Dictionary<string, string> _en = new()
    {
        // splash + titolo
        ["title"]           = "LAST HUMAN SURVIVAL",
        ["subtitle"]        = "A Zombie Survival Game",
        ["version"]         = "v1.0 — Built with Godot 4",

        // menu principale
        ["leaderboard"]     = "LEADERBOARD",
        ["lb_title"]        = "LEADERBOARD — TOP 5",
        ["close"]           = "CLOSE",
        ["lb_entry"]        = "#{0}  Round {1}   Kills {2}   {3} pts   {4}",
        ["lb_empty"]        = "#{0}  —",
        ["choose_map"]      = "CHOOSE MAP",
        ["back"]            = "BACK",
        ["start"]           = "START!",

        // nomi mappe
        ["map_suburb"]      = "DESTROYED SUBURB",
        ["map_hospital"]    = "ABANDONED HOSPITAL",
        ["map_factory"]     = "RUINED FACTORY",
        ["map_church"]      = "GOTHIC CHURCH",
        ["map_subway"]      = "SUBMERGED SUBWAY",

        // descrizioni mappe
        ["desc_suburb"]     = "Garage spawn · street · house · yard · basement",
        ["desc_hospital"]   = "Entrance · east wing · radiology · surgery · morgue",
        ["desc_factory"]    = "Hangar spawn · warehouse · ovens · workshop · depot",
        ["desc_church"]     = "Nave · left chapel · right chapel · apse · crypt",
        ["desc_subway"]     = "Platform spawn · north tunnel · depot · control room · gallery",

        // settings
        ["settings"]        = "SETTINGS",
        ["language"]        = "Language",
        ["lang_en"]         = "English",
        ["lang_it"]         = "Italiano",
        ["difficulty"]      = "Difficulty",
        ["easy"]            = "Easy",
        ["normal"]          = "Normal",
        ["hard"]            = "Hard",
        ["master_vol"]      = "Master",
        ["music_vol"]       = "Music",
        ["sfx_vol"]         = "SFX",
        ["mute"]            = "Mute",
        ["fullscreen"]      = "Fullscreen",
        ["show_fps"]        = "Show FPS",
        ["reset"]           = "Reset",

        // HUD
        ["combo"]           = "COMBO x2!",
        ["round"]           = "Round {0}",
        ["round_banner"]    = "ROUND {0}",
        ["last_zombie"]     = "LAST ZOMBIE!",
        ["last_zombies"]    = "LAST {0} ZOMBIES!",
        ["zombie_count"]    = "ZOMBIE: {0}",
        ["insta_kill"]      = "INSTA-KILL  {0}s",
        ["double_pts"]      = "2x POINTS  {0}s",
        ["fps"]             = "FPS: {0}",

        // game over
        ["game_over"]       = "GAME OVER",
        ["play_again"]      = "PLAY AGAIN",
        ["main_menu"]       = "MAIN MENU",
        ["new_record"]      = "★  NEW RECORD!  ★",
        ["round_reached"]   = "ROUND REACHED",
        ["zombies_killed"]  = "ZOMBIES KILLED",
        ["points_scored"]   = "POINTS SCORED",
        ["time_survived"]   = "TIME SURVIVED",
        ["best_round"]      = "BEST ROUND",
        ["top5"]            = "TOP 5",

        // pause stats
        ["kills"]           = "KILLS",
        ["pts_min"]         = "PTS/MIN",
        ["powerups"]        = "POWER-UPS COLLECTED",
        ["time"]            = "TIME",

        // perk
        ["juggernog"]       = "Juggernog",
        ["speed_cola"]      = "Speed Cola",
        ["double_tap"]      = "Double Tap",
        ["stamin_up"]       = "Stamin-Up",
        ["max_health"]      = "MAX HEALTH",
        ["fast_reload"]     = "FAST RELOAD",
        ["fire_rate"]       = "FIRE RATE x2",
        ["move_speed"]      = "MOVE SPEED",
        ["owned"]           = "OWNED",

        // mystery box
        ["mystery_box"]     = "Mystery Box",
        ["pick_up"]         = "Pick up {0}",
        ["already_owned"]   = "ALREADY OWNED — REFUNDED",

        // door
        ["open_door"]       = "Open Door",
        ["need_pts"]        = "Need {0} pts!",
        ["locked"]          = "[LOCKED]",

        // door labels per tema
        ["door_east_wing"]  = "Open East Wing",
        ["door_radiology"]  = "Open Radiology",
        ["door_surgery"]    = "Open Surgery",
        ["door_morgue"]     = "Open Morgue",
        ["door_warehouse"]  = "Open Warehouse",
        ["door_ovens"]      = "Open Ovens",
        ["door_workshop"]   = "Open Workshop",
        ["door_depot"]      = "Open Depot",
        ["door_left_chap"]  = "Open Left Chapel",
        ["door_right_chap"] = "Open Right Chapel",
        ["door_apse"]       = "Open Apse",
        ["door_crypt"]      = "Open Crypt",
        ["door_tunnel_n"]   = "Open North Tunnel",
        ["door_storage"]    = "Open Storage",
        ["door_ctrl_room"]  = "Open Control Room",
        ["door_gallery"]    = "Open Gallery",

        // bunker doors
        ["door_street"]     = "Open Street",
        ["door_house"]      = "Open House",
        ["door_yard"]       = "Open Yard",
        ["door_basement"]   = "Open Basement",

        // wall weapon
        ["refill"]          = "Refill {0}  [{1}$]",
        ["buy_weapon"]      = "Buy {0}  [{1}$]",

        // barricade
        ["repair"]          = "Repair barricade",

        // pack-a-punch
        ["pap_upgrade"]     = "Pack-a-Punch  [5000$]",
        ["pap_already"]     = "Already upgraded!",
        ["pap_upgrading"]   = "Upgrading…",
        ["pap_need"]        = "Need 5000 pts!  (have {0})",
        ["pap_label_top"]   = "PACK-A",
        ["pap_label_bot"]   = "PUNCH",

        // portal
        ["portal_enter"]    = "Enter room",
        ["portal_exit"]     = "Exit room",
        ["portal_locked"]   = "Portal locked: {0}/3 switches",

        // pap switch
        ["switch_done"]     = "Switch {0}/3  ✓",
        ["switch_activate"] = "Activate Switch  {0}/3",

        // power-up
        ["pu_max_ammo"]     = "MAX AMMO",
        ["pu_insta_kill"]   = "INSTA-KILL",
        ["pu_double_pts"]   = "2x POINTS",
        ["pu_nuke"]         = "NUKE",
        ["pu_death_machine"]= "DEATH MACHINE",

        // round interlude
        ["halfway"]         = "Halfway there.",

        // death machine HUD
        ["dm_hud"]          = "DEATH MACHINE  [{0}]  {1}s",

        // minimap
        ["map_label"]       = "MAP",
        ["pap_marker"]      = "PaP",
    };

    // ── Italian ──────────────────────────────────────────────────────────────
    private static readonly Dictionary<string, string> _it = new()
    {
        ["title"]           = "LAST HUMAN SURVIVAL",
        ["subtitle"]        = "Un Gioco di Sopravvivenza Zombie",
        ["version"]         = "v1.0 — Fatto con Godot 4",

        ["leaderboard"]     = "CLASSIFICA",
        ["lb_title"]        = "CLASSIFICA — TOP 5",
        ["close"]           = "CHIUDI",
        ["lb_entry"]        = "#{0}  Round {1}   Uccisioni {2}   {3} pts   {4}",
        ["lb_empty"]        = "#{0}  —",
        ["choose_map"]      = "SCEGLI LA MAPPA",
        ["back"]            = "INDIETRO",
        ["start"]           = "INIZIA!",

        ["map_suburb"]      = "SOBBORGO DISTRUTTO",
        ["map_hospital"]    = "OSPEDALE ABBANDONATO",
        ["map_factory"]     = "FABBRICA IN ROVINA",
        ["map_church"]      = "CHIESA GOTICA",
        ["map_subway"]      = "METROPOLITANA SOMMERSA",

        ["desc_suburb"]     = "Garage spawn · strada · casa · cortile · seminterrato",
        ["desc_hospital"]   = "Ingresso · reparto est · radiologia · chirurgia · morgue",
        ["desc_factory"]    = "Capannone spawn · magazzino · forni · officina · deposito",
        ["desc_church"]     = "Navata · cappella sin · cappella des · abside · cripta",
        ["desc_subway"]     = "Banchina spawn · tunnel nord · deposito · sala ctrl · galleria",

        ["settings"]        = "IMPOSTAZIONI",
        ["language"]        = "Lingua",
        ["lang_en"]         = "English",
        ["lang_it"]         = "Italiano",
        ["difficulty"]      = "Difficoltà",
        ["easy"]            = "Facile",
        ["normal"]          = "Normale",
        ["hard"]            = "Difficile",
        ["master_vol"]      = "Principale",
        ["music_vol"]       = "Musica",
        ["sfx_vol"]         = "Effetti",
        ["mute"]            = "Muto",
        ["fullscreen"]      = "Schermo intero",
        ["show_fps"]        = "Mostra FPS",
        ["reset"]           = "Ripristina",

        ["combo"]           = "COMBO x2!",
        ["round"]           = "Round {0}",
        ["round_banner"]    = "ROUND {0}",
        ["last_zombie"]     = "ULTIMO ZOMBIE!",
        ["last_zombies"]    = "ULTIMI {0} ZOMBIE!",
        ["zombie_count"]    = "ZOMBIE: {0}",
        ["insta_kill"]      = "INSTA-KILL  {0}s",
        ["double_pts"]      = "2x PUNTI  {0}s",
        ["fps"]             = "FPS: {0}",

        ["game_over"]       = "GAME OVER",
        ["play_again"]      = "RIGIOCA",
        ["main_menu"]       = "MENU PRINCIPALE",
        ["new_record"]      = "★  NUOVO RECORD!  ★",
        ["round_reached"]   = "ROUND RAGGIUNTO",
        ["zombies_killed"]  = "ZOMBIE UCCISI",
        ["points_scored"]   = "PUNTI OTTENUTI",
        ["time_survived"]   = "TEMPO SOPRAVVISSUTO",
        ["best_round"]      = "MIGLIOR ROUND",
        ["top5"]            = "TOP 5",

        ["kills"]           = "UCCISIONI",
        ["pts_min"]         = "PUNTI/MIN",
        ["powerups"]        = "POWER-UP RACCOLTI",
        ["time"]            = "TEMPO",

        ["juggernog"]       = "Juggernog",
        ["speed_cola"]      = "Speed Cola",
        ["double_tap"]      = "Double Tap",
        ["stamin_up"]       = "Stamin-Up",
        ["max_health"]      = "VITA MAX",
        ["fast_reload"]     = "RICARICA VELOCE",
        ["fire_rate"]       = "CADENZA x2",
        ["move_speed"]      = "VELOCITÀ",
        ["owned"]           = "ACQUISTATO",

        ["mystery_box"]     = "Mystery Box",
        ["pick_up"]         = "Raccogli {0}",
        ["already_owned"]   = "GIÀ POSSEDUTA — RIMBORSATO",

        ["open_door"]       = "Apri porta",
        ["need_pts"]        = "Servono {0} punti!",
        ["locked"]          = "[BLOCCATO]",

        ["door_east_wing"]  = "Apri Reparto Est",
        ["door_radiology"]  = "Apri Radiologia",
        ["door_surgery"]    = "Apri Chirurgia",
        ["door_morgue"]     = "Apri Morgue",
        ["door_warehouse"]  = "Apri Magazzino",
        ["door_ovens"]      = "Apri Forni",
        ["door_workshop"]   = "Apri Officina",
        ["door_depot"]      = "Apri Deposito",
        ["door_left_chap"]  = "Apri Cappella Sinistra",
        ["door_right_chap"] = "Apri Cappella Destra",
        ["door_apse"]       = "Apri Abside",
        ["door_crypt"]      = "Apri Cripta",
        ["door_tunnel_n"]   = "Apri Tunnel Nord",
        ["door_storage"]    = "Apri Deposito",
        ["door_ctrl_room"]  = "Apri Sala Controllo",
        ["door_gallery"]    = "Apri Galleria",

        // bunker doors
        ["door_street"]     = "Apri Strada",
        ["door_house"]      = "Apri Casa",
        ["door_yard"]       = "Apri Cortile",
        ["door_basement"]   = "Apri Seminterrato",

        ["refill"]          = "Ricarica {0}  [{1}$]",
        ["buy_weapon"]      = "Compra {0}  [{1}$]",

        ["repair"]          = "Ripara barricata",

        ["pap_upgrade"]     = "Pack-a-Punch  [5000$]",
        ["pap_already"]     = "Già potenziata!",
        ["pap_upgrading"]   = "Potenziamento…",
        ["pap_need"]        = "Servono 5000 punti!  (hai {0})",
        ["pap_label_top"]   = "PACK-A",
        ["pap_label_bot"]   = "PUNCH",

        ["portal_enter"]    = "Entra nella stanza",
        ["portal_exit"]     = "Esci dalla stanza",
        ["portal_locked"]   = "Portale bloccato: {0}/3 leve",

        ["switch_done"]     = "Leva {0}/3  ✓",
        ["switch_activate"] = "Attiva leva  {0}/3",

        ["pu_max_ammo"]     = "MUNIZIONI MAX",
        ["pu_insta_kill"]   = "INSTA-KILL",
        ["pu_double_pts"]   = "2x PUNTI",
        ["pu_nuke"]         = "BOMBA ATOMICA",
        ["pu_death_machine"]= "DEATH MACHINE",

        ["halfway"]         = "Metà strada.",

        ["dm_hud"]          = "DEATH MACHINE  [{0}]  {1}s",

        ["map_label"]       = "MAPPA",
        ["pap_marker"]      = "PaP",
    };
}
