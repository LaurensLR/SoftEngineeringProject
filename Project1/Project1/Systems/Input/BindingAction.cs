namespace CherryCollector.Systems.Input
{
    /// <summary>
    /// The actions whose keys the player can change (CONTROLS screen). The menu keys are not in
    /// this list on purpose: they always work, so a bad binding can never lock the player out.
    /// </summary>
    public enum BindingAction
    {
        Left,
        Right,
        Jump,
        Down,
        Pause,
        Mute,
    }
}
