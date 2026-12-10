// 상태 부여·공통 액티브(skills.json impl) — SkillRunner 일부 (u0.12.0에서 동작 그대로 나눔)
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
        // ================= 상태 부여 =================
        public void ApplyStatus(Monster m, Prm q, bool skipBleed = false, bool skipStun = false)
        {
            if (m.Dead || m.Breakable != null) return;
            var dur = O(q, "duration", 3);
            if (T(q, "burn")) { m.Bleeds.Add(new Bleed { Dps = w.RollPlayerDamage(R(q, "burn") / 100), Until = w.Time + dur, Color = World.BURN_COLOR }); w.ApplyBurn(m, dur); }
            if (T(q, "poison")) { m.Bleeds.Add(new Bleed { Dps = w.RollPlayerDamage(R(q, "poison") / 100), Until = w.Time + Math.Max(dur, 3), Color = World.POISON_COLOR }); w.ApplyPoison(m, Math.Max(dur, 3)); }
            if (T(q, "bleed") && !skipBleed) w.ApplyBleed(m, w.RollPlayerDamage(R(q, "bleed") / 100), dur);
            if (T(q, "freeze") && (!T(q, "freezeChance") || rng.Chance(R(q, "freezeChance") / 100))) w.Freeze(m, R(q, "freeze"));
            if (T(q, "slow")) m.SlowUntil = Math.Max(m.SlowUntil, w.Time + R(q, "slow"));
            if (T(q, "stun") && !skipStun) Stun(m, R(q, "stun"));
            if (T(q, "knockdown")) w.Knockdown(m, 0.6);
            if (T(q, "vuln")) Vuln(m, R(q, "vuln"), dur);
            if (T(q, "weaken")) { m.WeakenUntil = Math.Max(m.WeakenUntil, w.Time + dur); m.WeakenPct = R(q, "weaken"); }
        }

        // ================= 공통 액티브 (skills.json impl) =================
        void CastGeneric(string id, SkillDef def, Prm q, Vec point, Vec dir, double ang)
        {
            var color = Col(def.Color);
            var heavy = (def.Stagger ?? 100) >= 150;
            bool OnHit(Monster m, double? pctOpt = null, HitOptions extra = null)
            {
                var pct = pctOpt ?? R(q, "damage");
                if (m.Dead) return true;
                var o = new HitOptions { Knockback = heavy ? 0.7 : 0.35, Hitstop = heavy ? 70 : 45, Strong = heavy };
                if (extra != null)
                {
                    if (extra.Knockback != null) o.Knockback = extra.Knockback;
                    if (extra.Hitstop != null) o.Hitstop = extra.Hitstop;
                    if (extra.Ranged) o.Ranged = true;
                    if (extra.FromProc) o.FromProc = true;
                }
                var killed = Hit(m, id, pct, o);
                if (!killed) ApplyStatus(m, q);
                if (!o.FromProc && (def.Element != null || def.Mods != null)) w.Cascade.FromSkill(m, def, q);   // u0.16.0 연쇄
                return killed;
            }
            var after = Mod(id, "aftershock");
            string Status() => def.Family == "fire" ? "burn" : def.Family == "poison" ? "poison" : null;
            switch (def.Impl)
            {
                case "tornado": case "cloud": case "orbit": case "skyStrike": case "swarm": case "wave": case "beam": case "puddle": case "totem": case "mineLine":
                    CastObject(id, def, q, point, dir, ang, OnHit);   // u0.18.0 스킬 오브젝트 (SkillRunner.Objects.cs)
                    break;
                case "cone":
                    {
                        var half = (R(q, "angle") / 2) * DEG;
                        foreach (var m in w.Monsters.ToList()) if (!m.Dead && InCone(m, p.X, p.Y, dir, R(q, "radius"), half)) OnHit(m);
                        TouchArea(def, p.X + dir.X * R(q, "radius") * 0.5, p.Y + dir.Y * R(q, "radius") * 0.5, R(q, "radius") * 0.5, false);
                        FxCone(def, p.X + dir.X * R(q, "radius") * 0.45, p.Y + dir.Y * R(q, "radius") * 0.45, ang, R(q, "radius"), color, true, 0);
                        w.MoveActor(p, dir.X * 0.15, dir.Y * 0.15);
                        break;
                    }
                case "nova":
                    {
                        void Go(double mul)
                        {
                            w.Fx.Ring(p.X, p.Y, R(q, "radius"), color, 360, true); w.Fx.Ring(p.X, p.Y, R(q, "radius") * 1.2, 0xfff0d0, 300);
                            w.Fx.Dust(p.X, p.Y, heavy ? 10 : 4, 1.4); if (heavy) { w.Fx.Crack(p.X, p.Y); w.Fx.Shake(0.006, 120); }
                            foreach (var m in w.MonstersInRadius(p.X, p.Y, R(q, "radius"))) OnHit(m, R(q, "damage") * mul);
                            TouchArea(def, p.X, p.Y, R(q, "radius"), false);
                        }
                        Go(1);
                        if (after != null) w.Schedule(after["delay"], () => Go(after["damage"] / 100));
                        break;
                    }
                case "blast":
                    {
                        var at = ctrl.LastWalkableOnLine(p.Pos, ClampTarget(p.Pos, point, O(q, "range", 4)));
                        void Go()
                        {
                            w.Fx.Ring(at.X, at.Y, R(q, "radius"), color, 380, true); w.Fx.Ring(at.X, at.Y, R(q, "radius") * 1.25, 0xfff0c0, 320);
                            w.Fx.Sparks(at.X, at.Y, 24, color, 14, 1.3); w.Fx.Crack(at.X, at.Y);
                            if (heavy) { w.Fx.Shake(0.007, 140); w.Fx.Dust(at.X, at.Y, 10, 1.6); }
                            foreach (var m in w.MonstersInRadius(at.X, at.Y, R(q, "radius"))) OnHit(m);
                            TouchArea(def, at.X, at.Y, R(q, "radius"), true);
                        }
                        if (T(q, "delay")) { w.Fx.TelegraphCircle(at.X, at.Y, R(q, "radius"), R(q, "delay") * 1000, color); w.Schedule(R(q, "delay"), Go); }
                        else Go();
                        break;
                    }
                case "line":
                    {
                        var len = ClipLine(p.Pos, dir, R(q, "length"));
                        w.Fx.Beam(p.X, p.Y, p.X + dir.X * len, p.Y + dir.Y * len, color, 9, 260);
                        w.Fx.Streak(p.X + dir.X * len * 0.5, p.Y + dir.Y * len * 0.5, ang, color);
                        foreach (var m in w.Monsters.ToList()) if (!m.Dead && InLine(m, p.X, p.Y, dir, len, R(q, "width"))) OnHit(m);
                        w.Fx.ScreenFlash(color, 0.06, 90);
                        break;
                    }
                case "projectile":
                    {
                        var count = Math.Max(1, JsMath.Round(O(q, "count", 1))); var spread = O(q, "spread", 0);
                        void Explode(double x, double y)
                        {
                            w.Fx.Ring(x, y, R(q, "radius"), color, 340, true); w.Fx.Sparks(x, y, 20, color, 12, 1.3); w.Fx.Shake(0.004, 100);
                            w.Fx.Sfx("skill_explode", 0.8);
                            foreach (var m in w.MonstersInRadius(x, y, R(q, "radius"))) OnHit(m);
                            TouchArea(def, x, y, R(q, "radius"), true);
                            if (T(q, "field")) w.AddField(new GroundField { Pts = new List<Vec> { new Vec(x, y) }, R = R(q, "radius") * 0.8, DpsMul = 0.5, Until = w.Time + R(q, "field"), Tick = 0.5, Color = color, Status = Status() });
                        }
                        var muzzle = w.GunFired();
                        var hasR = T(q, "radius");
                        for (int i = 0; i < count; i++)
                        {
                            var a = count == 1 ? 0 : -spread / 2 + (spread * i) / (count - 1);
                            var d = Rotate(dir, a);
                            var boomed = false;
                            var kb = T(q, "knockback") ? R(q, "knockback") : (double?)null;
                            var shot = w.FirePlayerProjectile(p.Pos, d, O(q, "speed", 16) * 1.25, O(q, "range", 9), (m, pr) => { if (hasR) { boomed = true; Explode(m.X, m.Y); } else OnHit(m, R(q, "damage"), new HitOptions { Ranged = true, Knockback = kb }); },
                                0.35, hasR ? 0 : (int)JsMath.Round(O(q, "pierce", 0)), "bullet", color, null, 1, pr => { if (hasR && !boomed) Explode(pr.X, pr.Y); }, muzzle);
                            shot.Element = ElementTag(def);
                            if (T(q, "gust")) GustTrail(p.Pos, d, O(q, "range", 9), R(q, "gust"));   // u0.18.0 돌풍탄: 지나간 길에 순풍
                        }
                        { var sp = Iso.TileToScreen(dir.X, dir.Y); w.Fx.MuzzleFlash(p.X, p.Y, Math.Atan2(sp.Y, sp.X), muzzle); }
                        break;
                    }
                case "field":
                    {
                        var c = new Vec(p.X, p.Y);
                        w.AddField(new GroundField { Pts = new List<Vec> { c }, R = R(q, "radius"), DpsMul = (R(q, "damage") / 100) * 2, Until = w.Time + R(q, "duration"), Tick = 0.5, Color = color, Status = Status() });
                        w.Fx.Ring(c.X, c.Y, R(q, "radius"), color, 400, true);
                        TouchArea(def, c.X, c.Y, R(q, "radius"), false);
                        var pull = Mod(id, "pull"); var weak = Mod(id, "weaken");
                        for (double s = 0; s < R(q, "duration"); s += 0.5) w.Schedule(s, () =>
                        {
                            w.Fx.Dust(c.X + rng.Range(-1, 1), c.Y + rng.Range(-1, 1), 3, 1);
                            foreach (var m in w.MonstersInRadius(c.X, c.Y, R(q, "radius")))
                            {
                                if (m.Breakable != null) continue;
                                if (T(q, "slow")) m.SlowUntil = Math.Max(m.SlowUntil, w.Time + 0.7);
                                if (weak != null) { m.WeakenUntil = Math.Max(m.WeakenUntil, w.Time + weak["duration"]); m.WeakenPct = weak["weaken"]; }
                                if (pull != null && !m.IsBoss) { double dx = c.X - m.X, dy = c.Y - m.Y; var dd = JsMath.Hypot(dx, dy); if (dd == 0) dd = 1; m.KnockVx = (dx / dd) * pull["pull"] * 6; m.KnockVy = (dy / dd) * pull["pull"] * 6; m.KnockT = 0.12; }
                            }
                        });
                        break;
                    }
                case "buff":
                    {
                        var eff = new List<Effect>();
                        foreach (var k in new[] { "attackSpeedPct", "bleedChance", "damageReductionPct", "manaGenPct" }) if (T(q, k)) eff.Add(new Effect(k, q[k]));
                        var ts = Mod(id, "tonicSpeed"); if (ts != null) eff.Add(new Effect("moveSpeedPct", ts["moveSpeedPct"]));
                        var fc = Mod(id, "frenzyCrit"); if (fc != null) eff.Add(new Effect("critChance", fc["crit"]));
                        p.Buffs = p.Buffs.Where(b => b.Id != id).ToList();
                        p.Buffs.Add(new Buff { Id = id, Until = w.Time + R(q, "duration"), Effects = eff });
                        w.MarkStatsDirty();
                        if (T(q, "restore")) p.Mana = Math.Min(p.Stats.MaxMana, p.Mana + R(q, "restore"));
                        var wh = Mod(id, "willHeal"); if (wh != null) w.HealPlayer(p.MaxHp * wh["healPct"] / 100);
                        var tc = Mod(id, "tonicCdr"); if (tc != null) foreach (var k in p.SkillCd.Keys.ToList()) if (k != id) p.SkillCd[k] -= tc["seconds"];
                        w.Fx.Ring(p.X, p.Y, 1.4, color, 420, true); w.Fx.Ring(p.X, p.Y, 2, color, 500);
                        break;
                    }
                case "turret":
                    {
                        var at = ctrl.LastWalkableOnLine(p.Pos, ClampTarget(p.Pos, point, O(q, "place", 4)));
                        var prop = new World.Prop { Kind = "turret", X = at.X, Y = at.Y, Color = color }; w.Props.Add(prop);
                        var end = w.Time + R(q, "duration");
                        void Tick()
                        {
                            if (w.Time >= end || p.Dead) { prop.Alive = false; w.Props.Remove(prop); return; }
                            var t = JsSort.Sort(w.Monsters.Where(m => !m.Dead && m.Breakable == null && JsMath.Hypot(m.X - at.X, m.Y - at.Y) <= R(q, "range")).ToList(), (a, b) => JsMath.Hypot(a.X - at.X, a.Y - at.Y) - JsMath.Hypot(b.X - at.X, b.Y - at.Y)).FirstOrDefault();
                            if (t != null) { w.Fx.Beam(at.X, at.Y, t.X, t.Y, color, 4, 160, 40); OnHit(t, R(q, "damage"), new HitOptions { Knockback = 0.15, Hitstop = 0, FromProc = true }); }
                            w.Schedule(R(q, "interval"), Tick);
                        }
                        w.Schedule(0.3, Tick);
                        break;
                    }
                case "summon":
                    {
                        var n = Math.Max(1, JsMath.Round(R(q, "count"))); var end = w.Time + R(q, "duration");
                        var burst = Mod(id, "familiarBurst");
                        for (int i = 0; i < n; i++)
                        {
                            var st = new World.Prop { Kind = "familiar", X = p.X, Y = p.Y, Color = color }; w.Props.Add(st);
                            var a0 = (i / n) * Math.PI * 2; double busy = 0;
                            void Tick()
                            {
                                if (w.Time >= end || p.Dead)
                                {
                                    if (burst != null) { w.Fx.Ring(st.X, st.Y, burst["radius"], color, 300, true); foreach (var m in w.MonstersInRadius(st.X, st.Y, burst["radius"])) OnHit(m, burst["damage"]); }
                                    st.Alive = false; w.Props.Remove(st); return;
                                }
                                a0 += 0.35;
                                var t = JsSort.Sort(w.Monsters.Where(m => !m.Dead && m.Breakable == null && JsMath.Hypot(m.X - p.X, m.Y - p.Y) < 4).ToList(), (a, b) => JsMath.Hypot(a.X - st.X, a.Y - st.Y) - JsMath.Hypot(b.X - st.X, b.Y - st.Y)).FirstOrDefault();
                                if (t != null && w.Time >= busy) { st.X = t.X + Math.Cos(a0) * 0.3; st.Y = t.Y + Math.Sin(a0) * 0.3; OnHit(t, R(q, "damage"), new HitOptions { Knockback = 0.05, Hitstop = 0, FromProc = true }); busy = w.Time + R(q, "interval"); }
                                else if (t == null) { st.X = p.X + Math.Cos(a0) * 0.9; st.Y = p.Y + Math.Sin(a0) * 0.9; }
                                w.Schedule(0.1, Tick);
                            }
                            w.Schedule(0.1 + i * 0.05, Tick);
                        }
                        break;
                    }
            }
        }
    }
}
