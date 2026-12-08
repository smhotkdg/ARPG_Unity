// game/MonsterAI.ts + game/BossAI.ts — 몬스터 행동. behavior 타입별로 분기한다.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    public static class MonsterAI
    {
        static Rng rng => GlobalRng.Instance;
        static JObject AI = (JObject)Db.Raw("monsters")["ai"];
        static double SurroundStart => (double)AI["surround"]["startDist"];
        static double ArcPerMonster => (double)AI["surround"]["arcPerMonster"];
        static double RangedBehind => (double)AI["rangedBehind"];
        static double Dist(Actor a, Actor b) => JsMath.Hypot(a.X - b.X, a.Y - b.Y);
        static double Dist(Actor a, Vec b) => JsMath.Hypot(a.X - b.X, a.Y - b.Y);

        public static void UpdateMonster(World w, Monster m, double dt)
        {
            if (m.Breakable != null) return;
            if (w.Time < m.FrozenUntil || w.Time < m.StunUntil) return;
            var p = w.Player;
            var slowMul = (w.Time < m.SlowUntil ? 0.55 : 1) * (m.Def.Cursed == true && w.Time < m.LitUntil ? 1 - (double)RightClick.RC["light"]["cursedSlowPct"] / 100 : 1);
            m.AttackCd -= dt * slowMul;
            var d = Dist(m, p);
            if (!m.Aggro)
            {
                if (d < m.Def.AggroRange && Pathfinding.LineWalkable(w.Map, m.Pos, p.Pos, 0.1)) { m.Aggro = true; m.AggroTime = w.Time; }
                else { Wander(w, m, dt); return; }
            }
            if (p.Dead) { Wander(w, m, dt); return; }
            if (w.Time < m.TauntUntil && m.Def.Behavior == "ranged") { Taunted(w, m, dt, d, slowMul); return; }
            if (m.Def.FrontBlock is double fb && fb != 0) TurnShield(w, m, dt);
            switch (m.Def.Behavior)
            {
                case "melee": case "swarm": if (m.Def.Dash != null && JackalDash(w, m, dt, d, slowMul)) break; Melee(w, m, dt, d, slowMul); break;
                case "bomber": Bomber(w, m, dt, d, slowMul); break;
                case "ranged": Ranged(w, m, dt, d, slowMul); break;
                case "flee": Flee(w, m, dt, d); break;
                case "boss": BossAI.UpdateBoss(w, m, dt, d, slowMul); break;
            }
        }

        public static void FaceTo(Monster m, double tx, double ty) { m.View.FacingSx = Iso.TileToScreen(tx - m.X, ty - m.Y).X; }

        static void Wander(World w, Monster m, double dt)
        {
            m.WanderT -= dt;
            if (m.WanderT <= 0)
            {
                m.WanderT = rng.Range(1.5, 3.5);
                var a = rng.Range(0, Math.PI * 2);
                m.WanderDir = rng.Chance(0.5) ? new Vec(Math.Cos(a), Math.Sin(a)) : new Vec(0, 0);
            }
            var sp = m.Speed * 0.3 * dt;
            if (m.WanderDir.X != 0 || m.WanderDir.Y != 0) w.MoveActor(m, m.WanderDir.X * sp, m.WanderDir.Y * sp);
        }

        public static void Lunge(World w, Monster m, Player p, double px, double ms = 0)
        {
            var sp = Iso.TileToScreen(p.X - m.X, p.Y - m.Y); var l = JsMath.Hypot(sp.X, sp.Y); if (l == 0) l = 1;
            w.Fx.AttackLunge(m, sp.X / l, sp.Y / l, px, ms);
        }

        static void Melee(World w, Monster m, double dt, double d, double slowMul)
        {
            var p = w.Player;
            var reach = m.Def.AttackRange + m.Radius + p.Radius;
            if (m.Windup > 0)
            {
                m.Windup -= dt * slowMul;
                if (m.Windup <= 0)
                {
                    Lunge(w, m, p, 12);
                    if (Dist(m, p) <= reach + 0.35)
                    {
                        w.DamagePlayer(rng.Range(m.Damage[0], m.Damage[1]), "phys", m);
                        if (m.FireDamage != null) w.DamagePlayer(rng.Range(m.FireDamage[0], m.FireDamage[1]), "fire", null);
                    }
                    m.AttackCd = m.AttackCooldown;
                }
                return;
            }
            if (d <= reach && m.AttackCd <= 0)
            {
                m.Windup = m.Def.Behavior == "swarm" ? 0.18 : 0.32;
                w.Fx.Windup(m, m.Windup * 1000);
                FaceTo(m, p.X, p.Y);
                return;
            }
            if (d > reach * 0.9)
            {
                if (m.Def.Behavior == "swarm")
                {
                    var t = w.Time * 4 + m.Id;
                    double ox = Math.Cos(t) * 0.8, oy = Math.Sin(t * 1.3) * 0.8;
                    w.SteerTowards(m, new Vec(p.X + ox, p.Y + oy), m.Speed * slowMul, dt);
                }
                else w.SteerTowards(m, SurroundPoint(w, m, reach), m.Speed * slowMul, dt);
            }
        }

        static List<Monster> nearBuf = new List<Monster>();
        static Vec SurroundPoint(World w, Monster m, double reach)
        {
            var p = w.Player;
            var d = Dist(m, p);
            if (d > SurroundStart) return p.Pos;
            // u0.13.0 같은 계산을 재사용 목록으로 (몬스터마다 매 프레임 목록·정렬 배열을 만들지 않으려고). Id는 겹치지 않으므로 안정 삽입 정렬 = JsSort 결과
            var near = nearBuf; near.Clear();
            foreach (var o in w.Monsters) if (!o.Dead && o.Breakable == null && (o.Def.Behavior == "melee" || o.Def.Behavior == "bomber") && Dist(o, p) < SurroundStart + 1.5) near.Add(o);
            for (int i = 1; i < near.Count; i++) { var x = near[i]; int j = i - 1; while (j >= 0 && near[j].Id - x.Id > 0) { near[j + 1] = near[j]; j--; } near[j + 1] = x; }
            var n = Math.Max(1, near.Count);
            var idx = Math.Max(0, near.IndexOf(m));
            double sx = 0, sy = 0; foreach (var o in near) sx += o.X; foreach (var o in near) sy += o.Y;
            double cx = sx / n - p.X, cy = sy / n - p.Y;
            var bas = Math.Atan2(cy, cx);
            var spread = Math.Min(Math.PI * 2, ArcPerMonster * n);
            var a2 = bas - spread / 2 + spread * ((idx + 0.5) / n);
            var r = Math.Max(0.5, reach * 0.85);
            var goal = new Vec(p.X + Math.Cos(a2) * r, p.Y + Math.Sin(a2) * r);
            return w.Map.WalkableR(goal.X, goal.Y, m.Radius) ? goal : p.Pos;
        }

        static bool JackalDash(World w, Monster m, double dt, double d, double slowMul)
        {
            var p = w.Player; var c = m.Def.Dash; var pd = m.PatternData;
            if (pd.Get("dashState", 0) == 1)
            {
                pd["dashT"] = pd.Get("dashT", double.NaN) - dt * slowMul;
                if (pd["dashT"] <= 0) { pd["dashState"] = 2; pd["dashT"] = c.Distance / c.Speed; pd["dashHit"] = 0; w.Fx.Sfx("skill_dash", 0.5, 1.3); }
                return true;
            }
            if (pd.Get("dashState", 0) == 2)
            {
                var step = c.Speed * dt * slowMul;
                var moved = w.MoveActor(m, pd["dashX"] * step, pd["dashY"] * step);
                pd["dashT"] -= dt;
                if (pd.Get("dashHit", 0) == 0 && Dist(m, p) < m.Radius + p.Radius + 0.25) { pd["dashHit"] = 1; w.DamagePlayer(rng.Range(m.Damage[0], m.Damage[1]) * c.DamageMul, "phys", m); }
                if (World.MathRandom.Next() < 0.4) w.Fx.Dust(m.X, m.Y, 1, 0.5);
                if (pd["dashT"] <= 0 || !moved) { pd["dashState"] = 0; pd["dashCd"] = w.Time + c.Cooldown; m.AttackCd = Math.Max(m.AttackCd, 0.5); }
                return true;
            }
            if (d > c.MinRange && d < c.MaxRange && w.Time >= pd.Get("dashCd", 0) && m.Windup <= 0 && Pathfinding.LineWalkable(w.Map, m.Pos, p.Pos, 0.2))
            {
                pd["dashState"] = 1; pd["dashT"] = c.Telegraph;
                double dx = p.X - m.X, dy = p.Y - m.Y; var l = JsMath.Hypot(dx, dy); if (l == 0) l = 1;
                pd["dashX"] = dx / l; pd["dashY"] = dy / l;
                FaceTo(m, p.X, p.Y);
                w.Fx.Windup(m, c.Telegraph * 1000);
                w.Fx.TelegraphLine(m.X, m.Y, m.X + pd["dashX"] * c.Distance, m.Y + pd["dashY"] * c.Distance, 0.5, 0xffa040, c.Telegraph * 1000);
                return true;
            }
            return false;
        }

        static void TurnShield(World w, Monster m, double dt)
        {
            var p = w.Player; var pd = m.PatternData;
            var want = Math.Atan2(p.Y - m.Y, p.X - m.X);
            if (!pd.Has("face")) pd["face"] = want;
            var diff = want - pd["face"]; while (diff > Math.PI) diff -= Math.PI * 2; while (diff < -Math.PI) diff += Math.PI * 2;
            var rate = (m.Def.TurnRate ?? 90) * Math.PI / 180 * dt * (w.Time < m.SlowUntil ? 0.5 : 1);
            pd["face"] += Math.Max(-rate, Math.Min(rate, diff));
        }

        static void Bomber(World w, Monster m, double dt, double d, double slowMul)
        {
            var p = w.Player; var b = m.Def.Bomb; var pd = m.PatternData;
            if (pd.Get("fuse", 0) > 0)
            {
                pd["fuse"] -= dt;
                m.View.Alpha = Math.Sin(w.Time * 40) > 0 ? 1 : 0.55;
                if (pd["fuse"] <= 0)
                {
                    double x = m.X, y = m.Y;
                    w.Fx.Ring(x, y, b.Radius, 0xff7020, 320, true); w.Fx.Ring(x, y, b.Radius * 1.2, 0xffd080, 280);
                    w.Fx.Sparks(x, y, 20, 0xffa040, 16, 1.4); w.Fx.Shake(0.005, 120);
                    w.Fx.Sfx("skill_explode", 0.9);
                    if (JsMath.Hypot(x - p.X, y - p.Y) < b.Radius + p.Radius) w.DamagePlayer(rng.Range(m.Damage[0], m.Damage[1]) * b.DamageMul, "fire", null);
                    foreach (var o in w.MonstersInRadius(x, y, b.Radius)) if (o != m && o.Breakable == null) w.DamageMonster(o, rng.Range(m.Damage[0], m.Damage[1]) * b.DamageMul * 0.5, new DamageOpts { Color = "#ff9a40", From = new Vec(x, y), Knockback = 0.4 });
                    m.PatternData["exploded"] = 1; m.Dead = true; m.Hp = 0; m.View.Destroyed = true;
                }
                return;
            }
            if (d <= b.Trigger)
            {
                pd["fuse"] = b.Fuse;
                w.Fx.TelegraphCircle(m.X, m.Y, b.Radius, b.Fuse * 1000, 0xff6020);
                w.Fx.Sfx("trap_warn", 1, 1.6);
                return;
            }
            var t = w.Time * 5 + m.Id;
            w.SteerTowards(m, new Vec(p.X + Math.Cos(t) * 0.4, p.Y + Math.Sin(t) * 0.4), m.Speed * slowMul, dt);
        }

        static void Ranged(World w, Monster m, double dt, double d, double slowMul)
        {
            var p = w.Player; var def = m.Def;
            if (w.Time < m.StaggerUntil) return;
            var keep = def.KeepDistance ?? 4;
            var panic = def.PanicRange ?? 0;
            if (m.Windup > 0)
            {
                m.Windup -= dt * slowMul;
                if (m.Windup <= 0)
                {
                    if (m.WindupKind == "bash")
                    {
                        Lunge(w, m, p, 10);
                        if (Dist(m, p) <= panic + 0.4)
                        {
                            var md = def.MeleeDamage ?? new double[] { 2, 4 };
                            var dmgMul = m.Damage[0] / def.Damage[0];
                            w.DamagePlayer(rng.Range(md[0], md[1]) * dmgMul, "phys", m);
                        }
                        w.Fx.Sfx("swing");
                    }
                    else
                    {
                        w.FireArrow(m, rng.Range(m.Damage[0], m.Damage[1]), def.ProjectileSpeed ?? 8);
                        w.Fx.Sfx("swing");
                    }
                    m.AttackCd = m.AttackCooldown;
                }
                return;
            }
            var los = Pathfinding.LineWalkable(w.Map, m.Pos, p.Pos, 0.1);
            void EndRetreat() { if (m.RetreatStart >= 0) { m.RetreatStart = -1; m.RetreatCdUntil = w.Time + (def.RetreatCooldown ?? 0); } }
            if (panic > 0 && d < panic)
            {
                EndRetreat();
                FaceTo(m, p.X, p.Y);
                if (m.AttackCd <= 0) StartWindup(w, m, "bash", def.MeleeWindup ?? 0.35);
                return;
            }
            var maxT = def.RetreatMaxTime ?? double.PositiveInfinity;
            if (d < keep - 1.2 && w.Time >= m.RetreatCdUntil)
            {
                if (m.RetreatStart < 0) m.RetreatStart = w.Time;
                if (w.Time - m.RetreatStart <= maxT)
                {
                    double dx = (m.X - p.X) / d, dy = (m.Y - p.Y) / d;
                    var sp = m.Speed * (def.RetreatSpeedMul ?? 0.8) * slowMul * dt;
                    if (!w.MoveActor(m, dx * sp, dy * sp) && m.AttackCd <= 0 && los) { EndRetreat(); StartWindup(w, m, "shot", 0.45); }
                    FaceTo(m, p.X, p.Y);
                    return;
                }
            }
            EndRetreat();
            var shield = w.Monsters.FirstOrDefault(o => !o.Dead && o.Breakable == null && o.Def.Behavior == "melee" && Dist(o, p) < 3.5 && Dist(o, m) < 5);
            if (shield != null && d < def.AttackRange + 1 && w.Time >= m.RetreatCdUntil)
            {
                double sx = shield.X - p.X, sy = shield.Y - p.Y; var sl = JsMath.Hypot(sx, sy); if (sl == 0) sl = 1;
                var goal = new Vec(shield.X + (sx / sl) * RangedBehind, shield.Y + (sy / sl) * RangedBehind);
                if (Dist(m, goal) > 0.8 && w.Map.WalkableR(goal.X, goal.Y, m.Radius))
                {
                    w.SteerTowards(m, goal, m.Speed * 0.8 * slowMul, dt);
                    if (m.AttackCd <= 0 && los && d <= def.AttackRange) StartWindup(w, m, "shot", 0.45);
                    return;
                }
            }
            if (d <= def.AttackRange && los)
            {
                if (m.AttackCd <= 0) StartWindup(w, m, "shot", 0.45);
                FaceTo(m, p.X, p.Y);
            }
            else w.SteerTowards(m, p.Pos, m.Speed * slowMul, dt);
        }
        static void Taunted(World w, Monster m, double dt, double d, double slowMul)
        {
            var p = w.Player; var reach = m.Def.PanicRange ?? 1.2;
            if (m.Windup > 0) { Ranged(w, m, dt, d, slowMul); return; }
            if (d <= reach) { FaceTo(m, p.X, p.Y); if (m.AttackCd <= 0) StartWindup(w, m, "bash", m.Def.MeleeWindup ?? 0.35); return; }
            w.SteerTowards(m, p.Pos, m.Speed * slowMul, dt);
        }
        static void StartWindup(World w, Monster m, string kind, double t) { m.WindupKind = kind; m.Windup = t; w.Fx.Windup(m, t * 1000); }

        static void Flee(World w, Monster m, double dt, double d)
        {
            var p = w.Player;
            var despawn = m.Def.DespawnAfter ?? 15;
            if (w.Time - m.AggroTime > despawn)
            {
                w.Fx.Ring(m.X, m.Y, 1.2, 0xffd84a, 500, true);
                w.Fx.FloatingText(m.X, m.Y, m.View.Height, "사라졌다!", "#ffd84a");
                w.Fx.Sfx("portal");
                m.Dead = true; m.View.Destroyed = true;
                return;
            }
            if (d > 9) return;
            var best = new Vec(0, 0); var bestScore = double.NegativeInfinity;
            for (int k = 0; k < 12; k++)
            {
                var a = (k / 12.0) * Math.PI * 2;
                double dx = Math.Cos(a), dy = Math.Sin(a);
                double nx = m.X + dx * 1.2, ny = m.Y + dy * 1.2;
                if (!w.Map.WalkableR(nx, ny, m.Radius)) continue;
                double far = m.X + dx * 3, fy = m.Y + dy * 3;
                var open = w.Map.Walkable(far, fy) ? 1.5 : 0;
                var score = JsMath.Hypot(nx - p.X, ny - p.Y) + open + rng.Range(0, 0.3);
                if (score > bestScore) { bestScore = score; best = new Vec(dx, dy); }
            }
            var spd = m.Speed * dt;
            w.MoveActor(m, best.X * spd, best.Y * spd);
            m.View.FacingSx = Iso.TileToScreen(best.X, best.Y).X;
        }
    }

    public static class BossAI
    {
        static Rng rng => GlobalRng.Instance;
        static string[] PATTERNS = { "slam", "summon", "charge", "sandpool" };

        public static void UpdateBoss(World w, Monster m, double dt, double d, double slowMul)
        {
            var b = m.Def.Boss; var p = w.Player;
            var enraged = m.Hp < m.MaxHp * 0.5;
            m.PatternT -= dt;
            if (m.Pattern == "charge-wind")
            {
                m.PatternData["t"] -= dt;
                if (m.PatternData["t"] <= 0) { m.Pattern = "charge-go"; w.Fx.Sfx("bossRoar"); w.Fx.Shake(0.004, 150); }
                return;
            }
            if (m.Pattern == "charge-go")
            {
                var pd = m.PatternData;
                var step = b.Charge.Speed * dt;
                var moved = w.MoveActor(m, pd["dx"] * step, pd["dy"] * step);
                pd["left"] -= step;
                if (pd.Get("hit", 0) == 0 && JsMath.Hypot(p.X - m.X, p.Y - m.Y) < b.Charge.Width + m.Radius)
                {
                    pd["hit"] = 1;
                    w.DamagePlayer(rng.Range(b.Charge.Damage[0], b.Charge.Damage[1]), "phys", m);
                    w.Fx.Shake(0.008, 160);
                }
                if (pd["left"] <= 0 || !moved) { m.Pattern = null; w.Fx.ClearTelegraph(m.Id); w.Fx.Crack(m.X, m.Y); }
                return;
            }
            if (m.Pattern == "slam" || m.Pattern == "summon")
            {
                m.PatternData["t"] -= dt;
                if (m.PatternData["t"] <= 0) m.Pattern = null;
                return;
            }
            if (m.PatternT <= 0 && d < 12)
            {
                m.PatternT = b.PatternCooldown * (enraged ? 0.65 : 1);
                var pick = rng.Pick(PATTERNS);
                var summons = w.Monsters.Count(o => o.SummonedBy == m && !o.Dead);
                var maxSum = enraged ? b.Summon.EnragedMax ?? b.Summon.Max : b.Summon.Max;
                if (pick == "summon" && summons >= maxSum) pick = "slam";
                if (pick == "sandpool" && b.Sandpool == null) pick = "slam";
                if (pick == "charge" && d < 2.5) pick = "slam";
                StartPattern(w, m, pick, enraged);
                return;
            }
            var reach = m.Def.AttackRange + m.Radius + p.Radius;
            if (m.Windup > 0)
            {
                m.Windup -= dt * slowMul;
                if (m.Windup <= 0)
                {
                    MonsterAI.Lunge(w, m, p, 16, 120);
                    if (JsMath.Hypot(m.X - p.X, m.Y - p.Y) <= reach + 0.4) w.DamagePlayer(rng.Range(m.Damage[0], m.Damage[1]), "phys", m);
                    m.AttackCd = m.AttackCooldown;
                }
                return;
            }
            if (d <= reach && m.AttackCd <= 0) { m.Windup = 0.5; w.Fx.Windup(m, 500); return; }
            if (d > reach * 0.9) w.SteerTowards(m, p.Pos, m.Speed * slowMul * (enraged ? 1.25 : 1), dt);
        }

        static void StartPattern(World w, Monster m, string kind, bool enraged)
        {
            var b = m.Def.Boss; var p = w.Player;
            w.Fx.Windup(m, 400);
            if (kind == "slam")
            {
                var n = (int)(b.Slam.Count + (enraged ? 1 : 0));
                m.Pattern = "slam";
                m.PatternData = new PatternData { ["t"] = 0.35 * n + 0.4 };
                for (int i = 0; i < n; i++)
                {
                    var ii = i;
                    w.Schedule(i * 0.35, () =>
                    {
                        var tx = p.X + (ii == 0 ? 0 : rng.Range(-1.2, 1.2)); var ty = p.Y + (ii == 0 ? 0 : rng.Range(-1.2, 1.2));
                        w.Fx.TelegraphCircle(tx, ty, b.Slam.Radius, b.Slam.Telegraph * 1000, 0xff3030);
                        w.Schedule(b.Slam.Telegraph, () =>
                        {
                            w.Fx.Ring(tx, ty, b.Slam.Radius, 0xffa060, 300, true);
                            w.Fx.Crack(tx, ty);
                            w.Fx.Shake(0.006, 120);
                            w.Fx.Sfx("hit");
                            if (!m.Dead && JsMath.Hypot(p.X - tx, p.Y - ty) <= b.Slam.Radius) w.DamagePlayer(rng.Range(b.Slam.Damage[0], b.Slam.Damage[1]), "phys", null);
                        });
                    });
                }
                w.Fx.AttackLunge(m, 0, 1, 18, 200);
            }
            else if (kind == "sandpool")
            {
                var sp = b.Sandpool;
                m.Pattern = "slam"; m.PatternData = new PatternData { ["t"] = 0.6 };
                w.Fx.FloatingText(m.X, m.Y, m.View.Height + 10, "모래여, 삼켜라!", "#e0c080", 15);
                w.Fx.Sfx("skill_curse", 1, 0.7);
                for (int i = 0; i < sp.Count + (enraged ? 1 : 0); i++)
                {
                    var tx = p.X + (i == 0 ? 0 : rng.Range(-sp.Spread, sp.Spread)); var ty = p.Y + (i == 0 ? 0 : rng.Range(-sp.Spread, sp.Spread));
                    if (!w.Map.Walkable(tx, ty)) continue;
                    w.Fx.TelegraphCircle(tx, ty, sp.Radius, sp.Telegraph * 1000, 0xd8a040);
                    w.Schedule(sp.Telegraph, () =>
                    {
                        w.Fx.Pool(tx, ty, sp.Radius, sp.Duration * 1000, 0xc09040);
                        for (int k = 0; k < sp.Duration / 0.5; k++) w.Schedule(k * 0.5, () =>
                        {
                            if (World.MathRandom.Next() < 0.5) w.Fx.Dust(tx + rng.Range(-0.6, 0.6), ty + rng.Range(-0.6, 0.6), 2, 0.6);
                            if (!m.Dead && JsMath.Hypot(p.X - tx, p.Y - ty) <= sp.Radius) { w.DamagePlayer(rng.Range(sp.Damage[0], sp.Damage[1]), "phys", null); p.SlowUntil = Math.Max(p.SlowUntil, w.Time + 0.6); }
                        });
                    });
                }
            }
            else if (kind == "summon")
            {
                m.Pattern = "summon";
                m.PatternData = new PatternData { ["t"] = 1.0 };
                w.Fx.Sfx("bossRoar");
                w.Fx.Ring(m.X, m.Y, 3, 0x9a40ff, 600, true);
                w.Fx.FloatingText(m.X, m.Y, m.View.Height + 10, "일어나라, 내 종들이여!", "#c080ff", 16);
                var cnt = enraged ? b.Summon.EnragedCount ?? b.Summon.Count : b.Summon.Count;
                for (int i = 0; i < cnt; i++)
                {
                    var a = (i / cnt) * Math.PI * 2 + rng.Range(0, 1);
                    var at = new Vec(m.X + Math.Cos(a) * 2.2, m.Y + Math.Sin(a) * 2.2);
                    if (!w.Map.WalkableR(at.X, at.Y, 0.3)) at = new Vec(m.X, m.Y);
                    w.Schedule(0.5, () =>
                    {
                        if (m.Dead) return;
                        w.Fx.Ring(at.X, at.Y, 0.9, 0x9a40ff, 400, true);
                        var s = w.SpawnMonster(b.Summon.Monster, at);
                        s.SummonedBy = m; s.Aggro = true; s.AggroTime = w.Time; s.Xp = JsMath.Round(s.Xp * 0.5);
                    });
                }
            }
            else
            {
                double dx = p.X - m.X, dy = p.Y - m.Y; var l = JsMath.Hypot(dx, dy); if (l == 0) l = 1;
                double nx = dx / l, ny = dy / l;
                var len = b.Charge.Distance;
                m.Pattern = "charge-wind";
                m.PatternData = new PatternData { ["t"] = b.Charge.Telegraph, ["dx"] = nx, ["dy"] = ny, ["left"] = len, ["hit"] = 0 };
                w.Fx.TelegraphLine(m.X, m.Y, m.X + nx * len, m.Y + ny * len, b.Charge.Width * 2, 0xff3030, 0, m.Id);
                m.View.FacingSx = Iso.TileToScreen(nx, ny).X;
            }
        }
    }
}
