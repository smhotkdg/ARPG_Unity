// game/SkillRunner.ts — 스킬 실행: 주력 스킬(모양 엔진) + 액티브 + 변형 카드(mod) 공통 처리.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using Prm = Game.Core.JsDict<double>;

namespace Game.Sim
{
    public class SkillRunner
    {
        const double DEG = Math.PI / 180;
        static Rng rng => GlobalRng.Instance;
        static readonly JObject COMBAT = Combat.COMBAT_CFG;
        readonly World w; readonly PlayerController ctrl;
        Player p => w.Player;
        RunState run => w.Run;

        /// <summary>q[k] (없으면 NaN = undefined)</summary>
        static double R(Prm q, string k) => q.Get(k, double.NaN);
        /// <summary>q[k] ?? d</summary>
        static double O(Prm q, string k, double d) => q != null && q.TryGetValue(k, out var v) ? v : d;
        /// <summary>JS 참거짓 (0·NaN·undefined = 거짓)</summary>
        static bool T(Prm q, string k) { if (q == null || !q.TryGetValue(k, out var v)) return false; return v != 0 && !double.IsNaN(v); }
        static uint Col(string css) => World.Hex(css ?? "#ffffff");

        public SkillRunner(World w, PlayerController ctrl)
        {
            this.w = w; this.ctrl = ctrl;
            w.Blocked += OnBlocked;
            w.ArrowBlocked += OnArrowBlocked;
        }

        public Prm Params(string id) => Skills.SkillParams(id, run.Cards, p.EquipCards);
        public Prm Mod(string id, string m) { var c = new JsDict<double>(run.Cards); foreach (var kv in p.EquipCards) c[kv.Key] = kv.Value; return Skills.GetMod(id, c, m); }
        public string MainId() => Weapons.MainSkillOf(run.Equipment);

        // ================= 비용 · 충전 =================
        public double MaxCharges(string id) => O(Mod(id, "charges"), "charges", 1);
        public double Charges(string id)
        {
            var max = MaxCharges(id);
            if (!p.Charges.ContainsKey(id)) p.Charges[id] = max;
            while (p.Charges[id] < max && w.Time >= p.SkillCd.Get(id, 0))
            {
                p.Charges[id]++;
                if (p.Charges[id] < max) p.SkillCd[id] = w.Time + Cooldown(id);
            }
            return p.Charges[id];
        }
        public double Cooldown(string id) => (GameData.GetSkill(id).Cooldown ?? 0) * (1 - p.Stats.CooldownReduction / 100);
        public string CanCast(string id)
        {
            if (Charges(id) <= 0) return "cd";
            if ((GameData.GetSkill(id).Mana ?? 0) > p.Mana) return "mana";
            return "ok";
        }
        public void Pay(string id)
        {
            var def = GameData.GetSkill(id);
            var cost = def.Mana ?? 0;
            p.Mana -= cost;
            var full = Charges(id) >= MaxCharges(id);
            p.Charges[id]--;
            if ((def.Cooldown ?? 0) != 0 && (full || w.Time >= p.SkillCd.Get(id, 0))) p.SkillCd[id] = w.Time + Cooldown(id);
            if (run.PassiveOn("mana_flow"))
            {
                p.Mana = Math.Min(p.Stats.MaxMana, p.Mana + cost * run.PassiveParams("mana_flow")["refundPct"] / 100);
                var fc = run.PassiveMod("mana_flow", "flowCdr");
                if (fc != null) foreach (var k in p.SkillCd.Keys.ToList()) if (k != id) p.SkillCd[k] -= fc["seconds"];
            }
        }

        // ================= 공통 타격 + 변형 카드 =================
        public bool Hit(Monster m, string id, double pct, HitOptions o = null)
        {
            o = o ?? new HitOptions();
            if (m.Dead) return false;
            var def = GameData.GetSkill(id);
            var main = def.Kind == "main";
            var bonus = o.BonusPct ?? 0; var critBonus = o.CritBonus ?? 0; var knockback = o.Knockback;
            var lh = Mod(id, "lowHpBonus");
            if (lh != null && m.Hp / m.MaxHp * 100 <= lh["threshold"]) bonus += lh["bonus"];
            critBonus += O(Mod(id, "critBonus"), "crit", 0);
            var pb = Mod(id, "pointBlank");
            if (pb != null && Iso.Dist(p.Pos, m.Pos) <= pb["range"]) { bonus += pb["bonus"]; knockback = Math.Max(knockback ?? 0, pb["knockback"]); }
            var hadBleed = m.Bleeds.Count > 0;
            var opts = new HitOptions
            {
                Knockback = knockback, Hitstop = o.Hitstop, Fixed = o.Fixed, CritBonus = critBonus, CritDamageBonus = o.CritDamageBonus, StaggerMul = o.StaggerMul,
                BonusPct = bonus, Elemental = o.Elemental, Procs = o.Procs, Color = o.Color, SkillId = id, Strong = o.Strong, Skill = !main, Main = main,
                Ranged = o.Ranged || def.Tag == "ranged", FromProc = o.FromProc,
            };
            var killed = w.PlayerHit(m, pct / 100, opts);
            ApplyMods(id, m, killed, hadBleed);
            return killed;
        }
        void ApplyMods(string id, Monster m, bool killed, bool hadBleed)
        {
            foreach (var e in Skills.SkillMods(id, run.Cards))
            {
                var mod = e.Mod; var q = e.Params;
                if (mod == "explodeOnKill")
                {
                    if (killed && (!T(q, "needBleed") || hadBleed)) { double x = m.X, y = m.Y; w.Schedule(0.05, () => Explosion(x, y, R(q, "radius"), id, R(q, "damage"), 0xff4040)); }
                    continue;
                }
                if (killed || m.Dead) continue;
                if (mod == "pull" && !m.IsBoss)
                {
                    double dx = p.X - m.X, dy = p.Y - m.Y; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
                    var k = Math.Max(0, d - 1.0) * O(q, "pull", 0.6) * 9;
                    m.KnockVx = (dx / d) * k; m.KnockVy = (dy / d) * k; m.KnockT = 0.14;
                }
                else if (mod == "bleed") w.ApplyBleed(m, w.RollPlayerDamage(O(q, "bleed", 30) / 100), O(q, "duration", 3));
                else if (mod == "burn") { m.Bleeds.Add(new Bleed { Dps = w.RollPlayerDamage(O(q, "burn", 30) / 100), Until = w.Time + O(q, "duration", 3), Color = "#ff9040" }); w.ApplyBurn(m, O(q, "duration", 3)); }
                else if (mod == "poison") { m.Bleeds.Add(new Bleed { Dps = w.RollPlayerDamage(O(q, "poison", 25) / 100), Until = w.Time + O(q, "duration", 4), Color = "#b8e060" }); w.ApplyPoison(m, O(q, "duration", 4)); }
                else if (mod == "stun") { Stun(m, O(q, "stun", 0.5)); if (T(q, "knockup")) Knockup(m); }
                else if (mod == "slow") m.SlowUntil = Math.Max(m.SlowUntil, w.Time + O(q, "duration", 2));
                else if (mod == "vuln") Vuln(m, O(q, "vuln", 15), O(q, "duration", 3));
            }
        }
        public void Stun(Monster m, double t)
        {
            w.StaggerFromStun(m, t);
            var dur = m.IsBoss ? t * 0.25 : t;
            if (m.StunUntil < w.Time + dur)
            {
                if (m.StunUntil < w.Time) w.Fx.FloatingText(m.X, m.Y, m.View.Height + 6, "기절", "#ffe070", 12);
                m.StunUntil = w.Time + dur;
            }
            if (!m.IsBoss) m.Windup = 0;
        }
        public void Vuln(Monster m, double pct, double t)
        {
            m.VulnPct = m.VulnUntil > w.Time ? Math.Max(m.VulnPct, pct) : pct;
            m.VulnUntil = Math.Max(m.VulnUntil, w.Time + t);
        }
        public void Knockup(Monster m) { w.Fx.ViewAnim(m, "knockup", 320); }
        public void Explosion(double x, double y, double r, string id, double pct, uint color = 0xff8a30)
        {
            w.Fx.Ring(x, y, r, color, 340, true);
            w.Fx.Ring(x, y, r * 1.2, 0xfff0c0, 300);
            w.Fx.Sparks(x, y, 20, color, 14, 1.3);
            w.Fx.Shake(0.005, 120);
            foreach (var m in w.MonstersInRadius(x, y, r)) Hit(m, id, pct, new HitOptions { Knockback = 0.6, Hitstop = 40, Color = "#ffb060" });
        }

        // ================= 도형 판정 =================
        public bool InCone(Monster m, double cx, double cy, Vec dir, double r, double halfAng)
        {
            double dx = m.X - cx, dy = m.Y - cy; var d = JsMath.Hypot(dx, dy);
            if (d > r + m.Radius) return false;
            if (d < 0.35) return true;
            return Math.Acos(Math.Max(-1, Math.Min(1, (dx * dir.X + dy * dir.Y) / d))) <= halfAng;
        }
        public bool InLine(Monster m, double x0, double y0, Vec dir, double len, double width)
        {
            double rx = m.X - x0, ry = m.Y - y0; var along = rx * dir.X + ry * dir.Y;
            if (along < -0.3 || along > len + m.Radius) return false;
            return Math.Abs(rx * dir.Y - ry * dir.X) <= width + m.Radius;
        }
        public static Vec Rotate(Vec d, double deg) { var a = deg * DEG; return new Vec(d.X * Math.Cos(a) - d.Y * Math.Sin(a), d.X * Math.Sin(a) + d.Y * Math.Cos(a)); }
        public static double ScreenAng(Vec d) { var s = Iso.TileToScreen(d.X, d.Y); return Math.Atan2(s.Y, s.X); }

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
                return killed;
            }
            var after = Mod(id, "aftershock");
            string Status() => def.Family == "fire" ? "burn" : def.Family == "poison" ? "poison" : null;
            switch (def.Impl)
            {
                case "cone":
                    {
                        var half = (R(q, "angle") / 2) * DEG;
                        foreach (var m in w.Monsters.ToList()) if (!m.Dead && InCone(m, p.X, p.Y, dir, R(q, "radius"), half)) OnHit(m);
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
                            if (T(q, "field")) w.AddField(new GroundField { Pts = new List<Vec> { new Vec(x, y) }, R = R(q, "radius") * 0.8, DpsMul = 0.5, Until = w.Time + R(q, "field"), Tick = 0.5, Color = color, Status = Status() });
                        }
                        var muzzle = w.GunFired();
                        var hasR = T(q, "radius");
                        for (int i = 0; i < count; i++)
                        {
                            var a = count == 1 ? 0 : -spread / 2 + (spread * i) / (count - 1);
                            var d = Rotate(dir, a);
                            var boomed = false;
                            w.FirePlayerProjectile(p.Pos, d, O(q, "speed", 16) * 1.25, O(q, "range", 9), (m, pr) => { if (hasR) { boomed = true; Explode(m.X, m.Y); } else OnHit(m, R(q, "damage"), new HitOptions { Ranged = true }); },
                                0.35, hasR ? 0 : (int)JsMath.Round(O(q, "pierce", 0)), "bullet", color, null, 1, pr => { if (hasR && !boomed) Explode(pr.X, pr.Y); }, muzzle);
                        }
                        { var sp = Iso.TileToScreen(dir.X, dir.Y); w.Fx.MuzzleFlash(p.X, p.Y, Math.Atan2(sp.Y, sp.X), muzzle); }
                        break;
                    }
                case "field":
                    {
                        var c = new Vec(p.X, p.Y);
                        w.AddField(new GroundField { Pts = new List<Vec> { c }, R = R(q, "radius"), DpsMul = (R(q, "damage") / 100) * 2, Until = w.Time + R(q, "duration"), Tick = 0.5, Color = color, Status = Status() });
                        w.Fx.Ring(c.X, c.Y, R(q, "radius"), color, 400, true);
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

        // ================= 처치 시 =================
        public void OnKill(Monster m)
        {
            if (run.PassiveOn("kill_haste"))
            {
                var q = run.PassiveParams("kill_haste"); var atk = run.PassiveMod("kill_haste", "hasteAttack");
                p.HasteUntil = w.Time + q["duration"];
                p.Buffs = p.Buffs.Where(b => b.Id != "haste").ToList();
                var eff = new List<Effect> { new Effect("moveSpeedPct", JsMath.Round(q["moveSpeedPct"])) };
                if (atk != null) eff.Add(new Effect("attackSpeedPct", atk["attackSpeedPct"]));
                p.Buffs.Add(new Buff { Id = "haste", Until = p.HasteUntil, Effects = eff });
                w.MarkStatsDirty();
            }
            var hk = run.PassiveMod("lifesteal", "healOnKill");
            if (hk != null) w.HealPlayer(p.MaxHp * hk["pct"] / 100);
            var ex = Mod("battle_cry", "extendOnKill");
            var cry = p.Buffs.FirstOrDefault(b => b.Id == "battle_cry");
            if (ex != null && cry != null && run.Skills.Contains("battle_cry")) cry.Until += ex["seconds"];
            if (m.MarkedUntil > w.Time && Mod("mark", "spreadOnKill") != null)
            {
                var next = JsSort.Sort(w.Monsters.Where(o => !o.Dead && o != m && Iso.Dist(o.Pos, m.Pos) < 6).ToList(), (a, b) => Iso.Dist(a.Pos, m.Pos) - Iso.Dist(b.Pos, m.Pos)).FirstOrDefault();
                if (next != null) MarkTransfer(m, next);
            }
        }
        void MarkTransfer(Monster from, Monster to)
        {
            var q = Params("mark");
            to.MarkedUntil = w.Time + R(q, "duration"); to.PatternData["markCrit"] = from.PatternData.Get("markCrit", 0);
            Vuln(to, R(q, "vuln"), R(q, "duration"));
            w.Fx.Beam(from.X, from.Y, to.X, to.Y, 0xff70d0, 3, 220);
            w.Fx.Ring(to.X, to.Y, 1.0, 0xff70d0, 300, true);
        }

        public static Vec NormDir(Vec from, Vec to)
        {
            double dx = to.X - from.X, dy = to.Y - from.Y; var d = JsMath.Hypot(dx, dy);
            if (d < 0.01) return new Vec(0.707, 0.707);
            return new Vec(dx / d, dy / d);
        }
        public static Vec ClampTarget(Vec from, Vec to, double max)
        {
            var d = Iso.Dist(from, to);
            if (d <= max) return to.Copy();
            return new Vec(from.X + ((to.X - from.X) / d) * max, from.Y + ((to.Y - from.Y) / d) * max);
        }
    }
}
