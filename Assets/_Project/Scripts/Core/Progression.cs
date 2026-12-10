// progression.ts — 레벨업 3지선다. 주력 강화 / 보유 스킬 강화 / 새 스킬 / 패시브를 가중치로 섞는다.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>type: mainCard | ownedCard (CardId) · newSkill (SkillId, Replace) · passive (SkillId)</summary>
    public class Choice { public string Type, CardId, SkillId; public bool Replace; }
    /// <summary>판 중 빌드 상태</summary>
    public class BuildState
    {
        public List<string> Skills = new List<string>();
        public List<string> Slots = new List<string>();   // null = 빈 칸
        public JsDict<double> Cards = new CardStacks();
        public string MainSkill;
        public string Tag;   // melee | ranged
        /// <summary>u0.17.0 무기 카드 친화: 이 스킬(과 그 카드)의 가중치 +CardAffinityBonus. 비면 예전처럼 균등</summary>
        public List<string> Affinity;
    }
    public class ChoicePoolsResult
    {
        public List<SkillCardDef> MainCard, OwnedCard; public List<SkillDef> NewSkill, Passive; public bool SlotsFull;
        public List<(string Id, string Group)> Of(string cat)
        {
            switch (cat)
            {
                case "mainCard": return MainCard.Select(c => (c.Id, c.Group)).ToList();
                case "ownedCard": return OwnedCard.Select(c => (c.Id, c.Group)).ToList();
                case "newSkill": return NewSkill.Select(s => (s.Id, (string)null)).ToList();
                default: return Passive.Select(s => (s.Id, (string)null)).ToList();
            }
        }
    }
    public class ChoiceInfoResult { public string SkillId; public SkillCardDef Card; }

    public static class Progression
    {
        public static string ChoiceCategory(Choice c) => c.Type;

        /// <summary>각 종류의 후보</summary>
        public static ChoicePoolsResult ChoicePools(BuildState st, Rng rng = null)
        {
            bool Usable(string id) => Weapons.SkillUsable(id, st.Tag);
            var mainCard = GameData.CARDS.Where(c => c.Skill == st.MainSkill && Skills.CardAvailable(c, st.Cards)).ToList();
            var ownedCard = GameData.CARDS.Where(c => st.Skills.Contains(c.Skill) && Usable(c.Skill) && Skills.CardAvailable(c, st.Cards)).ToList();
            var slotsFull = !st.Slots.Contains(null);
            var allowReplace = !slotsFull || (rng != null && rng.Chance(GameData.SKILL_CONFIG.LevelUp.ReplaceChance));
            var newSkill = allowReplace ? GameData.SKILLS.Where(s => s.Kind == "active" && s.Hidden != true && !st.Skills.Contains(s.Id) && Usable(s.Id)).ToList() : new List<SkillDef>();
            var passive = GameData.SKILLS.Where(s => s.Kind == "passive" && !st.Skills.Contains(s.Id) && Usable(s.Id)).ToList();
            return new ChoicePoolsResult { MainCard = mainCard, OwnedCard = ownedCard, NewSkill = newSkill, Passive = passive, SlotsFull = slotsFull };
        }

        /// <summary>u0.17.0 카드 친화 가중치 (친화가 없거나 후보에 하나도 없으면 rng.Pick — 예전과 같은 소비)</summary>
        static (string Id, string Group) AffinityPick(Rng rng, List<(string Id, string Group)> ok, string cat, List<string> aff)
        {
            if (aff == null || aff.Count == 0) return rng.Pick(ok);
            string SkillOf(string id) => cat == "mainCard" || cat == "ownedCard" ? GameData.CARDS.FirstOrDefault(c => c.Id == id)?.Skill : id;
            if (!ok.Any(x => aff.Contains(SkillOf(x.Id)))) return rng.Pick(ok);
            var bonus = 1 + WeaponForms.CardAffinityBonus;
            var w = new List<(string key, double w)>();
            for (int i = 0; i < ok.Count; i++) w.Add((i.ToString(), aff.Contains(SkillOf(ok[i].Id)) ? bonus : 1));
            return ok[int.Parse(rng.Weighted(w))];
        }

        /// <summary>선택지 n장 (종류를 가중치로, 그 안에서 무작위. 같은 종류만 n장 금지. 액티브가 없으면 새 스킬 1장 보장)</summary>
        public static List<Choice> RollChoices(Rng rng, BuildState st, int? nOpt = null)
        {
            var n = nOpt ?? (int)GameData.SKILL_CONFIG.LevelUp.Choices;
            var pools = ChoicePools(st, rng);
            var used = new List<string>();   // Set (삽입 순서)
            Choice Take(string cat)
            {
                var list = pools.Of(cat).Where(x => !used.Contains(x.Id)).ToList();
                var usedGroups = new HashSet<string>(used.Select(id => GameData.CARDS.FirstOrDefault(c => c.Id == id)?.Group).Where(g => !string.IsNullOrEmpty(g)));
                var ok = list.Where(x => string.IsNullOrEmpty(x.Group) || !usedGroups.Contains(x.Group)).ToList();
                if (ok.Count == 0) return null;
                var pick = AffinityPick(rng, ok, cat, st.Affinity);
                if (!used.Contains(pick.Id)) used.Add(pick.Id);
                if (cat == "mainCard" || cat == "ownedCard") return new Choice { Type = cat, CardId = pick.Id };
                if (cat == "newSkill") return new Choice { Type = "newSkill", SkillId = pick.Id, Replace = pools.SlotsFull };
                return new Choice { Type = "passive", SkillId = pick.Id };
            }
            bool Remaining(string cat) => pools.Of(cat).Any(x => !used.Contains(x.Id));
            string PickCat(params string[] exclude)
            {
                var w = GameData.SKILL_CONFIG.LevelUp.Weights;
                var cands = w.KeysInOrder().Where(c => !exclude.Contains(c) && Remaining(c)).ToList();
                if (cands.Count == 0) return null;
                return rng.Weighted(cands.Select(c => (c, w[c])));
            }
            var outL = new List<Choice>();
            var hasActive = st.Skills.Any(s => GameData.GetSkill(s).Kind == "active");
            if (GameData.SKILL_CONFIG.LevelUp.FirstSkillGuaranteed && !hasActive && Remaining("newSkill")) { var c = Take("newSkill"); if (c != null) outL.Add(c); }
            int guard = 0;
            while (outL.Count < n && guard++ < 50)
            {
                var cat = PickCat();
                if (cat == null) break;
                if (outL.Count == n - 1 && outL.All(c => c.Type == cat)) cat = PickCat(cat) ?? cat;
                var ch = Take(cat);
                if (ch != null) outL.Add(ch);
            }
            return rng.Shuffle(outL);
        }

        /// <summary>선택 적용. 반환: 실제로 바뀐 슬롯 인덱스(새 액티브) 또는 -1</summary>
        public static int ApplyChoice(BuildState st, Choice c, int? replaceSlot = null)
        {
            if (c.CardId != null) { Skills.AddCard(st.Cards, c.CardId); return -1; }
            if (c.Type == "passive") { if (!st.Skills.Contains(c.SkillId)) st.Skills.Add(c.SkillId); return -1; }
            var i = st.Slots.IndexOf(null);
            if (c.Replace || i < 0)
            {
                i = replaceSlot ?? -1;
                if (i < 0 || i >= st.Slots.Count) return -1;
                var old = st.Slots[i];
                if (!string.IsNullOrEmpty(old)) { st.Skills = st.Skills.Where(s => s != old).ToList(); Skills.RemoveSkillCards(st.Cards, old); }
            }
            st.Slots[i] = c.SkillId;
            if (!st.Skills.Contains(c.SkillId)) st.Skills.Add(c.SkillId);
            return i;
        }

        /// <summary>선택지 표시용 정보</summary>
        public static ChoiceInfoResult ChoiceInfo(Choice c)
        {
            if (c.CardId != null) { var card = GameData.GetCard(c.CardId); return new ChoiceInfoResult { SkillId = card.Skill, Card = card }; }
            return new ChoiceInfoResult { SkillId = c.SkillId };
        }
    }
}
