using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.Player
{
    /// <summary>
    /// Turns raw Input System actions into simple values and events that gameplay
    /// code can use.
    ///
    /// WHY a separate component? (You already did this in MetroidVania. Good instinct!)
    ///  • PlayerMovement doesn't care whether input came from a keyboard, a gamepad,
    ///    or (later) a replay or an AI. It only reads Move / JumpHeld and listens to
    ///    events.
    ///  • Rebinding keys or adding a gamepad never touches movement code.
    ///
    /// SETUP: drag actions from Assets/InputSystem_Actions into the fields below
    /// (Player/Move, Player/Jump, and a "Dash" action you add yourself).
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [Tooltip("Vector2 action, e.g. Player/Move (WASD / left stick).")]
        [SerializeField] private InputActionReference moveAction;

        [Tooltip("Button action, e.g. Player/Jump.")]
        [SerializeField] private InputActionReference jumpAction;

        [Tooltip("Button action for dashing. Add a 'Dash' action in InputSystem_Actions (e.g. Left Shift / gamepad right shoulder).")]
        [SerializeField] private InputActionReference dashAction;

        /// <summary>Current movement input. x: -1 (left) to 1 (right), y: -1 (down) to 1 (up).</summary>
        public Vector2 Move { get; private set; }

        /// <summary>True while the jump button is held down.</summary>
        public bool JumpHeld { get; private set; }

        /// <summary>True while Down is held, used for dropping through platforms.</summary>
        public bool DownHeld => Move.y < -0.5f;

        // Events fire ONCE at the moment a button changes. Movement uses these for
        // "the instant you pressed jump", which is what buffering needs.
        public event Action JumpPressed;
        public event Action JumpReleased;
        public event Action DashPressed;

        private void OnEnable()
        {
            Enable(moveAction);
            Enable(jumpAction);
            Enable(dashAction);

            if (jumpAction != null)
            {
                jumpAction.action.performed += OnJumpPerformed;
                jumpAction.action.canceled += OnJumpCanceled;
            }
            if (dashAction != null)
                dashAction.action.performed += OnDashPerformed;
        }

        private void OnDisable()
        {
            if (jumpAction != null)
            {
                jumpAction.action.performed -= OnJumpPerformed;
                jumpAction.action.canceled -= OnJumpCanceled;
            }
            if (dashAction != null)
                dashAction.action.performed -= OnDashPerformed;
        }

        private void Update()
        {
            // Polling every frame is fine for continuous values like a stick direction.
            Move = moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
        }

        private void OnJumpPerformed(InputAction.CallbackContext _)
        {
            JumpHeld = true;
            JumpPressed?.Invoke();
        }

        private void OnJumpCanceled(InputAction.CallbackContext _)
        {
            JumpHeld = false;
            JumpReleased?.Invoke();
        }

        private void OnDashPerformed(InputAction.CallbackContext _) => DashPressed?.Invoke();

        private static void Enable(InputActionReference reference)
        {
            if (reference != null) reference.action.Enable();
        }
    }
}
