using UnityEngine;

namespace Abyss.Core
{
    /// <summary>
    /// Which system a log message comes from. The category is printed as a prefix
    /// like "[Gen]" so you can type it into the Console's search box and see only
    /// messages from that system.
    /// </summary>
    public enum LogCategory
    {
        General,
        Player,
        Combat,
        Enemies,
        Rooms,
        Gen,     // floor generation
        Items,
        Run,     // run state: seed, floors, death
    }

    /// <summary>
    /// A thin wrapper around Debug.Log that adds a category prefix.
    ///
    /// WHY: once the game has 10 systems all logging at once, the Console becomes
    /// noise. A consistent "[Category]" prefix makes it filterable, and having ONE
    /// place that logs means we can later add things like "turn off Combat logs"
    /// without touching every script.
    ///
    /// Usage:  Log.Info(LogCategory.Gen, $"Placed boss room at {pos}");
    /// </summary>
    public static class Log
    {
        public static void Info(LogCategory category, string message, Object context = null)
        {
            Debug.Log($"[{category}] {message}", context);
        }

        public static void Warn(LogCategory category, string message, Object context = null)
        {
            Debug.LogWarning($"[{category}] {message}", context);
        }

        public static void Error(LogCategory category, string message, Object context = null)
        {
            Debug.LogError($"[{category}] {message}", context);
        }
    }
}
