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
    /// This configurable controller remains available as a movement testbed. The
    /// shipped run scene uses AbyssPlayer so its combat and item effects share one owner.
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
            {
                _rb.gravityScale = config.baseGravityScale;
                _airJumpsLeft = config.extraAirJumps;
            }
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
            if (config != null) _jumpBufferTimer = config.jumpBufferTime;
        }

        private void OnJumpReleased()
        {
            if (config == null || !_isJumping || _rb.linearVelocity.y <= 0f) return;
            _rb.linearVelocityY *= config.jumpCutMultiplier;
            _isJumping = false;
        }

        private void OnDashPressed()
        {
            if (config == null || _dashCooldownTimer > 0f || _dashTimer > 0f) return;
            float direction = Mathf.Abs(_input.Move.x) > 0.1f ? Mathf.Sign(_input.Move.x) : FacingDirection;
            _dashDirection = new Vector2(direction, 0f);
            _dashTimer = config.dashDuration;
            _rb.gravityScale = 0f;
            Dashed?.Invoke();
        }

        // =====================================================================
        // Physics-step logic (called from FixedUpdate)
        // =====================================================================

        private void UpdateTimers(float dt)
        {
            _coyoteTimer = IsGrounded ? config.coyoteTime : Mathf.Max(0f, _coyoteTimer - dt);
            _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);
            _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - dt);
        }

        private void HandleRun(float dt)
        {
            float target = _input.Move.x * config.maxRunSpeed;
            bool accelerating = Mathf.Abs(target) > 0.01f;
            float rate = IsGrounded ? (accelerating ? config.groundAcceleration : config.groundDeceleration) : (accelerating ? config.airAcceleration : config.airDeceleration);
            _rb.linearVelocityX = Mathf.MoveTowards(_rb.linearVelocity.x, target, rate * dt);
        }

        private void HandleJump()
        {
            if (_jumpBufferTimer <= 0f) return;
            if (_input.DownHeld && IsOnOneWayPlatform())
            {
                if (TryDropThrough()) _jumpBufferTimer = 0f;
            }
            else if (_coyoteTimer > 0f)
            {
                DoJump(); _coyoteTimer = 0f; _jumpBufferTimer = 0f;
            }
            else if (_airJumpsLeft > 0)
            {
                DoJump(); _airJumpsLeft--; _jumpBufferTimer = 0f;
            }
        }

        /// <summary>Launches the player upward to reach config.jumpHeight using the authored gravity.</summary>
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
            _rb.gravityScale = config.baseGravityScale * (_rb.linearVelocity.y < 0f ? config.fallGravityMultiplier : 1f);
            if (_rb.linearVelocity.y < -config.maxFallSpeed) _rb.linearVelocityY = -config.maxFallSpeed;
            if (_rb.linearVelocity.y < 0f) _isJumping = false;
        }

        private void HandleDash(float dt)
        {
            _rb.linearVelocity = _dashDirection * config.dashSpeed;
            _dashTimer -= dt;
            if (_dashTimer <= 0f)
            {
                _dashTimer = 0f;
                _dashCooldownTimer = config.dashCooldown;
                _rb.gravityScale = config.baseGravityScale;
                _rb.linearVelocity = new Vector2(_dashDirection.x * config.maxRunSpeed, 0f);
            }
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
