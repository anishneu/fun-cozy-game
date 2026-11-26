using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyGame.Core
{
    /// <summary>
    /// Code-defined input actions (keyboard + mouse, and gamepad), shared by every scene.
    /// Defining them in code means no asset wiring is needed.
    ///
    ///   Move       WASD / arrows / left stick
    ///   Look       mouse delta        LookStick  right stick
    ///   Interact   E / gamepad Y      Attack     LMB / gamepad X
    ///   Secondary  RMB / RB           Skill3     Q / LB
    ///   Skill4     F / gamepad B      UseItem    Space / gamepad A
    ///   Cancel     Esc / Start        Emote1-3   1 2 3 / d-pad
    /// </summary>
    public static class GameInput
    {
        static InputAction _move, _look, _lookStick, _interact, _attack, _secondary, _skill3, _skill4,
            _useItem, _cancel, _emote1, _emote2, _emote3, _sprint;
        static InputAction[] _all;

        /// <summary>Menus increment this while open so gameplay ignores input.</summary>
        public static int GameplayBlockers;

        public static InputAction Move { get { EnsureCreated(); return _move; } }
        public static InputAction Look { get { EnsureCreated(); return _look; } }
        public static InputAction LookStick { get { EnsureCreated(); return _lookStick; } }
        public static InputAction Interact { get { EnsureCreated(); return _interact; } }
        public static InputAction Attack { get { EnsureCreated(); return _attack; } }
        public static InputAction Secondary { get { EnsureCreated(); return _secondary; } }
        public static InputAction Skill3 { get { EnsureCreated(); return _skill3; } }
        public static InputAction Skill4 { get { EnsureCreated(); return _skill4; } }
        public static InputAction UseItem { get { EnsureCreated(); return _useItem; } }
        public static InputAction Cancel { get { EnsureCreated(); return _cancel; } }
        public static InputAction Emote1 { get { EnsureCreated(); return _emote1; } }
        public static InputAction Emote2 { get { EnsureCreated(); return _emote2; } }
        public static InputAction Emote3 { get { EnsureCreated(); return _emote3; } }
        public static InputAction Sprint { get { EnsureCreated(); return _sprint; } }

        /// <summary>True when no menu is open and the player is not typing in a text field.</summary>
        public static bool GameplayAllowed => GameplayBlockers <= 0 && !IsTyping;

        public static bool IsTyping
        {
            get
            {
                if (GUIUtility.keyboardControl != 0) return true;
                var es = EventSystem.current;
                if (es == null || es.currentSelectedGameObject == null) return false;
                var field = es.currentSelectedGameObject.GetComponent<InputField>();
                return field != null && field.isFocused;
            }
        }

        public static Vector2 MoveValue => GameplayAllowed ? Move.ReadValue<Vector2>() : Vector2.zero;

        public static bool Pressed(InputAction action) => GameplayAllowed && action.WasPressedThisFrame();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            if (_all != null)
                foreach (var a in _all) { a.Disable(); a.Dispose(); }
            _all = null;
            GameplayBlockers = 0;
        }

        public static void EnsureCreated()
        {
            if (_all != null) return;

            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");

            _look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
            _lookStick = new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick", expectedControlType: "Vector2");

            _interact = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonNorth");
            _attack = Button("Attack", "<Mouse>/leftButton", "<Gamepad>/buttonWest");
            _secondary = Button("Secondary", "<Mouse>/rightButton", "<Gamepad>/rightShoulder");
            _skill3 = Button("Skill3", "<Keyboard>/q", "<Gamepad>/leftShoulder");
            _skill4 = Button("Skill4", "<Keyboard>/f", "<Gamepad>/buttonEast");
            _useItem = Button("UseItem", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            _cancel = Button("Cancel", "<Keyboard>/escape", "<Gamepad>/start");
            _emote1 = Button("Emote1", "<Keyboard>/1", "<Gamepad>/dpad/up");
            _emote2 = Button("Emote2", "<Keyboard>/2", "<Gamepad>/dpad/right");
            _emote3 = Button("Emote3", "<Keyboard>/3", "<Gamepad>/dpad/down");
            _sprint = Button("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");

            _all = new[]
            {
                _move, _look, _lookStick, _interact, _attack, _secondary, _skill3, _skill4,
                _useItem, _cancel, _emote1, _emote2, _emote3, _sprint
            };
            foreach (var a in _all) a.Enable();
        }

        static InputAction Button(string name, params string[] bindings)
        {
            var a = new InputAction(name, InputActionType.Button);
            foreach (var b in bindings) a.AddBinding(b);
            return a;
        }
    }
}
