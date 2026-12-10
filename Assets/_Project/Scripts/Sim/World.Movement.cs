// 루프·이동·충돌·투사체 — World 일부 (u0.12.0에서 동작 그대로 나눔)
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    public partial class World
    {
        // ---------------- 루프 ----------------
        public void Schedule(double delay, Action fn) { scheduled.Add((Time + delay, fn)); }
        /// <summary>u0.12.0 화면 손맛 배율 (Runtime이 FeelSettings.HitstopScale로 넣는다). 봇·테스트는 늘 1 → 결과가 같다</summary>
        [KeepOnReload] public static double HitstopScale = 1;
        public void Hitstop(double ms) { hitstopLeft = Math.Max(hitstopLeft, (HitstopScale == 1 ? ms : ms * HitstopScale) / 1000); }
        public bool Frozen => hitstopLeft > 0;
        public double HitstopLeft => hitstopLeft;

        public void Update(double dtReal, Action<double> playerUpdate)
        {
            if (hitstopLeft > 0) { hitstopLeft -= dtReal; ViewTick(); return; }
            var dt = Math.Min(dtReal, 0.05);
            if (slowmoLeft > 0) { slowmoLeft -= dtReal; dt *= slowmoScale; }
            Time += dt;
            if (statsDirty) RefreshStats();
            for (int i = scheduled.Count - 1; i >= 0; i--)
                if (i < scheduled.Count && scheduled[i].at <= Time) { var s = scheduled[i]; scheduled.RemoveAt(i); s.fn(); }
            Cascade.Update();
            playerUpdate?.Invoke(dt);
            // u0.8.0: 매 프레임 ToList 대신 재사용 버퍼에 복사 (순서·내용 같음)
            monsterSnap.Clear(); monsterSnap.AddRange(Monsters);
            foreach (var m in monsterSnap) if (!m.Dead) MonsterAI.UpdateMonster(this, m, dt);
            monsterSnap.Clear();
            UpdateProjectiles(dt);
            UpdatePlayerProjectiles(dt);
            Interact.Update(dt);
            UpdateFields(dt);
            UpdateDots(dt);
            Separate();
            // u0.8.0: 죽은 몬스터가 있을 때만 새 목록 (LINQ 없이, 순서 그대로)
            var anyDead = false; foreach (var m in Monsters) if (m.Dead) { anyDead = true; break; }
            if (anyDead) { var alive = new List<Monster>(Monsters.Count); foreach (var m in Monsters) if (!m.Dead) alive.Add(m); Monsters = alive; }
            foreach (var m in Monsters) if (m.Stagger != null) Combat.DecayStagger(m.Stagger, Time, dt);
            var chain = Massacre.Expire(Time);
            if (chain != null)
            {
                var p = Player;
                Fx.FloatingText(p.X, p.Y, p.View.Height + 34, $"학살 ×{JsFmt.Num(chain.Value)} 끝" + (massacreXp != 0 ? $" · 경험치 +{JsFmt.Num(JsMath.Round(massacreXp))}" : ""), "#ffb060", 15);
                MassacreEnd?.Invoke(chain.Value, massacreXp);
                massacreXp = 0;
            }
            merger.Prune(Time);
            ViewTick();
        }
        public void Slowmo(double sec, double scale) { slowmoLeft = Math.Max(slowmoLeft, sec); slowmoScale = scale; }

        /// <summary>web syncViews 안의 로직: 랜턴 불빛 안의 적 둔화 (히트스톱 중에도 매 프레임)</summary>
        void ViewTick()
        {
            var p = Player; if (p == null) return;
            var lr = p.Stats?.LanternSlow ?? 0;
            if (lr > 0) foreach (var m in MonstersInRadius(p.X, p.Y, lr)) m.SlowUntil = Math.Max(m.SlowUntil, Time + 0.25);
        }

        /// <summary>u0.13.0 until(x) > now 가 아닌 것이 하나라도 있나 (매 프레임 거르기 전에 — 지울 것이 없으면 목록을 새로 만들지 않는다)</summary>
        static bool AnyExpired<T>(List<T> xs, Func<T, double> until, double now)
        {
            for (int i = 0; i < xs.Count; i++) if (!(until(xs[i]) > now)) return true;
            return false;
        }

        // ---------------- 이동 ----------------
        public bool MoveActor(Actor a, double dx, double dy, bool keepSpeed = false)
        {
            var len = JsMath.Hypot(dx, dy);
            if (len < 1e-6) return true;
            var r = a.Radius * 0.85;
            double x = a.X, y = a.Y; Collision.SweepCircle(Map, ref x, ref y, dx, dy, r);
            double mx = x - a.X, my = y - a.Y; var moved = JsMath.Hypot(mx, my);
            if (keepSpeed && moved > len * 0.15 && moved < len * 0.97)
            {
                x = a.X; y = a.Y; Collision.SweepCircle(Map, ref x, ref y, (mx / moved) * len, (my / moved) * len, r);
                mx = x - a.X; my = y - a.Y;
            }
            a.X = x; a.Y = y;
            return JsMath.Hypot(mx, my) > len * 0.1;
        }

        public void SteerTowards(Monster a, Vec target, double speed, double dt)
        {
            if (Time < a.RootUntil) return;
            var step = speed * dt;
            var goal = target;
            if (!Pathfinding.LineWalkable(Map, a.Pos, target, a.Radius * 0.8))
            {
                a.RepathT -= dt;
                if (a.RepathT <= 0 || a.Path.Count == 0)
                {
                    a.Path = Pathfinding.FindPath(Map, a.Pos, target, 1500) ?? new List<Vec>();
                    a.RepathT = 0.5 + MathRandom.Next() * 0.3;
                }
                while (a.Path.Count > 0 && Iso.Dist(a.Pos, a.Path[0]) < 0.25) a.Path.RemoveAt(0);
                if (a.Path.Count > 0) goal = a.Path[0];
            }
            else a.Path.Clear();
            var d = Iso.Dist(a.Pos, goal);
            if (d < 0.01) return;
            var ddx = ((goal.X - a.X) / d) * Math.Min(step, d); var ddy = ((goal.Y - a.Y) / d) * Math.Min(step, d);
            MoveActor(a, ddx, ddy);
            a.View.FacingSx = Iso.TileToScreen(ddx, ddy).X;
        }

        void Separate()
        {
            var ms = Monsters; var p = Player;
            for (int i = 0; i < ms.Count; i++)
            {
                var a = ms[i];
                if (a.Dead) continue;
                for (int j = i + 1; j < ms.Count; j++)
                {
                    var b = ms[j];
                    if (b.Dead) continue;
                    double dx = b.X - a.X, dy = b.Y - a.Y; var d = JsMath.Hypot(dx, dy); var min = a.Radius + b.Radius;
                    if (d > 0 && d < min)
                    {
                        double nx = dx / d, ny = dy / d;
                        if (a.Breakable != null && b.Breakable != null) continue;
                        if (a.Breakable != null) { MoveActor(b, nx * (min - d), ny * (min - d)); continue; }
                        if (b.Breakable != null) { MoveActor(a, -nx * (min - d), -ny * (min - d)); continue; }
                        var push = (min - d) / 2 * 0.5;
                        MoveActor(a, -nx * push, -ny * push); MoveActor(b, nx * push, ny * push);
                    }
                }
                {
                    double dx = a.X - p.X, dy = a.Y - p.Y; var d = JsMath.Hypot(dx, dy); var min = a.Radius + p.Radius;
                    if (d > 0 && d < min)
                    {
                        if (a.Breakable != null) MoveActor(p, (-dx / d) * (min - d), (-dy / d) * (min - d));
                        else MoveActor(a, (dx / d) * (min - d), (dy / d) * (min - d));
                    }
                }
            }
        }

        void UpdateDots(double dt)
        {
            foreach (var m in Monsters.ToList())
            {
                if (m.Dead) continue;
                if (m.KnockT > 0)
                {
                    var k = Math.Min(dt, m.KnockT);
                    MoveActor(m, m.KnockVx * k, m.KnockVy * k);
                    m.KnockT -= dt; m.KnockVx *= 0.85; m.KnockVy *= 0.85;
                }
                if (m.Breakable != null) { m.Bleeds.Clear(); m.KnockT = 0; continue; }
                if (m.Bleeds.Count > 0)
                {
                    if (AnyExpired(m.Bleeds, b => b.Until, Time)) m.Bleeds = m.Bleeds.Where(b => b.Until > Time).ToList();   // u0.13.0 지울 것이 있을 때만 새 목록
                    var dps = m.Bleeds.Aggregate(0.0, (s, b) => s + b.Dps);
                    if (dps > 0)
                    {
                        m.Hp -= dps * dt * m.DamageTakenMul;
                        m.PatternData["bleedAcc"] = m.PatternData.Get("bleedAcc", 0) + dps * dt;
                        if (m.PatternData["bleedAcc"] >= 4 || m.Hp <= 0)
                        {
                            ShowDamage(m, m.PatternData["bleedAcc"], color: m.Bleeds.Count > 0 && m.Bleeds[0].Color != null ? m.Bleeds[0].Color : "#ff5a5a", kind: "dot");
                            m.PatternData["bleedAcc"] = 0;
                        }
                        if (m.Hp <= 0) KillMonster(m);
                    }
                }
            }
        }

        // ---------------- 투사체 ----------------
        public void FireArrow(Monster from, double damage, double speed)
        {
            var p = Player;
            double dx = p.X - from.X, dy = p.Y - from.Y; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
            Projectiles.Add(new Projectile { X = from.X, Y = from.Y, Vx = (dx / d) * speed, Vy = (dy / d) * speed, Ttl = 2, Damage = damage, From = from });
        }
        void UpdateProjectiles(double dt)
        {
            var p = Player;
            foreach (var pr in Projectiles.ToList())
            {
                pr.X += pr.Vx * dt; pr.Y += pr.Vy * dt; pr.Ttl -= dt;
                if (!Map.Walkable(pr.X, pr.Y)) pr.Ttl = 0;
                else if (JsMath.Hypot(pr.X - p.X, pr.Y - p.Y) < 0.45 && !p.Dead)
                {
                    if (Time < p.BlockUntil) { ArrowBlocked?.Invoke(pr); Fx.Sparks(p.X, p.Y, 40, 0xa0d0ff, 10, 1); }
                    else DamagePlayer(pr.Damage, "phys", null, new Vec(pr.X - pr.Vx * 0.2, pr.Y - pr.Vy * 0.2), pr);
                    pr.Ttl = 0;
                }
            }
            if (Projectiles.Exists(pr => !(pr.Ttl > 0))) Projectiles = Projectiles.Where(pr => pr.Ttl > 0).ToList();
        }
    }
}
