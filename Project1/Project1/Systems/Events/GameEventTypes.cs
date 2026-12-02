using Microsoft.Xna.Framework;

namespace CherryCollector.Systems.Events
{
    // The events of the game. Each one is a small immutable record that says what happened
    // (and where, when a sound or particle needs a position). Publishers: see the comment per event.

    /// <summary>A new game started from the menu (published by Game1).</summary>
    public readonly record struct GameStarted;

    /// <summary>A level was loaded: first level of a game, next level or a restart (published by LevelManager).</summary>
    public readonly record struct LevelStarted(int LevelNumber);

    /// <summary>The player left a game for the start menu with the MENU button (published by PauseState and WinState).</summary>
    public readonly record struct ReturnedToMenu;

    /// <summary>The hero entered an open door (published by PlayingState).</summary>
    public readonly record struct LevelCompleted(int LevelNumber);

    /// <summary>The last cherry of the level was taken, so the door is open (published by LevelManager).</summary>
    public readonly record struct DoorOpened(int LevelNumber);

    /// <summary>A cherry was picked up (published by Cherry).</summary>
    public readonly record struct CherryCollected(Vector2 Position);

    /// <summary>The hero landed on an enemy and killed it (published by Hero).</summary>
    public readonly record struct EnemyStomped(Vector2 Position);

    /// <summary>The hero lost a life to an enemy or spike; Position is the center of the hero (published by Hero).</summary>
    public readonly record struct HeroHurt(int LivesLeft, Vector2 Position = default);

    /// <summary>The hero has no lives left (published by Hero).</summary>
    public readonly record struct HeroDied;

    /// <summary>The hero started a jump; Position is the bottom center of the hero, its feet (published by Hero).</summary>
    public readonly record struct HeroJumped(Vector2 Position);

    /// <summary>The hero touched the ground after being in the air; Position is its feet (published by Hero).</summary>
    public readonly record struct HeroLanded(Vector2 Position);

    /// <summary>A menu button was clicked (published by the Button click helper the states use).</summary>
    public readonly record struct ButtonClicked(string Text);
}
