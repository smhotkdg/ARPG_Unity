// u0.16.0 연쇄 설명 문장 (툴팁·스킬 정보·도감). 엔진 비의존 → Presenter와 테스트가 같이 쓴다.
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    public static class CascadeText
    {
        public static Dictionary<string, string> MOD_NAMES = new Dictionary<string, string>
        {
            ["chain"] = "연쇄", ["bounce"] = "튕김", ["split"] = "분열", ["spread"] = "번짐",
            ["detonate"] = "폭발", ["tether"] = "속박", ["echo"] = "메아리", ["pull"] = "끌어당김",
        };
        public static Dictionary<string, string> ELEMENT_NAMES = new Dictionary<string, string>
        {
            ["lightning"] = "번개", ["fire"] = "화염", ["cold"] = "냉기", ["water"] = "물", ["poison"] = "독",
            ["bleed"] = "출혈", ["curse"] = "저주", ["earth"] = "대지", ["physical"] = "물리",
        };

        public static string ModName(string id) => MOD_NAMES.TryGetValue(id ?? "", out var n) ? n : id;
        public static string ElementName(string id) => ELEMENT_NAMES.TryGetValue(id ?? "", out var n) ? n : id;

        /// <summary>변형 하나: "연쇄 ×3 (4타일, 75%)"</summary>
        public static string Mod(ChainMod m)
        {
            var r = CascadeData.Resolve(m);
            switch (m.Mod)
            {
                case "chain": case "bounce": return $"{ModName(m.Mod)} ×{JsFmt.Num(r.N ?? 1)} ({JsFmt.Num(r.Range ?? 0)}타일, {JsFmt.Num(r.Pct ?? 0)}%)";
                case "split": return $"분열 ×{JsFmt.Num(r.N ?? 1)} (각 {JsFmt.Num(r.Share ?? 0)}%)";
                case "spread": return $"번짐 ({JsFmt.Num(r.Radius ?? 0)}타일, 상태 옮김 + {JsFmt.Num(r.Pct ?? 0)}%)";
                case "detonate": return $"폭발 ({JsFmt.Num(r.Radius ?? 0)}타일, {JsFmt.Num(r.Pct ?? 0)}%)";
                case "tether": return $"속박 {JsFmt.Num(r.N ?? 1)}회 ({JsFmt.Num(r.Interval ?? 0)}초마다 {JsFmt.Num(r.Pct ?? 0)}%)";
                case "echo": return $"메아리 ({JsFmt.Num(r.Delay ?? 0)}초 뒤 {JsFmt.Num(r.Mul ?? 0)}%)";
                case "pull": return $"끌어당김 ({JsFmt.Num(r.Radius ?? 0)}타일)";
                default: return m.Mod;
            }
        }

        /// <summary>스킬 툴팁·정보 줄: 원소 + 변형 + 이 스킬이 낄 수 있는 조합</summary>
        public static List<string> SkillLines(SkillDef def)
        {
            var o = new List<string>();
            if (def == null || (def.Element == null && def.Mods == null)) return o;
            if (def.Element != null)
            {
                var st = CascadeData.StatusOfElement(def.Element);
                o.Add($"<color={CascadeEngine.ElementCss(def.Element)}>⚡ {ElementName(def.Element)}</color>{(st != null ? $" — 맞은 적: {StatusName(st)}" : "")}");
            }
            if (def.Mods != null) foreach (var m in def.Mods) o.Add($"⛓ {Mod(m)}");
            var cs = CombosFor(def.Element, def.Mods?.Select(m => m.Mod), null);
            if (cs.Count > 0) o.Add($"조합 후보: {string.Join(", ", cs.Select(c => c.Name))}");
            return o;
        }

        /// <summary>유물 툴팁 줄</summary>
        public static List<string> Mechanics(UniqueDef u)
        {
            var o = new List<string>();
            var j = u?.Mechanics; if (j == null) return o;
            var text = (string)j["text"];
            if (!string.IsNullOrEmpty(text)) o.Add($"<color=#ff9ae0>◆ {text}</color>");
            var mods = j["mods"]?.ToObject<List<ChainMod>>(Json.Serializer);
            if (mods != null) foreach (var m in mods) o.Add($"⛓ {Mod(m)}");
            var cs = CombosFor((string)j["element"], mods?.Select(m => m.Mod), u.Id);
            if (cs.Count > 0) o.Add($"<color=#c0a0ff>조합 후보: {string.Join(", ", cs.Select(c => c.Name))}</color>");
            return o;
        }

        public static string StatusName(string st) => st switch
        {
            "shocked" => "감전", "wet" => "젖음", "chill" => "냉기", "burn" => "화상", "poison" => "중독", "bleed" => "출혈", _ => st,
        };

        /// <summary>이 원소·변형·장비가 조건 하나라도 채우는 조합</summary>
        public static List<ComboDef> CombosFor(string element, IEnumerable<string> mods, string itemId)
        {
            var ms = mods?.ToList() ?? new List<string>();
            return CascadeData.COMBOS.Where(c =>
            {
                var q = c.Requires; if (q == null) return false;
                if (element != null && q.Elements != null && q.Elements.Contains(element)) return true;
                if (q.Tags != null && q.Tags.Any(t => t.Split('|').Any(ms.Contains))) return true;
                if (itemId != null && q.Items != null && q.Items.Contains(itemId)) return true;
                return false;
            }).ToList();
        }

        /// <summary>도감: 조합 조건을 사람 말로</summary>
        public static string Requirement(ComboDef c)
        {
            var q = c.Requires; var parts = new List<string>();
            if (q.Elements != null) parts.Add(string.Join("+", q.Elements.Select(ElementName)));
            if (q.Tags != null) parts.Add(string.Join("+", q.Tags.Select(t => string.Join("/", t.Split('|').Select(ModName)))));
            if (q.Reactions != null) parts.Add(string.Join("+", q.Reactions.Select(r => CascadeData.GetReaction(r)?.Name ?? r)));
            if (q.Items != null) parts.Add(string.Join("+", q.Items.Select(i => { try { return GameData.GetUnique(i).Name; } catch (System.ArgumentException) { return i; } })));
            if (q.MinDepth is double d) parts.Add($"깊이 {JsFmt.Num(d)}+");
            return string.Join(" · ", parts);
        }
    }
}
