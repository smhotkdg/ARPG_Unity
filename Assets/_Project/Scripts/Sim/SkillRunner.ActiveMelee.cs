// 액티브: 도약·돌진·갈고리·방어·돌격·균열 — SkillRunner 일부 (u0.12.0에서 동작 그대로 나눔)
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
        // ================= 액티브 스킬 =================
        public void CastActive(string id, Monster target, Vec point)
        {
            var q = Params(id);
            var dir = NormDir(p.Pos, point);
            var ang = ScreenAng(dir);
            p.View.FacingSx = Iso.TileToScreen(dir.X, dir.Y).X;
            switch (id)
            {
                case "leap": Leap(id, q, point); return;
                case "charge": Charge(id, q, dir, ang); return;
                case "chain_hook": ChainHook(id, q, dir); return;
                case "tremor": Tremor(id, q); return;
                case "counter": Counter(id, q); return;
                case "rush": Rush(id, q, dir, ang, (int)JsMath.Round(R(q, "dashes"))); return;
                case "fissure": Fissure(id, q, dir); return;
                case "arrow_rain": ArrowRain(id, q, point); return;
                case "barrage": Barrage(id, q); return;
                case "explosive_arrow": ExplosiveArrow(id, q, dir); return;
                case "trap": TrapSkill(id, q, point, dir); return;
                case "disengage": Disengage(id, q, dir); return;
                case "battle_cry": BattleCry(id, q); return;
                case "taunt": Taunt(id, q); return;
                case "war_banner": WarBanner(id, q); return;
                case "throw_axe": ThrowAxe(id, q, dir); return;
                case "execute": case "mark": if (target != null) CastSingle(id, target); return;
            }
            var def = GameData.GetSkill(id);
            if (def.Impl != null) CastGeneric(id, def, q, point, dir, ang);
        }
        public void CastSingle(string id, Monster t)
        {
            var q = Params(id);
            if (id == "execute")
            {
                var low = t.Hp / t.MaxHp * 100 <= R(q, "threshold");
                var sp = Iso.TileToScreen(t.X - p.X, t.Y - p.Y);
                w.Fx.Slash(t.X, t.Y, 36, Math.Atan2(sp.Y, sp.X) + 0.3, 0xff2020, low ? 1.7 : 1.3, 220, 1);
                var killed = Hit(t, id, R(q, "damage") + (low ? R(q, "bonus") : 0), new HitOptions { Knockback = 0.6, Hitstop = low ? 130 : 90, Strong = true, Color = low ? "#ff3030" : null });
                if (low) { w.Fx.ScreenFlash(0xff2020, 0.15, 160); w.Fx.ZoomPunch(0.05, 110); w.Fx.Callout(t.X, t.Y, t.View.Height + 10, "처형!", "#ff4040"); }
                if (killed)
                {
                    p.Mana = Math.Min(p.Stats.MaxMana, p.Mana + R(q, "manaRefund"));
                    if (Mod(id, "cdResetOnKill") != null) { p.SkillCd[id] = 0; p.Charges[id] = MaxCharges(id); w.Fx.FloatingText(p.X, p.Y, p.View.Height + 20, "재사용 초기화", "#ff8080", 13); }
                }
            }
            else if (id == "mark")
            {
                t.MarkedUntil = w.Time + R(q, "duration");
                t.PatternData["markCrit"] = O(Mod(id, "critBonus"), "crit", 0);
                Vuln(t, R(q, "vuln"), R(q, "duration"));
                w.Fx.Ring(t.X, t.Y, 1.0, 0xff70d0, 400, true);
                w.Fx.Ring(t.X, t.Y, 1.6, 0xff70d0, 500);
                w.Fx.Beam(p.X, p.Y, t.X, t.Y, 0xff70d0, 3, 200);
                w.Fx.FloatingText(t.X, t.Y, t.View.Height + 10, $"표식 +{JsFmt.Num(JsMath.Round(R(q, "vuln")))}%", "#ff90e0", 14);
            }
        }

        void Leap(string id, Prm q, Vec point)
        {
            var to = ClampTarget(p.Pos, point, R(q, "range"));
            to = ctrl.LastWalkableOnLine(p.Pos, to);
            p.InvulnUntil = Math.Max(p.InvulnUntil, w.Time + 0.4);
            p.Motion = new Motion
            {
                FromX = p.X, FromY = p.Y, ToX = to.X, ToY = to.Y, T = 0, Dur = 0.4, Arc = 90,
                OnStep = (_, __) => { if (World.MathRandom.Next() < 0.5) w.Fx.Afterimage(p, 0xd0b080, 220); },
                OnEnd = () =>
                {
                    w.Fx.Ring(p.X, p.Y, R(q, "radius"), 0xd0b080, 340, true);
                    w.Fx.Ring(p.X, p.Y, R(q, "radius") * 1.5, 0xfff0c0, 420);
                    w.Fx.Crack(p.X, p.Y); w.Fx.Spikes(p.X, p.Y, 5); w.Fx.Dust(p.X, p.Y, 12, 2);
                    w.Fx.Shake(0.012, 200); w.Fx.ZoomPunch(0.05, 100); w.Fx.ScreenFlash(0xfff0c0, 0.12, 120);
                    foreach (var m in w.MonstersInRadius(p.X, p.Y, R(q, "radius"))) Hit(m, id, R(q, "damage"), new HitOptions { Knockback = 1.1, Hitstop = 90, Strong = true });
                },
            };
        }

        void Charge(string id, Prm q, Vec dir, double ang)
        {
            var to = ctrl.LastWalkableOnLine(p.Pos, new Vec(p.X + dir.X * R(q, "distance"), p.Y + dir.Y * R(q, "distance")));
            var hit = new HashSet<int>();
            var wall = Mod(id, "wallStun"); var guard = Mod(id, "postInvuln");
            p.Motion = new Motion
            {
                FromX = p.X, FromY = p.Y, ToX = to.X, ToY = to.Y, T = 0, Dur = Math.Max(0.12, Iso.Dist(p.Pos, to) / 16), Arc = 0,
                OnStep = (x, y) =>
                {
                    w.Fx.Afterimage(p, 0x80b0ff, 240);
                    if (World.MathRandom.Next() < 0.6) w.Fx.Streak(x, y, ang);
                    foreach (var m in w.MonstersInRadius(x, y, 0.9))
                    {
                        if (hit.Contains(m.Id)) continue;
                        hit.Add(m.Id);
                        var killed = Hit(m, id, R(q, "damage"), new HitOptions { Knockback = R(q, "knockback"), Hitstop = 70, Strong = true });
                        w.Fx.Sparks(m.X, m.Y, 30, 0x9fc8ff, 12, 1.3);
                        w.Fx.Shake(0.008, 90);
                        if (wall != null && !killed && !w.Map.WalkableR(m.X + dir.X * 1.2, m.Y + dir.Y * 1.2, m.Radius))
                        {
                            var mm = m;
                            w.Schedule(0.12, () => { if (mm.Dead) return; Stun(mm, wall["stun"]); Hit(mm, id, wall["damage"], new HitOptions { Hitstop = 80, Strong = true }); w.Fx.Callout(mm.X, mm.Y, mm.View.Height, "쾅!", "#9fc8ff"); });
                        }
                    }
                },
                OnEnd = () => { w.Fx.Dust(p.X, p.Y, 6, 1.2); w.Fx.Ring(p.X, p.Y, 1.2, 0x9fc8ff, 250); if (guard != null) p.InvulnUntil = Math.Max(p.InvulnUntil, w.Time + guard["duration"]); },
            };
        }

        void ChainHook(string id, Prm q, Vec dir)
        {
            var range = ClipLine(p.Pos, dir, R(q, "range"));
            var n = Math.Max(1, (int)JsMath.Round(R(q, "chains")));
            var cands = JsSort.Sort(w.Monsters.Where(m => !m.Dead && InLine(m, p.X, p.Y, dir, range, 0.55)).ToList(),
                (a, b) => ((a.X - p.X) * dir.X + (a.Y - p.Y) * dir.Y) - ((b.X - p.X) * dir.X + (b.Y - p.Y) * dir.Y)).Take(n).ToList();
            double endX = cands.Count > 0 ? cands[cands.Count - 1].X : p.X + dir.X * range, endY = cands.Count > 0 ? cands[cands.Count - 1].Y : p.Y + dir.Y * range;
            w.Fx.Beam(p.X, p.Y, endX, endY, 0xc0c8d0, 3, 260, 34);
            for (int i = 0; i < cands.Count; i++)
            {
                var m = cands[i]; var ii = i;
                w.Schedule(0.08 + i * 0.06, () =>
                {
                    if (m.Dead) return;
                    var killed = Hit(m, id, R(q, "damage"), new HitOptions { Knockback = 0, Hitstop = 80, Strong = true });
                    if (killed || m.IsBoss) return;
                    double tx = p.X + dir.X * (1.0 + ii * 0.6), ty = p.Y + dir.Y * (1.0 + ii * 0.6);
                    if (w.Map.WalkableR(tx, ty, m.Radius)) { m.X = tx; m.Y = ty; }
                    w.Fx.Dust(m.X, m.Y, 4, 0.8);
                    m.Windup = 0;
                });
            }
            if (cands.Count == 0) w.Fx.FloatingText(p.X, p.Y, p.View.Height, "빗나감", "#aaaaaa", 12);
        }

        void Tremor(string id, Prm q)
        {
            var r = R(q, "radius") * O(Mod(id, "clearProjectiles"), "radiusMul", 1);
            var stun = R(q, "stun") + O(Mod(id, "stunPlus"), "stun", 0);
            for (int k = 0; k < 3; k++) { var kk = k; w.Schedule(k * 0.08, () => w.Fx.Ring(p.X, p.Y, r * (0.5 + kk * 0.25), 0xd8b070, 320, kk == 0)); }
            w.Fx.Dust(p.X, p.Y, 14, 2); w.Fx.Shake(0.012, 260); w.Fx.ZoomPunch(0.04, 110);
            w.Fx.Windup(p, 180);
            foreach (var m in w.MonstersInRadius(p.X, p.Y, r)) if (!Hit(m, id, R(q, "damage"), new HitOptions { Knockback = 0.3, Hitstop = 60, Strong = true })) { Stun(m, stun); Knockup(m); }
            if (Mod(id, "clearProjectiles") != null)
                foreach (var pr in w.Projectiles) if (JsMath.Hypot(pr.X - p.X, pr.Y - p.Y) <= r) { pr.Ttl = 0; w.Fx.Sparks(pr.X, pr.Y, 30, 0xd8b070, 5, 0.8); }
        }

        void Counter(string id, Prm q)
        {
            p.BlockUntil = w.Time + R(q, "duration");
            p.Swing = new Swing { T = 0, Total = R(q, "duration"), ImpactAt = 0, Impacted = true, Action = PlayerAction.Skill(id, null, new Vec(p.X, p.Y)) };
            w.Fx.Ring(p.X, p.Y, 1.1, 0xa0d0ff, JsMath.Round(R(q, "duration") * 1000), true);
            w.Fx.Ring(p.X, p.Y, 1.4, 0xffffff, 300);
            w.Fx.Flash(p, 120);
        }
        void OnBlocked(Monster src)
        {
            var q = Params("counter");
            w.Fx.Callout(p.X, p.Y, p.View.Height, "막기!", "#a0d0ff");
            w.Fx.ScreenFlash(0xa0d0ff, 0.12, 120); w.Hitstop(90);
            if (src != null && !src.Dead && Iso.Dist(p.Pos, src.Pos) <= 3)
            {
                var sp = Iso.TileToScreen(src.X - p.X, src.Y - p.Y);
                w.Fx.Slash(src.X, src.Y, 34, Math.Atan2(sp.Y, sp.X), 0xa0d0ff, 1.5, 200, 1);
                Hit(src, "counter", R(q, "damage"), new HitOptions { Knockback = 1.2, Hitstop = 110, Strong = true });
            }
            BlockBuff();
        }
        void OnArrowBlocked(Projectile pr)
        {
            var rf = Mod("counter", "reflectToShooter");
            if (rf != null && pr.From != null && !pr.From.Dead)
            {
                var from = pr.From;
                w.Fx.Beam(p.X, p.Y, from.X, from.Y, 0xa0d0ff, 3, 220);
                w.Schedule(0.1, () => Hit(from, "counter", rf["damage"], new HitOptions { Knockback = 0.5, Hitstop = 60, Ranged = true }));
            }
            BlockBuff();
        }
        void BlockBuff()
        {
            var b = Mod("counter", "blockBuff");
            if (b == null) return;
            p.Buffs = p.Buffs.Where(x => x.Id != "counter").ToList();
            p.Buffs.Add(new Buff { Id = "counter", Until = w.Time + b["duration"], Effects = new List<Effect> { new Effect("damagePct", b["damagePct"]) } });
            w.MarkStatsDirty();
        }

        void Rush(string id, Prm q, Vec dir, double ang, int left)
        {
            var to = ctrl.LastWalkableOnLine(p.Pos, new Vec(p.X + dir.X * R(q, "distance"), p.Y + dir.Y * R(q, "distance")));
            var hit = new HashSet<int>();
            p.InvulnUntil = Math.Max(p.InvulnUntil, w.Time + 0.2);
            p.Motion = new Motion
            {
                FromX = p.X, FromY = p.Y, ToX = to.X, ToY = to.Y, T = 0, Dur = Math.Max(0.08, Iso.Dist(p.Pos, to) / 18), Arc = 4,
                OnStep = (x, y) =>
                {
                    w.Fx.Afterimage(p, 0xffd080, 200);
                    if (World.MathRandom.Next() < 0.5) w.Fx.Streak(x, y, ang, 0xffd080);
                    foreach (var m in w.MonstersInRadius(x, y, 0.95))
                    {
                        if (hit.Contains(m.Id)) continue;
                        hit.Add(m.Id);
                        Hit(m, id, R(q, "damage"), new HitOptions { Knockback = 0.4, Hitstop = 45 });
                    }
                },
                OnEnd = () =>
                {
                    w.Fx.Dust(p.X, p.Y, 4, 0.8);
                    if (left > 1) w.Schedule(0.06, () => { if (!p.Dead && p.Motion == null) Rush(id, q, dir, ang, left - 1); });
                    else
                    {
                        var fw = Mod(id, "finishWhirl");
                        if (fw != null)
                        {
                            w.Fx.ViewAnim(p, "spin", 260);
                            w.Fx.Ring(p.X, p.Y, fw["radius"], 0xffd080, 300, true);
                            foreach (var m in w.MonstersInRadius(p.X, p.Y, fw["radius"])) Hit(m, id, fw["damage"], new HitOptions { Knockback = 0.8, Hitstop = 70, Strong = true });
                        }
                    }
                },
            };
        }

        void Fissure(string id, Prm q, Vec dir)
        {
            var tw = Mod(id, "threeWay"); var lg = Mod(id, "lingering");
            var dirs = tw != null ? new[] { -25.0, 0, 25 }.Select(a => Rotate(dir, a)).ToList() : new List<Vec> { dir };
            var hit = new HashSet<int>();
            p.Swing = new Swing { T = 0, Total = 0.3, ImpactAt = 0, Impacted = true, Action = PlayerAction.Skill(id, null, new Vec(p.X, p.Y)) };
            var dsp = Iso.TileToScreen(dir.X, dir.Y);
            w.Fx.AttackLunge(p, dsp.X > 0 ? 1 : -1, 0.5, 18, 120);
            w.Fx.Slash(p.X + dir.X * 0.6, p.Y + dir.Y * 0.6, 20, Math.PI / 2, 0xffa050, 1.6, 200, 1);
            w.Fx.ZoomPunch(0.045, 120); w.Fx.ScreenFlash(0xffa050, 0.1, 120);
            foreach (var d in dirs)
            {
                var steps = (int)Math.Ceiling(R(q, "length") / 0.7);
                var pts = new List<Vec>();
                for (int i = 1; i <= steps; i++)
                {
                    double x = p.X + d.X * i * 0.7, y = p.Y + d.Y * i * 0.7; var ii = i;
                    if (!w.Map.Walkable(x, y)) break;
                    pts.Add(new Vec(x, y));
                    w.Schedule(i * 0.04, () =>
                    {
                        w.Fx.Crack(x, y); w.Fx.Spikes(x, y, 3);
                        if (ii % 2 == 0) w.Fx.Dust(x, y, 3, 0.8);
                        foreach (var m in w.MonstersInRadius(x, y, R(q, "width")))
                        {
                            if (hit.Contains(m.Id)) continue;
                            hit.Add(m.Id);
                            if (!Hit(m, id, R(q, "damage") * O(tw, "damageMul", 1), new HitOptions { Knockback = 0.6, Hitstop = 60, Strong = true })) { m.KnockT = 0; Knockup(m); }
                        }
                    });
                }
                if (lg != null) w.AddField(new GroundField { Pts = pts, R = R(q, "width"), DpsMul = lg["dps"] / 100, Until = w.Time + lg["duration"], Tick = 0.4, Color = 0xff9040 });
            }
            w.Fx.Shake(0.012, 400);
        }
    }
}
