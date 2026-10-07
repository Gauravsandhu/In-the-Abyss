using Abyss.Player;
using NUnit.Framework;

namespace Abyss.Tests
{
    /// <summary>
    /// These start RED (failing) on purpose. Fill in
    /// MovementMath.JumpVelocityForHeight and they should turn green.
    /// </summary>
    public class MovementMathTests
    {
        [Test]
        public void JumpVelocity_ForZeroHeight_IsZero()
        {
            Assert.AreEqual(0f, MovementMath.JumpVelocityForHeight(0f, 30f), 0.0001f);
        }

        [Test]
        public void JumpVelocity_MatchesPhysicsFormula()
        {
            // h = 2, g = 10, so v = sqrt(2 * 10 * 2) = sqrt(40) ≈ 6.3246
            Assert.AreEqual(6.3246f, MovementMath.JumpVelocityForHeight(2f, 10f), 0.001f);
        }

        [Test]
        public void JumpVelocity_FourTimesHeight_NeedsDoubleVelocity()
        {
            // A nice property of v ∝ √h: to jump 4x higher you only need 2x speed.
            float v1 = MovementMath.JumpVelocityForHeight(1f, 20f);
            float v4 = MovementMath.JumpVelocityForHeight(4f, 20f);
            Assert.AreEqual(v1 * 2f, v4, 0.001f);
        }
    }
}
