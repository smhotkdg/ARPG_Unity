// itemSkills.ts — 아이템 ↔ 스킬 연결: 발동·변환·변형 부여 모으기, 아이템이 강화하는 스킬, 빌드 연결 판정
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public class ProcEntry { public string Trigger, Skill, Source; public double Chance; }
    public class ConvertEntry { public string Skill, To, Source; public double Pct; }
    public class GrantEntry { public string Card, Source; }
    public class EquipSpecials
    {
        public List<ProcEntry> Procs = new List<ProcEntry>();
        public List<ConvertEntry> Converts = new List<ConvertEntry>();
        /// <summary>부여된 변형 카드 id (전용 효과는 __로 시작)</summary>
        public List<GrantEntry> Grants = new List<GrantEntry>();
        public double PotionSlots;
    }
    public class SkillLink { public string Skill, Kind, Text; }
    public class EquipSource { public EquipItem Item; public string Text; }

    public static class ItemSkills
    {
        public static readonly JsDict<string> SPECIAL_GRANTS = new JsDict<string>
        {
            ["__dash_teleport"] = "구르기가 순간이동으로 바뀐다 (무적 유지, 벽 너머로는 못 감)",
            ["__potion_poison"] = "구급 상자를 쓰면 주변 적에게 독 장판 (4초, 0.5초마다 공격력 40%)",
        };
        static readonly Dictionary<string, SkillCardDef> cardById = GameData.CARDS.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.Last());
        static SkillCardDef Card(string id) => id != null && cardById.TryGetValue(id, out var c) ? c : null;

        /// <summary>장착 중인 장비의 발동·변환·변형 부여·구급 상자 칸</summary>
        public static EquipSpecials GetEquipSpecials(Equipment eq)
        {
            var o = new EquipSpecials();
            foreach (var s in Slots.SLOTS)
            {
                var it = eq.Get(s); if (it == null) continue;
                var src = it.Name;
                foreach (var e in StatCalc.ItemEffects(it))
                {
                    if (e.Stat == "procChance" && e.Proc != null) o.Procs.Add(new ProcEntry { Trigger = e.Proc.Trigger, Skill = e.Proc.Skill, Chance = e.Value, Source = src });
                    if (e.Stat == "convertPct" && e.Convert != null) o.Converts.Add(new ConvertEntry { Skill = e.Convert.Skill, To = e.Convert.To, Pct = e.Value, Source = src });
                    if (e.Stat == "grantVariant" && !string.IsNullOrEmpty(e.Grant)) o.Grants.Add(new GrantEntry { Card = e.Grant, Source = src });
                }
                if (s == "belt") o.PotionSlots = GameData.GetBase(it.BaseId).PotionSlots ?? 0;
            }
            return o;
        }

        /// <summary>변환 비율 (%, 최대 100): 스킬 id · 근접/원거리 태그 · 전체</summary>
        public static (double fire, double cold) ConvertFor(EquipSpecials sp, string skillId, string tag)
        {
            double fire = 0, cold = 0;
            foreach (var c in sp.Converts)
                if (c.Skill == "all" || c.Skill == tag || c.Skill == skillId) { if (c.To == "fire") fire += c.Pct; else if (c.To == "cold") cold += c.Pct; }
            var t = fire + cold;
            if (t > 100) { fire = (fire / t) * 100; cold = (cold / t) * 100; }
            return (fire, cold);
        }

        static readonly Dictionary<string, string> TRIGGER_TEXT = new Dictionary<string, string> { ["hit"] = "적중", ["struck"] = "피격", ["kill"] = "처치", ["dash"] = "구르기", ["potion"] = "구급 상자 사용" };
        /// <summary>이 아이템이 강화·발동하는 스킬 목록 (툴팁·바닥 라벨·스킬 정보 창)</summary>
        public static List<SkillLink> ItemSkillLinks(Item item)
        {
            if (!(item is EquipItem it) || it.Unid == true) return new List<SkillLink>();
            var o = new List<SkillLink>();
            if (!string.IsNullOrEmpty(it.MainSkill)) o.Add(new SkillLink { Skill = it.MainSkill, Kind = "main", Text = "주력 스킬" });
            foreach (var sm in new[] { it.SkillMod, it.SkillMod2 })
                if (sm != null) { var c = Card(sm.Card); if (c != null) o.Add(new SkillLink { Skill = c.Skill, Kind = "card", Text = $"{c.Name} +{JsFmt.Num(sm.Stacks)}" }); }
            foreach (var e in StatCalc.ItemEffects(it))
            {
                if (e.Stat == "grantVariant" && !string.IsNullOrEmpty(e.Grant) && !e.Grant.StartsWith("__")) { var c = Card(e.Grant); if (c != null) o.Add(new SkillLink { Skill = c.Skill, Kind = "variant", Text = $"변형: {c.Name} — {c.Text}" }); }
                if (e.Stat == "procChance" && e.Proc != null) o.Add(new SkillLink { Skill = e.Proc.Skill, Kind = "proc", Text = $"{(TRIGGER_TEXT.TryGetValue(e.Proc.Trigger ?? "", out var tt) ? tt : "undefined")} 시 {JsFmt.Num(e.Value)}% 확률로 발동" });
                if (e.Stat == "convertPct" && e.Convert != null && e.Convert.Skill != "all" && e.Convert.Skill != "melee" && e.Convert.Skill != "ranged")
                    o.Add(new SkillLink { Skill = e.Convert.Skill, Kind = "convert", Text = $"피해의 {JsFmt.Num(e.Value)}% → {(e.Convert.To == "fire" ? "화염" : "냉기")}" });
            }
            return o;
        }

        /// <summary>빌드(주력 + 보유 스킬)와 연결되는 스킬 (주력 스킬 자체는 제외)</summary>
        public static List<SkillLink> BuildLinks(Item it, string main, List<string> skills)
        {
            var own = new HashSet<string>(new[] { main }.Concat(skills).Where(x => !string.IsNullOrEmpty(x)));
            return ItemSkillLinks(it).Where(l => l.Kind != "main" && l.Kind != "proc" && own.Contains(l.Skill)).ToList();
        }

        /// <summary>스킬별 장비 강화 출처 (HUD 배지·스킬 정보 창)</summary>
        public static List<EquipSource> EquipSourcesFor(Equipment eq, string skillId)
        {
            var o = new List<EquipSource>();
            foreach (var s in Slots.SLOTS)
            {
                var it = eq.Get(s); if (it == null) continue;
                foreach (var l in ItemSkillLinks(it)) if (l.Skill == skillId && l.Kind != "main") o.Add(new EquipSource { Item = it, Text = l.Text });
            }
            return o;
        }
        public static string SkillName(string id) { try { return GameData.GetSkill(id).Name; } catch (ArgumentException) { return id; } }
    }
}
