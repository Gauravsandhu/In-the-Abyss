using System;
using System.Collections.Generic;

namespace Abyss.Core
{
    /// <summary>
    /// A seeded random number generator for ONE run.
    ///
    /// WHY NOT UnityEngine.Random?
    /// UnityEngine.Random is a single global generator. Anything (an animation, a
    /// particle system, a sound pitch variation) can call it and "use up" numbers,
    /// so the same seed would NOT give the same floor every time.
    ///
    /// With our own instance, only the systems we hand it to can consume numbers.
    /// Same seed means the same floor, the same items and the same pedestals. When a
    /// player (or you) finds a bug, write down the seed shown in the debug overlay
    /// and you can replay that exact run. That is the #1 debugging tool for a
    /// roguelike.
    ///
    /// Later (Phase 5+) we will likely split this into several streams, e.g. one
    /// for map generation and one for item pools, so that picking up an item never
    /// changes the layout of the next floor. That's the same idea Isaac uses.
    /// </summary>
    public class RunRandom
    {
        private readonly Random _random;

        /// <summary>The seed this generator was created with. Show it to the player!</summary>
        public int Seed { get; }

        public RunRandom(int seed)
        {
            Seed = seed;
            _random = new Random(seed);
        }

        /// <summary>Makes a generator with a random seed (e.g. when "New Run" is pressed).</summary>
        public static RunRandom CreateWithRandomSeed()
        {
            // Environment.TickCount is fine for picking a fresh seed. We only
            // need it to be different each time, not secure.
            return new RunRandom(Environment.TickCount);
        }

        /// <summary>Integer in [minInclusive, maxExclusive). Same convention as Unity's Random.Range(int, int).</summary>
        public int Range(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);

        /// <summary>Float in [min, max).</summary>
        public float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);

        /// <summary>Float in [0, 1).</summary>
        public float Value() => (float)_random.NextDouble();

        /// <summary>Returns true with the given probability (0..1). Chance(0.5f) is a coin flip.</summary>
        public bool Chance(float probability) => _random.NextDouble() < probability;

        /// <summary>Picks a random element from a list.</summary>
        public T Pick<T>(IList<T> list)
        {
            if (list == null || list.Count == 0)
                throw new ArgumentException("Cannot pick from an empty list.");
            return list[_random.Next(list.Count)];
        }

        /// <summary>Shuffles a list in place (Fisher–Yates).</summary>
        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
