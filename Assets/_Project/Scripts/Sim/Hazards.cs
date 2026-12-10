// web src/game/Traps.ts · Breakables.ts — 함정(바위·화살 구멍·꺼지는 바닥)과 파괴 오브젝트(드묾 빛·위험 단서·저주·독가스).
// 그림은 Runtime/HazardView가 이 상태를 읽어 그린다. rng 소비 순서는 웹과 같다.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    public class TrapSystem
    {
        static Rng rng => GlobalRng.Instance;
        static Newtonsoft.Json.Linq.JObject T = Traps.TRAPS;
        static double C(string kind, string k) => (double)T[kind][k];
        static double[] P(string kind, string k) => ((Newtonsoft.Json.Linq.JArray)T[kind][k]).Select(x => (double)x).ToArray();

        public class Boulder { public TrapDef Def; public double Next, T, X, Y, Rot; public string State = "idle"; public HashSet<int> Hit = new HashSet<int>(); public int Key; }
        public class Hole { public TrapDef Def; public double Next; public bool Warned, Revealed; }
        public class Dart { public double X, Y, Vx, Vy, Ttl; }
        public class Pit { public TrapDef Def; public string State = "armed"; public double T; public bool Revealed; }

        public readonly List<Boulder> Boulders = new List<Boulder>();
        public readonly List<Hole> Holes = new List<Hole>();
        public List<Dart> Darts = new List<Dart>();
        public readonly List<Pit> Pits = new List<Pit>();
        public readonly List<TrapDef> Defs;
        readonly World w; readonly double mul;
        [KeepOnReload, ResetOnPlay(800000)] static int keySeq = 800000;

        public TrapSystem(World w, double depth)
        {
            this.w = w;
            mul = Traps.TrapDamageMul(depth);
            Defs = Traps.PlaceTraps(w.Map, rng, depth);
            foreach (var d in Defs)
            {
                if (d.Kind == "boulder") { var p = P("boulder", "period"); Boulders.Add(new Boulder { Def = d, Next = rng.Range(p[0], p[1]), X = d.From.X, Y = d.From.Y, Key = ++keySeq }); }
                else if (d.Kind == "arrowHole") { var p = P("arrowHole", "period"); Holes.Add(new Hole { Def = d, Next = rng.Range(p[0], p[1]) }); }
                else Pits.Add(new Pit { Def = d });
            }
        }

        double Dmg(double[] r) => rng.Range(r[0], r[1]) * mul;
        void Hurt(Actor a, double amount, string color = "#ffb070")
        {
            if (a == w.Player) w.DamagePlayer(amount, "phys", null);
            else w.DamageMonster((Monster)a, amount, new DamageOpts { Color = color, Knockback = 0.4, From = new Vec(a.X - 0.1, a.Y - 0.1), Trap = true, Strong = true });
        }
        List<Actor> Actors() { var o = new List<Actor> { w.Player }; o.AddRange(w.Monsters.Where(m => !m.Dead)); return o; }

        public void Update(double dt)
        {
            var fx = w.Fx;
            foreach (var b in Boulders)
            {
                b.T += dt;
                if (b.State == "idle" && b.T >= b.Next)
                {
                    b.State = "warn"; b.T = 0; fx.Sfx("trap_warn");
                    fx.TelegraphLine(b.Def.From.X, b.Def.From.Y, b.Def.To.X, b.Def.To.Y, C("boulder", "radius") * 2, 0xff8030, 0, b.Key);
                    fx.Sfx("bossRoar");
                }
                else if (b.State == "warn" && b.T >= C("boulder", "warn"))
                {
                    fx.ClearTelegraph(b.Key); b.State = "roll"; b.T = 0; b.X = b.Def.From.X; b.Y = b.Def.From.Y; b.Hit.Clear(); b.Rot = 0;
                }
                else if (b.State == "roll")
                {
                    double dx = b.Def.To.X - b.Def.From.X, dy = b.Def.To.Y - b.Def.From.Y; var len = JsMath.Hypot(dx, dy); if (len == 0) len = 1;
                    var sp = C("boulder", "speed");
                    b.X += dx / len * sp * dt; b.Y += dy / len * sp * dt; b.Rot += dt * 8;
                    if (rng.Chance(0.3)) fx.Dust(b.X, b.Y, 2, 0.8);
                    foreach (var a in Actors())
                    {
                        if (a.Dead || b.Hit.Contains(a.Id) || JsMath.Hypot(a.X - b.X, a.Y - b.Y) > C("boulder", "radius") + a.Radius) continue;
                        b.Hit.Add(a.Id);
                        Hurt(a, Dmg(P("boulder", "damage")));
                        fx.Shake(0.008, 140);
                    }
                    if (JsMath.Hypot(b.X - b.Def.From.X, b.Y - b.Def.From.Y) >= len)
                    {
                        fx.Dust(b.X, b.Y, 8, 1.4); fx.Shake(0.006, 120);
                        b.State = "idle"; b.T = 0; var p = P("boulder", "period"); b.Next = rng.Range(p[0], p[1]);
                    }
                }
            }
            foreach (var h in Holes)
            {
                h.Next -= dt;
                if (!h.Warned && h.Next <= C("arrowHole", "warn")) { h.Warned = true; fx.Sfx("trap_warn", 0.6); }
                if (h.Next <= 0)
                {
                    h.Warned = false; var p = P("arrowHole", "period"); h.Next = rng.Range(p[0], p[1]);
                    var s = C("arrowHole", "speed");
                    Darts.Add(new Dart { X = h.Def.At.X + h.Def.Dir.X * 0.6, Y = h.Def.At.Y + h.Def.Dir.Y * 0.6, Vx = h.Def.Dir.X * s, Vy = h.Def.Dir.Y * s, Ttl = C("arrowHole", "range") / s });
                }
            }
            foreach (var d in Darts)
            {
                d.X += d.Vx * dt; d.Y += d.Vy * dt; d.Ttl -= dt;
                if (!w.Map.Walkable(d.X, d.Y)) d.Ttl = 0;
                foreach (var a in Actors()) if (d.Ttl > 0 && !a.Dead && JsMath.Hypot(a.X - d.X, a.Y - d.Y) < a.Radius + 0.25) { Hurt(a, Dmg(P("arrowHole", "damage"))); d.Ttl = 0; }
            }
            Darts = Darts.Where(d => d.Ttl > 0).ToList();
            foreach (var pit in Pits)
            {
                var r = C("floor", "radius");
                pit.T += dt;
                if (pit.State == "armed")
                {
                    if (Actors().Any(a => !a.Dead && JsMath.Hypot(a.X - pit.Def.At.X, a.Y - pit.Def.At.Y) < r))
                    {
                        pit.State = "crack"; pit.T = 0; fx.Sfx("trap_warn", 1, 0.7);
                        fx.Dust(pit.Def.At.X, pit.Def.At.Y, 3, 0.6);
                    }
                }
                else if (pit.State == "crack" && pit.T >= C("floor", "warn"))
                {
                    pit.State = "open"; pit.T = 0;
                    fx.Dust(pit.Def.At.X, pit.Def.At.Y, 10, 1.2); fx.Shake(0.006, 120);
                    foreach (var a in Actors()) if (!a.Dead && JsMath.Hypot(a.X - pit.Def.At.X, a.Y - pit.Def.At.Y) < r + a.Radius) Hurt(a, Dmg(P("floor", "damage")));
                }
                else if (pit.State == "open" && pit.T >= C("floor", "recover")) { pit.State = "armed"; pit.T = 0; }
            }
        }

        /// <summary>디버그: 각 함정을 즉시 작동</summary>
        public void TriggerAll()
        {
            foreach (var b in Boulders) if (b.State == "idle") b.T = b.Next;
            foreach (var h in Holes) h.Next = C("arrowHole", "warn");
            foreach (var p in Pits) if (p.State == "armed") { p.State = "crack"; p.T = 0; }
        }
        public double WarnSec(string kind) => C(kind, "warn");

        /// <summary>랜턴 비추기: 부채꼴 안의 꺼지는 바닥·화살 구멍을 드러낸다. 새로 드러난 수</summary>
        public int RevealInCone(Vec from, Vec dir, double range, double halfRad)
        {
            bool InCone(double x, double y)
            {
                double dx = x - from.X, dy = y - from.Y; var d = JsMath.Hypot(dx, dy);
                return d <= range && (d < 0.4 || Math.Acos(Math.Max(-1, Math.Min(1, (dx * dir.X + dy * dir.Y) / d))) <= halfRad);
            }
            int n = 0;
            foreach (var pit in Pits)
            {
                if (pit.Revealed || pit.State != "armed" || !InCone(pit.Def.At.X, pit.Def.At.Y)) continue;
                pit.Revealed = true; n++;
                w.Fx.FloatingText(pit.Def.At.X, pit.Def.At.Y, 10, "꺼지는 바닥", "#ff9a7a", 12);
            }
            foreach (var h in Holes)
            {
                if (h.Revealed || !InCone(h.Def.At.X, h.Def.At.Y)) continue;
                h.Revealed = true; n++;
                w.Fx.FloatingText(h.Def.At.X, h.Def.At.Y, 40, "화살 구멍", "#ff9a7a", 12);
            }
            return n;
        }
        public int RevealedCount => Pits.Count(p => p.Revealed) + Holes.Count(h => h.Revealed);
        public void Destroy() { foreach (var b in Boulders) if (b.State == "warn") w.Fx.ClearTelegraph(b.Key); }
    }

    public class BreakableSystem
    {
        static Rng rng => GlobalRng.Instance;
        static Newtonsoft.Json.Linq.JObject B = Breakables.BREAKABLES;
        public class Gas { public double X, Y, R, Until, Tick; }

        public readonly List<BreakableSpawn> Spawns;
        public readonly List<Monster> Objects = new List<Monster>();
        /// <summary>드묾 바닥 빛 (몬스터 id) — 부서지면 빠진다</summary>
        public readonly HashSet<int> Glows = new HashSet<int>();
        public List<Gas> Gases = new List<Gas>();
        double cueT = 0;
        public int Broken, RareOpened;
        readonly World w; readonly double depth;

        public BreakableSystem(World w, double depth)
        {
            this.w = w; this.depth = depth;
            Spawns = Breakables.PlaceBreakables(w.Map, rng, depth);
            foreach (var sp in Spawns)
            {
                var m = w.SpawnBreakable(sp);
                Objects.Add(m);
                if (sp.Tier == "rare" && sp.Hazard == null) Glows.Add(m.Id);
            }
        }

        public List<Drop> OnBroken(Monster m, double magicFind, double goldFind)
        {
            var b = m.Breakable;
            Broken++;
            Glows.Remove(m.Id);
            if (b.Hazard == "cursed")
            {
                var hz = B["hazards"]["cursed"];
                w.Fx.Callout(m.X, m.Y, 30, $"{(string)hz["name"]}!", "#e0b0ff");
                w.Fx.Ring(m.X, m.Y, 1.4, 0x8040c0, 400, true);
                var n = rng.Int((double)hz["count"][0], (double)hz["count"][1]);
                for (int i = 0; i < n; i++)
                {
                    var a = i / n * Math.PI * 2;
                    var at = new Vec(m.X + Math.Cos(a) * 0.5, m.Y + Math.Sin(a) * 0.5);
                    if (!w.Map.WalkableR(at.X, at.Y, 0.2)) { at.X = m.X; at.Y = m.Y; }
                    var s = w.SpawnMonster((string)hz["monster"], at); s.Aggro = true; s.AggroTime = w.Time;
                }
                return new List<Drop>();
            }
            if (b.Hazard == "gas")
            {
                var hz = B["hazards"]["gas"];
                w.Fx.Callout(m.X, m.Y, 30, $"{(string)hz["name"]}!", "#d8ff9a");
                Gases.Add(new Gas { X = m.X, Y = m.Y, R = (double)hz["radius"], Until = w.Time + (double)hz["duration"], Tick = 0.25 });
                return new List<Drop>();
            }
            if (b.Tier == "rare") RareOpened++;
            return Breakables.RollBreakableDrops(rng, b.Tier, depth, magicFind, goldFind).Drops;
        }

        public void Update(double dt)
        {
            var p = w.Player;
            cueT -= dt;
            if (cueT <= 0)
            {
                cueT = 1.1;
                foreach (var m in Objects)
                {
                    if (m.Dead || m.Breakable?.Hazard == null || JsMath.Hypot(m.X - p.X, m.Y - p.Y) > (double)B["cueRadius"]) continue;
                    w.Fx.ViewAnim(m, "wobble", 420);
                    if (m.Breakable.Hazard == "gas") w.Fx.Sparks(m.X, m.Y, 30, 0x90e070, 2, 0.4);
                    else w.Fx.Sparks(m.X, m.Y, 30, 0xb070ff, 2, 0.4);
                }
            }
            var hz = B["hazards"]["gas"];
            foreach (var g in Gases)
            {
                g.Tick -= dt;
                if (g.Tick <= 0)
                {
                    g.Tick = 0.5;
                    if (rng.Chance(0.8)) w.Fx.Dust(g.X + rng.Range(-g.R, g.R) * 0.6, g.Y + rng.Range(-g.R, g.R) * 0.6, 2, 0.6);
                    var dmg = (double)hz["dps"] * 0.5 * (1 + (double)hz["depthMul"] * (depth - 1));
                    if (!p.Dead && JsMath.Hypot(p.X - g.X, p.Y - g.Y) <= g.R) w.DamagePlayer(dmg, "phys", null);
                    foreach (var m in w.MonstersInRadius(g.X, g.Y, g.R)) if (m.Breakable == null) w.DamageMonster(m, dmg, new DamageOpts { Color = "#90e070" });
                }
            }
            Gases = Gases.Where(g => g.Until > w.Time).ToList();
        }

        public List<Monster> RareLeft() => Objects.Where(m => !m.Dead && m.Breakable?.Tier == "rare" && m.Breakable.Hazard == null).ToList();
    }
}
