# Cherry dungeons

A 2D pixel platformer made with MonoGame (C#, .NET 8) for the Software Engineering course. You play a small
white hero in a dungeon: collect every cherry in a level, dodge spikes and enemies, then walk into the door to
reach the next level. The game has eight levels, a start menu, a level select screen, a pause menu, game over and
win screens, a level timer, saved progress and best times, and a hardcore mode with one life.

The assembly is called `CherryCollector`. The code is written to show SOLID principles and design patterns (see
[Design patterns](#design-patterns) and [docs/architecture.md](docs/architecture.md) for the class diagram), and
[BACKLOG.md](BACKLOG.md) holds the plan for what comes next.

## Controls

| Action | Keys |
|---|---|
| Move left / right | Left / Right arrow, or A / D |
| Jump (hold for a higher jump) | Up arrow, W or Space |
| Drop down through a one-way platform | Down arrow or S (press it while standing on the platform) |
| Pause / resume | Esc or P |
| Quit from the start menu | Esc |
| Mute / unmute all sound | M |
| Toggle windowed / fullscreen | F11 or Alt+Enter |
| Every menu (start, pause, game over, win, level select, settings, controls) | Mouse (hover and click), **or** Up / Down (W / S) to move the yellow focus, Left / Right on the settings screen, Enter or Space to confirm, Esc to go back |
| Gamepad (works at the same time as the keyboard) | Left stick or d-pad moves (down drops through a platform), A jumps, Start pauses, B goes back, Back/Select mutes. In the menus: stick or d-pad moves the focus (left/right changes a value), A confirms, B goes back |

The move, jump, drop down, pause and mute keys can be changed under **SETTINGS > CONTROLS**. The menu keys and the gamepad buttons are fixed.

## Settings

SETTINGS is on the start menu and on the pause menu (BACK returns to the menu you came from). Everything applies at once and is saved in the save file, so it is still set after a restart.

| Setting | What it does |
|---|---|
| Music volume, effects volume | 0 to 100% in steps of 10%. Left / Right changes it, Enter or a click goes up one step (and back to 0 after 100%) |
| Mute | Silences all sound (the same as `M`) |
| Fullscreen | Fullscreen or a 1280x720 window (the same as `F11`) |
| Reduce motion | Turns screen shake off |
| Show timer | Shows or hides the level timer in the HUD |
| Controls | Lists the rebindable actions. Select one, press Enter (or click) and then the new key; Esc cancels. RESET DEFAULTS restores the standard keys |

Rebinding rules: a rebound action has exactly that one key (RESET DEFAULTS brings back the arrows and WASD pairs). A key can only belong to one action: if you pick a key another action uses, that action loses it (and when that leaves it with no key it gets the keys your action had, so the two swap). Esc and F11 cannot be bound.

Rules in short:

- Land on an enemy from above to stomp it. You bounce and lose nothing. Touching an enemy from the side or touching
  a spike costs one life and knocks you back; you are safe for one second afterwards.
- The door only opens once all cherries of the level are collected.
- You have 3 lives (1 in hardcore mode, a toggle on the start menu). **Lives carry over between levels**; they are
  refilled only when a new game starts (from the menu, or with RETRY after game over).
- Falling out of the world costs a life. With lives left you start again at the last checkpoint flag you touched
  (or at the start of the level); on your last life it is game over.
- Lives are shown as pixel hearts (one heart in hardcore mode). A locked door has a padlock on it and opens the
  moment you take the last cherry.

## Level mechanics

| Map char | What it is |
|---|---|
| `-` | **One-way platform:** jump up through it, land on top, press Down to drop through. Snails walk through it. |
| `=` / `\|` | **Moving platform**, one-way like `-`, and you ride along. `=` goes right and back, `|` goes up and back, 6 tiles. Pieces next to each other move together. |
| `F` | **Checkpoint flag:** touch it and it goes up (green). After a fall you restart there. Only the last flag stays up. |
| `H` | **Extra life:** a heart, +1 life up to the maximum (3, or 1 in hardcore). At full lives it stays for later. |
| `%` | **Crumbling block:** solid, but 0.5 s after you stand on it, it shakes and falls away. It is back after 3 s. |
| `J` | **Spring pad:** touch it for a big bounce, more than twice as high as a jump. |
| `G` | **Frog:** every 1.8 s, when you are within 10 tiles, it crouches (a warning) and then jumps one arc towards you. Stomp it from above. |
| `T` | **Turret:** fires a slow shot every 2.5 s while you are within 30 tiles. It faces away from the wall it is built against (left when it has no wall, or walls on both sides). A shot costs a life and is stopped by walls. You can stomp the turret. |
| `*` | **Golden cherry:** optional, the door does not need it. The win table shows how many you found per level. |

## Levels

| # | Name | Size | What it teaches |
|---|---|---|---|
| 1 | Parkour Basics | 50 x 30 | Jumping, spikes, cherries |
| 2 | Enter the Snail | 50 x 30 | Ground enemies, stomping |
| 3 | Terror from Above | 90 x 30 | Bats, the scrolling camera |
| 4 | Planks and Flags | 104 x 30 | One-way platforms (also dropping through one into a closed room), a checkpoint before a pit of planks |
| 5 | Lifts and Springs | 112 x 30 | A spring up to a ledge, a horizontal and a vertical moving platform, a second spring to a high ledge |
| 6 | Shaky Ground | 104 x 30 | Crumbling blocks as a bridge and as stairs, frogs |
| 7 | Crossfire | 100 x 30 | Turrets (cover, stomping one, shots across stairs), an extra life |
| 8 | The Long Way Home | 150 x 30 | Everything mixed, with a snail and a bat |

Levels 4 to 8 each hide one golden cherry (levels 1 to 3 have none), so the total row of the win table shows `x/5`.

## Progress, timer and level select

- **Timer:** the HUD shows the time of the current level (`m:ss.t`) under the level number. `GameSettings.ShowTimer` turns it off (default on, switch in SETTINGS).
- **Win screen:** a table with the time, deaths, cherries and golden cherries of every level you played, a total row, and a yellow `NEW BEST` where your time beat the saved best (or was the first one).
- **Level select:** the LEVEL SELECT button on the start menu lists all levels. Level 1 is always open; finishing a level opens the next one. Each row shows your best time, your best **hardcore** time (a separate record for one-life runs) and the golden cherries you found. Picking a level starts a new game there with full lives.
- **Save file:** progress and settings are saved as JSON in `%AppData%/CherryDungeons/save.json` (on Windows `C:\Users\<you>\AppData\Roaming\CherryDungeons\save.json`): unlocked levels, best times (normal and hardcore), golden cherries, volumes, mute, fullscreen, reduce motion, show timer and your key bindings. It is saved when you finish a level and whenever you change a setting, a key, mute or fullscreen. Delete the file to start over. If the file is missing or damaged the game starts with defaults (a damaged file is kept as `save.json.bak`). Tests and capture mode never touch this file.

## Game feel

- **Sound:** jump, stomp, cherry, hurt, door, death, button click, level complete, spring, checkpoint, extra life, crumble, frog jump and turret shot effects, plus one looping
  chiptune track per level. There are no audio files: everything is generated at start-up by `SfxSynth` and
  `MusicComposer` (square, triangle and noise waves), so there are no audio credits. If there is no audio device the
  game just runs silent. `M` mutes; the volumes are in SETTINGS.
- **Particles:** a sparkle on a cherry, a puff on a stomp, dust on landing and red sparks when you are hurt, plus a burst for a golden cherry, a heart, a checkpoint, a spring and a crumbling block.
- **Screen shake** on a hit or death (small on a stomp). `GameSettings.ReduceMotion` turns it off.
- **Cherries bob**, the hero **squashes and stretches** at jump and landing (draw scale only, the hitbox stays the
  same), and every screen change and every level change **fades** out and in (about 0.3 s).

## How to run

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). From the repository root:

    dotnet run --project Project1/Project1

The first build restores the MonoGame content tools (`dotnet tool restore` runs by itself) and builds the content
pipeline, so it needs an internet connection once. The game starts fullscreen; press F11 for a 1280x720 window.

## How to test

Unit tests (xUnit) cover the save file (round trip, missing and corrupt files), progress tracking, the menu navigator, the win table, physics, the hero, the platforms, checkpoints, pickups, crumbling blocks and springs, levels and level loading, snails, frogs, turrets and their shots, the camera and its shake, settings, screen scaling, the input readers, the event bus, the generated sound, the particle pool, the fade and `PlayingState` (driven with a fake `IGameContext`). They need no window:

    dotnet test Project1/Project1.sln

Continuous integration (`.github/workflows/ci.yml`) builds the solution, runs these tests with coverage and runs the
capture tour on every push and pull request. The workflow uploads the coverage report (cobertura XML and a
ReportGenerator summary, also shown on the run page) and the capture PNGs as artifacts. The capture step is allowed to
fail (`continue-on-error`): a `windows-latest` runner has no GPU, so the OpenGL window may not open there.

### Code coverage

Coverage uses coverlet (`coverlet.msbuild` in the test project). From the repository root:

    dotnet test Project1/CherryCollector.Tests/CherryCollector.Tests.csproj -p:CollectCoverage=true
    dotnet tool restore --tool-manifest .config/dotnet-tools.json
    dotnet tool run reportgenerator "-reports:Project1/CherryCollector.Tests/TestResults/coverage.cobertura.xml" "-targetdir:coverage-report" "-reporttypes:Html"

`Game1`, `Program` and the `Systems/Capture` classes are not measured (they need a real window; the capture tour covers
them). The run takes about two minutes because of the instrumentation. Line coverage on 2026-12-03: 79.0% for the game
as a whole; Systems 82.6%, Levels 97.2%, Entities 79.2% (Systems, Entities and Levels together 82.7%). CI measures the
Release build, which counts fewer lines, so its numbers differ by about a percent.

### Capture mode

Capture mode checks the game without playing it. The game starts windowed at 800x480 with a fixed 60 fps step,
plays a scripted demo (menu, level select with fake saved bests, level 1, pause, level 2, level 3 at the start and scrolled by the camera, one picture of each of levels 4 to 8, game over, win with the stats table and NEW BEST tags, settings, controls), saves numbered PNG screenshots and
exits by itself:

    powershell -File Project1/capture.ps1 captures

or without the script:

    dotnet run --project Project1/Project1/CherryCollector.csproj -- --capture captures

`--capture` without a folder writes to `captures`. `--script <name>` picks another demo; `--script list` (or
`--list-scripts`) prints the names and exits:

| Script | Shows |
|---|---|
| `tour` | The default: every screen of the game (19 pictures) |
| `level1` ... `level8` | One per level (generated from the number of level files): the start and a few seconds of scripted running |
| `stomp` | The hero drops on the first enemy of level 2 and bounces off |
| `pause` | Running, pause, still paused, resume |
| `menus` | Start menu, level select, settings, controls |

`powershell -File Project1/capture.ps1 captures -Script level4` does the same through the script. Exit code 0 means the demo finished. On
an exception the exit code is 1 and the error is written to the console and to `captures/error.txt`. Without `--capture` the game
starts normally.

## Release

`release.ps1` builds a self-contained single-file Windows release and zips it:

    powershell -File release.ps1 -Version 1.0.0

The zip is `artifacts/CherryDungeons-1.0.0-win-x64.zip` (`artifacts/` is not in git). It holds `CherryCollector.exe` (the
game and the .NET runtime), `SDL2.dll` and `openal.dll` (MonoGame natives), the `Content` folder (textures and level
maps) and the `Licenses` folder: the license texts of the font, the snail, the hero, SDL2, OpenAL Soft and .NET. Keep
that folder with the game when you share it. The natives are not packed into the exe: with `IncludeNativeLibrariesForSelfExtract` MonoGame fails with
"Failed to load library: SDL2.dll". Unzip anywhere and run `CherryCollector.exe`; no .NET install is needed. The content
is found through `AppContext.BaseDirectory`, so it works from any folder. Checked: from an extracted zip,
`CherryCollector.exe --capture shots` exits 0 and writes the 19 PNGs.

The workflow `.github/workflows/release.yml` does the same when a tag `v*` is pushed (for example `git tag v1.0.0` and
`git push origin v1.0.0`) and attaches the zip to a new GitHub release.

## Design patterns

| Pattern | Where |
|---|---|
| **State** | `IGameState` with `StartState`, `PlayingState`, `PauseState`, `GameOverState`, `WinState` (Game1 only delegates to the current state; states get an `IGameContext`, never `Game1`). `IHeroState` with `NormalState` and `DeadState` for the hero. |
| **Factory** (with a registry) | `LevelObjectFactory` keeps a `Dictionary<char, Func<Vector2, IWorldQuery, IGameObject>>` and knows no object types itself. `DefaultObjects.Register` (called from Game1) links `#` tile, `^` spike, `C` cherry, `D` door, `S` snail, `B` bat, `-` `=` `|` platforms, `F` flag, `H` heart, `%` crumbling block, `J` spring, `*` golden cherry, `G` frog and `T` turret to their creators; unknown characters are ignored. `P` is the hero spawn and creates no object. A new object type is one `Register` line. |
| **Repository** | `ILevelRepository` is the source of level maps; `Level` only parses what it gets. `FileLevelRepository` reads `Content/Levels/levelN.txt` (sorted by number), `InMemoryLevelRepository` is used in the tests. |
| **Repository (save)** / **Observer** | `ISaveStore` (`FileSaveStore`, `InMemorySaveStore`) holds the `SaveData`; `ProgressTracker` listens to `LevelCompleted` and saves best times and unlocks. Tests and capture mode use the in-memory store. |
| **Camera** | `Camera2D` follows the hero with a lerp and is clamped to the level size (taken from the map, not from a screen constant). `PlayingState` draws the world with camera matrix * screen scale and the HUD with the screen scale only, so the HUD stays fixed. A level smaller than the screen is centered. |
| **Observer** | Event bus: `IEventBus` / `GameEvents` with typed events (`CherryCollected`, `GoldenCherryCollected`, `ExtraLifeCollected`, `CheckpointReached`, `SpringBounced`, `BlockCrumbled`, `FrogJumped`, `TurretFired`, `EnemyStomped`, `HeroHurt`, `HeroDied`, `HeroRespawned`, `HeroJumped`, `HeroLanded`, `LevelStarted`, `LevelCompleted`, `DoorOpened`, `ButtonClicked`, `GameStarted`). Entities publish; the subscribers are `GameStats` (deaths, hits, cherries, time per level), `AudioManager` (sound and music), `ParticleSystem` (effects), and `Game1` for the camera shake. No entity references any of them. `Hero` also raises `LivesChanged` and `Died`; `UIManager` listens. `CollisionManager` notifies both objects of a collision. |
| **Object Pool** | `ParticleSystem` creates its array of particle structs once. Spawning takes a free slot, expiring frees it, a full pool drops new particles, so no allocation happens per frame. |
| **Decorator** | `TransitionState` is an `IGameState` that wraps the old and the new state and draws a black fade on top. `Game1.ChangeState` puts it in; no existing state changed. (`PauseState` also draws the frozen `PlayingState` and adds a dark overlay in the same way.) |
| **Strategy** | `IInputReader` with `KeyBoardReader` (keys from `InputBindings`), `GamePadReader` and `ScriptedInputReader` (capture mode). Game1 also has two reset strategies (`ResetGame`, `RestartLevel`). |
| **Command** | `InputState` (move, jump held/pressed, down held / drop pressed, pause, menu up/down, confirm, back) is the device-free command that Hero, `PhysicsManager` and the states consume; nobody outside the readers reads `Keyboard`. |
| **Composite** | `CompositeInputReader` merges keyboard and gamepad into one `IInputReader`; `PolledInput` reads it once per frame so the "pressed" edges are seen by everyone. |
| **Template Method** | `Enemy` is the abstract base (shared drawing, animation, kill), `Snail`, `Bat`, `Frog` and `Turret` supply their own behaviour. `GroundEnemy` sits between: the gravity and landing that `Snail` and `Frog` share. |
| **Object Pool** | `Turret` makes three `Projectile`s once and reuses them, so shooting allocates nothing (like the particle pool). |
| **Facade / Mediator** | `LevelManager` gives the states one simple API over the level (cherries, doors, spawn point) and implements `IWorldQuery`. `IGameContext` (implemented by `Game1`) is the narrow interface through which states reach the hero, levels, HUD, camera, events and input. |
| **Dependency Injection** | Game1 builds everything and injects it: the `Hero` gets its input reader, managers, `GameSettings` and the event bus; snails, frogs and turrets get an `IWorldQuery` through the factory (a turret passes it on to its shots). |
| **Component / Manager** | `PhysicsManager`, `CollisionManager` and `AnimationManager` hold one concern each; Hero and enemies delegate to them. |
| **Composite interfaces** | `IGameObject` combines `ICollidable`, `IUpdatable` and `IDrawable` (interface segregation). `IStandable` (reacts when the hero stands on it), `ICarrier` (carries the hero) and `ICollectable` (removed when taken) are small extras that only the objects that need them implement. |

## Adding a level or an object type

**A level:** add `Project1/Project1/Content/Levels/level9.txt` (the next number). One character is one 16x16 tile;
the legend is in `Content/Levels/README.md`. Levels are loaded in number order (`level10` comes after `level9`), so no
code changes. A level can be any size and rows may have different lengths. The camera scrolls when the level is
bigger than the 800x480 screen. Each level needs one `P` (spawn) and a `D` (door).

**An object type:** add its texture to `LevelTextures`, load it in `Game1.LoadContent` (objects drawn with `PixelTexture` need no texture), and add one
`factory.Register('X', (position, world) => new MyObject(...))` line in `DefaultObjects.Register`. The factory class
itself stays unchanged.

## Project layout

    Project1/Project1/                the game (CherryCollector.csproj)
      Core/                           interfaces: IGameObject, ICollidable, IMovable, IWorldQuery, IGameContext ...
      Entities/                       Hero, Door, Cherry, GoldenCherry, ExtraLife, Checkpoint, Spring, CrumblingBlock, OneWayPlatform, MovingPlatform, Spike, Tile, Enemy, GroundEnemy, Snail, Bat, Frog, Turret, Projectile
      Levels/                         ILevelRepository (File/InMemory), Level, LevelObjectFactory, DefaultObjects, LevelManager
      States/                         game states and hero states
      Systems/                        physics, collision, camera, animation, UI, settings, capture mode
      Systems/Input/                  InputState, readers (keyboard, gamepad, scripted, composite), InputBindings, KeyCapture
      Systems/Events/                 event bus, event types, GameStats
      Systems/Save/                   SaveData, ISaveStore (File/InMemory), ProgressTracker
      Systems/Audio/                  SfxSynth and MusicComposer (generated sound), AudioManager
      Content/                        textures and font (built by the MonoGame content pipeline)
      Content/Levels/                 level1.txt, level2.txt ... (plain files, copied to the output) and the map legend
    Project1/CherryCollector.Tests/   xUnit tests
    docs/architecture.md              class diagram with the patterns labelled
    Resources/                        original asset downloads with their license texts

## Credits

The sprites and the font are third-party assets. The sound is made by the game itself and needs no credit. The license texts are kept in `Resources/`. This is my summary of
those texts, not legal advice.

- **Hero (`idle`, `walk`, `hurt`, `death`): "Hana Caraka - Base Character [sample]" by Otterisk**
  ([itch.io](https://otterisk.itch.io/)). The pack's `Read Me.txt` allows use in commercial and non-commercial
  projects and modifying the art. Credit is not required but appreciated. It asks to be told when the assets are
  used. It does **not** allow reselling, repackaging or redistributing the asset (even modified), including the
  assets in game-making tools or code templates, training AI image generators, or use in crypto/NFT/play-to-earn
  projects. The raw pack is in `Resources/Sprites/`. Because the repository includes the original pack files, check
  that "redistribute" does not apply before making the repository public.
- **Snail: "Jitsu - Snail" sprites** (`Resources/Sprites/Snail_Char`). `Credits.txt` says "Free to Use, Free to
  Edit, Commercial Allowed" with credit to **TheRealFusion**. The file does not name a license or link to the
  original page, so the exact terms are unclear. Credit is given here as asked.
- **Font: "Upheaval" by Brian Kent** ([Aenigma Games & Fonts](http://www.aenigmafonts.com/)).
  `Resources/Sprites/upheaval.txt` says it is freeware for personal and commercial use. The font may not be sold or
  distributed for profit, or altered, without asking the author. His text file has to stay with the font when it is
  offered elsewhere. The file is kept in `Resources/Sprites/`.
- **Bat, cherry, door, spike and tile images:** source unknown, check before release.
- **Code:** MonoGame (DesktopGL) is used under its own license, see the [MonoGame site](https://monogame.net/).
