using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CombatPrototype.Player
{
    public class PlayerInputHandler : MonoBehaviour
    {
        [SerializeField] private float gamepadLookSpeed = 1500f;

        private InputAction move;
        private InputAction lookMouse;
        private InputAction lookStick;
        private InputAction jump;
        private InputAction sprint;
        private InputAction attack;
        private InputAction dodge;
        private InputAction restart;
        private InputAction[] gameplayActions;

        public Vector2 Move => move.ReadValue<Vector2>();
        public Vector2 Look => lookMouse.ReadValue<Vector2>() + lookStick.ReadValue<Vector2>() * (gamepadLookSpeed * Time.deltaTime);
        public bool SprintHeld => sprint.IsPressed();

        public event Action JumpPressed;
        public event Action AttackPressed;
        public event Action DodgePressed;
        public event Action RestartPressed;

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            lookMouse = new InputAction("LookMouse", InputActionType.Value, "<Mouse>/delta");
            lookStick = new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");

            jump = CreateButton("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            sprint = CreateButton("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            attack = CreateButton("Attack", "<Mouse>/leftButton", "<Gamepad>/buttonWest");
            dodge = CreateButton("Dodge", "<Mouse>/rightButton", "<Keyboard>/leftCtrl", "<Gamepad>/buttonEast");
            restart = CreateButton("Restart", "<Keyboard>/r", "<Gamepad>/start");

            gameplayActions = new[] { move, lookMouse, lookStick, jump, sprint, attack, dodge };

            jump.performed += _ => JumpPressed?.Invoke();
            attack.performed += _ => AttackPressed?.Invoke();
            dodge.performed += _ => DodgePressed?.Invoke();
            restart.performed += _ => RestartPressed?.Invoke();
        }

        private void OnEnable()
        {
            SetGameplayEnabled(true);
            restart.Enable();
        }

        private void OnDisable()
        {
            SetGameplayEnabled(false);
            restart.Disable();
        }

        private void OnDestroy()
        {
            foreach (InputAction action in gameplayActions)
            {
                action.Dispose();
            }

            restart.Dispose();
        }

        public void SetGameplayEnabled(bool enabled)
        {
            foreach (InputAction action in gameplayActions)
            {
                if (enabled)
                {
                    action.Enable();
                }
                else
                {
                    action.Disable();
                }
            }
        }

        private static InputAction CreateButton(string name, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (string binding in bindings)
            {
                action.AddBinding(binding);
            }

            return action;
        }
    }
}
