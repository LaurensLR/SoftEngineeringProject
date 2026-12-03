# Architecture of Cherry dungeons

This page shows the main classes and which design pattern each part uses. It matches the code after backlog items A1 to A6, J1 to J7 and C1 to C5, C8, C10. For how to run and test the game, see the [README](../README.md).

## Patterns at a glance

| Pattern | Classes | What it buys |
|---|---|---|
| **State** | `IGameState` with `StartState`, `PlayingState`, `PauseState`, `GameOverState`, `WinState`; `IHeroState` with `NormalState`, `DeadState` | `Game1` and `Hero` delegate to the current state; no if-else chains over screens or hero modes |
| **Factory (registry)** | `LevelObjectFactory`, filled by `DefaultObjects` | A new map character is one `Register` line; the factory never changes |
| **Repository** | `ILevelRepository` with `FileLevelRepository`, `InMemoryLevelRepository` | `Level` parses maps and does not care where they are stored; tests use memory |
| **Observer (event bus)** | `IEventBus`, `GameEvents`, the events in `GameEventTypes.cs`, subscribers `GameStats`, `AudioManager`, `ParticleSystem` | Hero, cherries, levels and states publish; sound, particles and stats listen without being referenced |
| **Repository (save)** | `ISaveStore` with `FileSaveStore`, `InMemorySaveStore`; `SaveData` is the data | `ProgressTracker` does not care where the save lives; tests and capture mode use memory, the game uses `%AppData%/CherryDungeons/save.json` |
| **Observer (progress)** | `ProgressTracker` listening to `LevelCompleted` and `GameStarted` | Best times, golden cherries and unlocked levels are saved without any game object knowing |
| **Decorator** | `TransitionState` wrapping two `IGameState`s | A fade between screens added without changing any state |
| **Object Pool** | `ParticleSystem` | A fixed array of particle structs; nothing is allocated per frame |
| **Strategy (input readers)** | `IInputReader` with `KeyBoardReader`, `GamePadReader`, `ScriptedInputReader` | `Hero` does not know which device is used; capture mode swaps in a script |
| **Command / InputState** | `InputState` (readonly record struct), `InputBindings` | Device-free description of what the player wants this frame; key rebinding only touches `InputBindings` (the `KeyBoardReader` shares the object, so a rebind works at once) |
| **Reusable menu component** | `ButtonMenu` (+ `MenuNavigator`, `Button.Focused`) | Every button menu (start, pause, game over, win, settings, controls) gets mouse, keyboard and pad navigation, a focus frame and a confirm delay from one class |
| **Composite reader** | `CompositeInputReader` (and `PolledInput` as a wrapper) | Keyboard and gamepad work at the same time; one read per frame for everyone |
| **Camera** | `Camera2D` | Follows the hero, clamped to the level size, with a decaying screen shake; the HUD is drawn without it |
| **Mediator / Facade** | `IGameContext` (implemented by `Game1`), `LevelManager` | States see a narrow interface instead of `Game1`; one API over the level |
| **Capability interfaces (ISP)** | `IStandable`, `ICarrier`, `ICollectable` | `Hero` tells whatever is under its feet that it is stood on (crumbling block), is carried by it (moving platform); `LevelManager` removes anything collected. None of them knows the concrete types |
| **State (inside an object)** | `CrumblingBlock` with `CrumbleState` | Solid, Shaking, Gone driven by one timer; `CollisionType` follows the state, so physics needs no special case |
| **Template Method** | `Enemy` with `GroundEnemy`, `Snail`, `Frog`, `Bat`, `Turret` | Shared drawing, animation and kill in `Enemy`; `GroundEnemy` adds gravity and landing for `Snail` and `Frog`; each enemy adds its own behaviour |
| **Object Pool** | `Turret` with `Projectile` | A turret makes three shots once and reuses them (`IsActive`), so shooting allocates nothing in the frame loop |

## Class diagram

```mermaid
classDiagram
    direction TB

    %% ===== Game loop and states: STATE, MEDIATOR =====
    class Game1 {
        +ChangeState(IGameState)
        +ResetGame()
        +RestartLevel()
    }
    class IGameContext {
        <<interface>>
        +Hero
        +Levels
        +UI
        +Font
        +ScaleMatrix
        +ViewTransform
        +Camera
        +Particles
        +Settings
        +Events
        +Stats
        +Progress
        +Input
        +FadeSeconds
        +ChangeState(IGameState)
        +ResetGame()
        +StartGameAt(int)
        +RestartLevel()
        +FocusCameraOnHero()
        +Exit()
    }
    class ProgressTracker {
        +Data
        +IsNewBest(int)
        +SaveSettings()
    }
    class ISaveStore {
        <<interface>>
        +Load() SaveData
        +Save(SaveData)
    }
    class FileSaveStore
    class InMemorySaveStore
    class SaveData {
        +UnlockedLevels
        +BestTimes
        +HardcoreBestTimes
        +GoldenCherries
        +Settings
    }
    class MenuNavigator {
        +Selected
        +Update(InputState)
        +Select(int)
    }
    class LevelSelectState
    class ButtonMenu {
        +Selected
        +Update(IGameContext, float) int
        +Draw(SpriteBatch)
    }
    class SettingsState
    class ControlsState
    class IKeyListener {
        <<interface>>
        +IsListening
    }
    class IGameState {
        <<interface>>
        +Update(IGameContext, GameTime)
        +Draw(IGameContext, SpriteBatch)
    }
    class StartState
    class PlayingState
    class PauseState
    class GameOverState
    class WinState
    class TransitionState {
        +Current
        +Alpha
    }

    Game1 ..|> IGameContext : Mediator
    Game1 --> IGameState : current state (State)
    IGameState ..> IGameContext : uses, never Game1
    IGameState <|.. StartState
    IGameState <|.. PlayingState
    IGameState <|.. PauseState
    IGameState <|.. GameOverState
    IGameState <|.. WinState
    IGameState <|.. TransitionState : Decorator
    TransitionState o-- IGameState : fades from and to
    class ScreenFade {
        +Alpha
        +Update(dt)
    }
    TransitionState --> ScreenFade : timing, overlay
    PlayingState --> ScreenFade : level to level

    %% ===== Hero: STATE, components =====
    class Hero {
        +Lives
        +Input
        +Update(GameTime)
        +Reset(Vector2)
        +Respawn(Vector2)
    }
    class IHeroState {
        <<interface>>
        +Enter(Hero)
        +Update(Hero, GameTime)
    }
    class NormalState
    class DeadState
    class PhysicsManager {
        +Update(IMovable, InputState, objects, GameTime)
    }
    class CollisionManager
    class AnimationManager
    class IMovable {
        <<interface>>
    }

    Hero --> IHeroState : current state (State)
    IHeroState <|.. NormalState
    IHeroState <|.. DeadState
    Hero ..|> IMovable
    Hero --> PhysicsManager
    Hero --> CollisionManager
    Hero --> AnimationManager

    %% ===== Input: STRATEGY, COMMAND, COMPOSITE =====
    class IInputReader {
        <<interface>>
        +ReadInput() InputState
    }
    class InputState {
        <<readonly record struct>>
        +MoveX
        +JumpHeld
        +JumpPressed
        +PausePressed
        +MenuUp
        +MenuDown
        +MenuLeft
        +MenuRight
        +Confirm
        +Back
        +MutePressed
    }
    class InputBindings {
        +Rebind(BindingAction, Keys)
        +ResetToDefaults()
        +ToSaved()
        +ApplySaved()
    }
    class KeyCapture {
        +Poll() Keys
    }
    class KeyBoardReader
    class GamePadReader
    class ScriptedInputReader
    class CompositeInputReader
    class PolledInput

    IInputReader <|.. KeyBoardReader : Strategy
    IInputReader <|.. GamePadReader : Strategy
    IInputReader <|.. ScriptedInputReader : Strategy
    IInputReader <|.. CompositeInputReader : Composite
    IInputReader <|.. PolledInput : one read per frame
    CompositeInputReader o-- IInputReader : merges
    PolledInput o-- IInputReader : wraps
    KeyBoardReader --> InputBindings : keys per action
    IGameContext --> InputBindings : Bindings
    IGameContext --> KeyCapture : PressedKey (polled by Game1)
    ProgressTracker --> InputBindings : load and save
    IInputReader ..> InputState : produces (Command)
    Hero --> IInputReader
    PhysicsManager ..> InputState : consumes
    IGameContext ..> InputState : Input

    %% ===== Levels: REPOSITORY, FACTORY registry, FACADE =====
    class LevelManager {
        +NextLevel()
        +ResetLevel(bool)
        +CheckLevelCompletion(Rectangle)
        +SpawnPoint
    }
    class Level {
        +LoadLevel(int)
    }
    class ILevelRepository {
        <<interface>>
        +GetLevels()
    }
    class FileLevelRepository
    class InMemoryLevelRepository
    class LevelObjectFactory {
        +Register(char, creator)
        +CreateObject(char, Vector2, IWorldQuery)
    }
    class DefaultObjects {
        +Register(factory, textures, events)
    }
    class IWorldQuery {
        <<interface>>
        +IsSolidAt(Rectangle)
        +SolidBlocksIn(Rectangle)
        +HeroCenter
        +Spawn(IGameObject)
    }

    LevelManager --> Level : Facade over
    LevelManager ..|> IWorldQuery
    Level --> ILevelRepository : Repository
    Level --> LevelObjectFactory : Factory
    ILevelRepository <|.. FileLevelRepository
    ILevelRepository <|.. InMemoryLevelRepository
    DefaultObjects ..> LevelObjectFactory : fills the registry
    Hero --> LevelManager
    IGameContext --> LevelManager

    %% ===== Game objects: TEMPLATE METHOD =====
    class IGameObject {
        <<interface>>
    }
    class Enemy {
        <<abstract>>
    }
    class GroundEnemy {
        <<abstract>>
        #ApplyGravity(dt)
        #MoveHorizontally(dx)
    }
    class Snail
    class Frog
    class Turret
    class Projectile
    class Bat
    class Cherry
    class Door
    class Spike
    class Tile

    IGameObject <|.. Hero
    IGameObject <|.. Enemy
    IGameObject <|.. Cherry
    IGameObject <|.. Door
    IGameObject <|.. Spike
    IGameObject <|.. Tile
    Enemy <|-- GroundEnemy : Template Method
    GroundEnemy <|-- Snail
    GroundEnemy <|-- Frog
    Enemy <|-- Bat : Template Method
    Enemy <|-- Turret : Template Method
    IGameObject <|.. Projectile
    Turret o-- Projectile : pool of 3
    GroundEnemy --> IWorldQuery
    Turret --> IWorldQuery
    Level --> IGameObject : creates

    %% ===== Sprint 4 objects =====
    class ICollectable {
        <<interface>>
    }
    class IStandable {
        <<interface>>
        +OnStoodOn()
    }
    class ICarrier {
        <<interface>>
        +Delta
    }
    class OneWayPlatform
    class MovingPlatform
    class Checkpoint
    class ExtraLife
    class GoldenCherry
    class CrumblingBlock
    class Spring
    IGameObject <|.. OneWayPlatform
    IGameObject <|.. MovingPlatform
    IGameObject <|.. Checkpoint
    IGameObject <|.. ExtraLife
    IGameObject <|.. GoldenCherry
    IGameObject <|.. CrumblingBlock
    IGameObject <|.. Spring
    ICollectable <|.. Cherry
    ICollectable <|.. ExtraLife
    ICollectable <|.. GoldenCherry
    IStandable <|.. CrumblingBlock
    ICarrier <|.. MovingPlatform
    Hero ..> IStandable : tells it is stood on
    Hero ..> ICarrier : is carried
    LevelManager ..> ICollectable : removes when taken
    LevelManager ..> Checkpoint : RespawnPoint

    %% ===== Camera and HUD =====
    class Camera2D {
        +Follow(target, dt)
        +Shake(amount)
        +UpdateShake(dt)
        +GetMatrix()
    }
    class UIManager
    IGameContext --> Camera2D : Camera
    IGameContext --> UIManager

    %% ===== Events: OBSERVER =====
    class IEventBus {
        <<interface>>
        +Publish~T~(T)
        +Subscribe~T~(Action~T~)
        +Unsubscribe~T~(Action~T~)
    }
    class GameEvents
    class GameStats {
        +Tick(seconds)
    }
    class AudioManager {
        +Update()
    }
    class SfxSynth {
        <<static>>
    }
    class MusicComposer {
        <<static>>
    }
    class ParticleSystem {
        +Spawn(...)
        +Update(dt)
        +Draw(SpriteBatch)
    }
    class GameSettings {
        +MusicVolume
        +SfxVolume
        +Muted
        +ReduceMotion
    }

    IEventBus <|.. GameEvents : Observer
    GameStats ..> IEventBus : subscribes
    AudioManager ..> IEventBus : subscribes
    ParticleSystem ..> IEventBus : subscribes (Object Pool)
    Game1 ..> IEventBus : camera shake on hits
    AudioManager --> SfxSynth : effects
    AudioManager --> MusicComposer : music per level
    AudioManager --> GameSettings : volume, mute
    Camera2D --> GameSettings : ReduceMotion
    IGameContext --> ParticleSystem : Particles
    Game1 --> AudioManager : owns (not in capture mode)
    Hero ..> IEventBus : publishes
    Cherry ..> IEventBus : publishes
    LevelManager ..> IEventBus : publishes
    PlayingState ..> IEventBus : publishes
    Game1 --> GameEvents : owns
    IGameContext --> IEventBus : Events
    IGameContext --> GameStats : Stats
    IGameContext --> ProgressTracker : Progress
    ProgressTracker ..> IEventBus : subscribes
    ProgressTracker ..> GameStats : reads times
    ProgressTracker --> ISaveStore
    ProgressTracker --> SaveData : Data
    ISaveStore <|.. FileSaveStore
    ISaveStore <|.. InMemorySaveStore
    IGameState <|.. LevelSelectState
    LevelSelectState --> MenuNavigator
    LevelSelectState ..> IGameContext : Progress.Data
    ButtonMenu --> MenuNavigator
    ButtonMenu o-- Button
    IGameState <|.. SettingsState
    IGameState <|.. ControlsState
    IKeyListener <|.. ControlsState
    StartState --> ButtonMenu
    PauseState --> ButtonMenu
    GameOverState --> ButtonMenu
    WinState --> ButtonMenu
    SettingsState --> ButtonMenu
    ControlsState --> ButtonMenu
    StartState ..> SettingsState : SETTINGS
    PauseState ..> SettingsState : SETTINGS
    SettingsState ..> ControlsState : CONTROLS
    SettingsState ..> GameSettings : changes
    ControlsState ..> InputBindings : Rebind
```

## Events

All events are small immutable records in `Project1/Project1/Systems/Events/GameEventTypes.cs`.

| Event | Published by |
|---|---|
| `GameStarted` | `Game1.ResetGame` |
| `LevelStarted`, `DoorOpened` (last cherry taken) | `LevelManager` |
| `LevelCompleted` | `PlayingState` |
| `ReturnedToMenu` | `PauseState` and `WinState` (MENU button) |
| `CherryCollected` | `Cherry` |
| `EnemyStomped`, `HeroHurt`, `HeroDied`, `HeroJumped`, `HeroLanded` | `Hero` |
| `ButtonClicked` | `Button.IsClicked(matrix, events)`, used by every menu state |
| `GoldenCherryCollected` | `GoldenCherry` |
| `ExtraLifeCollected` | `ExtraLife` |
| `CheckpointReached` | `Checkpoint` (`LevelManager` listens too: it remembers the respawn point and lowers the other flags) |
| `SpringBounced`, `HeroRespawned` | `Hero` |
| `BlockCrumbled` | `CrumblingBlock` |
| `FrogJumped` | `Frog` |
| `TurretFired` | `Turret` |

Subscribers:

| Subscriber | Listens to | Does |
|---|---|---|
| `ProgressTracker` | `GameStarted`, `LevelCompleted` | Unlocks the next level, records the best time (normal or hardcore) from `GameStats`, the golden cherries, keeps the NEW BEST tags of this game, then saves |
| `GameStats` | `GameStarted`, `LevelStarted`, `CherryCollected`, `GoldenCherryCollected`, `HeroHurt`, `HeroDied` | Deaths, hits, cherries, golden cherries (collected and available) and time per level |
| `AudioManager` | `HeroJumped`, `EnemyStomped`, `CherryCollected`, `HeroHurt`, `DoorOpened`, `HeroDied`, `ButtonClicked`, `LevelCompleted`, `LevelStarted`, `ReturnedToMenu`, `GoldenCherryCollected`, `SpringBounced`, `CheckpointReached`, `ExtraLifeCollected`, `BlockCrumbled`, `FrogJumped`, `TurretFired` | Plays the generated sound effects and starts or stops the music of the level (menus are silent) |
| `ParticleSystem` | `CherryCollected`, `GoldenCherryCollected`, `ExtraLifeCollected`, `CheckpointReached`, `SpringBounced`, `BlockCrumbled`, `EnemyStomped`, `HeroLanded`, `HeroHurt`, `LevelStarted` | Spawns sparkles, puffs, dust and sparks from a fixed pool; a new level clears them |
| `Game1` (camera) | `HeroHurt`, `HeroDied`, `EnemyStomped`, `HeroRespawned` | `Camera2D.Shake`: big for a hit or death, small for a stomp; `Snap` to the hero after a respawn |

## Save file and progress

- **Where:** `FileSaveStore.DefaultPath` is `%AppData%/CherryDungeons/save.json` (JSON, System.Text.Json, indented). The path can be given, so tests use a temporary folder. `Game1` uses the file store; capture mode uses an `InMemorySaveStore` (filled with fake bests by the script) and the unit tests use `InMemorySaveStore` too, so neither ever touches the real file.
- **Data:** `SaveData` holds `UnlockedLevels`, `BestTimes`, `HardcoreBestTimes` and `GoldenCherries` (level number to value) and `SettingsData` (music and SFX volume, muted, fullscreen, reduce motion, show timer, and `KeyBindings`: action name to comma separated key names, e.g. `"Left": "Left,A"`, filled by `InputBindings.ToSaved` and read back by `InputBindings.ApplySaved`, which skips unknown names). `SaveSerializer` is the only place that knows the JSON options.
- **Safe loading:** a missing file, or a file that is damaged or empty or has the wrong shape, gives default data. A damaged file is copied to `save.json.bak` first. Missing parts are filled with defaults and impossible numbers are dropped (`SaveData.Normalize`). Loading never throws.
- **Safe saving:** the JSON is written to `save.json.tmp` and swapped in (`File.Replace`/`Move`), so a crash cannot leave half a file. A failed write is ignored.
- **When it is saved:** `ProgressTracker` saves on every `LevelCompleted` (time, golden cherries, unlock) and whenever `SaveSettings()` is called: by `Game1` (mute with M, F11) and by `SettingsState` and `ControlsState` after every change. When the tracker is created it applies the settings to `GameSettings` and the key bindings to the shared `InputBindings`.
- **Who reads it:** `LevelSelectState` reads `Progress.Data`, `WinSummary` and `WinState` use `Progress.IsNewBest` and `GameStats`, `UIManager` reads `GameStats` and `GameSettings.ShowTimer` for the HUD timer.

## Platforms, blocks and pads

- **Physics:** `PhysicsManager` treats `CollisionType.OneWay` (`OneWayPlatform`, `MovingPlatform`) as solid only for a body that is falling or standing with its feet at or above the top. A fresh `InputState.DropPressed` while grounded switches the platform under the feet off for 0.2 s. `ApplySpringBounce` launches at -650 (about 140 px, a jump is 67 px).
- **Enemies that look at the hero or shoot:** `IWorldQuery` has `HeroCenter` (set by `Hero` each frame, through `LevelManager`) and `Spawn(obj)`. `Frog` reads `HeroCenter` to decide whether to jump and which way; `Turret` reads it for its range and calls `Spawn` once, on its first update, to add its three `Projectile`s to the level (the level is not complete while its objects are made, so the constructor cannot). A `Projectile` has the `Enemy` collision type, so the hero's existing rule (a hit costs a life, knockback away from the object) applies; it is not an `Enemy`, so it cannot be stomped. Inactive projectiles have empty bounds and draw nothing.
- **What is under the feet:** edge contact is no overlap, so `OnCollision` never fires for a floor. After its collision check `Hero.FeelTheGround` looks at a 2 px strip below the feet: `IStandable`s get `OnStoodOn()` (crumbling block), the first `ICarrier` becomes the carrier. Next frame `Hero.Update` moves by `carrier.Delta` (whole pixels the platform moved in `LevelManager.Update`, which runs before the hero) through `PhysicsManager.Carry` before its own physics, so a wall stops the hero and the platform slides away.
- **Moving platform pieces:** every `=` / `|` is a 16 px `MovingPlatform` whose position is a ping-pong function of its own timer, so neighbours stay together without knowing each other.
- **Spring:** `Spring` is non-solid (`CollisionType.Spring`); `Hero.OnCollision` bounces when the vertical speed is not upwards and publishes `SpringBounced`.
- **Checkpoint and respawn:** `Checkpoint` publishes `CheckpointReached`; `LevelManager` keeps `RespawnPoint` (last flag, else spawn point; cleared when a level loads). Falling out of the level costs a life; with lives left `Hero` respawns at `RespawnPoint` (hurt cooldown, `HeroRespawned`, `HeroHurt`), on the last life it dies.
- **Pickups:** `ExtraLife` calls `Hero.TryGainLife()` (capped by `GameSettings.MaxLives`, not taken at full lives). `GoldenCherry` is not a `Cherry`, so the door ignores it; `LevelStarted` carries the number of golden cherries so `GameStats` can show collected/total on the win screen.

## Sound

`SfxSynth` (square, pulse, triangle and noise waves with a pitch slide and a volume envelope) and `MusicComposer` (a four bar melody, bass and hi-hat from a note table, one track per level, repeated when there are more levels than tracks) produce plain 16 bit samples and have no MonoGame types, so they are unit tested. `AudioManager` wraps them in `SoundEffect`s and applies `GameSettings.MusicVolume`, `SfxVolume` and `Muted`. Without an audio device it switches itself off. It is not created in capture mode or in tests. `Game1.UnloadContent` disposes it (music instance and every `SoundEffect`).

## Screen changes

`Game1.ChangeState` does not swap the state at once. It creates a `TransitionState(from, to, 0.3 s)`: the old state is drawn frozen and fades to black (first half), then the new state is drawn and updated while the black fades away (second half), then the new state becomes the current one. A change requested during a fade starts from the state that is on screen. The timing and the black overlay are a small `ScreenFade` class. Going to the next level is not a state change: `PlayingState` runs its own `ScreenFade` (the finished level is frozen while it goes dark, the next level is loaded at black and plays while the black fades away). Both use `IGameContext.FadeSeconds`; capture mode sets it to 0, and so does the fake context in the tests unless a test sets it.

## Input flow

1. `Game1.Update` calls `PolledInput.Poll()` once per frame. That reads the `CompositeInputReader` (keyboard + gamepad) or, in capture mode, the `ScriptedInputReader`.
2. The resulting `InputState` is shared: `Hero` reads it through `IInputReader.ReadInput()` (movement, jump), the states read it through `IGameContext.Input` (pause in `PlayingState` and `PauseState`, back in `StartState`), and `Game1` reads `MutePressed` (key M, pad Back) to toggle `GameSettings.Muted` in every state.
3. "Pressed" fields are edges (true on the first frame only), so no state has to remember the previous key state.
4. **Menus:** `MenuNavigator` (in `UI/`) turns `MenuUp`/`MenuDown` into a selected item. `ButtonMenu` wraps a list of `Button`s with it: the mouse moves the focus when it moves onto another button (a cursor that already rests on a button when the menu appears does not), Confirm (Enter, Space, pad A) or a click activates, and `Button.Focused` draws a yellow frame. The start, pause, game over, win, settings and controls screens use it; `LevelSelectState` uses `MenuNavigator` directly (rows, locked ones skipped). `ButtonMenu` has a confirm delay on the game over and win screens, because Space and A also jump. `SettingsState` reads `MenuLeft`/`MenuRight` for values; the win screen uses them as focus moves (side by side buttons). The pad fills the same `InputState` fields as the keyboard, so no state knows which device was used. `KeyBoardReader` does not report an Enter pressed with Alt as Confirm, so Alt+Enter only toggles fullscreen.
5. **Rebinding:** the menu keys (arrows/WASD, Enter/Space, Esc) are fixed `InputBindings` fields, the rebindable actions (`BindingAction`) are the movement, jump, drop, pause and mute keys. While `ControlsState` listens, it reads the raw key from `IGameContext.PressedKey` (`KeyCapture`, polled once per frame by `Game1`, not in capture mode) and `Game1` skips the mute toggle (`IKeyListener`), so binding M does not mute. Fullscreen is applied from `GameSettings.Fullscreen` in `Game1.Update`: F11 flips the setting, the settings menu sets it, and the window follows.
