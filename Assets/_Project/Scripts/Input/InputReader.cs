using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SonKandil.Input
{
    /// <summary>
    /// The single bridge between the Input System and gameplay. Gameplay code reads values
    /// (Move, Look) or subscribes to C# events (JumpPressed, ...) and never touches devices or
    /// action names directly, so bindings can change without touching gameplay code.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Input/Input Reader", fileName = "InputReader")]
    public sealed class InputReader : ScriptableObject, SonKandilControls.IPlayerActions
    {
        public event Action JumpPressed;
        public event Action JumpReleased;
        public event Action AttackPressed;
        public event Action AttackReleased;
        public event Action AltFirePressed;
        public event Action AltFireReleased;
        public event Action ReloadPressed;
        public event Action InteractPressed;
        public event Action ThrowPressed;
        public event Action ShovePressed;
        public event Action SprintPressed;
        public event Action PausePressed;
        public event Action DebugTogglePressed;
        /// <summary>Zero-based weapon slot selected with the number keys.</summary>
        public event Action<int> WeaponSlotPressed;
        /// <summary>+1 for next weapon, -1 for previous.</summary>
        public event Action<int> WeaponCyclePressed;

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        /// <summary>True when Look came from a pointer (per-frame delta) rather than a stick (rate).</summary>
        public bool LookIsDelta { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool CrouchHeld { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool AltFireHeld { get; private set; }
        public bool InteractHeld { get; private set; }

        private SonKandilControls _controls;
        private InputAction _volley, _autoFire, _survey, _flare, _slot4, _slot5;
        public event Action AutoFirePressed;
        public bool SurveyHeld => _survey != null && _survey.IsPressed();
        public bool Surveying { get; set; }
        public event Action VolleyPressed;
        public event Action FlarePressed;

        private void OnEnable()
        {
            if (_controls != null) return;
            _controls = new SonKandilControls();
            _controls.Player.SetCallbacks(this);
            _volley = new InputAction("Volley", InputActionType.Button, "<Keyboard>/q");
            _volley.AddBinding("<Gamepad>/rightStickPress");
            _volley.performed += _ => VolleyPressed?.Invoke();
            _autoFire = new InputAction("Gunners", InputActionType.Button, "<Keyboard>/t");
            _autoFire.AddBinding("<Gamepad>/dpad/up");
            _autoFire.performed += _ => AutoFirePressed?.Invoke();
            _survey = new InputAction("Survey", InputActionType.Button, "<Keyboard>/tab");
            _survey.AddBinding("<Gamepad>/select");
            _flare = new InputAction("KandilFlare", InputActionType.Button, "<Keyboard>/v");
            _flare.AddBinding("<Gamepad>/leftShoulder");
            _flare.performed += _ => FlarePressed?.Invoke();
            _slot4 = new InputAction("Weapon4", InputActionType.Button, "<Keyboard>/4");
            _slot4.performed += _ => WeaponSlotPressed?.Invoke(3);
            _slot5 = new InputAction("Weapon5", InputActionType.Button, "<Keyboard>/5");
            _slot5.performed += _ => WeaponSlotPressed?.Invoke(4);
        }

        private void OnDisable()
        {
            _controls?.Disable();
            DisableOrders();
        }

        /// <summary>Gameplay: every player action is live.</summary>
        public void EnableGameplay()
        {
            OnEnable();
            _controls.Player.Enable();
            _volley.Enable();
            _autoFire.Enable();
            _survey.Enable();
            _flare.Enable();
            _slot4.Enable();
            _slot5.Enable();
        }

        /// <summary>Menus: gameplay actions are off, only Pause stays live so Escape can close the menu.</summary>
        public void EnableMenuOnly()
        {
            OnEnable();
            _controls.Player.Disable();
            DisableOrders();
            ResetHeldState();
            _controls.Player.Pause.Enable();
        }

        public void DisableAll()
        {
            _controls?.Disable();
            DisableOrders();
            ResetHeldState();
        }

        private void DisableOrders()
        {
            Surveying = false;
            _volley?.Disable();
            _autoFire?.Disable();
            _survey?.Disable();
            _flare?.Disable();
            _slot4?.Disable();
            _slot5?.Disable();
        }

        private void OnDestroy()
        {
            _volley?.Dispose();
            _autoFire?.Dispose();
            _survey?.Dispose();
            _flare?.Dispose();
            _slot4?.Dispose();
            _slot5?.Dispose();
        }

        private void ResetHeldState()
        {
            Move = Vector2.zero;
            Look = Vector2.zero;
            SprintHeld = CrouchHeld = JumpHeld = AttackHeld = AltFireHeld = InteractHeld = false;
        }

        // ---- IPlayerActions --------------------------------------------------------------

        public void OnMove(InputAction.CallbackContext context) => Move = context.ReadValue<Vector2>();

        public void OnLook(InputAction.CallbackContext context)
        {
            Look = context.ReadValue<Vector2>();
            LookIsDelta = context.control?.device is Pointer;
        }

        public void OnSprint(InputAction.CallbackContext context)
        {
            SprintHeld = context.ReadValueAsButton();
            if (context.performed) SprintPressed?.Invoke();
        }

        public void OnCrouch(InputAction.CallbackContext context) => CrouchHeld = context.ReadValueAsButton();

        public void OnJump(InputAction.CallbackContext context)
        {
            if (context.started) { JumpHeld = true; JumpPressed?.Invoke(); }
            else if (context.canceled) { JumpHeld = false; JumpReleased?.Invoke(); }
        }

        public void OnAttack(InputAction.CallbackContext context)
        {
            if (context.started) { AttackHeld = true; AttackPressed?.Invoke(); }
            else if (context.canceled) { AttackHeld = false; AttackReleased?.Invoke(); }
        }

        public void OnAltFire(InputAction.CallbackContext context)
        {
            if (context.started) { AltFireHeld = true; AltFirePressed?.Invoke(); }
            else if (context.canceled) { AltFireHeld = false; AltFireReleased?.Invoke(); }
        }

        public void OnInteract(InputAction.CallbackContext context)
        {
            if (context.performed) { InteractHeld = true; InteractPressed?.Invoke(); }
            else if (context.canceled) InteractHeld = false;
        }
        public void OnReload(InputAction.CallbackContext context) { if (context.performed) ReloadPressed?.Invoke(); }
        public void OnThrow(InputAction.CallbackContext context) { if (context.performed) ThrowPressed?.Invoke(); }
        public void OnShove(InputAction.CallbackContext context) { if (context.performed) ShovePressed?.Invoke(); }
        public void OnPause(InputAction.CallbackContext context) { if (context.performed) PausePressed?.Invoke(); }
        public void OnToggleDebug(InputAction.CallbackContext context) { if (context.performed) DebugTogglePressed?.Invoke(); }
        public void OnPrevious(InputAction.CallbackContext context) { if (context.performed) WeaponCyclePressed?.Invoke(-1); }
        public void OnNext(InputAction.CallbackContext context) { if (context.performed) WeaponCyclePressed?.Invoke(1); }
        public void OnWeapon1(InputAction.CallbackContext context) { if (context.performed) WeaponSlotPressed?.Invoke(0); }
        public void OnWeapon2(InputAction.CallbackContext context) { if (context.performed) WeaponSlotPressed?.Invoke(1); }
        public void OnWeapon3(InputAction.CallbackContext context) { if (context.performed) WeaponSlotPressed?.Invoke(2); }
    }
}
