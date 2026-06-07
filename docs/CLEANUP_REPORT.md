# Cleanup Report — Zombie Survival
**Data:** 2026-05-28  
**Sessione:** FASE 3 (fisse FASE 2) + FASE 4 (audit fresco + 6 fix)

---

## 1. Problemi risolti

### FASE 3 — Fix eseguiti prima dell'audit fresco

| # | File | Riga (post-fix) | Problema | Soluzione |
|---|------|-----------------|----------|-----------|
| C1/H1 | `HUD.cs` | 226–242, 64, 214–222 | 9 signal GameManager/WaveManager connessi in `_Ready` senza mai disconnettersi → listener si duplicavano a ogni restart | Estratte lambda anonime in metodi named (`OnPointsChanged`, `OnPowerUpCount`, `OnWaveCompleted`); aggiunto `_ExitTree()` completo con 9× `-=` |
| H1 | `HUD.cs` | 64, 670–672, 690, 702 | Tween looping "NEW RECORD" (`SetLoops()`) anonimo — mai killato su restart/menu → crash potenziale | Campo `_recTween` aggiunto; `CreateTween().SetLoops()` salvato nel campo; `_recTween?.Kill()` aggiunto in entrambi i button handler |
| H2 | `PaPPortal.cs` | 47–51 | Signal `PaPPortalActivated` connesso a autoload `GameManager` senza `_ExitTree` → leak ogni scene reload | Aggiunto `_ExitTree()` con `PaPPortalActivated -= OnPortalActivated` |
| H3 | `Player.cs` | 65–66, 287–296 | Mobile button (Knife/Reload/Swap/Grenade) connessi in `ConnectButtons()` senza mai staccarsi → `Pressed` fired su player morto | Aggiunti campi `_knifeBtnRef/_reloadBtnRef/_swapBtnRef/_grenadeBtnRef`; estratto `ConnectButtons()`; aggiunto `_ExitTree()` con 4× `-=` |
| M3 | `GameManager.cs` | 251 | `LastGameWasRecord` non resettato in `ResetGame()` → banner "NEW RECORD" persisteva nella partita successiva | Aggiunto `LastGameWasRecord = false;` in `ResetGame()` |

### FASE 4 — 6 fix dall'audit fresco

| # | File | Riga (post-fix) | Problema | Soluzione |
|---|------|-----------------|----------|-----------|
| 1 | `Leaderboard.cs` | 77 | `_entries[_count - 1]` nel ramo `else` senza guard su `_count == 0` → IndexOutOfRange teorico con leaderboard vuota | Aggiunto guard `if (_count == 0) return false;` (dead code nella pratica, ma difensivo) |
| 2 | `Zombie.cs` | 45, 82, 173–179 | `GD.Load<AudioStream>(...)` chiamato dentro `OnGroanTimer()` ogni 3–6 s per zombie → lettura disco ripetuta | Campo `_groanStream` aggiunto; caricato una volta in `_Ready()`; callback usa il campo cached |
| 3 | `MysteryBox.cs` | 19, 88–96, 124–139 | `spinTimer` variabile locale nel callback → se il nodo veniva liberato durante lo spin, il timer continuava su nodo invalido | `_spinTimer` promosso a campo di classe; aggiunto `_ExitTree()` con `Stop()`+`QueueFree()` |
| 4 | `WaveManager.cs` | 227–258 | 5 blocchi spawn speciali e 1 switch ripetevano le stesse 4 assegnazioni di stat → codice fragile e difficile da bilanciare | Estratta `ZombieTemplate` readonly struct + 6 template statici + helper `ApplyTemplate(in ZombieTemplate)` |
| 5 | `PerkMachine.cs` | 18–48 | 4 switch separati (Name/Subtitle/Color/Letter) con la stessa struttura → ogni aggiunta perk richiedeva 4 switch | Unificato in `PerkData[]` array + `DataFor()` helper; 4 switch sostituiti da 4 property accessor a 1 riga |
| 6 | `MainMenu.cs` | 126–134, 758–765 | 3 blocchi `ValueChanged` identici per master/music/sfx (copia-incolla) → divergenza rischiosa su future modifiche | Estratto `SetupVolumeSlider(HSlider, Label, Action<float>, Action<float>)`; 3 blocchi → 3 chiamate di 2 righe |

---

## 2. Problemi NON toccati e perché

| File | Problema | Motivo per cui non toccato |
|------|----------|---------------------------|
| `GameMap.cs` | Metodo `SetupNonBunkerGame()` molto lungo (200+ righe) con layout hardcoded per 5 mappe | Non era nella lista richiesta; refactor richiederebbe test runtime su ogni tema |
| `HUD.cs` | God Object da ~880 righe — UI, HUD, minimap, perk icons, stats panel tutto nello stesso file | Decomposizione ampia, fuori scope; rischio alto di regressioni visive |
| Posizioni hardcoded | `MysteryBox._subReloc`/`_hospReloc`/etc., `WaveManager` template speeds, `GameMap` room Rect2 | Valori calibrati manualmente per il layout attuale; spostare senza runtime test è pericoloso |
| `Zombie.cs` | Costanti `_r1`…`_r5` Rect2 hardcoded per layout Bunker (possibile mismatch con tilemap) | Non riproducibile senza aprire Godot editor e confrontare con la scena; fuori scope |
| Naming booleani | `_sold` (PerkMachine), `_canAttack` (Zombie) — convenzione inversa (`IsSold`, `CanAttack`) | Rinomina puramente estetica; nessun impatto funzionale; richiede grep su tutti i caller |

---

## 3. Raccomandazioni per la prossima sessione

### Alta priorità

1. **Test runtime delle 6 fix** — le verifiche qui sono statiche. Testare in Godot:
   - Aprire/riavviare la partita 2–3 volte per confermare l'assenza di signal leak (punto C1/H1)
   - Uccidere il player mentre la MysteryBox gira per verificare fix 3
   - Monitorare il log per `GD.Load` durante le groan dei zombie (fix 2)

2. **HUD.cs — decomposizione parziale** — estrarre almeno:
   - `BuildGameOverStatsPanel()` → `GameOverPanel.cs`
   - `BuildPerkIcons()` + `UpdatePerkIcons()` → `PerkIconsUI.cs`
   Questo porta HUD.cs sotto 400 righe e rende i componenti testabili singolarmente.

3. **Zombie stat in risorsa esterna** — i 6 `ZombieTemplate` in `WaveManager.cs` sono ora un'ottima base. Il passo successivo è esportarli in una `Resource` Godot (`.tres`) così il bilanciamento può essere fatto senza ricompilare.

### Media priorità

4. **Spawn point da GameMap** — `GameMap.SetupNonBunkerGame()` è l'unica sorgente di verità per i `spawn_point`. Documentarlo con un commento `// AUTHORITATIVE` e rimuovere i nodi statici orfani da `main.tscn` per evitare confusione futura.

5. **AudioManager — pool di stream per i groan** — fix 2 ha eliminato il reload per zombie, ma ogni zombie carica `zombie_groan_1.mp3` nella stessa risorsa cachata. Valutare un array di 3 varianti (`zombie_groan_1/2/3`) con selezione casuale per ridurre la ripetitività percettiva.

6. **Leaderboard — reset `_loaded` su `ResetGame()`** — attualmente `_loaded = true` dopo il primo `Load()` e non si resetta mai. Se il file viene cancellato tra una partita e l'altra in runtime, il leaderboard non si ricarica. Aggiungere `Leaderboard.Invalidate()` (che setta `_loaded = false`) chiamato da `ResetGame()`.

### Bassa priorità

7. **Naming booleani** — rinominare `_sold` → `_isPurchased` in PerkMachine, `_canAttack` → `CanAttack` property in Zombie. Solo estetico, ma migliora la leggibilità.

8. **MainMenu.cs — pannello mappa da separare** — `BuildMapSelectPanel()` + `DrawMapPreview()` + `DrawThemeLandmark()` sono ~200 righe che potrebbero diventare `MapSelectPanel.cs`. Non urgente (MainMenu.cs è ancora leggibile).
