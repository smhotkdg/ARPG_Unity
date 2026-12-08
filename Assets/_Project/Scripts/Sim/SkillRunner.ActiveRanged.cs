// 액티브: 화살비·연사·폭발 화살·덫·후퇴·함성·도발·깃발·도끼 — SkillRunner 일부 (u0.12.0에서 동작 그대로 나눔)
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
        void ArrowRain(string id, Prm q, Vec point)
        {
            var c = ctrl.LastWalkableOnLine(p.Pos, ClampTarget(p.Pos, point, R(q, "range")));
            var waves = JsMath.Round(R(q, "waves"));
            w.Fx.TelegraphCircle(c.X, c.Y, R(q, "radius"), 300, 0xe0e8ff);
            for (int k = 0; k < waves; k++)
            {
                w.Schedule(0.25 + k * 0.22, () =>
                {
                    for (int i = 0; i < 6; i++)
                    {
                        double a = rng.Range(0, Math.PI * 2), r = rng.Range(0, R(q, "radius"));
                        w.Fx.Streak(c.X + Math.Cos(a) * r, c.Y + Math.Sin(a) * r, Math.PI / 2, 0xe0e8ff);
                    }
                    w.Fx.Ring(c.X, c.Y, R(q, "radius"), 0xe0e8ff, 200);
                    foreach (var m in w.MonstersInRadius(c.X, c.Y, R(q, "radius"))) Hit(m, id, R(q, "damage"), new HitOptions { Knockback = 0.1, Hitstop = 20, Ranged = true });
                });
            }
        }

        void Barrage(string id, Prm q)
        {
            var n = Math.Max(1, JsMath.Round(R(q, "arrows")));
            p.ChannelUntil = w.Time + R(q, "duration");
            var ps = Mod(id, "pierceShots"); var sp = Mod(id, "spreadShots");
            for (int i = 0; i < n; i++)
            {
                w.Schedule((i * R(q, "duration")) / n, () =>
                {
                    if (p.Dead) return;
                    var d = ctrl.AimDir();
                    if (sp != null) d = Rotate(d, rng.Range(-sp["spread"] / 2, sp["spread"] / 2));
                    p.View.FacingSx = Iso.TileToScreen(d.X, d.Y).X;
                    Arrow(id, d, new Prm { ["speed"] = 18, ["range"] = 9, ["knockback"] = 0.15 }, R(q, "damage"), (int)O(ps, "pierce", 0), 0.35, 0xf0e0c0);
                    w.Fx.Sfx("swing");
                });
            }
        }

        void ExplosiveArrow(string id, Prm q, Vec dir)
        {
            var cl = Mod(id, "cluster");
            void Boom(double x, double y)
            {
                Explosion(x, y, R(q, "radius"), id, R(q, "damage"), 0xff7a20);
                w.Fx.ScreenFlash(0xff8030, 0.08, 100);
                if (cl != null) for (int i = 0; i < cl["count"]; i++)
                    {
                        var a = (i / cl["count"]) * Math.PI * 2 + rng.Range(0, 1);
                        double bx = x + Math.Cos(a) * R(q, "radius"), by = y + Math.Sin(a) * R(q, "radius");
                        w.Schedule(0.15 + i * 0.07, () => Explosion(bx, by, R(q, "radius") * 0.55, id, cl["damage"], 0xffa040));
                    }
            }
            var done = false;
            w.FirePlayerProjectile(p.Pos, dir, R(q, "speed"), 9, (m, pr) => { done = true; Boom(m.X, m.Y); }, 0.4, 0, "player_arrow", 0xff9040, null, 1.2, pr => { if (!done) Boom(pr.X, pr.Y); });
        }

        void TrapSkill(string id, Prm q, Vec point, Vec dir)
        {
            var n = Math.Max(1, (int)JsMath.Round(R(q, "traps")));
            var c = ctrl.LastWalkableOnLine(p.Pos, ClampTarget(p.Pos, point, R(q, "range")));
            var perp = new Vec(-dir.Y, dir.X);
            for (int i = 0; i < n; i++)
            {
                var off = n == 1 ? 0 : (i - (n - 1) / 2.0) * 1.4;
                double x = c.X + perp.X * off, y = c.Y + perp.Y * off;
                if (!w.Map.Walkable(x, y)) continue;
                w.Traps.Add(new Trap
                {
                    X = x, Y = y, R = R(q, "radius"), Until = w.Time + 20,
                    OnTrigger = _ =>
                    {
                        w.Fx.Ring(x, y, R(q, "radius"), 0xc0a060, 320, true);
                        w.Fx.Spikes(x, y, 5); w.Fx.Shake(0.006, 120);
                        foreach (var m in w.MonstersInRadius(x, y, R(q, "radius")))
                            if (!Hit(m, id, R(q, "damage"), new HitOptions { Knockback = 0, Hitstop = 70, Strong = true, Ranged = true })) m.RootUntil = Math.Max(m.RootUntil, w.Time + R(q, "root"));
                    },
                });
            }
            while (w.Traps.Count > n * 2) w.Traps.RemoveAt(0);
        }

        void Disengage(string id, Prm q, Vec aim)
        {
            var back = new Vec(-aim.X, -aim.Y);
            var to = ctrl.LastWalkableOnLine(p.Pos, new Vec(p.X + back.X * R(q, "distance"), p.Y + back.Y * R(q, "distance")));
            var inv = Mod(id, "postInvuln");
            p.InvulnUntil = Math.Max(p.InvulnUntil, w.Time + 0.35 + O(inv, "duration", 0));
            var n = Math.Max(1, JsMath.Round(R(q, "arrows")));
            for (int i = 0; i < n; i++)
            {
                var a = n == 1 ? 0 : -10 + (20 * i) / (n - 1);
                Arrow(id, Rotate(aim, a), new Prm { ["speed"] = 18, ["range"] = 9, ["knockback"] = 0.5 }, R(q, "damage"), 0, 0.35, 0xa0e0b0);
            }
            p.Motion = new Motion
            {
                FromX = p.X, FromY = p.Y, ToX = to.X, ToY = to.Y, T = 0, Dur = 0.22, Arc = 14,
                OnStep = (_, __) => w.Fx.Afterimage(p, 0xa0e0b0, 220),
                OnEnd = () => w.Fx.Dust(p.X, p.Y, 4, 0.8),
            };
        }

        void BattleCry(string id, Prm q)
        {
            p.Buffs = p.Buffs.Where(b => b.Id != "battle_cry").ToList();
            p.Buffs.Add(new Buff { Id = "battle_cry", Until = w.Time + R(q, "duration"), Effects = new List<Effect> { new Effect("damagePct", JsMath.Round(R(q, "damagePct"))) } });
            w.MarkStatsDirty();
            for (int k = 0; k < 3; k++) { var kk = k; w.Schedule(k * 0.11, () => w.Fx.Ring(p.X, p.Y, 2.5 + kk * 1.2, 0xffc040, 500, kk == 0)); }
            w.Fx.Sparks(p.X, p.Y, 40, 0xffd060, 20, 1.6);
            w.Fx.FloatingText(p.X, p.Y, p.View.Height + 34, $"공격력 +{JsFmt.Num(JsMath.Round(R(q, "damagePct")))}%", "#ffc040", 18);
            w.Fx.ScreenFlash(0xffc040, 0.18, 220); w.Fx.Shake(0.007, 220); w.Fx.ZoomPunch(0.04, 120);
            w.Fx.Windup(p, 200);
            var fear = Mod(id, "intimidate");
            foreach (var m in w.MonstersInRadius(p.X, p.Y, O(fear, "radius", 3)))
            {
                if (!m.IsBoss) { m.KnockVx = (m.X - p.X) * 3; m.KnockVy = (m.Y - p.Y) * 3; m.KnockT = 0.12; w.Fx.HitReact(m, m.X - p.X, false); }
                if (fear != null) { m.WeakenUntil = w.Time + R(q, "duration"); m.WeakenPct = fear["weaken"]; }
            }
        }

        void Taunt(string id, Prm q)
        {
            var v = Mod(id, "vuln"); var dr = Mod(id, "tauntDr");
            var n = 0;
            foreach (var m in w.MonstersInRadius(p.X, p.Y, R(q, "radius")))
            {
                m.TauntUntil = w.Time + R(q, "duration"); m.Aggro = true; n++;
                if (v != null) Vuln(m, v["vuln"], R(q, "duration"));
                w.Fx.FloatingText(m.X, m.Y, m.View.Height + 4, "!", "#ff7040", 18);
            }
            if (dr != null) { p.TauntDrUntil = w.Time + R(q, "duration"); p.TauntDrPct = dr["dr"]; }
            for (int k = 0; k < 2; k++) { var kk = k; w.Schedule(k * 0.12, () => w.Fx.Ring(p.X, p.Y, R(q, "radius") * (0.6 + kk * 0.4), 0xff7040, 420, kk == 0)); }
            w.Fx.Shake(0.006, 160);
            w.Fx.FloatingText(p.X, p.Y, p.View.Height + 30, $"도발 {n}", "#ff9060", 16);
        }

        void WarBanner(string id, Prm q)
        {
            var max = Mod(id, "twoBanners") != null ? 2 : 1;
            w.Banners.Add(new Banner
            {
                X = p.X, Y = p.Y, R = R(q, "radius"), Until = w.Time + R(q, "duration"), Slow = Mod(id, "bannerSlow") != null,
                Effects = new List<Effect> { new Effect("attackSpeedPct", JsMath.Round(R(q, "attackSpeedPct"))), new Effect("hpRegen", R(q, "hpRegen")) },
            });
            while (w.Banners.Count > max) w.Banners.RemoveAt(0);
            w.Fx.Ring(p.X, p.Y, R(q, "radius"), 0xffd040, 400, true);
            w.Fx.Sparks(p.X, p.Y, 40, 0xffe080, 14, 1.2);
        }

        void ThrowAxe(string id, Prm q, Vec dir)
        {
            var tw = Mod(id, "threeWay"); var boom = Mod(id, "boomerang");
            var dirs = tw != null ? new[] { -20.0, 0, 20 }.Select(a => Rotate(dir, a)).ToList() : new List<Vec> { dir };
            void Fire(Vec from, Vec dd, double range, bool back) => w.FirePlayerProjectile(from, dd, R(q, "speed"), range,
                (m, pr) => { Hit(m, id, R(q, "damage") * O(tw, "damageMul", 1), new HitOptions { Knockback = 0.6, Hitstop = 60, Strong = true }); w.Fx.Sparks(m.X, m.Y, 30, 0xd0d8e0, 10, 1.1); },
                0.5, (int)JsMath.Round(R(q, "pierce")), "axe", null, 18, 1,
                !back && boom != null ? (Action<PlayerProjectile>)(pr => { var bd = NormDir(new Vec(pr.X, pr.Y), p.Pos); Fire(new Vec(pr.X, pr.Y), bd, Math.Max(1.5, JsMath.Hypot(pr.X - p.X, pr.Y - p.Y)), true); }) : null);
            foreach (var d in dirs) Fire(p.Pos, d, R(q, "range"), false);
        }
    }
}
