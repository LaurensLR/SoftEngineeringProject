# Cherry dungeons: backlog

The plan for what comes after `feature/game-polish` (PR #1). Items are grouped into sprints, and each sprint can ship on its own. Within a sprint, work top to bottom.

- **Priority:** P0 = broken or blocks other work, P1 = clearly worth it, P2 = nice, P3 = only if time is left
- **Size:** S = under an hour, M = an afternoon, L = a day or more
- **Course fit:** the item also makes the SOLID / design-pattern story stronger for the Software Engineering grade

Every item is done when `dotnet build` is clean, `dotnet test` is green, and the capture tour (`--capture`) shows the change.

---

## Sprint 1: Fixes and cleanup (P0/P1)

The goal is a codebase with no known bugs and no messy files.

| ID | Item | Why | Done when | Pri | Size |
|---|---|---|---|---|---|
| F1 | **Double stomp hurts.** Landing on two overlapping enemies in one frame kills the first one. The bounce then sets `Velocity.Y < 0`, so the second one counts as a side hit. | Unfair damage. | Stomping 2 stacked snails kills both, or kills one with no damage. A test covers it. | P1 | S |
| F2 | **Hero spawn is hardcoded.** `new Vector2(0, 450)` appears in Game1 (x2) and PlayingState. Add a `P` spawn tile to the level maps. | Each level can choose where the hero starts. Removes a magic number. | Every level has a `P`. The factory or level exposes `SpawnPoint`, and every reset uses it. | P1 | S |
| F3 | **Mixed file encodings.** `LevelRepository`, `Level`, `LevelFactory`, `LevelManager` and `PhysicsManager` are Windows-1252, the rest is UTF-8. The doc comments show broken bullets (`�`). | Broken text in the files you hand in. Tools refuse to edit those files. | All `.cs` files are UTF-8 with BOM and the bullets render. | P1 | S |
| F4 | **README is just `yes`.** | The repo front page is empty for the teacher. | README covers what the game is, controls, how to run it, the patterns used, how to test, and asset credits. | P1 | S |
| F5 | **Snail is special-cased.** `LevelManager.Update` does `if (obj is Snail) ... else obj.Update()`. Snail also has an empty `Update(GameTime)`. | Breaks OCP: every new enemy that needs the world needs another `if`. | Snail reads the world through an injected `IWorldQuery` (or `Update(GameTime, IWorld)` on every object), and LevelManager no longer checks types. | P1 | M |
| F6 | **Snail has no gravity.** A snail placed in the air floats, and it can walk off a ledge if its edge sensor misses. | The level designer has to place snails exactly right. | Snails fall onto the nearest floor. A test covers it. | P2 | S |
| F7 | **Door logic depends on update order.** `Door.Update` sets `IsPlayerInside = false` and the collision check sets it back to true later in the same frame. That only works because LevelManager updates before Hero. Only the first door is ever checked. | Hidden coupling that breaks if the order changes. | The door asks "does the hero overlap me" (or gets an event) without relying on order. Multiple doors work. | P2 | S |
| F8 | **Hero exposes too much.** `Position`, `Speed` and `InputReader` have public setters, `PhysicsManager`/`LevelManager` are public, and `MaxLives` is set from StartState. | Weak encapsulation, an easy exam question. | Setters are private or init-only, and difficulty is passed in through a `GameSettings` object. | P2 | M |
| F9 | **Lives refill on every level** (`Reset` sets `Lives = MaxLives`). | This is a design choice, not a bug. **Decide:** refill per level (current) or carry lives over (harder, makes extra-life pickups meaningful, see C4). | The decision is written in Decisions below and the code follows it. | P2 | S |
| F10 | **Fullscreen is forced, with no window option.** | Annoying while developing and on multi-monitor setups. | F11 or Alt+Enter toggles windowed/fullscreen and the scale matrix updates. | P2 | S |

---

## Sprint 2: Architecture (course fit)

The goal is to make the patterns real and remove the god object.

| ID | Item | Why | Done when | Pri | Size |
|---|---|---|---|---|---|
| A1 | **`IGameContext` instead of passing `Game1` everywhere.** States get an interface (Hero, Levels, UI, Font, ScaleMatrix, ChangeState, Exit), not the whole `Game1`. | DIP: states depend on an abstraction. Game1 becomes testable and states can be unit-tested. | No state references `Game1`. A test drives PlayingState with a fake context. | P1 | M |
| A2 | **Levels in text files.** Move the maps out of `LevelRepository` (static, hardcoded) into `Content/Levels/level1.txt` and so on, loaded by a `FileLevelRepository : ILevelRepository`. | This is the repository pattern the doc comment already promises. Adding a level then needs no code change. | Levels load from files, and an in-memory repository is used in tests. Adding `level4.txt` adds a level. | P1 | M |
| A3 | **A factory registry instead of a growing constructor.** `LevelObjectFactory` takes one texture parameter per type and has a switch. Replace them with a `Dictionary<char, Func<Vector2, IGameObject>>` that types register into. | OCP: a new tile type means registering it, not editing the factory. | Adding a new object needs no change to the factory class itself. | P1 | S |
| A4 | **Camera and scrolling levels.** `PhysicsManager.MapWidth = 800` and the 50-column maps tie a level to the screen size. Add a `Camera2D` that follows the hero, with the map size taken from the level. | Unlocks bigger, more interesting levels. Needed for Sprint 4. | Levels can be any width or height, the camera follows smoothly and is clamped to the level bounds, and the HUD stays fixed. | P1 | L |
| A5 | **Command pattern for input.** `IInputReader` returns a `Vector2` where `Y > 0` means jump. Replace it with an `InputState { MoveX, JumpHeld, JumpPressed, PausePressed }` read from bindings. | A clearer contract. Enables rebinding (M4) and gamepad (M5). | Keyboard, scripted and gamepad readers all fill `InputState`, and the states stop reading `Keyboard` directly. | P2 | M |
| A6 | **Event bus for game events** (cherry collected, enemy stomped, hero hurt, level done). Today only Hero has events. | Observer pattern done properly. Audio (J1), particles (J2) and stats (M2) can listen without coupling to each other. | Sound, particles and stats subscribe and no entity references them. | P2 | M |
| A7 | **UML class diagram** (Mermaid in `docs/architecture.md`) with each pattern labelled. | Useful for the report and the exam. | The diagram matches the code after A1 to A6. | P2 | S |

---

## Sprint 3: Juice (game feel)

The goal is a game that feels good. Small effort, big effect.

| ID | Item | Why | Done when | Pri | Size |
|---|---|---|---|---|---|
| J1 | **Sound effects and music:** jump, stomp, cherry, hurt, door, death, button click, plus one looping track per level. Use free CC0 assets, with credits in the README. | The game is completely silent now. | An `AudioManager` subscribes to A6 events. Volume is in settings (M3) and mute is on M. | P1 | M |
| J2 | **Particles:** a cherry sparkle, a stomp puff, dust on landing, a spark when hurt. Use a small `ParticleSystem` with pooled particles. | Makes every action readable. | Each event spawns particles with no allocation in the frame loop. | P1 | M |
| J3 | **Screen shake** on hurt and death, and a small one on stomp. Needs A4's camera. | The hit is felt. | Shake that decays over time, turned off by a reduce-motion setting. | P2 | S |
| J4 | **Hearts for lives** instead of `LIVES: 3`: a full or empty pixel heart, drawn with PixelTexture or a sprite. | Easier to read at a glance. | The HUD shows hearts and hardcore mode shows one. | P2 | S |
| J5 | **Cherry bob and door state:** cherries bob up and down, and the door shows locked or open (tinted or with an icon) depending on whether all cherries are collected. | Players see the goal without reading text. | The door changes look the moment the last cherry is taken. | P2 | S |
| J6 | **Fade between states** (menu to play, death to game over, level to level) with a `TransitionState` wrapper. | Polish, and a nice State/Decorator example. | Every state change fades in about 0.3 s. | P3 | S |
| J7 | **Squash and stretch on the hero** at jump and landing (draw scale only). | Cheap, and it adds a lot of character. | Visible in the capture tour. | P3 | S |

---

## Sprint 4: Content (new mechanics and levels)

The goal is more game. Each mechanic gets a level that teaches it. This sprint needs A2, A3 and A4.

| ID | Item | Map char | Pri | Size |
|---|---|---|---|---|
| C1 | **One-way platforms:** jump up through them, land on top, press Down to drop through. | `-` | P1 | M |
| C2 | **Moving platforms** (horizontal or vertical, the hero rides along). | `=` | P1 | L |
| C3 | **Checkpoint flag:** respawn there after a hit or death instead of at the level start. | `F` | P1 | S |
| C4 | **Extra-life pickup** (only meaningful if F9 is "carry lives over"). | `H` | P2 | S |
| C5 | **Crumbling block:** shakes and falls 0.5 s after you stand on it, comes back after 3 s. | `%` | P2 | M |
| C6 | **New enemy, a frog** that jumps toward the hero periodically. The Template Method from Enemy fits here. | `G` | P2 | M |
| C7 | **New enemy, a turret** that shoots slow projectiles in one direction. | `T` | P2 | M |
| C8 | **Spring pad:** a big bounce. | `J` | P2 | S |
| C9 | **Levels 4 to 8:** one per new mechanic, then a final level that mixes everything. Use wider levels with the camera from A4. | - | P1 | L |
| C10 | **Secret cherries:** an optional golden cherry per level, counted on the win screen. | `*` | P3 | S |

---

## Sprint 5: Meta (progress, settings, controls)

| ID | Item | Why | Done when | Pri | Size |
|---|---|---|---|---|---|
| M1 | **Save file** (JSON in `%AppData%/CherryDungeons/save.json`): unlocked levels, best time per level, golden cherries, settings. | Progress survives a restart. | A corrupt or missing save falls back to defaults. Tests cover the round trip. | P1 | M |
| M2 | **Stats and timer:** a level timer in the HUD, and deaths, time and cherries per level on the win screen. Best times come from M1. | Gives a reason to replay. | Win screen shows a per-level table, and a "NEW BEST" tag shows up. | P1 | M |
| M3 | **Settings menu:** music and SFX volume, fullscreen, reduce-motion, show timer. | Basic quality of life. | Settings persist through M1. | P2 | M |
| M4 | **Key rebinding** in settings. Needs A5. | Accessibility. | Bindings are saved and every action can be rebound. | P3 | M |
| M5 | **Gamepad support** with a `GamePadReader : IInputReader`. The Strategy pattern already planned for this in Game1's comments. | Makes the design claim real. Plays well on a pad. | Pad and keyboard work at the same time, and the menus work with the pad. | P2 | S |
| M6 | **Level select** screen with locked and unlocked levels and the best time on each. | Players can replay a single level. | Reached from the start menu and uses M1 data. | P2 | M |
| M7 | **Hardcore mode stats:** a separate best time for one-life runs. | It gives the hardcore toggle a point. | Shown on level select. | P3 | S |

---

## Sprint 6: Tooling and release

| ID | Item | Why | Done when | Pri | Size |
|---|---|---|---|---|---|
| T1 | **GitHub Actions CI:** `dotnet build` + `dotnet test` on `windows-latest` for every push and PR. | PR #1 has no checks. Catches regressions automatically. | The workflow is green on main and shows on PRs. | P1 | S |
| T2 | **CI capture:** run `--capture` in CI and upload the PNGs as an artifact. | Visual check of every PR without playing. | The screenshots can be downloaded from the PR run. | P2 | S |
| T3 | **More capture scripts:** one per level (`--script level2`), plus a stomp, pause and resume run. | Faster visual checks of one feature. | `--script <name>` lists the available scripts. | P2 | S |
| T4 | **Code coverage** (coverlet) with a goal of 70%+ on Systems/Entities/Levels. | Shows the tests are real. | Coverage report in CI. | P3 | S |
| T5 | **Release build:** `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true`, attached to a GitHub release. | A playable `.exe` to hand in or share. | A tagged release ships a zip with the exe and content. | P1 | S |
| T6 | **Asset credits check:** the Hana Caraka character, the Jitsu snail and the Upheaval font all have license files in `Resources/`. Make sure their terms allow use in this project and credit them in the README. | Legal and course requirement. | README has a Credits section. | P1 | S |

---

## Decisions

- 2025-11-18: **No jump animation.** Keep it that way, unless you change this decision.
- 2026-12-01: **Lives carry over between levels** (F9). Lives are refilled only when a new game starts (start menu, or RETRY after game over). `Hero.Respawn` keeps lives, `Hero.Reset` refills them. This makes the extra-life pickup (C4) meaningful.
- 2026-12-01: **Hero spawn is the `P` map character** (F2). Every level has exactly one `P`. `Level.SpawnPoint` and `LevelManager.SpawnPoint` expose it and every respawn uses it.
- 2026-12-01: **Snails read the world through `IWorldQuery`** (F5). The factory injects it, so `LevelManager.Update` no longer checks types. Snails also get gravity (F6).
- 2026-12-01: **Difficulty goes through `GameSettings`** (F8). The Hero gets it in its constructor and no longer exposes a public `MaxLives`.
- 2026-12-01: **F11 and Alt+Enter toggle windowed (1280x720) and fullscreen** (F10). The game still starts fullscreen.
- 2026-12-01: **All `.cs` files are UTF-8 with BOM** (F3).
- 2026-12-02: **No downloaded audio assets** (J1). Every sound effect and one looping track per level are generated at start-up as 16 bit PCM (square, pulse, triangle and noise waves with pitch slides and envelopes), so there are no CC0 files and no credits to track. `SfxSynth` and `MusicComposer` hold the maths (unit tested); `AudioManager` turns it into `SoundEffect`s and subscribes to the event bus. It switches itself off when there is no audio device and is not created in capture mode.
- 2026-12-02: **Mute is `M`** (pad Back/Select), toggled in `Game1` through `InputState.MutePressed`. `GameSettings` holds `MusicVolume`, `SfxVolume`, `Muted` and `ReduceMotion`, so the settings menu of Sprint 5 only has to set them. The music stops on game over (`HeroDied`), after the last level (`LevelCompleted`) and on the MENU button (`ReturnedToMenu`), so menus are silent.
- 2026-12-02: **Particles use a fixed pool** (J2). `ParticleSystem` allocates its array once; a particle spawned when the pool is full is dropped, never added.
- 2026-12-02: **Screen shake lives in `Camera2D`** (J3) as decaying trauma. `Game1` triggers it from `HeroHurt`/`HeroDied` (big) and `EnemyStomped` (small); `GameSettings.ReduceMotion` turns it off.
- 2026-12-02: **Fades are a `TransitionState` decorator** (J6) that `Game1.ChangeState` puts around the old and new state (0.15 s out, 0.15 s in). Level to level is not a state change, so `PlayingState` runs its own `ScreenFade` with the same `IGameContext.FadeSeconds`: the finished level freezes while it goes dark, the next level loads at black. Capture mode sets `FadeSeconds` to 0, so the screenshots are not dark; the fake test context uses 0 too unless a test sets it.
- 2026-12-02: **Squash and stretch is draw scale only** (J7). The decision of 2025-11-18 stands: no jump animation, no new sprite frames, and the hitbox never changes.
- 2026-12-02: **Sprint 4 mechanics C1, C2, C3, C4, C5, C8, C10** are in. C6, C7 and C9 followed the same day (see the next entries), so Sprint 4 is complete. All new objects are registered in `DefaultObjects` and drawn with `PixelTexture` (no new assets).
- 2026-12-02: **One-way platforms** (C1) are `CollisionType.OneWay`: solid only from above. Down (S, arrow, pad stick/d-pad) drops through; `InputState` has `DownHeld` and `DropPressed`. Snails do not see them.
- 2026-12-02: **Moving platforms** (C2) are two characters: `=` moves 6 tiles right and back, `|` moves 6 tiles up and back, from the position in the map (decided because the factory creates one object per character and the map is not visible to it). Each character is a 16 px piece; neighbours stay together because the position depends only on time. They are one-way, never push the hero and do not stop at walls. The hero is carried by the whole-pixel delta of the platform; a wall stops the carried hero (`PhysicsManager.Carry`).
- 2026-12-02: **Falling out of the level costs a life** (C3). With lives left the hero respawns at the last checkpoint (else the level start) with the 1 s hurt cooldown; on the last life it is game over as before. Spike and enemy hits still only knock back. Checkpoints reset when a level loads.
- 2026-12-02: **Extra life (C4) is not taken at full lives**; it stays in the level for later. Hardcore has 1 max life, so hearts never work there.
- 2026-12-02: **Crumbling block (C5):** stays solid while shaking (0.5 s), is gone for 3 s, then solid again. It waits to come back while the hero is inside its place.
- 2026-12-02: **Spring (C8)** bounces whenever the hero touches it and is not rising (landing or walking in), at -650 px/s, about 140 px high.
- 2026-12-02: **Golden cherry (C10)** is its own class, not counted for the door or the HUD cherry counter. `LevelStarted` carries the golden total; the win screen shows `GOLDEN CHERRIES found/total` when the game had any.
- 2026-12-02: **Reachability checker** treats `-` and `%` as standable, adds a Down-drop move, bounces on `J`, ignores `F` and `H`, checks `*` separately (not needed for `CanBeFinished`), and treats `=` and `|` as standing still at the start and the far end plus a ride between them (optimistic about timing). Its search runs in parallel per layer.
- 2026-12-02: **Slow tests:** the reachability search was the only slow part (about 13 of 16 s, one thread). It now runs each layer with `Parallel.For` and merges in order; the suite takes about 5 s.

- 2026-12-02: **Frog (C6)**, `G`: waits on the floor; while the hero is within 160 px sideways and 96 px up or down (10 and 6 tiles) it counts 1.8 s, crouches for the last 0.35 s (visible warning, no jump animation) and jumps one arc towards the hero (420 px/s up, 100 px/s sideways: about 59 px high and long). A far frog resets its timer and sits still. It stops at walls in the air and can be stomped. Gravity is shared with the Snail in a new abstract `GroundEnemy : Enemy` (`ApplyGravity`, now also with a ceiling, and `MoveHorizontally`); the Snail now extends it with unchanged behaviour. Event `FrogJumped`, sound `Sfx.FrogJump`.
- 2026-12-02: **Turret (C7)**, `T`: stationary, fires one slow shot (110 px/s, 8 px, range 320 px) every 2.5 s while the hero is within 480 px sideways, first shot 1 s after the hero comes in range. One character only: it faces away from the wall it is built against (block on its left side only: right; otherwise left). **Stompable** like every `Enemy` (the hero bounces); its shots in flight keep going. The `Projectile` is a pooled `IGameObject` (3 per turret, `IsActive`, empty bounds when inactive, never allocated in the frame loop) with `CollisionType.Enemy`, so the hero's normal hit rule applies. It is used up when it touches the hero, also during the hero's hurt cooldown, and disappears at solid blocks or after its range. Event `TurretFired`, sound `Sfx.Shoot`.
- 2026-12-02: **`IWorldQuery` grew two members**, `HeroCenter` and `Spawn(IGameObject)`, instead of a new interface, because the factory hands out only one world argument. This bends ISP a little (a read-only view that can add), accepted and written in the interface comment. `Hero` sets `HeroCenter` on each update and respawn; before that it is far away so nothing reacts.
- 2026-12-02: **Levels 4 to 8 (C9)**, built from reusable section blocks and checked by the reachability tests: 4 Planks and Flags (104 columns: planks, a closed room under a slab entered by dropping through a plank, a flag, a pit of planks), 5 Lifts and Springs (112: spring, ferry `=`, lift `|`, a second spring to a high ledge), 6 Shaky Ground (104: crumbling bridge and stairs, frogs), 7 Crossfire (100: cover blocks, turrets, stairs under fire, a heart), 8 The Long Way Home (150: all of it, plus a snail and a bat). All are 30 rows (one screen high), have one `P`, one door and one golden cherry (levels 4 to 8, so the win screen shows `x/5`). Moving platform and crumbling sections have solid ground or a solid ledge close below, so a miss costs time, not a life; only the ferry in level 5 and 8 has spikes under its path.
- 2026-12-02: **Capture tour** (`--capture`) now shows levels 4 to 8 (hero placed with `Teleport`, which also snaps the camera) and the win screen with `GOLDEN CHERRIES 1/5` (one `GoldenCherryCollected` is published by the script). The tour is about 770 frames; its screenshots are taken after the 1.5 s level banner is gone.
- 2026-12-02: **Save file (M1)** is JSON at `%AppData%/CherryDungeons/save.json`, behind `ISaveStore` (`FileSaveStore`, `InMemorySaveStore`). `ProgressTracker` loads it, applies the settings to `GameSettings` and saves on every `LevelCompleted` and on mute or fullscreen changes. A missing or damaged file gives defaults; a damaged one is copied to `save.json.bak`. Writing is atomic (temp file, then replace) and a failed write is ignored. Tests and capture mode use `InMemorySaveStore`, so they never touch the real file. The key bindings are only a placeholder in the file until M4. `GameSettings` got `ShowTimer` (default on) and `Fullscreen` (default on, the start-up window mode, kept in sync with F11).
- 2026-12-02: **Unlocking (M6):** `UnlockedLevels` = highest completed level + 1 (at least 1). It never goes down, also when an earlier level is replayed. It can be one more than the level count after the last level; the level select screen just shows every level unlocked then. Starting a level from the select screen is a new game there (`IGameContext.StartGameAt(n)`, stats cleared, lives full, hardcore as set on the start menu). The stats and the win table then only cover the levels played in that game.
- 2026-12-02: **Times and NEW BEST (M2, M7):** the time of a level is `GameStats` seconds at `LevelCompleted`, so it includes the time of earlier tries (deaths and retries) of that level in the same game. It counts for the hardcore best when `GameSettings.Hardcore` is on, otherwise for the normal best; the two never mix. A time is NEW BEST when it beats the saved best of its mode, or when the level had no time yet (first clear). The tags are kept by `ProgressTracker` for the current game only, because the saved best is already replaced when the win screen shows. The golden cherries saved are the highest count of one run, written only at level completion (dying after taking one does not count).
- 2026-12-02: **HUD timer and win table (M2):** the HUD shows `m:ss.t` of the current level under the level number when `GameSettings.ShowTimer` is on (`TimeFormat` cuts the tenth, no rounding). The win screen has a table (`WinSummary`, one row per level played: time, deaths, cherries, golden found/total, NEW BEST, then a TOTAL row) and replaced the old `GOLDEN CHERRIES x/y` line, which is now the gold column and the total. The table fits about 9 rows plus the total on the 480 px screen. The MENU/QUIT buttons moved side by side at the bottom.
- 2026-12-02: **Level select (M6, M7):** a LEVEL SELECT button on the start menu (the other buttons moved down 20 px) opens `LevelSelectState`: one row per level with BEST, HARDCORE (second column, orange) and GOLD (most golden cherries found), locked levels grey with LOCKED. Mouse click or hover, or MenuUp/MenuDown + Confirm with `MenuNavigator` (locked rows skipped, BACK is the last item); Back/Esc returns to the start menu. `MenuNavigator` is small and reusable for the pad navigation of the other menus (M5).

- 2026-12-02: **Settings menu (M3)**: `SettingsState` is reached from the start menu and the pause menu and takes the state it returns to (the same instance, so BACK from the pause menu lands on the same pause menu). Rows: music volume, effects volume, mute, fullscreen, reduce motion, show timer, CONTROLS, BACK. Volumes step 10% with left/right (kept 0 to 100%); Enter, A or a click goes up one step and wraps to 0 after 100%, switches flip. Every change calls `Progress.SaveSettings()` at once. Fullscreen is applied from `GameSettings.Fullscreen` in `Game1.Update` (F11 now flips the setting instead of the window), so the menu and F11 share one path.
- 2026-12-02: **Key rebinding (M4)** rules. Rebindable: left, right, jump, drop down, pause, mute (`BindingAction`). The menu keys (arrows/WASD, Enter/Space, Esc) are fixed, so a bad binding can never lock the player out of the menus; the pad is fixed too. A rebind gives the action exactly the one pressed key. **Conflicts are resolved by taking the key from the other action** (swap): when that leaves the other action without a key it gets the keys of the rebound action. Rejected keys: Esc (cancels the listening), F11 (fullscreen) and Alt. Esc always pauses: Pause never loses it and no other action can get it. The save keeps `Action` to comma separated key names; loading skips unknown names and keeps the standard keys of an action without a valid one. `ControlsState` listens through `IGameContext.PressedKey` (`KeyCapture`) and `IKeyListener` stops `Game1` from muting on the pressed key.
- 2026-12-02: **Menus with every device (M5)**: new `ButtonMenu` (mouse hover moves the focus, MenuUp/Down move it, Confirm or click activates, yellow frame via `Button.Focused`) used by the start, pause, game over, win, settings and controls screens; level select already used `MenuNavigator`. `InputState` got `MenuLeft`/`MenuRight` (keys and pad stick/d-pad). Confirm is now Enter **and Space** (pad A). Because Space and A are also jump, the game over and win screens ignore Confirm for 0.5 s (the pause menu 0.2 s). Esc or pad B also resumes from the pause menu. The start menu got a SETTINGS button and its controls hint is two short lines, scaled down when too wide (`CenteredText`). `CompositeInputReader` already merged keyboard and pad (a test checks it).

- 2026-12-03: **Capture scripts (T3):** `--capture <dir> --script <name>`; `--script list` or `--list-scripts` prints the names and exits 0 (no `--capture` needed). `CaptureScripts` is one registry table (`Names(levelCount)`, `Create(name, levelCount)`), so the list and the factory cannot differ. Scripts: `tour` (default, unchanged, 19 pictures), `level1`..`levelN` (generated from the number of level files; start plus a few seconds of scripted running), `stomp` (hero dropped on the first enemy of level 2), `pause` (pause and resume of the same `PlayingState`), `menus`. `capture.ps1` has `-Script`. Unit tests in `CaptureScriptTests`. The game is a `WinExe` without a console, so `CaptureConsole` joins the terminal that started it before it prints. `--capture` without a folder uses `captures`.
- 2026-12-03: **Coverage (T4) uses `coverlet.msbuild`, not `coverlet.collector`.** The collector failed on this machine with "Failed to instrument modules ... CherryCollector.dll is being used by another process" (and wrote an empty report); `dotnet test -p:CollectCoverage=true` works. Settings (cobertura, include `[CherryCollector]*`, exclude `Game1.cs`, `Program.cs`, `Systems/Capture/**`) sit in the test csproj, output goes to `TestResults/` (ignored). ReportGenerator 5.6.1 is in a repo-root `.config/dotnet-tools.json` (separate from the mgcb manifest so the game build does not restore it). Line coverage (Debug): whole game 79.0%, Systems 82.6%, Levels 97.2%, Entities 79.2% (goal 70% met for each). CI prints the summary to the run page and uploads the cobertura file.
- 2026-12-03: **CI capture (T2):** `ci.yml` runs the tour after the tests and uploads `captures/` (`if: always()`). The step has `continue-on-error: true` because a `windows-latest` runner has no GPU and the OpenGL window may not open; it is not verified on a real runner yet. `ci.yml` is still local only (the token has no workflow scope).
- 2026-12-03: **Release (T5):** `release.ps1 -Version x` publishes `win-x64` self-contained single file and zips the exe, `SDL2.dll`, `openal.dll`, `Content` and `Licenses` (the texts that have to travel with the assets and libraries) into `artifacts/CherryDungeons-<version>-win-x64.zip`. **Deviation from the plan:** `IncludeNativeLibrariesForSelfExtract` is not used, because the packed exe fails with "Failed to load library: SDL2.dll" (MonoGame looks next to the exe). Checked from an extracted zip: `--capture` exits 0 and writes 19 PNGs. The script rebuilds the content from scratch, because the content builder keeps the output of renamed assets. There is no GitHub release and no release workflow in the repo: the zip is made and shared by hand.

## Suggested order

1. **Sprint 1** (all of it) and **T1** (CI). Cheap, and it protects everything after it.
2. **A2 + A3 + F2**: levels in files with spawn points.
3. **A4** (camera), then **C1, C3, C9**: bigger levels with the first new mechanics.
4. **A6**, then **J1 + J2**: sound and particles hang off the event bus.
5. **A1, A5, A7**: finish the architecture story before the exam or hand-in.
6. **M1, M2, M6**: save, stats and level select.
7. Rest by appetite, and **T5** release at the end.
