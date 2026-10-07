using Abyss.Core;
using NUnit.Framework;

namespace Abyss.Tests
{
    /// <summary>
    /// The whole point of RunRandom is "same seed gives the same results".
    /// These tests prove it, and they also check the test assembly is set up right.
    /// Run them in Window → General → Test Runner → EditMode.
    /// </summary>
    public class RunRandomTests
    {
        [Test]
        public void SameSeed_ProducesSameSequence()
        {
            var a = new RunRandom(12345);
            var b = new RunRandom(12345);

            for (int i = 0; i < 100; i++)
                Assert.AreEqual(a.Range(0, 1000), b.Range(0, 1000));
        }

        [Test]
        public void DifferentSeeds_ProduceDifferentSequences()
        {
            var a = new RunRandom(1);
            var b = new RunRandom(2);

            bool anyDifferent = false;
            for (int i = 0; i < 20; i++)
                if (a.Range(0, 1000) != b.Range(0, 1000)) anyDifferent = true;

            Assert.IsTrue(anyDifferent);
        }

        [Test]
        public void IntRange_IsMinInclusiveMaxExclusive()
        {
            var rng = new RunRandom(7);
            for (int i = 0; i < 1000; i++)
            {
                int v = rng.Range(3, 6);
                Assert.That(v, Is.InRange(3, 5));
            }
        }
    }
}
