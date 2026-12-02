using Microsoft.Xna.Framework;

namespace CherryCollector.Systems.Events
{
    // The events of the game. Each one is a small immutable record that says what happened
    // (and where, when a sound or particle needs a position). Publishers: see the comment per event.

    /// <summary>A new game started from the menu (published by Game1).</summary>
    public readonly record struct GameStarted;

    /// <summary>A level was loaded: first level of a game, next level or a restart (published by LevelManager).
    /// GoldenCherries is how many golden cherries the level holds, so GameStats can show collected/total.</summary>
    public readonly record struct LevelStarted(int LevelNumber, int GoldenCherries = 0);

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

    /// <summary>A golden cherry (optional, not needed for the door) was picked up (published by GoldenCherry).</summary>
    public readonly record struct GoldenCherryCollected(Vector2 Position);

    /// <summary>The hero took a heart and gained a life (published by ExtraLife).</summary>
    public readonly record struct ExtraLifeCollected(Vector2 Position);

    /// <summary>The hero touched a flag that was not raised yet. Position is the point the hero
    /// respawns at (published by Checkpoint; LevelManager listens and remembers it).</summary>
    public readonly record struct CheckpointReached(Vector2 Position);

    /// <summary>The hero was launched by a spring pad; Position is the feet of the hero (published by Hero).</summary>
    public readonly record struct SpringBounced(Vector2 Position);

    /// <summary>A crumbling block shook long enough and fell away (published by CrumblingBlock).</summary>
    public readonly record struct BlockCrumbled(Vector2 Position);

    /// <summary>A frog jumped; Position is its feet (published by Frog).</summary>
    public readonly record struct FrogJumped(Vector2 Position);

    /// <summary>A turret fired a shot; Position is the muzzle (published by Turret).</summary>
    public readonly record struct TurretFired(Vector2 Position);

    /// <summary>The hero fell out of the level, lost a life and was put back at the last checkpoint
    /// or the level start; Position is where it stands now, so the camera can jump there (published by Hero).</summary>
    public readonly record struct HeroRespawned(Vector2 Position);

    /// <summary>A menu button was clicked (published by the Button click helper the states use).</summary>
    public readonly record struct ButtonClicked(string Text);
}
