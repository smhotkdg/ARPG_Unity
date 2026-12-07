// 입력: Input System 액션 맵을 keybinds.json(+사용자 지정)에서 실행 중에 만든다. 키 이름은 웹 그대로(Q, SPACE, MOUSE2 …).
using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    public class InputBridge : IDisposable
    {
        public InputActionMap Map { get; private set; }
        public readonly Dictionary<string, InputAction> Actions = new Dictionary<string, InputAction>();
        public JsDict<string> Keymap { get; private set; }
        public InputAction Click, Shift, MoveW, MoveA, MoveS, MoveD;
        public event Action<string, string> Pressed;    // 행동, 키
        public event Action<string, string> Released;

        public static string PathOf(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            switch (key)
            {
                case "MOUSE2": return "<Mouse>/rightButton";
                case "MOUSE3": return "<Mouse>/middleButton";
                case "MOUSE4": return "<Mouse>/backButton";
                case "MOUSE5": return "<Mouse>/forwardButton";
                case "SPACE": return "<Keyboard>/space";
                case "TAB": return "<Keyboard>/tab";
                case "ESCAPE": return "<Keyboard>/escape";
                case "ALT": return "<Keyboard>/alt";
                case "SHIFT": return "<Keyboard>/shift";
                case "CTRL": return "<Keyboard>/ctrl";
                case "CAPS": return "<Keyboard>/capsLock";
                case "`": return "<Keyboard>/backquote";
                case "-": return "<Keyboard>/minus";
                case "=": return "<Keyboard>/equals";
                case "[": return "<Keyboard>/leftBracket";
                case "]": return "<Keyboard>/rightBracket";
                case ";": return "<Keyboard>/semicolon";
                case "'": return "<Keyboard>/quote";
                case ",": return "<Keyboard>/comma";
                case ".": return "<Keyboard>/period";
                case "/": return "<Keyboard>/slash";
                case "\\": return "<Keyboard>/backslash";
            }
            if (key.StartsWith("NUM") && key.Length == 4) return "<Keyboard>/numpad" + key.Substring(3);
            if (key.Length >= 2 && key[0] == 'F' && char.IsDigit(key[1])) return "<Keyboard>/f" + key.Substring(1);
            if (key.Length == 1 && char.IsLetterOrDigit(key[0])) return "<Keyboard>/" + key.ToLowerInvariant();
            return null;
        }

        /// <summary>조작 방식(action|classic)과 사용자 지정으로 액션 맵을 다시 만든다</summary>
        public void Build(Settings settings)
        {
            Dispose();
            Keymap = Keybinds.KeymapOf(settings.ControlMode ?? "action", settings.Keybinds);
            Map = new InputActionMap("Game");
            foreach (var a in Keybinds.BIND_ACTIONS)
            {
                var path = PathOf(Keymap.Get(a)); if (path == null) continue;
                var act = Map.AddAction(a, InputActionType.Button, path);
                var name = a;
                act.started += _ => Pressed?.Invoke(name, Keymap.Get(name));
                act.canceled += _ => Released?.Invoke(name, Keymap.Get(name));
                Actions[a] = act;
            }
            Click = Map.AddAction("click", InputActionType.Button, "<Mouse>/leftButton");
            Shift = Map.AddAction("shift", InputActionType.Button, "<Keyboard>/shift");
            MoveW = Map.AddAction("moveW", InputActionType.Button, "<Keyboard>/w");
            MoveA = Map.AddAction("moveA", InputActionType.Button, "<Keyboard>/a");
            MoveS = Map.AddAction("moveS", InputActionType.Button, "<Keyboard>/s");
            MoveD = Map.AddAction("moveD", InputActionType.Button, "<Keyboard>/d");
            Map.Enable();
        }
        public void Dispose() { if (Map != null) { Map.Disable(); Map.Dispose(); Map = null; } Actions.Clear(); }
    }
}
