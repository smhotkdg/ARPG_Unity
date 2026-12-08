// keybinds.ts — v0.9.0 키 설정. 기본값은 data/keybinds.json, 사용자 값은 profile.settings.keybinds[모드]
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class RebindResult { public bool Ok; public string SwappedWith, Reason; }

    public static class Keybinds
    {
        static JObject DATA = Db.Raw("keybinds");
        /// <summary>v0.17.0 문맥 키: 다른 행동과 키를 같이 써도 된다</summary>
        public static string[] CONTEXT_ACTIONS = { "interact" };
        public static List<string> BIND_ACTIONS = ((JObject)DATA["actions"]).Properties().Select(p => p.Name).ToList();
        public static JsDict<string> BIND_NAMES = Json.To<JsDict<string>>(DATA["actions"]);
        public static string[] SKILL_ACTIONS = { "skill1", "skill2", "skill3", "skill4" };
        public static JsDict<string> DefaultKeymap(string mode) => Json.To<JsDict<string>>(DATA["defaults"][mode]);
        public static List<string> ReservedKeys(string mode) => ((JArray)DATA["reserved"][mode]).Select(x => (string)x).ToList();

        /// <summary>기본값 + 사용자 값</summary>
        public static JsDict<string> KeymapOf(string mode, JsDict<JsDict<string>> ov)
        {
            var m = DefaultKeymap(mode);
            var u = ov?.Get(mode);
            if (u != null) foreach (var k in u.KeysInOrder()) m[k] = u[k];
            return m;
        }

        /// <summary>KeyboardEvent.code → 키 이름 (물리 키 기준)</summary>
        public static string CodeToKey(string code)
        {
            if (Regex.IsMatch(code, "^Key[A-Z]$")) return code.Substring(3);
            if (Regex.IsMatch(code, @"^Digit\d$")) return code.Substring(5);
            if (Regex.IsMatch(code, @"^Numpad\d$")) return "NUM" + code.Substring(6);
            if (Regex.IsMatch(code, @"^F\d{1,2}$")) return code;
            var map = new Dictionary<string, string>
            {
                ["Space"] = "SPACE", ["Tab"] = "TAB", ["Escape"] = "ESCAPE", ["AltLeft"] = "ALT", ["AltRight"] = "ALT", ["ShiftLeft"] = "SHIFT", ["ShiftRight"] = "SHIFT",
                ["ControlLeft"] = "CTRL", ["ControlRight"] = "CTRL", ["Backquote"] = "`", ["Minus"] = "-", ["Equal"] = "=", ["BracketLeft"] = "[", ["BracketRight"] = "]",
                ["Semicolon"] = ";", ["Quote"] = "'", ["Comma"] = ",", ["Period"] = ".", ["Slash"] = "/", ["Backslash"] = "\\", ["CapsLock"] = "CAPS",
            };
            return map.TryGetValue(code, out var v) ? v : code.ToUpperInvariant();
        }
        /// <summary>v0.18.0 마우스 버튼 → 키 이름 (왼쪽 버튼 0은 지정 불가)</summary>
        public static string MouseButtonKey(int button)
        {
            switch (button) { case 1: return "MOUSE3"; case 2: return "MOUSE2"; case 3: return "MOUSE4"; case 4: return "MOUSE5"; default: return null; }
        }
        /// <summary>화면 표시용 키 이름</summary>
        static Dictionary<string, string> keyLabels = new Dictionary<string, string> { ["SPACE"] = "Space", ["TAB"] = "Tab", ["ESCAPE"] = "Esc", ["SHIFT"] = "Shift", ["CTRL"] = "Ctrl", ["CAPS"] = "Caps", ["MOUSE2"] = "우클릭", ["MOUSE3"] = "휠 클릭", ["MOUSE4"] = "마우스 4", ["MOUSE5"] = "마우스 5" };
        public static string KeyLabel(string key) => key != null && keyLabels.TryGetValue(key, out var v) ? v : key;   // u0.13.0 표는 한 번만 만든다
        /// <summary>키 이름 → 행동 (문맥 키는 그 키를 쓰는 다른 행동이 없을 때만)</summary>
        public static string ActionOfKey(JsDict<string> map, string key)
        {
            foreach (var a in BIND_ACTIONS) if (map.Get(a) == key && !CONTEXT_ACTIONS.Contains(a)) return a;
            foreach (var a in CONTEXT_ACTIONS) if (map.Get(a) == key) return a;
            return null;
        }
        /// <summary>키 다시 지정. 다른 행동이 쓰던 키면 맞바꾼다. 예약 키는 거부. ov를 직접 고친다</summary>
        public static RebindResult Rebind(JsDict<JsDict<string>> ov, string mode, string action, string key)
        {
            if (ReservedKeys(mode).Contains(key) || key == "SHIFT" || key == "CTRL") return new RebindResult { Ok = false, Reason = $"{KeyLabel(key)} 키는 지정할 수 없습니다" };
            var cur = KeymapOf(mode, ov);
            var prev = cur.Get(action);
            if (prev == key) return new RebindResult { Ok = true, SwappedWith = null };
            var other = CONTEXT_ACTIONS.Contains(action) ? null : BIND_ACTIONS.FirstOrDefault(a => cur.Get(a) == key && !CONTEXT_ACTIONS.Contains(a));
            var next = ov.Get(mode)?.Clone() ?? new JsDict<string>();
            next[action] = key;
            if (other != null) next[other] = prev;
            var def = DefaultKeymap(mode);
            foreach (var a in next.KeysInOrder()) if (next[a] == def.Get(a)) next.Remove(a);
            ov[mode] = next;
            return new RebindResult { Ok = true, SwappedWith = other };
        }
        public static void ResetKeybinds(JsDict<JsDict<string>> ov, string mode) => ov.Remove(mode);
    }
}
