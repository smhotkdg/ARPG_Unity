// combat.ts — v0.15.0 전투 규칙: 기력 생성 · 무력화 게이지 · 피격 반응 단계 · 상태 반응 판정 · 피해 숫자 합산 · 학살 연쇄
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class ReactionDef
    {
        public string Id, Name, Color, Sfx, BoostStat, Description;
        public List<string> Need = new List<string>(), Hit = new List<string>();
        public double Cooldown;
        public double? DamagePct, Radius, ShardPct, BurstMul, FieldPct, FieldTime, KnockdownMul;
    }
    public class StaggerState { public double Value, Max, Until, ImmuneUntil, LastHit; }
    public class StatusSet { public bool Frozen, Bleed, Burn, Poison, Stun, Staggered, Knockdown; }
    public class HitFlags { public bool Strong, Crit, Execute, Trap, Fire, Poison; }
    public class MergeEntry { public double Key, Total; public bool Crit; public string Kind; public double Start, Last; }
    public class MergeResult { public string Action; public MergeEntry Entry; }

    public static class Combat
    {
        public static readonly JObject COMBAT_CFG = Db.Raw("combat");
        static double C(string a, string b) => (double)COMBAT_CFG[a][b];
        static readonly JObject REACTIONS = Db.Raw("reactions");
        public static readonly List<ReactionDef> REACTION_DEFS = Json.To<List<ReactionDef>>(REACTIONS["reactions"]);
        public static readonly HashSet<string> EXECUTE_SKILLS = new HashSet<string>(REACTIONS["executeSkills"].Select(x => (string)x));
        public static ReactionDef GetReaction(string id) => REACTION_DEFS.FirstOrDefault(r => r.Id == id);

        // ---------------- 자원 루프 ----------------
        /// <summary>주력 스킬 한 번 휘두름에서 index번째(0부터) 적중 대상이 주는 기력</summary>
        public static double ManaFromHit(int index, double gainedSoFar, bool ranged = false, double genPct = 0)
        {
            var b = index == 0 ? C("resource", "perHit") : C("resource", "perExtraTarget");
            var mul = (ranged ? C("resource", "rangedMul") : 1) * (1 + genPct / 100);
            var cap = C("resource", "maxPerSwing") * (1 + genPct / 100);
            return Math.Max(0, Math.Min(b * mul, cap - gainedSoFar));
        }

        // ---------------- 무력화 게이지 ----------------
        /// <summary>kind: elite | boss</summary>
        public static StaggerState NewStagger(double maxHp, string kind) =>
            new StaggerState { Value = 0, Max = Math.Max(1, maxHp * (double)COMBAT_CFG["stagger"]["hpRatio"][kind]), Until = 0, ImmuneUntil = 0, LastHit = -99 };
        /// <summary>게이지에 amount를 쌓는다. 반환: 이번에 가득 차서 무력화가 시작됐는지</summary>
        public static bool AddStagger(StaggerState s, double amount, double now, string kind)
        {
            if (now < s.Until || amount <= 0) return false;
            var mul = now < s.ImmuneUntil ? C("stagger", "immuneGainMul") : 1;
            s.Value = Math.Min(s.Max, s.Value + amount * mul);
            s.LastHit = now;
            if (s.Value >= s.Max)
            {
                s.Value = 0;
                s.Until = now + (double)COMBAT_CFG["stagger"]["duration"][kind];
                s.ImmuneUntil = s.Until + C("stagger", "immuneTime");
                return true;
            }
            return false;
        }
        /// <summary>시간 경과: 한동안 맞지 않으면 게이지가 줄어든다</summary>
        public static void DecayStagger(StaggerState s, double now, double dt)
        {
            if (now - s.LastHit > C("stagger", "decayDelay") && s.Value > 0) s.Value = Math.Max(0, s.Value - s.Max * C("stagger", "decayPerSec") * dt);
        }
        public static bool IsStaggered(StaggerState s, double now) => s != null && now < s.Until;

        // ---------------- 피격 반응 단계 ----------------
        /// <summary>피해량 ÷ 최대 체력 → none | flinch | push | knockdown</summary>
        public static string HitTier(double dmg, double maxHp, bool strong = false, bool canFall = true)
        {
            var r = dmg / Math.Max(1, maxHp);
            var kd = C("reactions", "knockdown") * (strong ? C("reactions", "strongKnockdownMul") : 1);
            if (r >= kd && canFall) return "knockdown";
            if (r >= C("reactions", "push")) return "push";
            if (r >= C("reactions", "flinch")) return "flinch";
            return "none";
        }
        public static bool IsOverkill(double dmg, double hpBefore) => hpBefore > 0 && dmg >= hpBefore * C("overkill", "mul");

        // ---------------- 상태 반응 ----------------
        static bool StatusHas(StatusSet st, string k)
        {
            switch (k)
            {
                case "frozen": return st.Frozen; case "bleed": return st.Bleed; case "burn": return st.Burn; case "poison": return st.Poison;
                case "stun": return st.Stun; case "staggered": return st.Staggered; case "knockdown": return st.Knockdown; default: return false;
            }
        }
        static bool HitHas(HitFlags h, string k)
        {
            switch (k)
            {
                case "strong": return h.Strong; case "crit": return h.Crit; case "execute": return h.Execute; case "trap": return h.Trap;
                case "fire": return h.Fire; case "poison": return h.Poison; default: return false;
            }
        }
        /// <summary>대상 상태 + 이번 타격 → 일어나는 반응들 (cooldown은 호출 쪽에서)</summary>
        public static List<ReactionDef> ReactionsFor(StatusSet st, HitFlags hit, List<ReactionDef> defs = null)
        {
            defs ??= REACTION_DEFS;
            return defs.Where(d => d.Need.All(k => k.Split('|').Any(x => StatusHas(st, x))) && d.Hit.All(k => HitHas(hit, k))).ToList();
        }

        // ---------------- 피해 숫자 ----------------
        /// <summary>mode: all | merged | crit | off</summary>
        public static bool ShowDamageNumber(string mode, bool crit = false, string kind = null, bool player = false)
        {
            if (player) return mode != "off";
            if (mode == "off") return false;
            if (mode == "crit") return crit || (kind != null && kind != "normal");
            return true;
        }
    }

    /// <summary>같은 대상의 피해를 window초 안이면 하나로 합친다</summary>
    public class DamageMerger
    {
        readonly Dictionary<double, MergeEntry> open = new Dictionary<double, MergeEntry>();
        readonly List<double> order = new List<double>();
        readonly double window;
        public DamageMerger(double? window = null) { this.window = window ?? (double)Combat.COMBAT_CFG["damageNumbers"]["mergeWindow"]; }
        public MergeResult Add(double key, double amount, double now, bool crit = false, string kind = null)
        {
            kind ??= "normal";
            if (open.TryGetValue(key, out var e) && now - e.Start <= window && e.Kind == kind)
            {
                e.Total += amount; e.Crit = e.Crit || crit; e.Last = now;
                return new MergeResult { Action = "update", Entry = e };
            }
            var n = new MergeEntry { Key = key, Total = amount, Crit = crit, Kind = kind, Start = now, Last = now };
            if (!open.ContainsKey(key)) order.Add(key);
            open[key] = n;
            return new MergeResult { Action = "new", Entry = n };
        }
        public void Prune(double now)
        {
            foreach (var k in order.ToList()) if (now - open[k].Start > window * 4) { open.Remove(k); order.Remove(k); }
        }
    }

    /// <summary>학살 연쇄</summary>
    public class MassacreChain
    {
        public double Count = 0, Last = -99, BonusXp = 0;
        readonly double window, minShow, xpPerKillPct, maxXpPct;
        public MassacreChain()
        {
            var c = Combat.COMBAT_CFG["massacre"];
            window = (double)c["window"]; minShow = (double)c["minShow"]; xpPerKillPct = (double)c["xpPerKillPct"]; maxXpPct = (double)c["maxXpPct"];
        }
        /// <summary>처치 1회. 반환: 이번 처치의 추가 경험치 배율(%)</summary>
        public double Kill(double now)
        {
            if (now - Last > window) { Count = 0; BonusXp = 0; }
            Count++; Last = now;
            return Count >= 3 ? Math.Min(maxXpPct, xpPerKillPct * (Count - 2)) : 0;
        }
        /// <summary>연쇄가 끊겼으면 결과(처치 수) 반환 후 초기화</summary>
        public double? Expire(double now)
        {
            if (Count >= minShow && now - Last > window) { var n = Count; Count = 0; return n; }
            if (Count > 0 && now - Last > window) Count = 0;
            return null;
        }
    }
}
