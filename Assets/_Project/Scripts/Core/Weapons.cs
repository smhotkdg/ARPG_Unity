// weapons.ts — 무기 종류 · 주력 스킬 · 태그 잠금
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public class SwapPreviewResult
    {
        public string CurMain, NextMain;
        public bool MainChanges, TagChanges;
        public List<string> Locked;
        public double RestoredCards;
    }

    public static class Weapons
    {
        public const string UNARMED_MAIN = "fists";

        public static string WeaponTypeOf(EquipItem item)
        {
            if (item == null) return null;
            var t = GameData.GetBase(item.BaseId).WeaponType;
            return string.IsNullOrEmpty(t) ? null : t;
        }
        /// <summary>u0.17.0 바탕 hands가 있으면 그것 (형태마다 다름), 없으면 계열 twoHanded</summary>
        public static bool IsTwoHanded(EquipItem item) { var t = WeaponTypeOf(item); return t != null && WeaponForms.HandsOf(GameData.GetBase(item.BaseId)) == 2; }
        /// <summary>장착 무기의 태그 (무기 없음 = 근접)</summary>
        public static string WeaponTag(Equipment eq)
        {
            var t = WeaponTypeOf(eq.Get("weapon"));
            return t != null ? GameData.WEAPON_TYPES[t].Tag : "melee";
        }
        /// <summary>주력 스킬 굴림 (무기 종류 후보 가중치)</summary>
        public static string RollMainSkill(Rng rng, string type, string exclude = null, string baseId = null)
        {
            var w = (baseId != null ? WeaponForms.MainsOf(GameData.GetBase(baseId)) : GameData.WEAPON_TYPES[type].Mains).Clone();
            if (!string.IsNullOrEmpty(exclude) && w.Count > 1) w.Remove(exclude);
            return rng.Weighted(w);
        }
        /// <summary>현재 주력 스킬</summary>
        public static string MainSkillOf(Equipment eq)
        {
            var w = eq.Get("weapon");
            if (w == null || WeaponTypeOf(w) == null) return UNARMED_MAIN;
            return w.MainSkill ?? WeaponForms.MainsOf(GameData.GetBase(w.BaseId)).KeysInOrder()[0];
        }
        /// <summary>이 무기 태그로 쓸 수 있는 스킬인가 (공용은 항상)</summary>
        public static bool SkillUsable(string skillId, string tag)
        {
            var t = GameData.GetSkill(skillId).Tag;
            return t == "common" || t == tag;
        }
        /// <summary>비활성 카드: 지금 주력이 아닌 주력 스킬에 묶여 보관 중인 카드 수</summary>
        public static double InactiveMainCards(JsDict<double> cards, string currentMain)
        {
            double n = 0;
            foreach (var kv in cards)
            {
                var skill = kv.Key.Split('.')[0];
                if (skill != currentMain && GameData.GetSkill(skill).Kind == "main") n += kv.Value;
            }
            return n;
        }
        /// <summary>무기 교체 미리보기</summary>
        public static SwapPreviewResult SwapPreview(Equipment eq, EquipItem next, List<string> owned, JsDict<double> cards)
        {
            var curMain = MainSkillOf(eq);
            var nextEq = eq.Clone(); nextEq["weapon"] = next;
            var nextMain = MainSkillOf(nextEq);
            string tag = WeaponTag(nextEq), curTag = WeaponTag(eq);
            var locked = owned.Where(s => GameData.GetSkill(s).Kind != "main" && SkillUsable(s, curTag) && !SkillUsable(s, tag)).ToList();
            var restored = Skills.CardsOfSkill(nextMain).Aggregate(0.0, (s, c) => s + cards.Get(c.Id, 0));
            return new SwapPreviewResult { CurMain = curMain, NextMain = nextMain, MainChanges = curMain != nextMain, Locked = locked, RestoredCards = restored, TagChanges = tag != curTag };
        }
    }
}
