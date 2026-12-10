// skills.ts — 스킬 수치 계산 (순수 함수). num 카드는 수치에 중첩, variant 카드는 동작(mod)을 바꾼다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Game.Core
{
    /// <summary>보유 카드 (card id → 중첩 수)</summary>
    public class CardStacks : JsDict<double>
    {
        public CardStacks() { }
        public CardStacks(IEnumerable<KeyValuePair<string, double>> src) : base(src) { }
    }

    public class SkillModEntry { public string Mod; public JsDict<double> Params; public SkillCardDef Card; }

    public static class Skills
    {
        static Dictionary<string, List<SkillCardDef>> bySkill = Build();
        static Dictionary<string, List<SkillCardDef>> Build()
        {
            var d = new Dictionary<string, List<SkillCardDef>>();
            foreach (var c in GameData.CARDS) { if (!d.ContainsKey(c.Skill)) d[c.Skill] = new List<SkillCardDef>(); d[c.Skill].Add(c); }
            return d;
        }
        public static List<SkillCardDef> CardsOfSkill(string skillId) => skillId != null && bySkill.TryGetValue(skillId, out var l) ? l : new List<SkillCardDef>();

        static bool Truthy(double v) => v != 0 && !double.IsNaN(v);

        /// <summary>스킬 수치 = 기본 params ← 변형 카드 params 덮어쓰기 ← 수치 카드(mul/add) × 중첩</summary>
        public static JsDict<double> SkillParams(string id, JsDict<double> cards = null, JsDict<double> extra = null)
        {
            cards ??= new CardStacks(); extra ??= new CardStacks();
            var def = GameData.GetSkill(id);
            var outD = def.Params.Clone();
            foreach (var c in CardsOfSkill(id)) if (c.Kind == "variant" && Truthy(cards.Get(c.Id, 0)) && c.Params != null) foreach (var kv in c.Params) outD[kv.Key] = kv.Value;
            foreach (var c in CardsOfSkill(id))
            {
                if (c.Kind != "num" || string.IsNullOrEmpty(c.Param)) continue;
                var n = cards.Get(c.Id, 0) + extra.Get(c.Id, 0);
                if (!Truthy(n)) continue;
                var b = outD.Get(c.Param, 0);
                outD[c.Param] = c.Mul != null ? b * (1 + c.Mul.Value * n) : b + (c.Add ?? 0) * n;
            }
            foreach (var k in outD.KeysInOrder()) outD[k] = JsMath.Round(outD[k] * 100) / 100;
            return outD;
        }

        /// <summary>보유한 변형(mod) 목록</summary>
        public static List<SkillModEntry> SkillMods(string id, JsDict<double> cards) =>
            CardsOfSkill(id).Where(c => c.Kind == "variant" && Truthy(cards.Get(c.Id, 0)) && !string.IsNullOrEmpty(c.Mod))
                .Select(c => new SkillModEntry { Mod = c.Mod, Params = c.ModParams ?? new JsDict<double>(), Card = c }).ToList();
        /// <summary>특정 mod를 가졌으면 그 수치, 없으면 null</summary>
        public static JsDict<double> GetMod(string id, JsDict<double> cards, string mod) => SkillMods(id, cards).FirstOrDefault(x => x.Mod == mod)?.Params;

        /// <summary>이 카드를 지금 고를 수 있는가: 수치형은 최대 중첩 미만, 변형형은 같은 그룹을 아직 안 골랐을 때</summary>
        public static bool CardAvailable(SkillCardDef c, JsDict<double> cards)
        {
            if (c.Kind == "num") return cards.Get(c.Id, 0) < (c.Max ?? 3);
            return !CardsOfSkill(c.Skill).Any(o => o.Kind == "variant" && o.Group == c.Group && Truthy(cards.Get(o.Id, 0)));
        }
        /// <summary>스킬에 붙은 카드 수 (중첩 포함)</summary>
        public static double CardCount(string skillId, JsDict<double> cards) => CardsOfSkill(skillId).Aggregate(0.0, (s, c) => s + cards.Get(c.Id, 0));

        /// <summary>카드 적용. 변형형 그룹이 이미 차 있으면 false</summary>
        public static bool AddCard(JsDict<double> cards, string cardId)
        {
            var c = GameData.GetCard(cardId);
            if (!CardAvailable(c, cards)) return false;
            cards[cardId] = cards.Get(cardId, 0) + 1;
            return true;
        }
        /// <summary>스킬의 카드 전부 제거 (슬롯 교체 시)</summary>
        public static void RemoveSkillCards(JsDict<double> cards, string skillId)
        {
            foreach (var c in CardsOfSkill(skillId)) cards.Remove(c.Id);
        }

        public static string DescribeSkill(string id, JsDict<double> cards = null, JsDict<double> extra = null)
        {
            var p = SkillParams(id, cards, extra);
            return Regex.Replace(GameData.GetSkill(id).Description, @"\{(\w+)\}", m => Fmt(p.ContainsKey(m.Groups[1].Value) ? p[m.Groups[1].Value] : (double?)null));
        }
        static string Fmt(double? v) => v == null ? "?" : JsMath.IsInteger(v.Value) ? JsFmt.Num(v.Value) : JsFmt.Num(JsMath.Round(v.Value * 10) / 10);
        /// <summary>카드 설명 (장비 옵션 표기용)</summary>
        public static string DescribeCard(string cardId, double stacks = 1)
        {
            var c = GameData.GetCard(cardId);
            return $"{GameData.GetSkill(c.Skill).Name}: {c.Text}{(stacks > 1 ? $" ×{JsFmt.Num(stacks)}" : "")}";
        }

        // ================= v0.16.0 계열 =================
        public static JsDict<string> FAMILY_NAMES = new JsDict<string> { ["fire"] = "화염", ["cold"] = "냉기", ["poison"] = "독", ["bleed"] = "출혈", ["earth"] = "대지", ["light"] = "빛", ["curse"] = "저주", ["physical"] = "물리", ["lightning"] = "번개", ["wind"] = "바람" };
        public static JsDict<string> FAMILY_COLORS = new JsDict<string> { ["fire"] = "#ff8a40", ["cold"] = "#8fd8ff", ["poison"] = "#a8e060", ["bleed"] = "#ff5060", ["earth"] = "#d8a868", ["light"] = "#fff0a0", ["curse"] = "#c080ff", ["physical"] = "#d8d0c0", ["lightning"] = "#ffe14a", ["wind"] = "#d8f0e0" };
        public static JsDict<string> FAMILY_STAT = new JsDict<string> { ["fire"] = "fireSkillPct", ["cold"] = "coldSkillPct", ["poison"] = "poisonSkillPct", ["bleed"] = "bleedSkillPct", ["earth"] = "earthSkillPct", ["light"] = "lightSkillPct", ["curse"] = "curseSkillPct" };

        /// <summary>계열 숙련: 같은 계열 스킬에 붙인 강화 카드 1장마다 그 계열 피해 +perCard% (최대 max%)</summary>
        public static double FamilyMastery(string family, JsDict<double> cards, SkillConfig.MasteryCfg cfg = null, bool useDefault = true)
        {
            if (useDefault && cfg == null) cfg = GameData.SKILL_CONFIG.FamilyMastery;
            if (string.IsNullOrEmpty(family) || family == "physical" || cfg == null) return 0;
            double n = 0;
            foreach (var kv in cards)
            {
                if (!Truthy(kv.Value)) continue;
                SkillCardDef c;
                try { c = GameData.GetCard(kv.Key); } catch (ArgumentException) { continue; }
                if (GameData.GetSkill(c.Skill).Family == family) n += kv.Value;
            }
            return Math.Min(cfg.Max, n * cfg.PerCard);
        }
        /// <summary>계열 피해 보너스 합 (%): 숙련 + 스탯(장비·패시브)</summary>
        public static double FamilyBonus(string family, JsDict<double> cards, JsDict<double> stats)
        {
            if (string.IsNullOrEmpty(family) || family == "physical") return 0;
            return FamilyMastery(family, cards) + stats.Get(FAMILY_STAT.Get(family) ?? "", 0);
        }
    }
}
