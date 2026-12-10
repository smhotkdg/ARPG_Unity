// u0.16.0 연쇄 엔진 데이터 (cascade.json · combos.json) + 엔진 비의존 판정(조합 충족·반응 찾기).
// 실행(대기열·타격·연출)은 Sim/Cascade/CascadeEngine. 파일이 없으면(골든 고정 사본) 빈 값으로 둔다.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class CascadeLimits
    {
        public double MaxDepth = 8, ChildCap = 4, EventsPerFrame = 64, QueueMax = 256, SameTargetCooldown = 0.12, DepthDamage = 0.85, HopsPerCascade = 48, FrameDamageCapMul = 60, ComboCooldown = 2;
    }
    public class CascadeReactionDef
    {
        public string Id, Name, Description, Color;
        public List<string> Need = new List<string>();
        public double? Pct, Radius, Vuln, VulnTime, Range, Max, Freeze, BurstMul, HealPct, Cooldown;
    }
    public class ComboReq { public List<string> Tags, Elements, Items, Reactions; public double? MinDepth; /// <summary>u0.18.0 스킬 오브젝트 상호작용 id (interactions.json)</summary>
        public List<string> Interactions; }
    public class ComboExplode { public double Radius, Pct; }
    public class ComboBonus { public double? DamagePct, HealPct, Mana; public ComboExplode Explode; }
    public class ComboDef
    {
        public string Id, Name, Banner, Hint, Color;
        public ComboReq Requires = new ComboReq();
        public ComboBonus Bonus = new ComboBonus();
    }
    /// <summary>한 연쇄에서 지금까지 일어난 것 (조합 판정용)</summary>
    public class CascadeTrace
    {
        public readonly HashSet<string> Tags = new HashSet<string>();
        public readonly HashSet<string> Elements = new HashSet<string>();
        public readonly HashSet<string> Reactions = new HashSet<string>();
        /// <summary>u0.18.0 일어난 상호작용</summary>
        public readonly HashSet<string> Interactions = new HashSet<string>();
        public int MaxDepth;
        public void Clear() { Tags.Clear(); Elements.Clear(); Reactions.Clear(); Interactions.Clear(); MaxDepth = 0; }
    }

    public static class CascadeData
    {
        static JObject Try(string name) { try { return Db.Raw(name); } catch (Exception) { return null; } }
        static JObject CASCADE = Try("cascade");
        static JObject COMBO_FILE = Try("combos");

        public static CascadeLimits LIMITS = CASCADE?["limits"] != null ? Json.To<CascadeLimits>(CASCADE["limits"]) : new CascadeLimits();
        public static List<CascadeReactionDef> REACTIONS = CASCADE?["reactions"] != null ? Json.To<List<CascadeReactionDef>>(CASCADE["reactions"]) : new List<CascadeReactionDef>();
        public static JObject STATUSES = (CASCADE?["statuses"] as JObject) ?? new JObject();
        public static JsDict<string> ELEMENT_STATUS = CASCADE?["elementStatus"] != null ? Json.To<JsDict<string>>(CASCADE["elementStatus"]) : new JsDict<string>();
        public static JsDict<ChainMod> MOD_DEFAULTS = CASCADE?["mods"] != null ? Json.To<JsDict<ChainMod>>(CASCADE["mods"]) : new JsDict<ChainMod>();
        public static JObject DROPS = (CASCADE?["drops"] as JObject) ?? new JObject();
        public static List<ComboDef> COMBOS = COMBO_FILE?["combos"] != null ? Json.To<List<ComboDef>>(COMBO_FILE["combos"]) : new List<ComboDef>();

        public static string[] MOD_KINDS = { "chain", "bounce", "split", "spread", "detonate", "tether", "echo", "pull" };

        public static double Status(string id, string key, double d = 0) => STATUSES[id]?[key] is JValue v ? (double)v : d;
        public static double Drop(string key, double d = 0) => DROPS[key] is JValue v ? (double)v : d;
        public static string StatusOfElement(string el) => el != null ? ELEMENT_STATUS.Get(el) : null;
        public static CascadeReactionDef GetReaction(string id) => REACTIONS.FirstOrDefault(r => r.Id == id);
        public static ComboDef GetCombo(string id) => COMBOS.FirstOrDefault(c => c.Id == id);

        /// <summary>빈 값을 cascade.json mods 기본값으로 채운 사본. extraN = 카드·반지가 더하는 연쇄 수</summary>
        public static ChainMod Resolve(ChainMod m, double extraN = 0)
        {
            var d = MOD_DEFAULTS.Get(m.Mod) ?? new ChainMod();
            var r = m.Clone();
            r.N = (m.N ?? d.N ?? 1) + extraN; r.Range ??= d.Range ?? 4; r.Radius ??= d.Radius ?? 2; r.Pct ??= d.Pct ?? 50;
            r.Delay ??= d.Delay ?? 0.4; r.Mul ??= d.Mul ?? 50; r.Interval ??= d.Interval ?? 0.4; r.Force ??= d.Force ?? 0.8; r.Share ??= d.Share ?? 50;
            return r;
        }

        /// <summary>대상이 가진 상태로 일어나는 연쇄 반응 (cascade.json 순서)</summary>
        public static List<CascadeReactionDef> ReactionsFor(ICollection<string> statuses)
        {
            var o = new List<CascadeReactionDef>();
            foreach (var r in REACTIONS) if (r.Need.All(statuses.Contains)) o.Add(r);
            return o;
        }

        /// <summary>조합 조건: 모든 칸이 만족해야 한다. tags의 "a|b"는 둘 중 하나</summary>
        public static bool Satisfied(ComboDef c, CascadeTrace t, ICollection<string> items)
        {
            var q = c.Requires; if (q == null) return false;
            if (q.MinDepth is double md && t.MaxDepth < md) return false;
            if (q.Tags != null) foreach (var tag in q.Tags) if (!tag.Split('|').Any(t.Tags.Contains)) return false;
            if (q.Elements != null) foreach (var e in q.Elements) if (!t.Elements.Contains(e)) return false;
            if (q.Reactions != null) foreach (var r in q.Reactions) if (!t.Reactions.Contains(r)) return false;
            if (q.Items != null) foreach (var i in q.Items) if (items == null || !items.Contains(i)) return false;
            if (q.Interactions != null) foreach (var i in q.Interactions) if (!t.Interactions.Contains(i)) return false;
            return true;
        }
    }
}
