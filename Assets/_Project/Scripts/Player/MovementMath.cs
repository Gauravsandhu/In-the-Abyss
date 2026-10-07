namespace Abyss.Player
{
    /// <summary>
    /// Pure maths helpers for movement. They don't use MonoBehaviour or the scene,
    /// so they can be unit-tested (see Tests/EditMode/MovementMathTests.cs).
    ///
    /// This is the "humble object" idea from the plan: keep the logic in plain C#,
    /// and keep the MonoBehaviour thin.
    /// </summary>
    public static class MovementMath
    {
        /// <summary>
        /// The upward launch velocity needed to reach a peak height
        /// <paramref name="height"/> under gravity <paramref name="gravityMagnitude"/>
        /// (a positive number, e.g. 9.81 * gravityScale).
        /// </summary>
        public static float JumpVelocityForHeight(float height, float gravityMagnitude)
        {
            // TODO(you): return the launch velocity.
            //
            // Hint: this is the classic physics equation  v² = u² + 2as.
            //   At the top of the jump the velocity is 0. Run it backwards: you
            //   start at speed v, slow down at rate g, and stop after distance h.
            //   So  0 = v² - 2·g·h, which gives  v = ?
            //
            // Unity has Mathf.Sqrt. Run the tests in MovementMathTests to check.
            return 0f;
        }
    }
}
