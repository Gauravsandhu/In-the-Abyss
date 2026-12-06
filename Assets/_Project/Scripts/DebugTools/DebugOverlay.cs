using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.DebugTools
{
    /// <summary>
    /// An on-screen debug panel, toggled with F1. It shows FPS plus any values
    /// other scripts "watch".
    ///
    /// HOW TO USE FROM ANY SCRIPT:
    ///     void OnEnable()  => DebugOverlay.Watch(this, "Velocity", () => _rb.linearVelocity.ToString("F2"));
    ///     void OnDisable() => DebugOverlay.Unwatch(this);
    ///
    /// The overlay calls your lambda every frame to get the current text. Your
    /// script doesn't need to know the overlay exists beyond those two lines.
    /// That's a tiny example of the OBSERVER idea: the overlay *pulls* values
    /// instead of every script *pushing* to the screen.
    ///
    /// The overlay creates itself automatically when you press Play (see
    /// AutoCreate below), so you never need to add it to a scene.
    ///
    /// The folder is called "DebugTools", not "Debug", so the namespace doesn't
    /// clash with UnityEngine.Debug.
    /// </summary>
    public class DebugOverlay : MonoBehaviour
    {
        private class WatchEntry
        {
            public object Owner;
            public string Label;
            public Func<string> Getter;
        }

        private static readonly List<WatchEntry> Entries = new();

        [Tooltip("Show the overlay as soon as Play starts.")]
        [SerializeField] private bool visibleOnStart = true;

        private bool _visible;
        private float _smoothedDeltaTime;
        private GUIStyle _style;
        private readonly StringBuilder _sb = new();

        // ---------- Public API ----------

        /// <summary>Show a live value on the overlay. Owner is usually 'this'.</summary>
        public static void Watch(object owner, string label, Func<string> getter)
        {
            Entries.Add(new WatchEntry { Owner = owner, Label = label, Getter = getter });
        }

        /// <summary>Remove every value watched by this owner. Call it in OnDisable/OnDestroy.</summary>
        public static void Unwatch(object owner)
        {
            Entries.RemoveAll(e => e.Owner == owner);
        }

        // ---------- Setup ----------

        // Runs automatically after the first scene loads, in Play mode and in builds.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<AbyssGame>() is { SpawnAreaOnly: true }) return;
            if (FindAnyObjectByType<DebugOverlay>() != null) return;
            var go = new GameObject("[DebugOverlay]");
            go.AddComponent<DebugOverlay>();
            DontDestroyOnLoad(go);
        }

        // With "Enter Play Mode Options" (domain reload off), static lists survive
        // between Play sessions. Clear them so old entries don't pile up.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Entries.Clear();

        private void Awake()
        {
            _visible = visibleOnStart;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
                _visible = !_visible;

            // Smooth the frame time so the FPS number doesn't flicker unreadably.
            _smoothedDeltaTime += (Time.unscaledDeltaTime - _smoothedDeltaTime) * 0.1f;
        }

        private void OnGUI()
        {
            if (!_visible) return;

            _style ??= new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 14,
                richText = true,
                padding = new RectOffset(8, 8, 6, 6),
            };

            _sb.Clear();
            float fps = _smoothedDeltaTime > 0f ? 1f / _smoothedDeltaTime : 0f;
            _sb.AppendLine($"<b>DEBUG</b> (F1)   FPS: {fps:0}");

            foreach (var e in Entries)
            {
                string value;
                try { value = e.Getter(); }
                catch (Exception ex) { value = $"<color=red>{ex.GetType().Name}</color>"; }
                _sb.AppendLine($"{e.Label}: {value}");
            }

            var content = new GUIContent(_sb.ToString());
            Vector2 size = _style.CalcSize(content);
            GUI.Box(new Rect(10, 10, Mathf.Max(220, size.x), size.y), content, _style);
        }
    }
}
