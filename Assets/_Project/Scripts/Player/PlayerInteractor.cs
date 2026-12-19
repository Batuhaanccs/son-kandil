using SonKandil.Input;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Finds the interactable under the crosshair and drives it: a short press = Interact,
    /// holding = CompleteHold after the object's hold time. Publishes the prompt only when it changes.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private Transform viewPoint;
        [SerializeField] private InteractionPromptEventChannel promptChannel;
        [SerializeField, Min(0.1f)] private float range = 3f;
        [SerializeField] private LayerMask mask = ~0;
        [Tooltip("Presses shorter than this count as a tap when released.")]
        [SerializeField, Min(0.05f)] private float tapMaxDuration = 0.3f;
        [Tooltip("While carrying, the Interact key only sets the object down.")]
        [SerializeField] private PlayerCarry carry;

        private IInteractable _current;
        private float _heldTime;
        private bool _holdConsumed;
        private bool _wasHeld;
        private bool _repeating;
        private InteractionPrompt _lastPrompt = InteractionPrompt.Hidden;

        private void OnDisable()
        {
            _current = null;
            Publish(InteractionPrompt.Hidden);
        }

        private void Update()
        {
            bool carrying = carry != null && carry.IsCarrying;
            IInteractable target = carrying ? null : FindTarget();
            if (target != _current)
            {
                _current = target;
                _heldTime = 0f;
                _holdConsumed = true; // a hold that started on something else does not carry over
            }

            bool held = input.InteractHeld;
            if (held && !_wasHeld) { _heldTime = 0f; _holdConsumed = false; _repeating = false; }
            if (carrying)
            {
                // This press is spent on setting the object down; nothing else happens until E is released.
                if (held && !_wasHeld) { carry.Drop(); _holdConsumed = true; }
                _wasHeld = held;
                Publish(InteractionPrompt.Hidden);
                return;
            }

            if (_current != null && _current.CanInteract)
            {
                if (held && !_wasHeld && _current.HoldDuration <= 0f)
                {
                    // Nothing to hold for: act on the press itself, not on release, so it feels instant.
                    _current.Interact();
                    _holdConsumed = true;
                }
                else if (held && !_holdConsumed)
                {
                    _heldTime += Time.deltaTime;
                    if (_current.HoldDuration > 0f && _heldTime >= _current.HoldDuration)
                    {
                        _current.CompleteHold();
                        if (_current != null && _current.RepeatHold) { _heldTime = 0f; _repeating = true; } // next step
                        else _holdConsumed = true;
                    }
                }
                else if (!held && _wasHeld && !_holdConsumed && _heldTime <= tapMaxDuration)
                {
                    _current.Interact();
                }
            }
            if (!held) _holdConsumed = false;
            _wasHeld = held;

            bool showHold = held && !_holdConsumed && _current != null && _current.HoldDuration > 0f && (_heldTime > tapMaxDuration || _repeating);
            InteractionPrompt prompt = _current != null && _current.CanInteract
                ? new InteractionPrompt(true, _current.Prompt, showHold ? Mathf.Clamp01(_heldTime / _current.HoldDuration) : 0f)
                : InteractionPrompt.Hidden;
            Publish(prompt);
        }

        private IInteractable FindTarget()
        {
            if (viewPoint == null) return null;
            if (!Physics.Raycast(viewPoint.position, viewPoint.forward, out RaycastHit hit, range, mask, QueryTriggerInteraction.Collide))
                return null;
            return hit.collider.GetComponentInParent<IInteractable>();
        }

        private void Publish(in InteractionPrompt prompt)
        {
            if (prompt.SameAs(_lastPrompt)) return;
            _lastPrompt = prompt;
            if (promptChannel != null) promptChannel.Raise(prompt);
        }
    }
}
