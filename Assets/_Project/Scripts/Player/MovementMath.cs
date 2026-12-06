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
            if (height <= 0f || gravityMagnitude <= 0f) return 0f;
            return UnityEngine.Mathf.Sqrt(2f * height * gravityMagnitude);
        }
    }
}
