// u0.16.2 플레이어 표정 규칙 (순수 C#, 값 = Data/playerFaces.json). 연출 전용 — Sim 결과를 바꾸지 않는다.
//   이벤트(hit·levelUp·crit·pickup)는 Trigger로 시각을 남기고 sec 동안 유지, 상태(dead·stunned·lowHp·attack)는 매 프레임 State로.
//   여럿이 맞으면 priority가 큰 것.
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;

namespace Game.Runtime
{
    public sealed class FaceRules
    {
        public sealed class Rule { public string When, Face; public double Sec, Priority, HpBelow = 0.25; }
        public struct State { public bool Dead, Stunned, Attacking; public double HpFrac; }

        public readonly List<Rule> Rules = new List<Rule>();
        public string Default = "neutral";
        readonly Dictionary<string, double> until = new Dictionary<string, double>();

        public static FaceRules Parse(JObject j)
        {
            var r = new FaceRules { Default = (string)j?["default"] ?? "neutral" };
            if (j?["rules"] is JArray a)
                foreach (JObject o in a)
                    r.Rules.Add(new Rule { When = (string)o["when"], Face = (string)o["face"], Sec = (double?)o["sec"] ?? 0, Priority = (double?)o["priority"] ?? 0, HpBelow = (double?)o["hpBelow"] ?? 0.25 });
            // 안정 정렬: priority 내림차순, 같으면 파일 순서
            var idx = new Dictionary<Rule, int>(); for (int i = 0; i < r.Rules.Count; i++) idx[r.Rules[i]] = i;
            r.Rules.Sort((x, y) => x.Priority != y.Priority ? y.Priority.CompareTo(x.Priority) : idx[x].CompareTo(idx[y]));
            return r;
        }
        public static FaceRules Load(string dataDir)
        {
            var p = Path.Combine(dataDir, "playerFaces.json");
            try { return File.Exists(p) ? Parse(JObject.Parse(File.ReadAllText(p))) : Parse(null); } catch { return Parse(null); }
        }

        /// <summary>이벤트 (hit·levelUp·crit·pickup): 규칙의 sec 동안 유지</summary>
        public void Trigger(string ev, double now)
        {
            foreach (var r in Rules) if (r.When == ev) { var u = now + r.Sec; if (!until.TryGetValue(ev, out var old) || old < u) until[ev] = u; }
        }
        public void Reset() => until.Clear();

        public string Pick(State s, double now)
        {
            foreach (var r in Rules)
            {
                bool on;
                switch (r.When)
                {
                    case "dead": on = s.Dead; break;
                    case "stunned": on = s.Stunned; break;
                    case "lowHp": on = !s.Dead && s.HpFrac > 0 && s.HpFrac < r.HpBelow; break;
                    case "attack": on = s.Attacking; break;
                    default: on = until.TryGetValue(r.When, out var u) && now < u; break;
                }
                if (on) return r.Face;
            }
            return Default;
        }
    }
}
