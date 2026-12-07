// web src/game/RightClick.ts — 우클릭 행동: 발굴 → 보조구(막기·비추기) → 무기 특수(차지 강타·끌어당기기·정조준) → 밀쳐내기.
// 판정·수치는 Core/RightClick.cs. 부채꼴·게이지·작살 줄 그림은 Runtime/HazardView가 이 상태를 읽어 그린다.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    /// <summary>리그에 넘기는 우클릭 자세 (web rcPose 반환값)</summary>
    public class RcPoseOut { public string Kind; public double Stage; public RcPose Hold; public bool Loop; public Vec Face; }

    public class RightClickSystem : PlayerController.IRc
    {
        static Rng rng => GlobalRng.Instance;
        static readonly Newtonsoft.Json.Linq.JObject RC = RightClick.RC;
        static double R(string a, string b) => (double)RC[a][b];
        const double DEG = Math.PI / 180;

        class Push { public Actor M; public double Vx, Vy, Left; }
        public class Harpoon { public PlayerProjectile Pr; public Monster Pulled; public double Until; }
        public class Counters { public int Parries, Blocks, GuardBreaks, Reflects, Pulls, BossPulls, Kicks, LitMonsters, RevealedTraps, RevealedHazards, Fails; public double AimHeld, OilUsed; public List<int> Charges = new List<int>(); }

        public string Action = "kick";
        public bool Held;
        public string ActiveAction { get; private set; }
        double pressedAt = -9, parryCdUntil = 0, kickCdUntil = 0, pullCdUntil = 0;
        public double ChargeT { get; private set; }
        public int ChargeStageNow { get; private set; }
        public double AimT { get; private set; }
        DigSystem.Site digSite;
        List<Push> pushes = new List<Push>();
        public Harpoon Line { get; private set; }
        double revealT = 0;
        /// <summary>비추기로 정체가 드러난 위험 오브젝트</summary>
        public readonly List<Monster> Marks = new List<Monster>();
        public readonly Counters C = new Counters();
        public Func<Vec, Vec, double, double, int> RevealTraps;
        public event Action Parried;

        readonly World w; readonly PlayerController ctrl; readonly DigSystem dig; readonly RunState run;
        Player P => w.Player;

        public RightClickSystem(World w, PlayerController ctrl, DigSystem dig, RunState run)
        {
            this.w = w; this.ctrl = ctrl; this.dig = dig; this.run = run;
            w.Guard = Guard;
            w.RcPoseFn = Pose;
            w.RcAim = () =>
            {
                if (!(ActiveAction == "aim" && Held)) return null;
                var b = RightClick.AimBonus(AimT, P.Stats.AimCritDamagePct);
                return new World.RcAimBonus { RangeMul = b.RangeMul, CritBonus = b.CritBonus, SpreadMul = b.SpreadMul, CritDamagePct = b.CritDamagePct };
            };
            ctrl.Rc = this;
        }

        Vec AimDir() => ctrl.AimDir();

        public string Resolve()
        {
            var wpn = run.Equipment.Weapon;
            var site = dig?.SiteAt(ctrl.PointerTile, P);
            return RightClick.RcActionFor(run.Equipment, Weapons.WeaponTypeOf(wpn), wpn != null && Weapons.IsTwoHanded(wpn), site != null);
        }
        public string EquipAction() { var wpn = run.Equipment.Weapon; return RightClick.RcActionFor(run.Equipment, Weapons.WeaponTypeOf(wpn), wpn != null && Weapons.IsTwoHanded(wpn), false); }

        // ================= 입력 =================
        public void Down()
        {
            var p = P;
            if (p.Dead || Held || ctrl.InputBlocked() || ctrl.AttackBlocked()) return;
            ctrl.UpdatePointerHook();
            var a = Resolve();
            Action = a; Held = true; pressedAt = w.Time;
            switch (a)
            {
                case "dig":
                    {
                        var s = dig?.SiteAt(ctrl.PointerTile, p);
                        if (s == null) { Held = false; return; }
                        ActiveAction = "dig"; digSite = s;
                        p.Path = new List<Vec>(); p.Pending = null; ctrl.CancelPickup();
                        dig.Press(s);
                        return;
                    }
                case "block": ActiveAction = "block"; p.Pending = null; w.Fx.Sfx("block", 0.4, 1.4); return;
                case "light":
                    if (run.Oil <= 0.5) { Fail("기름 없음"); Held = false; return; }
                    ActiveAction = "light"; revealT = 0; return;
                case "charge": ActiveAction = "charge"; ChargeT = 0; ChargeStageNow = 0; p.Pending = null; return;
                case "aim": ActiveAction = "aim"; AimT = 0; return;
                case "pull": Held = false; Pull(); return;
                case "kick": Held = false; Kick(); return;
            }
        }
        public void Up()
        {
            if (!Held) return;
            Held = false;
            var a = ActiveAction; ActiveAction = null;
            if (a == "charge") ReleaseCharge();
            else if (a == "dig") dig?.Release();
        }
        public void OnDash()
        {
            if (ActiveAction == "charge" && ChargeT > 0.1) w.Fx.FloatingText(P.X, P.Y, P.View.Height + 6, "차지 취소", "#c0c0c0", 12);
            if (ActiveAction == "dig") dig?.Interrupt("구르기 — 발굴 중단");
            if (ActiveAction != null && ActiveAction != "aim" && ActiveAction != "light") { ActiveAction = null; Held = false; }
        }
        public double MoveMul()
        {
            if (!Held || ActiveAction == null) return 1;
            switch (ActiveAction)
            {
                case "block": return R("block", "moveMul");
                case "charge": return R("charge", "moveMul");
                case "aim": return R("aim", "moveMul");
                case "dig": return 0;
                default: return 1;
            }
        }
        public bool BlocksAttack() => Held && (ActiveAction == "block" || ActiveAction == "charge" || ActiveAction == "dig");
        public bool Aiming() => ActiveAction == "aim" && Held;

        void Fail(string msg)
        {
            var p = P; C.Fails++;
            w.Fx.FloatingText(p.X, p.Y, p.View.Height + 8, msg, "#c8c8c8", 13);
            w.Fx.Sfx("fail");
        }

        // ================= 자세 =================
        RcPoseOut Pose()
        {
            if (!Held || ActiveAction == null) return null;
            var p = P;
            Vec FaceTo(Vec t) { var s = Iso.TileToScreen(t.X - p.X, t.Y - p.Y); return JsMath.Hypot(s.X, s.Y) > 0.5 ? s : null; }
            if (ActiveAction == "dig")
            {
                var r = dig?.Active; var spin = r?.Phase == "spin";
                return new RcPoseOut { Kind = "dig", Stage = spin ? 1 : 0, Hold = AnimRules.RC_POSES["dig"], Loop = spin, Face = digSite != null ? FaceTo(new Vec(digSite.X, digSite.Y)) : null };
            }
            return new RcPoseOut { Kind = ActiveAction, Stage = ActiveAction == "charge" ? ChargeStageNow : 0, Hold = AnimRules.RC_POSES[ActiveAction], Face = FaceTo(ctrl.PointerTile) };
        }
        public bool ParryOpen => Held && ActiveAction == "block" && RightClick.IsParry(pressedAt, w.Time) && w.Time >= parryCdUntil;

        // ================= 막기 · 패링 =================
        double? Guard(double amount, string type, Monster source, Vec from, Projectile proj)
        {
            var p = P;
            if (!Held || ActiveAction != "block" || p.Motion != null) return amount;
            var ad = AimDir();
            if (!RightClick.InFrontArc(Math.Atan2(ad.Y, ad.X), Math.Atan2(from.Y - p.Y, from.X - p.X))) return amount;
            var bonus = source?.Def.ParryWindowBonus ?? 0;
            if (RightClick.IsParry(pressedAt, w.Time, R("block", "parryWindow") + bonus) && w.Time >= parryCdUntil) { Parry(source, proj, from); return null; }
            var cost = R("block", "manaPerBlock");
            if (p.Mana < cost)
            {
                C.GuardBreaks++;
                p.SlowUntil = Math.Max(p.SlowUntil, w.Time + R("block", "guardBreakStun"));
                w.Fx.FloatingText(p.X, p.Y, p.View.Height + 10, "방어 뚫림!", "#ff8060", 14);
                return amount;
            }
            p.Mana -= cost; C.Blocks++;
            w.Fx.Sparks(p.X + ad.X * 0.35, p.Y + ad.Y * 0.35, 34, 0xa0d0ff, 7, 1);
            w.Fx.Sfx("block");
            var sd = Iso.TileToScreen(ad.X, ad.Y);
            w.Fx.AttackLunge(p, -sd.X / 40, -sd.Y / 40, 4, 60);
            return RightClick.BlockedDamage(amount, p.Stats.BlockDrPct);
        }
        void Parry(Monster source, Projectile proj, Vec from)
        {
            var p = P; var s = p.Stats;
            C.Parries++;
            parryCdUntil = w.Time + R("block", "parryCooldown");
            p.SureCritUntil = w.Time + R("block", "parryCritSec");
            if (s.ParryHealPct > 0) w.HealPlayer(p.MaxHp * s.ParryHealPct / 100);
            w.Fx.Sfx("parry");
            w.Fx.ScreenFlash(0xffffff, 0.16, 120);
            w.Fx.RigPlayRc("parry");
            w.Fx.Ring(p.X, p.Y, 1.1, 0xe8f4ff, 260, true);
            w.Fx.Sparks(p.X + (from.X - p.X) * 0.3, p.Y + (from.Y - p.Y) * 0.3, 36, 0xffffff, 16, 1.4);
            w.Fx.Callout(p.X, p.Y, p.View.Height + 14, "패링!", "#e8f4ff");
            w.Hitstop(90);
            if (proj != null)
            {
                C.Reflects++;
                var tgt = proj.From != null && !proj.From.Dead ? proj.From : null;
                double dx = tgt != null ? tgt.X - p.X : -proj.Vx, dy = tgt != null ? tgt.Y - p.Y : -proj.Vy; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
                w.FirePlayerProjectile(p.Pos, new Vec(dx / d, dy / d), R("block", "reflectSpeed"), 10,
                    (m, _) => w.PlayerHit(m, R("block", "reflectDamagePct") / 100, new HitOptions { Ranged = true, Strong = true, Knockback = 0.4, Color = "#e8f4ff" }),
                    width: 0.4, texture: "arrow", tint: 0xe8f4ff);
            }
            if (source != null && !source.Dead)
            {
                if (source.Stagger != null) w.ParryStagger(source, R("block", "parryStaggerPct"));
                if (!source.IsBoss) { ctrl.Runner.Stun(source, R("block", "parryStun")); source.Windup = 0; }
                w.Fx.HitReact(source, source.X - p.X, true);
            }
            Parried?.Invoke();
        }

        // ================= 차지 강타 =================
        void ReleaseCharge()
        {
            var p = P;
            if (ChargeT < R("charge", "minSec")) return;
            var stage = RightClick.ChargeStage(ChargeT, p.Stats.ChargeSpeedPct);
            var st = RightClick.ChargeStrike(stage);
            C.Charges.Add(stage);
            var dir = AimDir(); var runner = ctrl.Runner;
            var mainId = runner.MainId(); var def = GameData.GetSkill(mainId);
            var color = World.Hex(def.Color ?? "#ffd080");
            double cx = p.X + dir.X * 0.6, cy = p.Y + dir.Y * 0.6;
            var half = R("charge", "arcDeg") / 2 * DEG;
            var stMul = st.StaggerMul * (1 + p.Stats.ChargeStaggerPct / 100);
            foreach (var m in w.Monsters.ToList())
            {
                if (m.Dead || !runner.InCone(m, p.X, p.Y, dir, st.Radius, half)) continue;
                var killed = runner.Hit(m, mainId, st.DamagePct, new HitOptions { Strong = stage >= 2, Knockback = 0.4 + stage * 0.15, Hitstop = 60 + stage * 20, StaggerMul = stMul });
                if (!killed && st.Knockdown && m.Breakable == null) w.Knockdown(m, R("charge", "knockdownSec"));
            }
            w.Fx.Ring(cx, cy, st.Radius, color, 320 + stage * 60, true);
            w.Fx.Ring(cx, cy, st.Radius * 1.15, 0xfff0c0, 300);
            w.Fx.Crack(cx, cy);
            w.Fx.Dust(cx, cy, 4 + stage * 2, 1 + stage * 0.2);
            w.Fx.Shake(0.004 + stage * 0.002, 120 + stage * 30);
            if (stage >= 3) { w.Fx.ZoomPunch(0.03, 110); w.Fx.Callout(p.X, p.Y, p.View.Height + 10, "최대 차지!", "#ffd25a"); }
            w.Fx.Sfx("skill_slam", 0.8 + stage * 0.15);
            w.Fx.RigPlay("heavy", 300);
            p.AttackCd = Math.Max(p.AttackCd, R("charge", "recoverSec"));
            var sp = Iso.TileToScreen(dir.X, dir.Y); var l = JsMath.Hypot(sp.X, sp.Y); if (l == 0) l = 1;
            w.Fx.AttackLunge(p, sp.X / l, sp.Y / l, 16 + stage * 4, 90);
        }

        // ================= 끌어당기기 =================
        Monster PullTarget()
        {
            var p = P; var range = R("pull", "range");
            var h = ctrl.Hovered;
            if (h != null && !h.Dead && h.Breakable == null && JsMath.Hypot(p.X - h.X, p.Y - h.Y) <= range + h.Radius) return h;
            Monster best = null; var bd = R("pull", "assistRadius");
            foreach (var m in w.Monsters)
            {
                if (m.Dead || m.Breakable != null || JsMath.Hypot(p.X - m.X, p.Y - m.Y) > range + m.Radius) continue;
                var d = JsMath.Hypot(m.X - ctrl.PointerTile.X, m.Y - ctrl.PointerTile.Y);
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }
        void Pull()
        {
            var p = P;
            if (w.Time < pullCdUntil) { Fail($"끌어당기기 — {JsFmt.Fixed(pullCdUntil - w.Time, 1)}초"); return; }
            if (p.Motion != null || p.Swing != null) { Fail("지금은 못 던짐"); return; }
            var t = PullTarget();
            if (t == null) { Fail("끌어당길 대상 없음"); return; }
            pullCdUntil = w.Time + R("pull", "cooldown") * (1 - p.Stats.PullCdPct / 100);
            double dx = t.X - p.X, dy = t.Y - p.Y; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
            var dir = new Vec(dx / d, dy / d);
            w.Fx.Sfx("harpoon");
            w.Fx.RigPlayRc("pull");
            var pr = w.FirePlayerProjectile(p.Pos, dir, R("pull", "speed"), R("pull", "range") + 0.6,
                (m, _) => { if (m.Breakable == null) DoPull(m); else w.DamageMonster(m, 1, new DamageOpts { From = p.Pos }); },
                width: 0.45, pierce: 0, texture: "bullet", tint: 0xd8d0c0, scale: 1.4);
            Line = new Harpoon { Pr = pr, Until = w.Time + R("pull", "range") / R("pull", "speed") + 0.1 };
        }
        void DoPull(Monster m)
        {
            var p = P;
            C.Pulls++;
            var d = JsMath.Hypot(p.X - m.X, p.Y - m.Y);
            var kind = m.IsBoss ? "boss" : m.IsElite ? "elite" : "normal";
            var plan = RightClick.PullPlan(d - m.Radius, kind);
            ctrl.Runner.Hit(m, ctrl.Runner.MainId(), R("pull", "damagePct"), new HitOptions { Knockback = 0, Hitstop = 50 });
            if (m.Dead) return;
            var dd = d == 0 ? 1 : d;
            double ux = (m.X - p.X) / dd, uy = (m.Y - p.Y) / dd;
            var pullSec = R("pull", "pullSec");
            if (plan.Who == "player")
            {
                C.BossPulls++;
                var to = ctrl.LastWalkableOnLine(p.Pos, new Vec(p.X + ux * plan.Dist, p.Y + uy * plan.Dist));
                p.Motion = new Motion { FromX = p.X, FromY = p.Y, ToX = to.X, ToY = to.Y, T = 0, Dur = pullSec * 1.4, Arc = 0, OnStep = (_, __) => w.Fx.Afterimage(p, 0xd8d0c0, 140) };
                w.Fx.Callout(p.X, p.Y, p.View.Height + 8, "끌려간다!", "#d8d0c0");
            }
            else if (plan.Dist > 0.05)
            {
                pushes.Add(new Push { M = m, Vx = -ux * plan.Dist / pullSec, Vy = -uy * plan.Dist / pullSec, Left = pullSec });
                m.Windup = 0;
            }
            var stun = p.Stats.PullStunSec;
            if (stun > 0 && plan.Who == "target") ctrl.Runner.Stun(m, stun);
            if (Line != null) { Line.Pulled = m; Line.Until = w.Time + pullSec + 0.1; }
            w.Fx.Sparks(m.X, m.Y, m.View.Height * 0.5, 0xd8d0c0, 8, 1);
            w.Fx.Sfx("hit_pierce");
        }

        // ================= 밀쳐내기 =================
        void Kick()
        {
            var p = P;
            if (w.Time < kickCdUntil) { Fail($"밀쳐내기 — {JsFmt.Fixed(kickCdUntil - w.Time, 1)}초"); return; }
            if (p.Motion != null || p.Swing != null) return;
            kickCdUntil = w.Time + R("kick", "cooldown");
            C.Kicks++;
            var dir = AimDir(); var half = R("kick", "arcDeg") / 2 * DEG;
            var bonus = 1 + p.Stats.KickPushPct / 100;
            w.Fx.RigPlayRc("kick");
            var sp = Iso.TileToScreen(dir.X, dir.Y); var l = JsMath.Hypot(sp.X, sp.Y); if (l == 0) l = 1;
            w.Fx.AttackLunge(p, sp.X / l, sp.Y / l, 14, 80);
            w.Fx.Sfx("kick");
            w.Fx.Slash(p.X + dir.X * 0.6, p.Y + dir.Y * 0.6, 26, Math.Atan2(sp.Y, sp.X), 0xf0e0c0, 0.7, 120, 1);
            foreach (var m in w.Monsters.ToList())
            {
                if (m.Dead || !ctrl.Runner.InCone(m, p.X, p.Y, dir, R("kick", "range"), half)) continue;
                if (m.Breakable != null) { w.DamageMonster(m, 1, new DamageOpts { From = p.Pos }); continue; }
                w.PlayerHit(m, R("kick", "damagePct") / 100 * bonus, new HitOptions { Knockback = 0, Hitstop = 45, Procs = false });
                if (m.Dead) continue;
                ctrl.Runner.Stun(m, R("kick", "stun"));
                if (!m.IsBoss)
                {
                    double dx = m.X - p.X, dy = m.Y - p.Y; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
                    var push = R("kick", "push") * bonus * (m.IsElite ? 0.6 : 1);
                    var ps = R("kick", "pushSec");
                    pushes.Add(new Push { M = m, Vx = dx / d * push / ps, Vy = dy / d * push / ps, Left = ps });
                    m.Windup = 0;
                }
            }
        }

        // ================= 매 프레임 =================
        public void Update(double dt)
        {
            var p = P;
            foreach (var ps in pushes)
            {
                var k = Math.Min(dt, ps.Left); ps.Left -= dt;
                w.MoveActor(ps.M, ps.Vx * k, ps.Vy * k);
            }
            pushes = pushes.Where(ps => ps.Left > 0 && !ps.M.Dead).ToList();
            if (Line != null)
            {
                var h = Line; var endAlive = h.Pulled != null && !h.Pulled.Dead || !h.Pr.Ended;
                if (!endAlive || w.Time > h.Until) Line = null;
            }
            Marks.RemoveAll(m => m.Dead);
            if (!Held)
            {
                if (!p.Dead) Action = Resolve();
                return;
            }
            if (p.Dead || ctrl.InputBlocked()) { Up(); return; }
            if (ActiveAction != null && ActiveAction != "dig" && EquipAction() != ActiveAction) { Up(); return; }
            switch (ActiveAction)
            {
                case "light": UpdateLight(dt); break;
                case "charge": UpdateCharge(dt); break;
                case "aim": AimT += dt; C.AimHeld += dt; break;
                case "dig": if (dig == null || !dig.Digging) { Held = false; ActiveAction = null; } break;
            }
        }
        /// <summary>작살 줄 끝 (그리기용)</summary>
        public Vec LineEnd() { var h = Line; if (h == null) return null; if (h.Pulled != null && !h.Pulled.Dead) return h.Pulled.Pos; return !h.Pr.Ended ? new Vec(h.Pr.X, h.Pr.Y) : null; }

        void UpdateLight(double dt)
        {
            var p = P;
            var use = R("light", "oilPerSec") * (1 - p.Stats.OilEfficiencyPct / 100) * dt;
            run.Oil = Math.Max(0, run.Oil - use); C.OilUsed += use;
            if (run.Oil <= 0) { Fail("기름이 떨어졌다"); Up(); return; }
            var d = AimDir(); var half = R("light", "arcDeg") / 2 * DEG; var range = R("light", "range");
            int lit = 0;
            foreach (var m in w.Monsters)
            {
                if (m.Dead || !ctrl.Runner.InCone(m, p.X, p.Y, d, range, half)) continue;
                m.LitUntil = w.Time + 0.2; lit++;
                if (m.Breakable?.Hazard != null && !m.PatternData.ContainsKey("revealed"))
                {
                    m.PatternData["revealed"] = 1; C.RevealedHazards++;
                    Marks.Add(m);
                    w.Fx.FloatingText(m.X, m.Y, 34, m.Breakable.Hazard == "gas" ? "독가스 단지!" : "저주받은 항아리!", "#ff9a7a", 12);
                    w.Fx.Sfx("lantern_reveal");
                }
            }
            C.LitMonsters = Math.Max(C.LitMonsters, lit);
            revealT -= dt;
            if (revealT <= 0)
            {
                revealT = 0.15;
                dig?.RevealInCone(p.Pos, d, range, half);
                C.RevealedTraps += RevealTraps?.Invoke(p.Pos, d, range, half) ?? 0;
            }
        }
        void UpdateCharge(double dt)
        {
            var p = P;
            ChargeT = Math.Min(R("charge", "maxSec"), ChargeT + dt);
            var st = RightClick.ChargeStage(ChargeT, p.Stats.ChargeSpeedPct);
            if (st > ChargeStageNow)
            {
                ChargeStageNow = st;
                w.Fx.Sfx("charge_step", 1, 1 + st * 0.18);
                uint[] cols = { 0xffe0a0, 0xffc060, 0xff8a30 };
                w.Fx.Ring(p.X, p.Y, 0.6 + st * 0.15, st - 1 < cols.Length ? cols[st - 1] : 0xffffffu, 220, true);
                if (st >= ((Newtonsoft.Json.Linq.JArray)RC["charge"]["stages"]).Count) w.Fx.Sparks(p.X, p.Y, 30, 0xffd25a, 10, 1.2);
            }
        }

        public class HudInfo { public string Action, Name, Glyph, Style, ResKind; public double Frac; public string Text; public bool Active; }
        public HudInfo Hud()
        {
            var a = Held && ActiveAction != null ? ActiveAction : Action; var p = P;
            var h = new HudInfo { Action = a, Name = RightClick.RC_NAMES.Get(a), Glyph = RightClick.RC_GLYPH.Get(a), Style = RightClick.RC_STYLE.Get(a), ResKind = "none", Frac = 1, Text = "", Active = Held };
            if (a == "light") { h.ResKind = "oil"; h.Frac = run.Oil / R("light", "oilMax"); h.Text = $"기름 {JsFmt.Num(JsMath.Round(run.Oil))}"; }
            else if (a == "block") { h.ResKind = "mana"; h.Frac = Math.Min(1, p.Mana / Math.Max(1, R("block", "manaPerBlock") * 5)); h.Text = $"기력 {JsFmt.Num(Math.Floor(p.Mana))}"; }
            else if (a == "kick") { h.ResKind = "cd"; h.Frac = Math.Max(0, (kickCdUntil - w.Time) / R("kick", "cooldown")); }
            else if (a == "pull") { h.ResKind = "cd"; h.Frac = Math.Max(0, (pullCdUntil - w.Time) / R("pull", "cooldown")); }
            else if (a == "charge" && Held) { h.ResKind = "charge"; h.Frac = ChargeT / R("charge", "maxSec"); h.Text = $"{ChargeStageNow}단계"; }
            return h;
        }
        public void AddOil(double n) { run.Oil = Math.Min(R("light", "oilMax"), run.Oil + n); var p = P; w.Fx.FloatingText(p.X, p.Y, p.View.Height + 8, $"랜턴 기름 +{JsFmt.Num(JsMath.Round(n))}", "#ffd080", 13); }
        public double RollBarrel(string tier)
        {
            var ch = RC["light"]["barrelChance"]?[tier] is Newtonsoft.Json.Linq.JToken t ? (double)t : 0;
            if (!rng.Chance(ch)) return 0;
            var r = (Newtonsoft.Json.Linq.JArray)RC["light"]["oilPerBarrel"]; return rng.Int((double)r[0], (double)r[1]);
        }
        public void Destroy() { w.Guard = null; w.RcPoseFn = null; w.RcAim = null; if (ctrl.Rc == this) ctrl.Rc = null; }
    }
}
