// u0.18.0 스킬 오브젝트 상호작용 데이터 (interactions.json) + 엔진 비의존 판정(규칙 찾기·상한 묶음).
// 실행(오브젝트 갱신·겹침·결과)은 Sim/Interact/InteractEngine. 파일이 없으면(골든 고정 사본) 빈 값.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class InteractRuleDef
    {
        public string Id, Name, A, Result, Color, Element, Text;
        public List<string> B = new List<string>();
        public JsDict<double> Params = new JsDict<double>();
        public double P(string k, double d = 0) => Params != null && Params.TryGetValue(k, out var v) ? v : d;
    }

    public static class InteractData
    {
        static JObject Try(string name) { try { return Db.Raw(name); } catch (Exception) { return null; } }
        static JObject FILE = Try("interactions");

        public static List<InteractRuleDef> RULES = FILE?["rules"] != null ? Json.To<List<InteractRuleDef>>(FILE["rules"]) : new List<InteractRuleDef>();
        public static JsDict<double> CAPS = FILE?["limits"]?["caps"] != null ? Json.To<JsDict<double>>(FILE["limits"]["caps"]) : new JsDict<double>();
        public static double PairCooldown = (double?)FILE?["limits"]?["pairCooldown"] ?? 0.5;
        public static double PerFrame = (double?)FILE?["limits"]?["perFrame"] ?? 24;
        public static double TouchPerFrame = (double?)FILE?["limits"]?["touchPerFrame"] ?? 12;
        public static JsDict<List<string>> STATUS_TAGS = FILE?["statusTags"] is JObject st
            ? Json.To<JsDict<List<string>>>(new JObject(st.Properties().Where(p => p.Name != "_comment")))
            : new JsDict<List<string>>();

        /// <summary>오브젝트 태그 13종 + 원소 태그 8종 (지시서 u0.18.0 §1)</summary>
        public static string[] OBJECT_TAGS = { "tornado", "cloud", "orb", "pillar", "puddle_oil", "puddle_water", "ice", "swarm", "wave", "beam", "prism", "void", "explosive" };
        public static string[] ELEMENT_TAGS = { "fire", "cold", "lightning", "poison", "bleed", "curse", "light", "earth" };

        public static InteractRuleDef Get(string id) => RULES.FirstOrDefault(r => r.Id == id);

        /// <summary>상한 묶음: 웅덩이는 기름·물·독을 합쳐 센다</summary>
        public static string CapGroup(string kind) => kind != null && kind.StartsWith("puddle") ? "puddle" : kind;
        public static int Cap(string kind) { var g = CapGroup(kind); return g != null && CAPS.TryGetValue(g, out var v) ? (int)v : int.MaxValue; }

        /// <summary>a 쪽 태그와 b 쪽 태그로 맞는 규칙 (데이터 순서). swapped = 규칙의 a가 두 번째 쪽</summary>
        public static void Match(ICollection<string> x, ICollection<string> y, List<(InteractRuleDef rule, bool swapped)> into)
        {
            into.Clear();
            foreach (var r in RULES)
            {
                if (x.Contains(r.A) && AnyB(r, y)) into.Add((r, false));
                else if (y.Contains(r.A) && AnyB(r, x)) into.Add((r, true));
            }
        }
        static bool AnyB(InteractRuleDef r, ICollection<string> tags) { foreach (var b in r.B) if (tags.Contains(b)) return true; return false; }

        /// <summary>적 상태 → 태그 (cascade 상태 이름 기준)</summary>
        public static void StatusTags(ICollection<string> statuses, HashSet<string> into)
        {
            into.Clear();
            foreach (var s in statuses) if (STATUS_TAGS.TryGetValue(s, out var l)) foreach (var t in l) into.Add(t);
        }
    }
}
