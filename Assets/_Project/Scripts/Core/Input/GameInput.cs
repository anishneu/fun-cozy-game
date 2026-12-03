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
    ///   Interact   E / gamepad Y      Attack     1 / gamepad X
    ///   Secondary  2 / RB             Skill3     3 / LB
    ///   Skill4     4 / gamepad B      UseItem    Space / gamepad A (dodge in the dojo)
    ///   Cancel     Esc / Start        Emote1-3   1 2 3 / d-pad
    /// </summary>
    public static class GameInput
    {
        static InputAction _move, _look, _lookStick, _interact, _attack, _secondary, _skill3, _skill4,
            _useItem, _cancel, _emote1, _emote2, _emote3, _sprint, _ultimate;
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
        /// <summary>Dodge in Ninja vs Samurai (the same button as UseItem: Space / gamepad A).</summary>
        public static InputAction Dodge => UseItem;
        public static InputAction UseItem { get { EnsureCreated(); return _useItem; } }
        public static InputAction Cancel { get { EnsureCreated(); return _cancel; } }
        public static InputAction Emote1 { get { EnsureCreated(); return _emote1; } }
        public static InputAction Emote2 { get { EnsureCreated(); return _emote2; } }
        public static InputAction Emote3 { get { EnsureCreated(); return _emote3; } }
        public static InputAction Sprint { get { EnsureCreated(); return _sprint; } }
        /// <summary>The Ninja vs Samurai ultimate (R / right trigger).</summary>
        public static InputAction Ultimate { get { EnsureCreated(); return _ultimate; } }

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
            // mini-game skills on the number row (the lobby's emotes also use 1-3; the two never run together)
            _attack = Button("Attack", "<Keyboard>/1", "<Gamepad>/buttonWest");
            _secondary = Button("Secondary", "<Keyboard>/2", "<Gamepad>/rightShoulder");
            _skill3 = Button("Skill3", "<Keyboard>/3", "<Gamepad>/leftShoulder");
            _skill4 = Button("Skill4", "<Keyboard>/4", "<Gamepad>/buttonEast");
            _useItem = Button("UseItem", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            _cancel = Button("Cancel", "<Keyboard>/escape", "<Gamepad>/start");
            _emote1 = Button("Emote1", "<Keyboard>/1", "<Gamepad>/dpad/up");
            _emote2 = Button("Emote2", "<Keyboard>/2", "<Gamepad>/dpad/right");
            _emote3 = Button("Emote3", "<Keyboard>/3", "<Gamepad>/dpad/down");
            _sprint = Button("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            _ultimate = Button("Ultimate", "<Keyboard>/r", "<Gamepad>/rightTrigger");

            _all = new[]
            {
                _move, _look, _lookStick, _interact, _attack, _secondary, _skill3, _skill4,
                _useItem, _cancel, _emote1, _emote2, _emote3, _sprint, _ultimate
            };
            LoadOverrides();
            foreach (var a in _all) a.Enable();
        }

        // ---------------- rebinding (keyboard) ----------------

        /// <summary>One keyboard control the player can change in Settings.</summary>
        public readonly struct Rebind
        {
            public readonly string Group, Label;
            public readonly InputAction Action;
            public readonly int Index;
            public Rebind(string group, string label, InputAction action, int index) { Group = group; Label = label; Action = action; Index = index; }
            public string Key => KeyName(Action, Index);
        }

        /// <summary>The keyboard controls shown in Settings (Move is its four WASD parts).</summary>
        public static System.Collections.Generic.List<Rebind> Rebindable
        {
            get
            {
                EnsureCreated();
                return new System.Collections.Generic.List<Rebind>
                {
                    new("Lobby", "Move up", _move, 1), new("Lobby", "Move down", _move, 2),
                    new("Lobby", "Move left", _move, 3), new("Lobby", "Move right", _move, 4),
                    new("Lobby", "Interact", _interact, 0), new("Lobby", "Wave", _emote1, 0),
                    new("Lobby", "Cheer", _emote2, 0), new("Lobby", "Dance", _emote3, 0),
                    new("Games", "Skill 1", _attack, 0), new("Games", "Skill 2", _secondary, 0),
                    new("Games", "Skill 3", _skill3, 0), new("Games", "Skill 4", _skill4, 0),
                    new("Games", "Dodge / item", _useItem, 0), new("Games", "Drift / sprint", _sprint, 0), new("Games", "Ultimate", _ultimate, 0),
                };
            }
        }

        /// <summary>True while Settings waits for a key (menus ignore Esc then).</summary>
        public static bool Rebinding { get; private set; }

        /// <summary>A short name for a control's key ("E", "SPACE", "WASD" for the whole Move).</summary>
        public static string KeyName(InputAction action, int index = -1)
        {
            EnsureCreated();
            if (action == null) return "?";
            if (action == _move && index < 0)
            {
                string Part(int i) => KeyName(_move, i);
                var parts = new[] { Part(1), Part(3), Part(2), Part(4) };   // up, left, down, right
                return parts[0] == "W" && parts[1] == "A" && parts[2] == "S" && parts[3] == "D" ? "WASD"
                    : System.Array.TrueForAll(parts, p => p.Length == 1) ? string.Concat(parts) : parts[0] + "/" + parts[2];
            }
            if (index < 0)
                for (int i = 0; i < action.bindings.Count; i++)
                    if (!action.bindings[i].isComposite && action.bindings[i].effectivePath.StartsWith("<Keyboard>")) { index = i; break; }
            if (index < 0 || index >= action.bindings.Count) return "?";
            var name = InputControlPath.ToHumanReadableString(action.bindings[index].effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
            return name.Replace("Left ", "L-").Replace("Right ", "R-").ToUpperInvariant();
        }

        /// <summary>Wait for the next key and bind it to this control (Esc cancels). Saved for next time.</summary>
        public static void StartRebind(InputAction action, int index, System.Action done)
        {
            EnsureCreated();
            Rebinding = true;
            action.Disable();
            action.PerformInteractiveRebinding(index)
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.05f)
                .OnComplete(op => { op.Dispose(); action.Enable(); Rebinding = false; done?.Invoke(); })
                .OnCancel(op => { op.Dispose(); action.Enable(); Rebinding = false; done?.Invoke(); })
                .Start();
        }

        /// <summary>Back to the default keys (Save to keep them).</summary>
        public static void ResetBindings()
        {
            EnsureCreated();
            foreach (var a in _all) a.RemoveAllBindingOverrides();
        }

        /// <summary>Keep the current keys (they're used from now on and next time).</summary>
        public static void SaveBindings() { EnsureCreated(); SaveOverrides(); }

        /// <summary>Throw away unsaved key changes: back to the last saved setup.</summary>
        public static void RevertBindings()
        {
            EnsureCreated();
            foreach (var a in _all) a.RemoveAllBindingOverrides();
            LoadOverrides();
        }

        /// <summary>Whether the keys differ from the last saved setup.</summary>
        public static bool HasUnsavedBindings { get { EnsureCreated(); return CurrentOverrides() != PlayerPrefs.GetString(OverridesKey, ""); } }

        const string OverridesKey = "cozy.bindings";

        static string CurrentOverrides()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var a in _all)
                for (int i = 0; i < a.bindings.Count; i++)
                    if (!string.IsNullOrEmpty(a.bindings[i].overridePath)) sb.Append(a.name).Append('|').Append(i).Append('|').Append(a.bindings[i].overridePath).Append('\n');
            return sb.ToString();
        }

        static void SaveOverrides()
        {
            PlayerPrefs.SetString(OverridesKey, CurrentOverrides());
            PlayerPrefs.Save();
        }

        static void LoadOverrides()
        {
            var raw = PlayerPrefs.GetString(OverridesKey, "");
            if (string.IsNullOrEmpty(raw)) return;
            foreach (var line in raw.Split('\n'))
            {
                var f = line.Split('|');
                if (f.Length != 3 || !int.TryParse(f[1], out int i)) continue;
                var a = System.Array.Find(_all, x => x.name == f[0]);
                if (a != null && i >= 0 && i < a.bindings.Count) a.ApplyBindingOverride(i, f[2]);
            }
        }

        static InputAction Button(string name, params string[] bindings)
        {
            var a = new InputAction(name, InputActionType.Button);
            foreach (var b in bindings) a.AddBinding(b);
            return a;
        }
    }
}
