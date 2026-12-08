// 처치 시 — SkillRunner 일부 (u0.12.0에서 동작 그대로 나눔)
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using Prm = Game.Core.JsDict<double>;

namespace Game.Sim
{
    public partial class SkillRunner
    {
        // ================= 처치 시 =================
        public void OnKill(Monster m)
        {
            if (run.PassiveOn("kill_haste"))
            {
                var q = run.PassiveParams("kill_haste"); var atk = run.PassiveMod("kill_haste", "hasteAttack");
                p.HasteUntil = w.Time + q["duration"];
                p.Buffs = p.Buffs.Where(b => b.Id != "haste").ToList();
                var eff = new List<Effect> { new Effect("moveSpeedPct", JsMath.Round(q["moveSpeedPct"])) };
                if (atk != null) eff.Add(new Effect("attackSpeedPct", atk["attackSpeedPct"]));
                p.Buffs.Add(new Buff { Id = "haste", Until = p.HasteUntil, Effects = eff });
                w.MarkStatsDirty();
            }
            var hk = run.PassiveMod("lifesteal", "healOnKill");
            if (hk != null) w.HealPlayer(p.MaxHp * hk["pct"] / 100);
            var ex = Mod("battle_cry", "extendOnKill");
            var cry = p.Buffs.FirstOrDefault(b => b.Id == "battle_cry");
            if (ex != null && cry != null && run.Skills.Contains("battle_cry")) cry.Until += ex["seconds"];
            if (m.MarkedUntil > w.Time && Mod("mark", "spreadOnKill") != null)
            {
                var next = JsSort.Sort(w.Monsters.Where(o => !o.Dead && o != m && Iso.Dist(o.Pos, m.Pos) < 6).ToList(), (a, b) => Iso.Dist(a.Pos, m.Pos) - Iso.Dist(b.Pos, m.Pos)).FirstOrDefault();
                if (next != null) MarkTransfer(m, next);
            }
        }
        void MarkTransfer(Monster from, Monster to)
        {
            var q = Params("mark");
            to.MarkedUntil = w.Time + R(q, "duration"); to.PatternData["markCrit"] = from.PatternData.Get("markCrit", 0);
            Vuln(to, R(q, "vuln"), R(q, "duration"));
            w.Fx.Beam(from.X, from.Y, to.X, to.Y, 0xff70d0, 3, 220);
            w.Fx.Ring(to.X, to.Y, 1.0, 0xff70d0, 300, true);
        }

        public static Vec NormDir(Vec from, Vec to)
        {
            double dx = to.X - from.X, dy = to.Y - from.Y; var d = JsMath.Hypot(dx, dy);
            if (d < 0.01) return new Vec(0.707, 0.707);
            return new Vec(dx / d, dy / d);
        }
        public static Vec ClampTarget(Vec from, Vec to, double max)
        {
            var d = Iso.Dist(from, to);
            if (d <= max) return to.Copy();
            return new Vec(from.X + ((to.X - from.X) / d) * max, from.Y + ((to.Y - from.Y) / d) * max);
        }
    }
}
