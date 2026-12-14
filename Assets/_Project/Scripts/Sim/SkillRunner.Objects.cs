// u0.18.0 스킬 오브젝트를 만드는 impl 10종 — SkillRunner 일부.
// tornado(이동 필드·끌어당김·흡수) · cloud(따라다니는 낙뢰 구름) · orbit(몸 주위 구슬) · skyStrike(하늘에서 여러 번 낙하)
// swarm(추적하는 무리) · wave(전진하는 줄) · beam(휩쓰는 광선) · puddle(바닥 웅덩이) · totem(설치물: 프리즘·공허) · mineLine(일렬 폭발물)
// 오브젝트 동작·상호작용은 Sim/Interact/InteractEngine.*.
using System;
using System.Collections.Generic;
using Game.Core;
using Prm = Game.Core.JsDict<double>;

namespace Game.Sim
{
    public partial class SkillRunner
    {
        public delegate bool ObjHit(Monster m, double? pct = null, HitOptions extra = null);

        /// <summary>스킬 원소 태그 (element가 없으면 원소 계열 이름)</summary>
        public static string ElementTag(SkillDef def)
        {
            if (def.Element != null) return def.Element;
            return def.Family != null && Array.IndexOf(InteractData.ELEMENT_TAGS, def.Family) >= 0 ? def.Family : null;
        }

        /// <summary>기존 스킬의 범위 타격이 스킬 오브젝트에 닿음 (원소 태그 · 큰 폭발은 explosion). 소나기는 물웅덩이를 남긴다</summary>
        void TouchArea(SkillDef def, double x, double y, double r, bool blast)
        {
            var el = ElementTag(def);
            if (el == "water") w.Interact.SpawnPuddle("puddle_water", def.Id, x, y, Math.Max(0.8, r * 0.8), 5);
            if (w.Interact.Count == 0) return;
            var boom = blast && (el == "fire" || (def.Stagger ?? 100) >= 150);
            if (el != null && boom) w.Interact.Touch(x, y, r, 0, el, "explosion");
            else if (el != null) w.Interact.Touch(x, y, r, 0, el);
            else if (boom) w.Interact.Touch(x, y, r, 0, "explosion");
        }

        void GustTrail(Vec from, Vec d, double range, double life)
        {
            for (double s = 1; s <= range; s += 1.1)
            {
                double x = from.X + d.X * s, y = from.Y + d.Y * s;
                if (!w.Map.Walkable(x, y)) break;
                w.Interact.SpawnGust(x, y, life);
            }
        }

        Vec Toward(Vec point, double range) => ctrl.LastWalkableOnLine(p.Pos, ClampTarget(p.Pos, point, range));

        void CastObject(string id, SkillDef def, Prm q, Vec point, Vec dir, double ang, ObjHit onHit)
        {
            var I = w.Interact;
            var color = Col(def.Color);
            var dmg = R(q, "damage");
            var plague = InteractEngine.IsPlague(id);
            double Active() => def.Impl switch
            {
                "swarm" => O(q, "duration", 8), "wave" => O(q, "length", 7) / Math.Max(0.5, O(q, "speed", 5)) + 0.5,
                _ => O(q, "delay", 0) + O(q, "count", 1) * O(q, "interval", 0.2) + 1,
            };
            var mul = plague ? I.PlagueCast(id, Active()) : 1;
            w.Fx.Sfx(def.Family == "fire" ? "skill_fire" : def.Family == "cold" ? "skill_ice" : def.Family == "poison" ? "skill_poison" : def.Family == "light" ? "skill_light" : def.Family == "curse" ? "skill_curse" : "skill", 0.6, 1);
            switch (def.Impl)
            {
                case "tornado":
                    {
                        if (T(q, "follow"))
                        {
                            var o = I.SpawnTornado(id, p.X, p.Y, new Vec(0, 0), dmg, R(q, "radius"), 0, R(q, "duration"), O(q, "pull", 0.2), (int)O(q, "absorb", 1), true);
                            o.DmgMul = mul;
                            break;
                        }
                        var n = (int)Math.Max(1, JsMath.Round(O(q, "count", 1)));
                        var sp = O(q, "speed", 2.2); var life = R(q, "duration");
                        if (n == 1)
                        {
                            var o = I.SpawnTornado(id, p.X + dir.X * 0.8, p.Y + dir.Y * 0.8, dir, dmg, R(q, "radius"), sp, life, O(q, "pull", 0.5), (int)O(q, "absorb", 1));
                            o.DmgMul = mul;
                        }
                        else
                        {
                            // 쌍둥이: 양옆에서 출발해 앞의 한 점에서 만난다 (만나면 거대 회오리)
                            var meet = Toward(new Vec(p.X + dir.X * sp * life * 0.45, p.Y + dir.Y * sp * life * 0.45), sp * life * 0.45);
                            var perp = new Vec(-dir.Y, dir.X);
                            for (int i = 0; i < n; i++)
                            {
                                var side = i % 2 == 0 ? 1 : -1;
                                var sx = p.X + perp.X * 1.5 * side + dir.X * 0.4; var sy = p.Y + perp.Y * 1.5 * side + dir.Y * 0.4;
                                if (!w.Map.Walkable(sx, sy)) { sx = p.X; sy = p.Y; }
                                double dx = meet.X - sx, dy = meet.Y - sy; var dd = Math.Max(1e-6, JsMath.Hypot(dx, dy));
                                var o = I.SpawnTornado(id, sx, sy, new Vec(dx / dd, dy / dd), dmg, R(q, "radius"), sp, life, O(q, "pull", 0.4), (int)O(q, "absorb", 1));
                                o.DmgMul = mul;
                            }
                        }
                        break;
                    }
                case "cloud":
                    { var o = I.SpawnCloud(id, dmg, R(q, "duration"), O(q, "interval", 0.8), O(q, "range", 4)); o.DmgMul = mul; break; }
                case "orbit":
                    I.SpawnOrbs(id, (int)Math.Max(1, JsMath.Round(O(q, "count", 3))), dmg * mul, O(q, "radius", 1.3), R(q, "duration"), O(q, "spin", 3));
                    break;
                case "skyStrike": SkyStrike(id, def, q, point, dir, mul, onHit); break;
                case "swarm":
                    {
                        var at = Toward(point, O(q, "range", 6));
                        var o = I.SpawnSwarm(id, at.X, at.Y, dmg, R(q, "duration"), O(q, "speed", 4), O(q, "radius", 0.9), 1);
                        o.DmgMul = mul; o.Data["grow"] = O(q, "grow", 3); o.Data["growLeft"] = Math.Max(0, O(q, "grow", 3) - 1);
                        w.Fx.Dust(at.X, at.Y, 8, 1.2, 0xa8e040);
                        break;
                    }
                case "wave":
                    {
                        var o = I.SpawnWave(id, p.X + dir.X * 0.5, p.Y + dir.Y * 0.5, dir, dmg, O(q, "width", 1.2), O(q, "length", 7), O(q, "speed", 5));
                        o.DmgMul = mul;
                        break;
                    }
                case "beam":
                    I.SpawnBeam(id, dir, dmg * mul, O(q, "length", 6), O(q, "duration", 1.5), O(q, "sweep", 80), O(q, "width", 0.5), O(q, "tick", 0.15));
                    break;
                case "puddle":
                    {
                        var at = Toward(point, O(q, "range", 6));
                        w.Fx.Ring(at.X, at.Y, R(q, "radius"), color, 300, true); w.Fx.Sparks(at.X, at.Y, 6, color, 10, 1);
                        foreach (var m in w.MonstersInRadius(at.X, at.Y, R(q, "radius"))) onHit(m);
                        I.SpawnPuddle(T(q, "oil") ? "puddle_oil" : "puddle_water", id, at.X, at.Y, R(q, "radius"), R(q, "duration"));
                        break;
                    }
                case "totem":
                    {
                        var at = Toward(point, O(q, "range", 5));
                        if (T(q, "void"))
                            I.SpawnVoid(id, new Vec(p.X + dir.X * 0.5, p.Y + dir.Y * 0.5), at, O(q, "speed", 8), O(q, "absorb", 2), O(q, "pullRadius", 3), O(q, "radius", 2.2), dmg * mul, O(q, "perAbsorb", 10), O(q, "maxAbsorb", 10));
                        else { I.SpawnPrism(id, at.X, at.Y, R(q, "duration"), O(q, "radius", 0.8), dmg * mul, O(q, "pulseRadius", 1.5)); w.Fx.Ring(at.X, at.Y, 1, color, 300, true); }
                        break;
                    }
                case "mineLine":
                    {
                        var n = (int)Math.Max(1, JsMath.Round(O(q, "count", 5)));
                        for (int i = 0; i < n; i++)
                        {
                            var at = Toward(new Vec(p.X + dir.X * O(q, "spacing", 1) * (i + 1), p.Y + dir.Y * O(q, "spacing", 1) * (i + 1)), O(q, "spacing", 1) * (i + 1));
                            I.SpawnExplosive(id, at.X, at.Y, O(q, "fuse", 1) + i * O(q, "gap", 0.12), O(q, "radius", 1.2), dmg * mul);
                        }
                        break;
                    }
            }
        }

        /// <summary>하늘에서 여러 번 낙하: 벼락(bolt) · 불기둥(line, pillar) · 유성(meteor) · 혜성(ice) · 우박(freezeEvery) · 두꺼비(puddle)</summary>
        void SkyStrike(string id, SkillDef def, Prm q, Vec point, Vec dir, double mul, ObjHit onHit)
        {
            var I = w.Interact;
            var color = Col(def.Color);
            var center = Toward(point, O(q, "range", 7));
            var n = (int)Math.Max(1, JsMath.Round(O(q, "count", 1)));
            var r = O(q, "radius", 1);
            var dmg = R(q, "damage") * mul;
            var hits = new Dictionary<int, int>();
            for (int i = 0; i < n; i++)
            {
                Vec at;
                if (T(q, "line")) at = Toward(new Vec(p.X + dir.X * O(q, "spacing", 1.5) * (i + 1), p.Y + dir.Y * O(q, "spacing", 1.5) * (i + 1)), O(q, "spacing", 1.5) * (i + 1));
                else if (T(q, "spread")) { var a = rng.Range(0, Math.PI * 2); var rr = Math.Sqrt(rng.Next()) * R(q, "spread"); at = new Vec(center.X + Math.Cos(a) * rr, center.Y + Math.Sin(a) * rr); if (!w.Map.Walkable(at.X, at.Y)) at = center; }
                else at = center;
                var t = O(q, "delay", 0) + i * O(q, "interval", 0.2);
                if (t > 0.05) w.Fx.TelegraphCircle(at.X, at.Y, r, t * 1000, color);
                if (!T(q, "bolt")) w.Fx.SkyDrop(at.X, at.Y, r, t, id);   // u0.18.1 화면만 (유성·혜성·우박·두꺼비)
                var x = at.X; var y = at.Y;
                w.Schedule(t, () => Impact(x, y));
            }
            if (T(q, "bolt") && T(q, "extra"))
            {
                // 감전된 적 위에 한 번 더
                w.Schedule(O(q, "delay", 0) + n * O(q, "interval", 0.25) + 0.1, () =>
                {
                    int k = 0;
                    foreach (var m in w.MonstersInRadius(center.X, center.Y, 3))
                        if (m.ShockedUntil > w.Time && k++ < n) I.Strike(m.X, m.Y, 0.7, dmg * 0.6 * R(q, "extra"), id, 0);
                });
            }

            void Impact(double x, double y)
            {
                if (T(q, "bolt")) { I.Strike(x, y, r, dmg, id, 0); return; }
                var meteor = T(q, "meteor"); var pillar = T(q, "pillar");
                w.Fx.Ring(x, y, r, color, 300, true); w.Fx.Sparks(x, y, 10, color, meteor ? 16 : 8, meteor ? 1.4 : 1);
                if (meteor || T(q, "ice")) { w.Fx.Shake(0.005, 120); w.Fx.Crack(x, y); w.Fx.Sfx("skill_explode", 0.6); }
                if (pillar) { w.Fx.Beam(x, y, x, y, color, 14, 360, 90); w.Fx.Sfx("skill_fire", 0.5); }
                foreach (var m in w.MonstersInRadius(x, y, r))
                {
                    if (m.Dead) continue;
                    var killed = onHit(m, dmg);
                    if (!killed && !m.Dead && T(q, "freezeEvery"))
                    {
                        hits[m.Id] = (hits.TryGetValue(m.Id, out var c) ? c : 0) + 1;
                        if (hits[m.Id] % (int)R(q, "freezeEvery") == 0) w.Freeze(m, O(q, "freezeTime", 0.8));
                    }
                }
                if (pillar) I.SpawnMarker("pillar", id, x, y, r, 0.6, "pillar", "fire");
                if (meteor)
                {
                    I.SpawnMarker("meteor", id, x, y, r, 0.5, "meteor", "fire");
                    if (T(q, "crater")) w.AddField(new GroundField { Pts = new List<Vec> { new Vec(x, y) }, R = r * 0.8, DpsMul = 0.3, Until = w.Time + R(q, "crater"), Tick = 0.5, Color = 0xff5020, Status = "burn" });
                }
                if (T(q, "ice")) I.SpawnMarker("ice", id, x, y, Math.Max(0.8, r * 0.7), R(q, "ice"), "ice", "cold");
                if (T(q, "freezeEvery")) I.Touch(x, y, r, 0, "cold");
                if (T(q, "puddle")) { I.SpawnPuddle("puddle_poison", id, x, y, 0.8, R(q, "puddle"), dmg * 0.25); I.Touch(x, y, r, 0, "poison"); }
            }
        }
    }
}
