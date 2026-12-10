// resonance.ts — 주문 공명 · 도감 마일스톤
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class ResonanceDef
    {
        public string Id, Name, Special, Description;
        public List<string> Runewords = new List<string>();
        public List<Effect> Effects = new List<Effect>();
        public JsDict<double> Params;
    }
    public class MilestoneReward { public string Type; public double Cols, Rows, Amount; public string Title; }
    public class MilestoneDef { public double Count; public MilestoneReward Reward; public string Text; }
    public class MilestoneBonuses { public int SafeCols, SafeRows; public double RunePouch, StashRows; public string Title; }

    public static class Resonance
    {
        public static List<ResonanceDef> RESONANCES = Db.Get<List<ResonanceDef>>("resonance", "resonances");
        public static ResonanceDef GetResonance(string id) => RESONANCES.FirstOrDefault(r => r.Id == id);

        /// <summary>착용 장비로 활성화된 공명</summary>
        public static List<ResonanceDef> ActiveResonances(Equipment eq)
        {
            var worn = new HashSet<string>(Slots.SLOTS.Select(s => eq.Get(s)?.Runeword).Where(x => !string.IsNullOrEmpty(x)));
            return RESONANCES.Where(r => worn.Contains(r.Runewords[0]) && worn.Contains(r.Runewords[1])).ToList();
        }
        /// <summary>이 고대 주문이 참여하는 공명</summary>
        public static List<ResonanceDef> ResonancesOf(string runewordId) => RESONANCES.Where(r => r.Runewords.Contains(runewordId)).ToList();

        // ---------- 도감 마일스톤 ----------
        public static List<MilestoneDef> MILESTONES = Db.Get<List<MilestoneDef>>("milestones", "milestones");
        static JObject Facilities = Db.Raw("facilities");
        static JObject Blacksmith = Db.Raw("blacksmith");

        /// <summary>도감 등록 수 = 발견한 고대 주문 + 발견한 공명</summary>
        public static int CodexCount(Profile p) => p.Codex.Count + p.Resonances.Count;
        public static int CodexTotal() => GameData.RUNEWORDS.Count + RESONANCES.Count;
        public static List<MilestoneDef> UnlockedMilestones(Profile p) => MILESTONES.Where(m => CodexCount(p) >= m.Count).ToList();
        public static MilestoneDef NextMilestone(Profile p) => MILESTONES.FirstOrDefault(m => CodexCount(p) < m.Count);

        /// <summary>마일스톤 보상 합산</summary>
        public static MilestoneBonuses GetMilestoneBonuses(Profile p)
        {
            var b = new MilestoneBonuses { SafeCols = GameData.ECONOMY.SafePouch.Cols, SafeRows = GameData.ECONOMY.SafePouch.Rows };
            foreach (var m in UnlockedMilestones(p))
            {
                var r = m.Reward;
                if (r.Type == "safePouch") { b.SafeCols = (int)Math.Max(b.SafeCols, r.Cols); b.SafeRows = (int)Math.Max(b.SafeRows, r.Rows); }
                else if (r.Type == "runePouch") b.RunePouch += r.Amount;
                else if (r.Type == "stashRows") b.StashRows += r.Amount;
                else if (r.Type == "title") b.Title = r.Title;
            }
            return b;
        }
        /// <summary>마일스톤을 프로필에 반영 (여러 번 호출해도 같은 결과). 새로 열린 마일스톤 반환</summary>
        public static List<MilestoneDef> ApplyMilestones(Profile p, int? prevCount = null)
        {
            var b = GetMilestoneBonuses(p);
            p.SafePouch.Resize(b.SafeCols, b.SafeRows);
            var rowsArr = (JArray)Facilities["facilities"]["stash"]["effects"]["rows"];
            var lvl = p.Facilities.Get("stash", 0);
            var facRows = JsList.At(rowsArr.Select(x => (double)x).ToList(), lvl, double.NaN);
            if (double.IsNaN(facRows)) facRows = 0;
            var rows = GameData.ECONOMY.Stash.Rows + p.StashUpgrades * (double)Blacksmith["stashExpand"]["rowsPerPurchase"] + b.StashRows + facRows + WeaponCodex.StashRows(p);
            p.Stash.Resize(p.Stash.Cols, (int)rows);
            p.Title = b.Title ?? WeaponCodex.Title(p);   // u0.17.0 무기 도감 칭호는 해독 도감 칭호가 없을 때
            return prevCount == null ? new List<MilestoneDef>() : MILESTONES.Where(m => m.Count > prevCount && m.Count <= CodexCount(p)).ToList();
        }

        /// <summary>공명 도감 등록. 처음이면 true</summary>
        public static bool DiscoverResonance(Profile p, string id)
        {
            if (p.Resonances.Contains(id)) return false;
            p.Resonances.Add(id);
            p.ResonanceHints[id] = 2;
            return true;
        }
    }
}
