# Architecture of Cherry dungeons

This page shows the main classes and which design pattern each part uses. It matches the code after backlog items A1 to A6. For how to run and test the game, see the [README](../README.md).

## Patterns at a glance

| Pattern | Classes | What it buys |
|---|---|---|
| **State** | `IGameState` with `StartState`, `PlayingState`, `PauseState`, `GameOverState`, `WinState`; `IHeroState` with `NormalState`, `DeadState` | `Game1` and `Hero` delegate to the current state; no if-else chains over screens or hero modes |
| **Factory (registry)** | `LevelObjectFactory`, filled by `DefaultObjects` | A new map character is one `Register` line; the factory never changes |
| **Repository** | `ILevelRepository` with `FileLevelRepository`, `InMemoryLevelRepository` | `Level` parses maps and does not care where they are stored; tests use memory |
| **Observer (event bus)** | `IEventBus`, `GameEvents`, the events in `GameEventTypes.cs`, subscriber `GameStats` | Hero, cherries, levels and states publish; sound, particles and stats can listen without being referenced |
| **Strategy (input readers)** | `IInputReader` with `KeyBoardReader`, `GamePadReader`, `ScriptedInputReader` | `Hero` does not know which device is used; capture mode swaps in a script |
| **Command / InputState** | `InputState` (readonly record struct), `InputBindings` | Device-free description of what the player wants this frame; key rebinding only touches `InputBindings` |
| **Composite reader** | `CompositeInputReader` (and `PolledInput` as a wrapper) | Keyboard and gamepad work at the same time; one read per frame for everyone |
| **Camera** | `Camera2D` | Follows the hero, clamped to the level size; the HUD is drawn without it |
| **Mediator / Facade** | `IGameContext` (implemented by `Game1`), `LevelManager` | States see a narrow interface instead of `Game1`; one API over the level |
| **Template Method** | `Enemy` with `Snail`, `Bat` | Shared drawing, animation and kill; each enemy adds its own behaviour |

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
        +Settings
        +Events
        +Stats
        +Input
        +ChangeState(IGameState)
        +ResetGame()
        +RestartLevel()
        +FocusCameraOnHero()
        +Exit()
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

    Game1 ..|> IGameContext : Mediator
    Game1 --> IGameState : current state (State)
    IGameState ..> IGameContext : uses, never Game1
    IGameState <|.. StartState
    IGameState <|.. PlayingState
    IGameState <|.. PauseState
    IGameState <|.. GameOverState
    IGameState <|.. WinState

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
        +Confirm
        +Back
    }
    class InputBindings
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
    class Snail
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
    Enemy <|-- Snail : Template Method
    Enemy <|-- Bat : Template Method
    Snail --> IWorldQuery
    Level --> IGameObject : creates

    %% ===== Camera and HUD =====
    class Camera2D {
        +Follow(target, dt)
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

    IEventBus <|.. GameEvents : Observer
    GameStats ..> IEventBus : subscribes
    Hero ..> IEventBus : publishes
    Cherry ..> IEventBus : publishes
    LevelManager ..> IEventBus : publishes
    PlayingState ..> IEventBus : publishes
    Game1 --> GameEvents : owns
    IGameContext --> IEventBus : Events
    IGameContext --> GameStats : Stats
```

## Events

All events are small immutable records in `Project1/Project1/Systems/Events/GameEventTypes.cs`.

| Event | Published by |
|---|---|
| `GameStarted` | `Game1.ResetGame` |
| `LevelStarted`, `DoorOpened` (last cherry taken) | `LevelManager` |
| `LevelCompleted` | `PlayingState` |
| `CherryCollected` | `Cherry` |
| `EnemyStomped`, `HeroHurt`, `HeroDied`, `HeroJumped`, `HeroLanded` | `Hero` |
| `ButtonClicked` | `Button.IsClicked(matrix, events)`, used by every menu state |

`GameStats` is the first subscriber (deaths, hits, cherries and time per level). Audio, particles and the save file can subscribe the same way in later sprints.

## Input flow

1. `Game1.Update` calls `PolledInput.Poll()` once per frame. That reads the `CompositeInputReader` (keyboard + gamepad) or, in capture mode, the `ScriptedInputReader`.
2. The resulting `InputState` is shared: `Hero` reads it through `IInputReader.ReadInput()` (movement, jump), the states read it through `IGameContext.Input` (pause in `PlayingState` and `PauseState`, back in `StartState`).
3. "Pressed" fields are edges (true on the first frame only), so no state has to remember the previous key state.
4. Menus are mouse-only for now: buttons read `Mouse` inside `Button`. The readers already fill `MenuUp`, `MenuDown` and `Confirm`, but no state reads them yet. Keyboard and gamepad menu navigation is backlog item M5 (Sprint 5).
