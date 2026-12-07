// game/Procs.ts — 장비 발동 스킬: 적중·피격·처치·구르기·구급 상자 사용 시 확률 발동
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    public class ProcSystem
    {
        const double ICD = 0.35;
        readonly Dictionary<string, double> last = new Dictionary<string, double>();
        public readonly JsDict<double> Fired = new JsDict<double>();
        readonly World w; readonly SkillRunner runner;
        static Rng rng => GlobalRng.Instance;
        public ProcSystem(World w, SkillRunner runner) { this.w = w; this.runner = runner; }

        public void Trigger(string kind, Monster target = null)
        {
            var sp = w.Specials; if (sp == null) return;
            foreach (var pr in sp.Procs)
            {
                if (pr.Trigger != kind) continue;
                var mul = w.Run.PassiveOn("trigger_habit") ? 1 + w.Run.PassiveParams("trigger_habit")["procMul"] / 100 : 1;
                if (!rng.Chance(pr.Chance * mul / 100)) continue;
                var t = w.Time;
                if (t - (last.TryGetValue(pr.Skill, out var l) ? l : -9) < ICD) continue;
                last[pr.Skill] = t;
                Cast(pr.Skill, target);
            }
        }

        public void Cast(string id, Monster target)
        {
            var p = w.Player; var def = GameData.GetSkill(id);
            var q = Skills.SkillParams(id, new JsDict<double>(), new JsDict<double>());
            Fired[id] = Fired.Get(id, 0) + 1;
            w.Fx.FloatingText(p.X, p.Y, p.View.Height + 26, $"발동: {def.Name}", def.Color ?? "#ffe0a0", 13);
            var color = World.Hex(def.Color ?? "#ffffff");
            void Hit(Monster m, double pct) => w.PlayerHit(m, pct / 100, new HitOptions { Skill = true, FromProc = true, Color = def.Color, Knockback = 0.2, Hitstop = 20 });
            var at = target != null && !target.Dead ? new Vec(target.X, target.Y) : new Vec(p.X, p.Y);
            switch (id)
            {
                case "arrow_rain": case "tremor": case "explosive_arrow":
                    runner.CastActive(id, target, at); return;
                case "proc_scarabs":
                    {
                        var ms = JsSort.Sort(w.Monsters.Where(m => !m.Dead && m.Breakable == null && Iso.Dist(m.Pos, p.Pos) <= q["range"]).ToList(), (a, b) => Iso.Dist(a.Pos, p.Pos) - Iso.Dist(b.Pos, p.Pos)).Take((int)q["count"]).ToList();
                        foreach (var m in ms)
                        {
                            var d = JsMath.Hypot(m.X - p.X, m.Y - p.Y); if (d == 0) d = 1;
                            w.FirePlayerProjectile(p.Pos, new Vec((m.X - p.X) / d, (m.Y - p.Y) / d), 8, q["range"], (o, _) => Hit(o, q["damage"]), 0.35, 0, "spark", color, null, 1.4);
                        }
                        return;
                    }
                case "proc_curse_chain":
                    {
                        var cur = target != null && !target.Dead ? target : w.Monsters.FirstOrDefault(m => !m.Dead && m.Breakable == null && Iso.Dist(m.Pos, p.Pos) < 5);
                        var done = new HashSet<int>(); Vec from = p.Pos;
                        for (int k = 0; k < q["jumps"] && cur != null; k++)
                        {
                            done.Add(cur.Id);
                            w.Fx.Beam(from.X, from.Y, cur.X, cur.Y, color, 4, 220);
                            Hit(cur, q["damage"]); cur.SlowUntil = Math.Max(cur.SlowUntil, w.Time + q["slow"]);
                            from = cur.Pos;
                            var c0 = cur;
                            cur = JsSort.Sort(w.Monsters.Where(m => !m.Dead && m.Breakable == null && !done.Contains(m.Id) && Iso.Dist(m.Pos, c0.Pos) < 4).ToList(), (a, b) => Iso.Dist(a.Pos, c0.Pos) - Iso.Dist(b.Pos, c0.Pos)).FirstOrDefault();
                        }
                        return;
                    }
                case "proc_sandstorm": case "proc_venom":
                    {
                        var c = id == "proc_venom" ? at : new Vec(p.X, p.Y);
                        w.Fx.Ring(c.X, c.Y, q["radius"], color, 400, true);
                        w.AddField(new GroundField { Pts = new List<Vec> { c }, R = q["radius"], DpsMul = (q["damage"] / 100) * 2, Until = w.Time + q["duration"], Tick = 0.5, Color = color, Status = id == "proc_venom" ? "poison" : null });
                        for (double s = 0; s < q["duration"]; s += 0.5) w.Schedule(s, () =>
                        {
                            foreach (var m in w.MonstersInRadius(c.X, c.Y, q["radius"])) if (m.Breakable == null) m.SlowUntil = Math.Max(m.SlowUntil, w.Time + 0.6);
                            w.Fx.Dust(c.X + rng.Range(-1, 1), c.Y + rng.Range(-1, 1), 2, 0.8);
                        });
                        return;
                    }
                case "proc_sun_flare":
                    {
                        w.Fx.Ring(p.X, p.Y, q["radius"], color, 380, true); w.Fx.ScreenFlash(0xfff0a0, 0.1, 120);
                        foreach (var m in w.MonstersInRadius(p.X, p.Y, q["radius"])) if (m.Breakable == null) { Hit(m, q["damage"]); m.StunUntil = Math.Max(m.StunUntil, w.Time + q["stun"]); }
                        return;
                    }
                case "proc_frost_nova":
                    {
                        w.Fx.Ring(p.X, p.Y, q["radius"], color, 420, true);
                        foreach (var m in w.MonstersInRadius(p.X, p.Y, q["radius"])) if (m.Breakable == null) { w.PlayerHit(m, q["damage"] / 100, new HitOptions { Skill = true, FromProc = true, Color = "#9fd8ff", Elemental = false }); if (!m.Dead) w.Freeze(m, q["freeze"]); }
                        return;
                    }
            }
        }
    }
}
