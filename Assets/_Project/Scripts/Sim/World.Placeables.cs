// 플레이어 투사체·장판·덫·깃발 — World 일부 (u0.12.0에서 동작 그대로 나눔)
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    public partial class World
    {
        // ---------------- 플레이어 투사체 · 장판 · 덫 · 깃발 ----------------
        public Vec GunFired() { var tip = GunTip?.Invoke(); Fx.RigFire(); return tip; }
        public PlayerProjectile FirePlayerProjectile(Vec from, Vec dir, double speed, double range, Action<Monster, PlayerProjectile> onHit,
            double width = 0.35, int pierce = 0, string texture = null, uint? tint = null, double? spin = null, double scale = 1, Action<PlayerProjectile> onEnd = null, Vec muzzle = null)
        {
            var pr = new PlayerProjectile
            {
                X = from.X + dir.X * 0.4, Y = from.Y + dir.Y * 0.4, Vx = dir.X * speed, Vy = dir.Y * speed, Ttl = range / speed,
                Width = width, Pierce = pierce, Texture = texture ?? "arrow", Tint = tint, Spin = spin, Scale = scale, OnHit = onHit, OnEnd = onEnd, MuzzleScreen = muzzle,
            };
            PlayerProjectiles.Add(pr);
            return pr;
        }
        void UpdatePlayerProjectiles(double dt)
        {
            foreach (var pr in PlayerProjectiles.ToList())
            {
                if (pr.Ended) continue;
                pr.X += pr.Vx * dt; pr.Y += pr.Vy * dt; pr.Ttl -= dt;
                var end = pr.Ttl <= 0 || !Map.Walkable(pr.X, pr.Y);
                if (!end) foreach (var m in Monsters.ToList())
                    {
                        if (m.Dead || pr.Hit.Contains(m.Id)) continue;
                        if (JsMath.Hypot(m.X - pr.X, m.Y - pr.Y) > m.Radius + pr.Width) continue;
                        pr.Hit.Add(m.Id);
                        pr.OnHit(m, pr);
                        if (pr.Pierce-- <= 0) { end = true; break; }
                    }
                if (end) { pr.Ended = true; pr.OnEnd?.Invoke(pr); }
            }
            if (PlayerProjectiles.Exists(pr => pr.Ended)) PlayerProjectiles = PlayerProjectiles.Where(pr => !pr.Ended).ToList();   // u0.13.0 지울 것이 있을 때만
        }
        public void AddField(GroundField f) { Fields.Add(f); }
        void UpdateFields(double dt)
        {
            var p = Player;
            foreach (var f in Fields.ToList())
            {
                f.Tick -= dt;
                if (f.Tick <= 0)
                {
                    f.Tick = 0.5;
                    foreach (var pt in f.Pts) if (rng.Chance(0.5)) Fx.Dust(pt.X, pt.Y, 1, 0.5);
                    foreach (var m in Monsters.ToList())
                    {
                        if (m.Dead || !f.Pts.Any(pt => JsMath.Hypot(m.X - pt.X, m.Y - pt.Y) <= f.R + m.Radius)) continue;
                        var c = f.Status == "poison" ? POISON_COLOR : f.Status == "burn" ? "#ff9a40" : "#ffb070";
                        if (!DamageMonster(m, RollPlayerDamage(f.DpsMul * 0.5), new DamageOpts { Color = c, Kind = "dot" }))
                        {
                            if (f.Status == "poison") ApplyPoison(m, 1.2); else if (f.Status == "burn") ApplyBurn(m, 1.2);
                        }
                    }
                }
            }
            if (AnyExpired(Fields, f => f.Until, Time)) Fields = Fields.Where(f => f.Until > Time).ToList();
            foreach (var t in Traps.ToList())
            {
                var m = Monsters.FirstOrDefault(o => !o.Dead && JsMath.Hypot(o.X - t.X, o.Y - t.Y) <= t.R * 0.6 + o.Radius);
                if (m != null) { t.Until = 0; t.OnTrigger(m); }
            }
            if (AnyExpired(Traps, t => t.Until, Time)) Traps = Traps.Where(t => t.Until > Time).ToList();
            List<Effect> inside = new List<Effect>();
            foreach (var b in Banners)
            {
                if (JsMath.Hypot(p.X - b.X, p.Y - b.Y) <= b.R) inside = b.Effects;
                if (b.Slow) foreach (var m in MonstersInRadius(b.X, b.Y, b.R)) m.SlowUntil = Math.Max(m.SlowUntil, Time + 0.3);
            }
            if ((inside.Count > 0) != (p.BannerEffects.Count > 0)) { p.BannerEffects = inside; MarkStatsDirty(); }
            if (AnyExpired(Banners, b => b.Until, Time)) Banners = Banners.Where(b => b.Until > Time).ToList();
        }
    }
}
