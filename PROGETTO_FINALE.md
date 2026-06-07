# LAST HUMAN — Progetto Universitario
## Documento di Consegna

---

## 1. Modifiche apportate in questa sessione di revisione finale

### Identità visiva
| File | Modifica |
|------|---------|
| `icon.svg` | Sostituita icona Godot default con silhouette sopravvissuto + scritta "LAST HUMAN" (rosso sangue su nero) |
| `boot_splash.svg` | Nuova splash screen: sfondo nero, titolo "LAST HUMAN" centrato, sottotitolo "A Zombie Survival Game" |
| `project.godot` | `config/name` → "Last Human", `config/icon` → icon.svg, `boot_splash/image` → boot_splash.svg, `boot_splash/bg_color` → nero |

### Interfaccia giocatore
| File | Modifica |
|------|---------|
| `MainMenu.cs:385` | Titolo nel menu principale: "ZOMBIE SURVIVAL" → "LAST HUMAN" |
| `HUD.cs:629,651-658` | Game over: aggiunta riga "TIME SURVIVED" (mm:ss in ciano). Pannello allargato da 240→290px per fare spazio |

### Pulizia codice
| File | Modifica |
|------|---------|
| `Zombie.cs:124-125` | `GD.Load<PackedScene>("res://power_up.tscn")` spostato in `_Ready()` (eliminato lazy load fuori da _Ready) |

### Sessioni precedenti (già implementate)
- `AudioManager.cs`: `_Notification(NotificationExitTree)` → `Instance = null` (fix can_process)
- `MainMenu.cs`: `CloseSettings()` chiama `Settings.Apply()` dopo `Settings.Save()`
- `Zombie.cs`: pathfinding NavigationAgent2D completo con stuck detection e direct-chase fallback
- `Player.cs`: down system, Quick Revive, LastStand, camera shake
- `HUD.cs`: fade in/out, zombie counter, combo flash, sessione stats nel menu pausa

---

## 2. Istruzioni per esportare su Android

### Prerequisiti
- Godot 4.6 con il template Android installato
  (`Editor → Export Templates → Download and Install`)
- JDK 17 installato in: `C:\Users\gallu\Downloads\OpenJDK17U-jdk_x64_windows_hotspot_17.0.19_10\jdk-17.0.19+10`
- Android SDK (via Android Studio o standalone)
- `sfx_explosion.wav` aggiunto manualmente in `res://audio/` (file ancora mancante)

### Configurazione Godot
1. `Editor → Editor Settings → Export → Android`
   - **Android SDK path**: percorso della tua Android SDK
   - **Java SDK path**: `C:\Users\gallu\Downloads\OpenJDK17U-jdk_x64_windows_hotspot_17.0.19_10\jdk-17.0.19+10`
2. `Project → Export → Add... → Android`
   - **Package unique name**: `com.tuonome.lasthuman`
   - **Min SDK**: 24 (Android 7.0)
   - **Target SDK**: 34
   - **Architectures**: ✓ arm64-v8a, ✓ armeabi-v7a
   - **Gradle Build**: ✓ abilitato (già configurato nella cartella `android/build/`)
3. In **Permissions**: aggiungi `VIBRATE` (per feedback aptico mobile)
4. **Orienta schermo**: Landscape

### Esportazione
```
Project → Export → Android → Export Project
```
Scegli formato `.apk` per il test, `.aab` per il Play Store.

Per il test su dispositivo fisico:
```
Project → Export → Android → Export and Install on Device
```

---

## 3. Checklist pre-consegna

### Core
- [x] Icona personalizzata impostata (`icon.svg` con silhouette + "LAST HUMAN")
- [x] Splash screen personalizzato (`boot_splash.svg`, sfondo nero, "LAST HUMAN")
- [x] Nome progetto impostato a "Last Human" in `project.godot`
- [x] Titolo "LAST HUMAN" visibile e animato nel menu principale
- [x] Versione `v1.0 — University Project` nell'angolo del menu

### Gameplay
- [x] Game over funzionante (countdown 3s + statistiche)
- [x] Game over mostra: Round, Zombie uccisi, Punti, Tempo, Best Round
- [x] Leaderboard top 5 funzionante (persistenza `user://leaderboard.cfg`)
- [x] NEW RECORD pulsante oro visibile se entrato in top 5
- [x] Pulsanti "PLAY AGAIN" e "MAIN MENU" funzionanti
- [x] Audio stabile tra scene (AudioManager singleton + NotificationExitTree fix)
- [x] Tutti i 5 temi mappa funzionanti (Bunker/Hospital/Factory/Church/Subway)
- [x] Selezione mappa con preview interattiva nel menu
- [x] Controlli mobile funzionanti (twin-stick + joystick addon)
- [ ] FPS stabili con 24 zombie attivi ← verificare in-game

### Da completare manualmente
- [ ] Aggiungere `sfx_explosion.wav` in `res://audio/` (granate e ZombieNapalm usano questo file)
- [ ] Eseguire test su dispositivo Android reale o emulatore
- [ ] Firmare l'APK con keystore per distribuzione (opzionale per consegna)

---

## Note tecniche per il professore

**Architettura:** Pattern Singleton (GameManager autoload, AudioManager/HUD come child node), segnali Godot per comunicazione tra sistemi, NavigationAgent2D con fallback per pathfinding multi-tema.

**Sistemi implementati:** 5 temi mappa procedurali, 6 varianti zombie, Pack-a-Punch, Easter Egg, power-up, perk machine, mystery box, leaderboard persistente, down system, illuminazione dinamica, particelle sangue procedurale, twin-stick mobile.

**Linguaggio:** C# esclusivamente (nessun GDScript).

---

## Ultima Revisione

### PaPRoom (GameManager.cs, Player.cs, Zombie.cs, MiniMap.cs, PaPRoom.cs)
- Zombie congelati mentre il player è nella stanza PaP (`GameManager.PlayerInPaPRoom` flag, reset in `ResetGame()`)
- Player appare nella metà bassa della stanza (`PaPRoom.PlayerEntry = (2400, 560)`)
- Macchina PaP posizionata nella metà alta (`PaPRoom.MachinePosition = (2400, 420)`)
- Minimap: triangolo player sostituito da cerchio viola + label "PaP" nell'angolo alto-destra quando il player è in PaPRoom

### MysteryBox (MysteryBox.cs, Player.cs)
- Arma estratta va in **seconda slot** se vuota (pistola rimane in mano)
- Arma estratta **sostituisce solo quella in mano** se entrambi gli slot sono occupati
- Se l'arma è già posseduta (in prima o seconda slot): rimborso 950 punti + banner "GIÀ POSSEDUTA — RIMBORSATO" + riposizionamento box
- Versione PaP (`MP5†`) trattata come arma distinta dalla base (`MP5`)

### Scaling difficoltà esponenziale (WaveManager.cs)
- **HP:** lineare r≤10, esponenziale `2.35 × 1.12^(r-10)` per r>10
- **Velocità:** +5%/round fino a r10, poi +8%/round senza cap rigido (max `MaxSpd × 1.5`)
- **Danno:** cap `MaxDmg` fino a r10, nessun cap dopo
- **Cap zombie per ondata:** 24 fino a r10, poi `min(24 + (r-10)×2, 40)` — max 40 zombie
- **Spawn interval:** da 1.9s (r1) a 1.0s (r10), poi da 0.95s a 0.4s (r21+)
