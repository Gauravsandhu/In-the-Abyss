namespace Abyss.Player
{
    /// <summary>
    /// What the player's body is doing right now. Shown on the debug overlay.
    ///
    /// Later the Animator reads this ("Falling" plays the fall animation), and items
    /// can react to it (e.g. "while Dashing, you're invincible").
    /// </summary>
    public enum MovementState
    {
        Grounded,
        Rising,
        Falling,
        Dashing,
    }
}
