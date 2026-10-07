using System;
using System.Collections;
using Abyss.DebugTools;
using UnityEngine;

namespace Abyss.Player
{
    /// <summary>
    /// Moves the player: run, jump (variable height, coyote time, buffering),
    /// air jumps, dash, and dropping through one-way platforms.
    ///
    /// APPROACH: a Dynamic Rigidbody2D where WE set the velocity (the same approach
    /// as your MetroidVania controller). Unity handles collisions; we control how
    /// velocity changes over time, and that is what "game feel" is.
    ///
    /// FLOW (every physics step, FixedUpdate):
    ///   CheckGrounded → UpdateTimers → [Dash takes over if dashing]
    ///   → HandleRun → HandleJump → ApplyGravity → UpdateState → UpdateFacing
    ///
    /// Input arrives as EVENTS from PlayerInputReader (JumpPressed etc.). Events
    /// only RECORD intent (e.g. "jump was pressed, start the buffer timer"). The
    /// actual physics happens in FixedUpdate. Self-check: why split it this way?
    ///
    /// Your work is every "TODO(you)". Everything else is wiring you can read and learn from.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(PlayerInputReader))]
    public class PlayerMovement : MonoBehaviour
    {
        [Tooltip("All the feel numbers. Create one via Create → Abyss → Player → Movement Config.")]
        [SerializeField] private PlayerMovementConfig config;

        [Header("Ground Check")]
        [Tooltip("Layers that count as ground. Include your Ground AND OneWayPlatform layers.")]
        [SerializeField] private LayerMask groundLayers;

        [Tooltip("Just the one-way platform layer, used to find what to drop through.")]
        [SerializeField] private LayerMask oneWayPlatformLayers;

        [Tooltip("How far below the collider we look for ground.")]
        [SerializeField] private float groundCheckDistance = 0.05f;

        [Tooltip("Ground-check box width as a fraction of the collider width. <1 stops you 'standing' on walls you're touching.")]
        [Range(0.5f, 1f)] [SerializeField] private float groundCheckWidthScale = 0.9f;

        // ---------- Public read-only state (other systems & debug read these) ----------
        public MovementState State { get; private set; }
        public bool IsGrounded { get; private set; }
        public int FacingDirection { get; private set; } = 1;
        public Vector2 Velocity => _rb.linearVelocity;

        // ---------- Events: Phase 6 items hook into these (e.g. "on land, release spores") ----------
        public event Action Jumped;
        public event Action Landed;
        public event Action Dashed;

        // ---------- Components ----------
        private Rigidbody2D _rb;
        private Collider2D _collider;
        private PlayerInputReader _input;

        // ---------- Timers (seconds remaining; <= 0 means "not active") ----------
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _dashTimer;
        private float _dashCooldownTimer;

        // ---------- Other runtime state ----------
        private int _airJumpsLeft;
        private bool _isJumping;          // true from takeoff until we start falling. Used for the jump cut.
        private Vector2 _dashDirection;

        // =====================================================================
        // Unity lifecycle
        // =====================================================================

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _collider = GetComponent<Collider2D>();
            _input = GetComponent<PlayerInputReader>();

            if (config == null)
                Debug.LogError("PlayerMovement has no PlayerMovementConfig assigned!", this);
            else
                _rb.gravityScale = config.baseGravityScale;
        }

        private void OnEnable()
        {
            _input.JumpPressed += OnJumpPressed;
            _input.JumpReleased += OnJumpReleased;
            _input.DashPressed += OnDashPressed;

            DebugOverlay.Watch(this, "State", () => State.ToString());
            DebugOverlay.Watch(this, "Grounded", () => IsGrounded.ToString());
            DebugOverlay.Watch(this, "Velocity", () => _rb.linearVelocity.ToString("F2"));
            DebugOverlay.Watch(this, "Coyote", () => _coyoteTimer.ToString("F3"));
            DebugOverlay.Watch(this, "JumpBuffer", () => _jumpBufferTimer.ToString("F3"));
            DebugOverlay.Watch(this, "AirJumps", () => _airJumpsLeft.ToString());
            DebugOverlay.Watch(this, "DashCD", () => _dashCooldownTimer.ToString("F2"));
        }

        private void OnDisable()
        {
            _input.JumpPressed -= OnJumpPressed;
            _input.JumpReleased -= OnJumpReleased;
            _input.DashPressed -= OnDashPressed;

            DebugOverlay.Unwatch(this);
        }

        private void FixedUpdate()
        {
            if (config == null) return;
            float dt = Time.fixedDeltaTime;

            bool wasGrounded = IsGrounded;
            IsGrounded = CheckGrounded();
            if (IsGrounded && !wasGrounded) OnLanded();

            UpdateTimers(dt);

            if (_dashTimer > 0f)
            {
                // While dashing, the dash controls velocity completely.
                HandleDash(dt);
            }
            else
            {
                HandleRun(dt);
                HandleJump();
                ApplyGravity();
            }

            UpdateState();
            UpdateFacing();
        }

        // =====================================================================
        // Input event handlers: these only RECORD intent, they don't move anything.
        // =====================================================================

        private void OnJumpPressed()
        {
            // TODO(you): JUMP BUFFERING, part 1 of 2.
            // Don't jump here! Just remember that the player WANTS to jump by
            // starting the buffer timer. HandleJump() (in FixedUpdate) will use it.
            //
            // Hint: one line. Which config value is the buffer window?
        }

        private void OnJumpReleased()
        {
            // TODO(you): VARIABLE JUMP HEIGHT (the "jump cut").
            // If we're still rising from a jump (_isJumping and velocity.y > 0),
            // multiply the upward velocity by config.jumpCutMultiplier, then set
            // _isJumping = false so it can only happen once per jump.
            //
            // Result: tap = short hop, hold = full jump. Try it with 0.5 and with 0.2.
        }

        private void OnDashPressed()
        {
            // TODO(you), bonus (do this one last): start a dash.
            // Only allowed when the cooldown is over and we're not already dashing.
            //  • _dashDirection: use input direction x if there is one, otherwise
            //    FacingDirection. Keep it horizontal for now: new Vector2(dir, 0).
            //  • _dashTimer = config.dashDuration
            //  • _rb.gravityScale = 0 so the dash goes in a straight line
            //  • fire the Dashed event: Dashed?.Invoke();
        }

        // =====================================================================
        // Physics-step logic (called from FixedUpdate)
        // =====================================================================

        private void UpdateTimers(float dt)
        {
            // TODO(you): COYOTE TIME.
            // If grounded, keep the coyote timer "full" (= config.coyoteTime).
            // If NOT grounded, count it down by dt.
            // That way, for coyoteTime seconds after walking off a ledge, the
            // timer is still > 0 and HandleJump will allow a normal jump.
            //
            // Self-check question: why can't this just be a bool "wasGroundedRecently"?

            // TODO(you): JUMP BUFFERING, part 2a: count _jumpBufferTimer down by dt.

            // TODO(you): count _dashCooldownTimer down by dt.
        }

        private void HandleRun(float dt)
        {
            // TODO(you): ACCELERATION / DECELERATION.
            // Right now there's no horizontal movement at all. Steps:
            //   1. targetSpeed = _input.Move.x * config.maxRunSpeed
            //   2. Choose a rate:
            //        - accelerating (|targetSpeed| > 0.01) or stopping?
            //        - on the ground or in the air?
            //      That's 4 combinations, matching the 4 run values in the config.
            //   3. Move the current x velocity TOWARDS the target by at most rate * dt:
            //        _rb.linearVelocityX = Mathf.MoveTowards(current, target, rate * dt);
            //
            // Compare with your old MetroidVania code: velocity = input * speed
            // (instant). Why does accelerating feel better? (Try very high values
            // to get the old feel back.)
        }

        private void HandleJump()
        {
            // TODO(you): JUMP BUFFERING, part 2b, plus COYOTE TIME and AIR JUMPS.
            //
            // The rule: "if the player wanted to jump recently (_jumpBufferTimer > 0)
            // AND is allowed to jump now, jump."
            //
            //   if buffer > 0:
            //       if DownHeld and we're standing on a one-way platform:
            //           TryDropThrough() instead of jumping, and clear the buffer
            //       else if coyote > 0          -> ground jump: DoJump(), then
            //                                      set BOTH timers to 0 (why both?)
            //       else if _airJumpsLeft > 0   -> air jump: DoJump(), _airJumpsLeft--,
            //                                      clear the buffer
            //
            // Bug to watch for: if you forget to zero the coyote timer on a ground
            // jump, pressing jump twice quickly gives a free second jump while the
            // timer is still running. Try it and see!
        }

        /// <summary>Launches the player upward to reach config.jumpHeight. Already wired, but it needs your MovementMath TODO.</summary>
        private void DoJump()
        {
            float gravity = Mathf.Abs(Physics2D.gravity.y) * config.baseGravityScale;
            float jumpVelocity = MovementMath.JumpVelocityForHeight(config.jumpHeight, gravity);

            _rb.gravityScale = config.baseGravityScale; // reset any fall multiplier so the height stays correct
            _rb.linearVelocityY = jumpVelocity;
            _isJumping = true;
            Jumped?.Invoke();
        }

        private void ApplyGravity()
        {
            // TODO(you): FASTER FALLING + TERMINAL VELOCITY.
            //  • Falling (velocity.y < 0): gravityScale = base * fallGravityMultiplier.
            //    Otherwise: gravityScale = base.
            //  • Never fall faster than config.maxFallSpeed. Clamp velocity.y so
            //    it's >= -maxFallSpeed.
            //  • Once we're falling, we're no longer "jumping": set _isJumping = false.
            //
            // Feel test: set fallGravityMultiplier to 1 and then to 2.5. Notice the difference?
        }

        private void HandleDash(float dt)
        {
            // TODO(you), bonus: while dashing:
            //  • hold velocity at _dashDirection * config.dashSpeed
            //  • count _dashTimer down by dt
            //  • when it reaches 0: restore gravity (config.baseGravityScale),
            //    start the cooldown (_dashCooldownTimer = config.dashCooldown),
            //    and cap the leftover speed so you don't fly off. For example,
            //    set velocity.x to _dashDirection.x * config.maxRunSpeed.
        }

        private void OnLanded()
        {
            _airJumpsLeft = config.extraAirJumps;
            _isJumping = false;
            Landed?.Invoke();
        }

        private void UpdateState()
        {
            if (_dashTimer > 0f) State = MovementState.Dashing;
            else if (IsGrounded) State = MovementState.Grounded;
            else if (_rb.linearVelocity.y > 0.01f) State = MovementState.Rising;
            else State = MovementState.Falling;
        }

        private void UpdateFacing()
        {
            float x = _input.Move.x;
            if (Mathf.Abs(x) < 0.01f || _dashTimer > 0f) return;

            int newFacing = x > 0 ? 1 : -1;
            if (newFacing == FacingDirection) return;

            FacingDirection = newFacing;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * FacingDirection;
            transform.localScale = scale;
        }

        // =====================================================================
        // Ground check & one-way platforms (written for you; read through them)
        // =====================================================================

        private bool CheckGrounded()
        {
            // If we're moving upward, we're not grounded. This also stops one-way
            // platforms from "catching" us as we jump up through them.
            if (_rb.linearVelocity.y > 0.01f) return false;

            return CastBelow(groundLayers).collider != null;
        }

        /// <summary>Box-casts a thin box just under the collider's feet.</summary>
        private RaycastHit2D CastBelow(LayerMask mask)
        {
            Bounds b = _collider.bounds;
            Vector2 origin = new Vector2(b.center.x, b.min.y);
            Vector2 size = new Vector2(b.size.x * groundCheckWidthScale, 0.02f);
            return Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundCheckDistance, mask);
        }

        /// <summary>Starts dropping through the one-way platform under us, if there is one. Returns true if it did.</summary>
        private bool TryDropThrough()
        {
            Collider2D platform = CastBelow(oneWayPlatformLayers).collider;
            if (platform == null) return false;

            StartCoroutine(IgnorePlatformFor(platform, config.dropThroughDuration));
            return true;
        }

        /// <summary>True if we're grounded on a one-way platform. Use this in HandleJump.</summary>
        private bool IsOnOneWayPlatform() => IsGrounded && CastBelow(oneWayPlatformLayers).collider != null;

        private IEnumerator IgnorePlatformFor(Collider2D platform, float seconds)
        {
            Physics2D.IgnoreCollision(_collider, platform, true);
            yield return new WaitForSeconds(seconds);
            if (platform != null) Physics2D.IgnoreCollision(_collider, platform, false);
        }

        // =====================================================================
        // Gizmos: see the ground check in the Scene view (select the player)
        // =====================================================================

        private void OnDrawGizmosSelected()
        {
            var col = _collider != null ? _collider : GetComponent<Collider2D>();
            if (col == null) return;

            Bounds b = col.bounds;
            Vector3 center = new Vector3(b.center.x, b.min.y - groundCheckDistance * 0.5f, 0f);
            Vector3 size = new Vector3(b.size.x * groundCheckWidthScale, groundCheckDistance + 0.02f, 0f);

            Gizmos.color = Application.isPlaying && IsGrounded ? Color.green : Color.red;
            Gizmos.DrawWireCube(center, size);
        }
    }
}
