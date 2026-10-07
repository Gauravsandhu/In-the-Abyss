using UnityEngine;

namespace Abyss.Player
{
    /// <summary>
    /// Every number that controls how movement FEELS lives here, in a ScriptableObject.
    ///
    /// WHY a ScriptableObject and not fields on PlayerMovement?
    ///  1. You can tweak these in Play mode and the changes stick after you stop
    ///     playing. (Changes to a component's fields are lost when Play mode ends.)
    ///  2. You can keep several "feel presets" (e.g. Movement_Floaty,
    ///     Movement_Tight) and swap them to compare.
    ///  3. In Phase 2 the stat system and items will modify some of these values
    ///     (MoveSpeed, JumpHeight, ExtraJumps), so they need ONE clear home.
    ///
    /// Create one with: right-click in Project → Create → Abyss → Player → Movement Config.
    /// Put it in Assets/_Project/Data/Player/.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "Abyss/Player/Movement Config")]
    public class PlayerMovementConfig : ScriptableObject
    {
        [Header("Run")]
        [Tooltip("Top horizontal speed in units/second. 1 unit = 1 tile.")]
        public float maxRunSpeed = 8f;

        [Tooltip("How fast you reach top speed on the ground (units/s²). Higher feels snappier.")]
        public float groundAcceleration = 80f;

        [Tooltip("How fast you stop on the ground when you let go. Higher means less sliding.")]
        public float groundDeceleration = 90f;

        [Tooltip("Acceleration while in the air. Usually lower than on the ground, so air control feels weightier.")]
        public float airAcceleration = 50f;

        [Tooltip("Deceleration while in the air when there's no input. Low values keep your momentum.")]
        public float airDeceleration = 40f;

        [Header("Jump")]
        [Tooltip("Peak height of a full jump, in units (tiles). We work out the velocity from this, so you think in tiles, not forces.")]
        public float jumpHeight = 3.5f;

        [Tooltip("Extra jumps allowed in the air. 0 = no double jump. Items like Larval Wings will raise this.")]
        public int extraAirJumps = 0;

        [Tooltip("When jump is released early while rising, upward velocity is multiplied by this. 0.5 = cut it in half. This gives variable jump height.")]
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.5f;

        [Header("Gravity")]
        [Tooltip("Rigidbody2D gravity scale while rising and on the ground.")]
        public float baseGravityScale = 3f;

        [Tooltip("Gravity is multiplied by this while falling. >1 makes falls faster than rises, which feels much less floaty.")]
        public float fallGravityMultiplier = 1.7f;

        [Tooltip("Terminal velocity. You never fall faster than this (units/s).")]
        public float maxFallSpeed = 20f;

        [Header("Forgiveness (Celeste-style)")]
        [Tooltip("Seconds after walking off a ledge where you can STILL jump. ~0.08–0.12 feels right.")]
        public float coyoteTime = 0.1f;

        [Tooltip("Seconds a jump press is REMEMBERED before landing. If you land within this window, you jump instantly.")]
        public float jumpBufferTime = 0.12f;

        [Header("Dash")]
        public float dashSpeed = 20f;

        [Tooltip("How long a dash lasts, in seconds.")]
        public float dashDuration = 0.15f;

        [Tooltip("Seconds after a dash ends before you can dash again.")]
        public float dashCooldown = 0.4f;

        [Header("Drop-through platforms")]
        [Tooltip("How long collision with a one-way platform is ignored after pressing Down+Jump.")]
        public float dropThroughDuration = 0.25f;
    }
}
