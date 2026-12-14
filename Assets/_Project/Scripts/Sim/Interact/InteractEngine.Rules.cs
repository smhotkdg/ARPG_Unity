// u0.18.0 상호작용 규칙 19종의 결과 (interactions.json의 id 칸 = 여기 case). 수치는 규칙 params.
// 새 규칙 추가: interactions.json에 줄을 넣고 → 여기 case 하나 → combos.json에 같은 id 조합(선택) → InteractionTests가 자동으로 늘어난다.
using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Sim
{
    public partial class InteractEngine
    {
        /// <summary>회오리 원소 변신 (흡수 원소 수만큼만)</summary>
        static readonly HashSet<string> TORNADO_ELEMENT = new HashSet<string> { "fire_tornado", "storm_tornado", "blizzard", "plague_cyclone", "sand_storm", "blood_whirl" };

        public int AbsorbCap(SkillObject o) => (int)o.Data.Get("absorb", 1);

        bool Applicable(InteractRuleDef r, SkillObject a, InteractSource b)
        {
            if (TORNADO_ELEMENT.Contains(r.Id))
            {
                if (a.Variants.Contains(r.Id)) return false;
                if (a.Absorbed.Count >= AbsorbCap(a)) return false;
                if (r.Id == "plague_cyclone" && b.Obj != null && b.Obj.Kind == "tornado") return false;
                return true;
            }
            switch (r.Id)
            {
                case "mega_tornado": return b.Obj != null && b.Obj.Kind == "tornado" && b.Obj != a;
                case "void_vortex": return b.Obj != null && b.Obj.Kind == "void" && !b.Obj.Variants.Contains(r.Id);
                case "supercell": return !a.Variants.Contains(r.Id) && b.Obj != null;
                case "orbit_storm": return !a.Variants.Contains(r.Id) && b.Obj != null;
                case "burning_swarm": return !a.Variants.Contains(r.Id);
                case "black_ice": return a.Kind == "puddle_water";
                case "inferno_field": return !b.Tags.Contains("meteor");   // 유성은 대폭발이 먼저
                case "conduction_field": return a.Kind == "puddle_water";
                case "tailwind": return b.Proj != null && !b.Proj.Tailwind;
                case "prism_split":
                    if (b.Proj != null) return b.Proj.Reflect < r.P("maxReflect", 5) && !b.Proj.Split.Contains(a.Id);
                    return b.Obj != null && b.Obj.Kind == "beam" && b.Obj.Data.Get("ray", 0) == 0;
                case "refraction": return b.Obj != null && b.Obj.Kind == "beam" && b.Obj.Data.Get("ray", 0) == 0;
                default: return true;
            }
        }

        void Apply(InteractRuleDef r, SkillObject a, InteractSource b)
        {
            var col = World.Hex(r.Color ?? "#ffffff");
            if (TORNADO_ELEMENT.Contains(r.Id))
            {
                a.Variants.Add(r.Id);
                if (r.Element != null) { a.Absorbed.Add(r.Element); a.Tags.Add(r.Element); a.Element = r.Element; }
                a.Color = col;
                if (r.Id == "blizzard") a.R *= r.P("radiusMul", 1.4);
                if (r.Id == "blood_whirl") a.Pull *= r.P("pullMul", 2.2);
                if (r.Id == "plague_cyclone" && b.Obj != null && b.Obj.Kind == "swarm") { a.Data["swarm"] = a.Data.Get("swarm", 0) + b.Obj.Size; Kill(b.Obj); a.Tags.Add("swarm"); }
                w.Fx.Ring(a.X, a.Y, a.R * 1.3, col, 380, true);
                w.Fx.Sfx("combo_found", 0.5, 1.2);
                return;
            }
            switch (r.Id)
            {
                case "mega_tornado":
                    {
                        var o = b.Obj;
                        if (!a.Variants.Contains(r.Id)) { a.Scale *= r.P("scale", 1.8); a.R *= r.P("scale", 1.8); a.Pct *= r.P("pctMul", 1.3); a.Variants.Add(r.Id); }
                        a.Until = Math.Max(a.Until, o.Until) + r.P("addTime", 2);
                        foreach (var v in o.Variants) if (!a.Variants.Contains(v)) a.Variants.Add(v);
                        foreach (var e in o.Absorbed) if (!a.Absorbed.Contains(e)) { a.Absorbed.Add(e); a.Tags.Add(e); }
                        a.X = (a.X + o.X) / 2; a.Y = (a.Y + o.Y) / 2;
                        a.Vx = (a.Vx + o.Vx) / 2; a.Vy = (a.Vy + o.Vy) / 2;
                        if (a.Element == null) a.Element = o.Element;
                        Kill(o);
                        w.Fx.Ring(a.X, a.Y, a.R, col, 500, true); w.Fx.Shake(0.006, 160);
                        break;
                    }
                case "void_vortex":
                    {
                        // 회오리를 삼킨 공허: 더 넓게 오래 빨아들인 뒤 크게 터진다 (회오리 원소를 싣고)
                        var v = b.Obj; v.Variants.Add(r.Id);
                        v.Data["pullR"] = Math.Max(v.Data.Get("pullR", 3), r.P("pullRadius", 4));
                        v.Data["vortexPct"] = r.P("pct", 160);
                        v.R *= r.P("radiusMul", 1.6);
                        v.Fuse = Math.Max(v.Fuse, w.Time + r.P("pullTime", 1.2)); v.Until = v.Fuse + 0.2;
                        foreach (var e in a.Absorbed) if (!v.Absorbed.Contains(e)) v.Absorbed.Add(e);
                        v.Data["absorbed"] = v.Data.Get("absorbed", 0) + 2;
                        v.Color = col;
                        Kill(a);
                        break;
                    }
                case "supercell":
                    a.Variants.Add(r.Id); a.Host = b.Obj; a.RateMul *= r.P("rateMul", 2); a.Color = col;
                    break;
                case "conduction_field":
                    ConductAt(a.X, a.Y, a.R, r, b.Obj?.SkillId ?? a.SkillId, a.Depth, false);
                    break;
                case "inferno_field":
                    {
                        var rr = a.R * r.P("radiusMul", 1.5);
                        w.AddField(new GroundField { Pts = new List<Vec> { new Vec(a.X, a.Y) }, R = rr, DpsMul = r.P("dps", 0.6), Until = w.Time + r.P("time", 4), Tick = 0.5, Color = col, Status = "burn" });
                        Boom(a.X, a.Y, r.P("boomRadius", 2.2), r.P("boomPct", 120), a.SkillId ?? "oil_flask", "fire", a.Depth);
                        Kill(a);
                        break;
                    }
                case "fuse_chain":
                    Explode(a, true);
                    break;
                case "black_ice":
                    a.Kind = "ice"; a.Tags.Remove("puddle_water"); a.Tags.Add("ice"); a.Tags.Add("cold");
                    a.Variants.Add(r.Id); a.Until = Math.Max(a.Until, w.Time + r.P("time", 5)); a.Color = col;
                    a.Data["slip"] = 1; a.Data["knock"] = r.P("knockChance", 25); a.Data["vuln"] = r.P("vuln", 20);
                    break;
                case "prism_split": PrismSplit(r, a, b); break;
                case "refraction": Rays(a.X, a.Y, Ang(b.Obj.Dir), 360, (int)r.P("rays", 6), r.P("length", 2.5), r.P("pct", 35), b.Obj.SkillId ?? "sun_beam", "cold", col, a.Depth, true); break;
                case "burning_swarm":
                    a.Variants.Add(r.Id); a.Tags.Add("fire"); a.Element = "fire"; a.Color = col; a.Data["burnPct"] = r.P("burnPct", 25);
                    break;
                case "orbit_storm":
                    a.Variants.Add(r.Id); a.Host = b.Obj; a.OrbitR = r.P("orbitRadius", 1.4); a.Data["chain"] = r.P("chain", 2); a.Color = col;
                    break;
                case "meteor_blast":
                    Boom(a.X, a.Y, Math.Max(a.R, b.Obj?.R ?? 1) * r.P("radiusMul", 2), r.P("pct", 150), b.Obj?.SkillId ?? "meteor_shower", "fire", a.Depth);
                    Kill(a);
                    break;
                case "tailwind":
                    {
                        var p = b.Proj; p.Tailwind = true;
                        var mul = r.P("speedMul", 1.5); p.Vx *= mul; p.Vy *= mul; p.Ttl /= mul;   // 사거리는 그대로
                        p.Scale *= r.P("scaleMul", 1.5); p.Width *= r.P("scaleMul", 1.5);
                        w.Fx.Streak(p.X, p.Y, Math.Atan2(p.Vy, p.Vx), col);
                        break;
                    }
            }
        }

        // ---------------------------------------------------------------- 결과 도우미
        void Kill(SkillObject o) { o.Dead = true; }

        /// <summary>전도: 물 위(또는 젖은 적 주변) 적 전체 감전 + 피해, 첫 적에서 체인</summary>
        void ConductAt(double x, double y, double r, InteractRuleDef rule, string skillId, int depth, bool wetOnly)
        {
            Monster first = null; var sid = skillId ?? "thunderbolt";
            foreach (var m in w.MonstersInRadius(x, y, r))
            {
                if (wetOnly && !(m.WetUntil > w.Time)) continue;
                first ??= m;
                w.Fx.CascadeHop(x, y, m.X, m.Y, m.View.Height * 0.5, 1, "lightning", "chain");
                HitPlain(sid, m, rule.P("pct", 60), "lightning");
            }
            w.Fx.Ring(x, y, r, World.Hex(rule.Color ?? "#6ab0e8"), 360, true);
            if (first != null && !first.Dead && rule.P("chain", 0) > 0)
                w.Cascade.Start(first, "conduction_field", "lightning", new List<ChainMod> { new ChainMod { Mod = "chain", N = rule.P("chain", 2) } }, rule.P("pct", 60) * 0.6, 0);
        }

        void PrismSplit(InteractRuleDef r, SkillObject prism, InteractSource b)
        {
            var rays = (int)(HasItem("prism_ring") ? r.P("ringRays", 5) : r.P("rays", 3)) + ForkBonus();
            var col = World.Hex(r.Color ?? "#fff0a0");
            if (b.Proj != null)
            {
                var p = b.Proj; p.Split.Add(prism.Id);
                var sp = JsMath.Hypot(p.Vx, p.Vy); if (sp < 1e-6) return;
                var ang = Math.Atan2(p.Vy, p.Vx);
                for (int i = 0; i < rays - 1; i++)
                {
                    var off = (i % 2 == 0 ? 1 : -1) * (i / 2 + 1) * 25 * Math.PI / 180;
                    var d = new Vec(Math.Cos(ang + off), Math.Sin(ang + off));
                    var np = w.FirePlayerProjectile(new Vec(prism.X - d.X * 0.4, prism.Y - d.Y * 0.4), d, sp, Math.Max(1, p.Ttl * sp), p.OnHit, p.Width, p.Pierce, p.Texture, col, p.Spin, p.Scale, null);
                    np.Element = p.Element ?? "light"; np.Reflect = p.Reflect + 1; np.Split.Add(prism.Id); np.Tailwind = p.Tailwind;
                }
                p.Reflect++;
                w.Fx.Ring(prism.X, prism.Y, 0.8, col, 260, true);
                return;
            }
            Rays(prism.X, prism.Y, Ang(b.Obj.Dir), 60, rays, r.P("length", 5), r.P("pct", 45), b.Obj.SkillId ?? "sun_beam", "light", col, prism.Depth, false);
        }

        static double Ang(Vec d) => Math.Atan2(d.Y, d.X);

        /// <summary>한 점에서 짧은 광선 n갈래 (fan = 퍼지는 각도, 360 = 사방). 갈래 광선은 다시 갈라지지 않는다</summary>
        void Rays(double x, double y, double ang, double fanDeg, int n, double len, double pct, string skillId, string element, uint col, int depth, bool around)
        {
            n = Math.Max(1, n);
            for (int i = 0; i < n; i++)
            {
                var a = around ? ang + i * Math.PI * 2 / n : ang + (n == 1 ? 0 : (-fanDeg / 2 + fanDeg * i / (n - 1)) * Math.PI / 180);
                var d = new Vec(Math.Cos(a), Math.Sin(a));
                w.Fx.Beam(x, y, x + d.X * len, y + d.Y * len, col, 5, 200, 26);
                foreach (var m in w.Monsters)
                {
                    if (m.Dead) continue;
                    double rx = m.X - x, ry = m.Y - y; var along = rx * d.X + ry * d.Y;
                    if (along < 0 || along > len + m.Radius) continue;
                    if (Math.Abs(rx * d.Y - ry * d.X) > 0.45 + m.Radius) continue;
                    pending.Add(m);
                }
                foreach (var m in pending) HitPlain(skillId, m, pct, element);
                pending.Clear();
                var ray = Add(new SkillObject { Kind = "beam", X = x, Y = y, Dir = d, Len = len, Width = 0.3, R = 0, Until = w.Time + 0.15, SkillId = skillId, Color = col, Depth = depth });
                ray.Tags.Add("beam"); ray.Data["ray"] = 1;
            }
        }
        readonly List<Monster> pending = new List<Monster>();

        /// <summary>폭발 (피해 + 순간 접촉 explosion·fire → 폭발물 연쇄)</summary>
        public void Boom(double x, double y, double r, double pct, string skillId, string element, int depth)
        {
            var col = element == "fire" ? 0xff8a30u : 0xfff0c0u;
            w.Fx.Ring(x, y, r, col, 340, true); w.Fx.Ring(x, y, r * 1.2, 0xfff0c0, 300); w.Fx.Blast(x, y, r, element);
            w.Fx.Sparks(x, y, 20, col, 16, 1.3); w.Fx.Shake(0.006, 130); w.Fx.Sfx("skill_explode", 0.8);
            foreach (var m in w.MonstersInRadius(x, y, r)) HitPlain(skillId, m, pct, element, 0.6);
            var touchR = w.Run.PassiveOn("fuse_master") ? Math.Max(r, w.Run.PassiveParams("fuse_master").Get("radius", 3)) : r;
            Touch(x, y, touchR, depth, "explosion", "fire");
        }

        /// <summary>폭발물 터뜨리기 (도화선이 다 탔거나 불·폭발이 닿음)</summary>
        public void Explode(SkillObject o, bool chained)
        {
            if (o.Dead) return;
            o.Dead = true;
            var chainR = InteractData.Get("fuse_chain")?.P("chainRadius", 2.5) ?? 2.5;
            Boom(o.X, o.Y, o.R, o.Pct, o.SkillId ?? "dynamite_line", "fire", o.Depth);
            if (chained || w.Run.PassiveOn("fuse_master"))
            {
                var r = w.Run.PassiveOn("fuse_master") ? Math.Max(chainR, w.Run.PassiveParams("fuse_master").Get("radius", 3)) : chainR;
                Touch(o.X, o.Y, r, o.Depth, "explosion");
            }
        }
    }
}
