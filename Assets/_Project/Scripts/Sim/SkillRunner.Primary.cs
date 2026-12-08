// 주력 스킬(모양 엔진)·연출 — SkillRunner 일부 (u0.12.0에서 동작 그대로 나눔)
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
        // ================= 주력 스킬 =================
        public double MainReach()
        {
            var id = MainId(); var def = GameData.GetSkill(id); var q = Params(id);
            switch (def.Shape)
            {
                case "cone": return R(q, "radius") * 0.85;
                case "circle": return O(q, "offset", 0) + R(q, "radius") * 0.8;
                case "line": return R(q, "length") * 0.85;
                case "single": return R(q, "range");
                case "projectile": return R(q, "range") * 0.85;
                default: return 1.2;
            }
        }
        public double MainSpeed() => O(Params(MainId()), "atkSpeed", 1);

        public void MainAttack(Vec dir, Monster target)
        {
            var id = MainId(); var def = GameData.GetSkill(id); var q = Params(id);
            var melee = def.Tag != "ranged";
            if (w.Time > p.ComboUntil) p.Combo = 0;
            p.Combo++;
            p.SwingSeq++;
            p.ComboUntil = w.Time + GameData.MAIN_COMBO.ResetAfter;
            var finisher = melee && p.Combo % GameData.MAIN_COMBO.Every == 0;
            var hits = Math.Max(1, JsMath.Round(O(q, "hits", 1)));
            for (int k = 0; k < hits; k++)
            {
                var last = k == hits - 1; var kk = k;
                Action go = () => MainHit(id, def, q, dir, target, last, finisher && last, kk);
                if (k == 0) go(); else w.Schedule(k * O(q, "interval", 0.1), go);
            }
            if (finisher) { w.Fx.Shake(0.008, 130); w.Fx.ZoomPunch(0.03, 90); }
        }

        void MainHit(string id, SkillDef def, Prm q, Vec dir, Monster target, bool last, bool finisher, int k)
        {
            if (p.Dead) return;
            var color = Col(def.Color);
            var ang = ScreenAng(dir);
            var dmgMul = (finisher ? GameData.MAIN_COMBO.DamageMul : 1) * O(Mod(id, "wide"), "damageMul", 1);
            var pct = R(q, "damage") * dmgMul;
            var kb = O(q, "knockback", 0.4) * (finisher ? GameData.MAIN_COMBO.KnockbackMul : 1);
            if (id == "sweep" && !last) kb = 0.3;
            var sp = Iso.TileToScreen(dir.X, dir.Y); var l = JsMath.Hypot(sp.X, sp.Y); if (l == 0) l = 1;
            w.Fx.AttackLunge(p, sp.X / l, sp.Y / l, finisher ? 28 : 18, finisher ? 110 : 80);
            var stepMelee = (double)COMBAT["step"]["melee"];
            if (k == 0 && def.Tag != "ranged") w.MoveActor(p, dir.X * stepMelee * (finisher ? 1.5 : 1), dir.Y * stepMelee * (finisher ? 1.5 : 1));
            void OnHit(Monster m)
            {
                var killed = Hit(m, id, pct, new HitOptions { Knockback = kb, Hitstop = finisher ? 95 : 60, Strong = finisher });
                if (killed) return;
                if (T(q, "bleed")) w.ApplyBleed(m, w.RollPlayerDamage((R(q, "bleed") * O(Mod(id, "bleedStack"), "bleedMul", 1)) / 100), O(q, "duration", 3));
                if (T(q, "stun")) Stun(m, R(q, "stun"));
                ApplyStatus(m, q, true, true);
                var sl = Mod(id, "stunLast");
                if (sl != null && last) Stun(m, sl["stun"]);
            }
            switch (def.Shape)
            {
                case "cone":
                    {
                        var half = (R(q, "angle") / 2) * DEG;
                        foreach (var m in w.Monsters.ToList()) if (!m.Dead && InCone(m, p.X, p.Y, dir, R(q, "radius"), half)) OnHit(m);
                        FxCone(def, p.X + dir.X * R(q, "radius") * 0.45, p.Y + dir.Y * R(q, "radius") * 0.45, ang, R(q, "radius"), color, finisher, k);
                        break;
                    }
                case "circle":
                    {
                        var off = O(q, "offset", 0);
                        double cx = p.X + dir.X * off, cy = p.Y + dir.Y * off;
                        foreach (var m in w.MonstersInRadius(cx, cy, R(q, "radius"))) OnHit(m);
                        FxCircle(def, cx, cy, R(q, "radius"), color, finisher);
                        var af = Mod(id, "aftershock");
                        if (af != null) w.Schedule(af["delay"], () => { w.Fx.Ring(cx, cy, R(q, "radius"), color, 260, true); w.Fx.Crack(cx, cy); foreach (var m in w.MonstersInRadius(cx, cy, R(q, "radius"))) Hit(m, id, R(q, "damage") * af["damage"] / 100, new HitOptions { Knockback = 0.3, Hitstop = 40 }); });
                        break;
                    }
                case "line":
                    {
                        var tw = Mod(id, "threeWay");
                        var dirs = tw != null ? new[] { -30.0, 0, 30 }.Select(a => Rotate(dir, a)).ToList() : new List<Vec> { dir };
                        var hitSet = new HashSet<int>();
                        foreach (var d in dirs)
                        {
                            var len = ClipLine(p.Pos, d, R(q, "length"));
                            foreach (var m in w.Monsters.ToList()) if (!m.Dead && !hitSet.Contains(m.Id) && InLine(m, p.X, p.Y, d, len, R(q, "width")))
                                {
                                    hitSet.Add(m.Id);
                                    if (tw != null) { var killed = Hit(m, id, pct * tw["damageMul"], new HitOptions { Knockback = kb, Hitstop = 60 }); if (!killed && T(q, "bleed")) w.ApplyBleed(m, w.RollPlayerDamage(R(q, "bleed") / 100), 3); }
                                    else OnHit(m);
                                }
                            FxLine(def, p.X, p.Y, d, len, color, finisher);
                            var lg = Mod(id, "lingering");
                            if (lg != null) w.AddField(new GroundField { Pts = LinePoints(p.Pos, d, len), R = R(q, "width"), DpsMul = lg["dps"] / 100, Until = w.Time + lg["duration"], Tick = 0.3, Color = color });
                        }
                        break;
                    }
                case "single":
                    {
                        var t = target != null && !target.Dead && Iso.Dist(p.Pos, target.Pos) <= R(q, "range") + target.Radius + 0.4 ? target : ctrl.AimTarget(R(q, "range"));
                        if (t != null)
                        {
                            OnHit(t);
                            FxSmash(t.X, t.Y, color, finisher);
                            var sw = Mod(id, "shockSpread");
                            if (sw != null)
                            {
                                var dd = Iso.Dist(p.Pos, t.Pos); if (dd == 0) dd = 1;
                                var d2 = new Vec((t.X - p.X) / dd, (t.Y - p.Y) / dd);
                                foreach (var m in w.Monsters.ToList()) if (!m.Dead && m != t && InCone(m, t.X, t.Y, d2, sw["radius"], (sw["angle"] / 2) * DEG)) Hit(m, id, sw["damage"], new HitOptions { Knockback = 0.5, Hitstop = 40 });
                                w.Fx.Ring(t.X, t.Y, sw["radius"], 0xffc060, 300);
                            }
                        }
                        else if (!w.HandArt) w.Fx.Slash(p.X + dir.X * 0.8, p.Y + dir.Y * 0.8, 30, ang, color, 1.1, 160, 1);
                        break;
                    }
                case "projectile":
                    {
                        var count = Math.Max(1, JsMath.Round(O(q, "count", 1)));
                        var ab = w.RcAim?.Invoke();
                        Prm qq = q;
                        if (ab != null) { qq = q.Clone(); qq["range"] = O(q, "range", 9) * ab.RangeMul; }
                        var spread = O(q, "spread", 0) * (ab != null ? ab.SpreadMul : 1);
                        var ms = Mod(id, "multiShot");
                        var wide = Mod(id, "wideProjectile");
                        var pierce = JsMath.Round(O(q, "pierce", 0)) + O(run.PassiveMod("marksman", "pierceAll"), "pierce", 0);
                        for (int i = 0; i < count; i++)
                        {
                            var a = count == 1 ? 0 : -spread / 2 + (spread * i) / (count - 1);
                            Arrow(id, Rotate(dir, a), qq, pct * O(ms, "damageMul", 1) * O(wide, "damageMul", 1), (int)pierce, O(wide, "widthMul", 1) * 0.35, color, m => { if (!m.Dead) ApplyStatus(m, q); },
                                ab != null ? new HitOptions { CritBonus = ab.CritBonus, CritDamageBonus = ab.CritDamagePct } : null);
                        }
                        if (!w.HandArt) w.Fx.Slash(p.X + dir.X * 0.5, p.Y + dir.Y * 0.5, 34, ang, 0xfff0d0, 0.55, 120, 1);
                        var ws = SfxRules.WeaponSounds(Weapons.WeaponTypeOf(run.Equipment.Weapon), run.Equipment.Weapon?.BaseId);
                        w.Fx.Sfx(ws.swing);
                        var recoil = (double)COMBAT["step"]["gunRecoil"];
                        w.MoveActor(p, -dir.X * recoil, -dir.Y * recoil);
                        w.Fx.AttackLunge(p, -sp.X / l, -sp.Y / l, 6, 60);
                        w.Fx.ShellCasing(p.X, p.Y, ang, w.GripWorld?.Invoke());
                        if (ws.shell != null) w.Fx.Sfx(ws.shell, delay: 0.28);
                        return;
                    }
            }
        }

        public void Arrow(string id, Vec dir, Prm q, double pct, int pierce, double width, uint color, Action<Monster> extra = null, HitOptions hitExtra = null)
        {
            var endEx = Mod(id, "endExplode");
            var muzzle = w.GunFired();
            { var sp = Iso.TileToScreen(dir.X, dir.Y); w.Fx.MuzzleFlash(p.X, p.Y, Math.Atan2(sp.Y, sp.X), muzzle); }
            w.FirePlayerProjectile(p.Pos, dir, O(q, "speed", 16) * 1.25, O(q, "range", 9), (m, pr) =>
            {
                var killed = Hit(m, id, pct, new HitOptions { Knockback = O(q, "knockback", 0.25), Hitstop = 40, Ranged = true, CritBonus = hitExtra?.CritBonus ?? 0, CritDamageBonus = hitExtra?.CritDamageBonus });
                w.Fx.Sparks(m.X, m.Y, m.View.Height * 0.55, 0xfff0c0, 8, 1);
                if (!killed) w.Fx.Dust(m.X, m.Y, 2, 0.5);
                extra?.Invoke(m);
            }, width, pierce, "bullet", color, null, 1, endEx != null ? (Action<PlayerProjectile>)(pr => Explosion(pr.X, pr.Y, endEx["radius"], id, endEx["damage"])) : null, muzzle);
        }

        public double ClipLine(Vec from, Vec d, double len)
        {
            for (double t = 0.3; t <= len; t += 0.3) if (!w.Map.Walkable(from.X + d.X * t, from.Y + d.Y * t)) return Math.Max(0.6, t - 0.2);
            return len;
        }
        public List<Vec> LinePoints(Vec from, Vec d, double len)
        {
            var o = new List<Vec>();
            for (double t = 0.7; t <= len; t += 0.7) o.Add(new Vec(from.X + d.X * t, from.Y + d.Y * t));
            return o;
        }

        // ---- 주력 연출 ----
        int side = 1;
        void FxCone(SkillDef def, double cx, double cy, double ang, double r, uint color, bool finisher, int k)
        {
            var s = Math.Max(0.9, r / 1.4);
            side *= -1;
            if (def.Fx == "wave")
            {
                for (int i = 0; i < 3; i++) { var ii = i; w.Schedule(i * 0.04, () => w.Fx.Slash(cx, cy, 20, ang, color, s * (0.7 + ii * 0.25), 200, 1)); }
                w.Fx.Sparks(cx, cy, 20, color, 10, 1.2);
            }
            else if (def.Fx == "shield")
            {
                w.Fx.Slash(cx, cy, 28, ang, 0x9fc8ff, s * 0.9, 160, side);
                w.Fx.Ring(cx, cy, 0.9, 0x9fc8ff, 220, true);
                w.Fx.Streak(cx, cy, ang);
            }
            else if (def.Fx == "rend")
            {
                w.Fx.Slash(cx, cy, 34, ang + 0.5, 0xff3030, s, 170, 1);
                w.Schedule(0.05, () => w.Fx.Slash(cx, cy, 34, ang - 0.5, 0xff7070, s, 170, -1));
            }
            else if (w.HandArt) { if (finisher) w.Fx.Sparks(cx, cy, 24, 0xffe0a0, 10, 1.1); }
            else
            {
                w.Fx.Slash(cx, cy, 34, ang, color, s * (finisher ? 1.35 : 1.1), finisher ? 230 : 170, side);
                if (finisher || k > 0) w.Fx.Slash(cx, cy, 30, ang, 0xffe0a0, s, 200, -side);
            }
            if (finisher) w.Fx.Ring(cx, cy, r * 0.8, 0xffe0a0, 260);
        }
        void FxCircle(SkillDef def, double cx, double cy, double r, uint color, bool finisher)
        {
            if (def.Fx == "spin")
            {
                w.Fx.ViewAnim(p, "spin", 240);
                for (int k = 0; k < 4; k++)
                {
                    var a = (k / 4.0) * Math.PI * 2;
                    var off = Iso.TileToScreen(Math.Cos(a), Math.Sin(a));
                    w.Schedule(k * 0.04, () => w.Fx.Slash(p.X + Math.Cos(a) * r * 0.6, p.Y + Math.Sin(a) * r * 0.6, 30, Math.Atan2(off.Y, off.X) + Math.PI / 2, color, 1.1, 180, 1));
                }
                w.Fx.Ring(cx, cy, r, color, 260, finisher);
            }
            else FxSmash(cx, cy, color, finisher, r);
        }
        void FxSmash(double x, double y, uint color, bool finisher, double r = 1.1)
        {
            w.Fx.Slash(x, y, 28, Math.PI / 2, color, finisher ? 1.6 : 1.3, 200, 1);
            w.Fx.Ring(x, y, r, color, 280, true);
            w.Fx.Crack(x, y);
            w.Fx.Dust(x, y, finisher ? 8 : 4, 1.2);
            if (finisher) w.Fx.Shake(0.009, 110);
            if (finisher) { w.Fx.Spikes(x, y, 4); w.Fx.ScreenFlash(0xffa040, 0.08, 100); }
        }
        void FxLine(SkillDef def, double x, double y, Vec d, double len, uint color, bool finisher)
        {
            if (def.Fx == "thrust")
            {
                w.Fx.Beam(x + d.X * 0.3, y + d.Y * 0.3, x + d.X * len, y + d.Y * len, color, finisher ? 7 : 4, 160);
                w.Fx.Streak(x + d.X * len * 0.5, y + d.Y * len * 0.5, ScreenAng(d), color);
            }
            else
            {
                var steps = (int)Math.Ceiling(len / 0.7);
                for (int i = 1; i <= steps; i++)
                {
                    double px = x + d.X * i * 0.7, py = y + d.Y * i * 0.7; var ii = i;
                    w.Schedule(i * 0.03, () => { w.Fx.Crack(px, py); if (ii % 2 != 0) w.Fx.Spikes(px, py, 2); });
                }
                if (finisher) w.Fx.Shake(0.009, 160);
            }
        }
    }
}
