// game/PlayerController.ts — 플레이어 입력(명령) 처리 + 이동 · 회피 · 스윙 타이밍. 스킬의 실제 동작은 SkillRunner.
// 입력 장치는 Runtime(또는 봇)이 아래 입력 필드를 채운다: PointerDown·PressKind·PointerWorld·MoveKeys·ShiftDown.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    public class PlayerController
    {
        public static class DASH { public const double Distance = 3.2, Duration = 0.17, Cooldown = 1.1, Invuln = 0.3; }
        static readonly Dictionary<string, Vec> SCREEN_DIRS = new Dictionary<string, Vec> { ["W"] = new Vec(-1, -1), ["S"] = new Vec(1, 1), ["A"] = new Vec(-1, 1), ["D"] = new Vec(1, -1) };
        static double CTRL(string k) => (double)Controls.CONTROLS[k];

        // ---- 입력 상태 ----
        public bool PointerDown;
        /// <summary>item | interact | attack | move | inplace | null</summary>
        public string PressKind;
        public Monster Hovered;
        public Vec PointerTile = new Vec(0, 0);
        public Vec PointerWorld = new Vec(0, 0);
        /// <summary>W A S D 눌림 (화면 기준)</summary>
        public readonly Dictionary<string, bool> MoveKeys = new Dictionary<string, bool> { ["W"] = false, ["A"] = false, ["S"] = false, ["D"] = false };
        public bool ShiftDown;
        /// <summary>update 시작에 포인터를 다시 읽는다 (web updatePointer). 봇은 빈 함수로 바꾼다</summary>
        public Action UpdatePointerHook;

        double holdRepath = 0;
        public Action OnArrive;
        public Func<bool> InputBlocked = () => false;
        public Func<bool> AttackBlocked = () => false;
        /// <summary>클릭 대상 판정 (Session): allowHidden=false 보이는 라벨·상호작용 / true 숨은 아이템</summary>
        public Func<double, double, bool, Action> ClickResolver;
        public Func<string, bool> KeyInterceptor;
        public readonly SkillRunner Runner;
        class Buf { public int Slot; public double Expire; }
        Buf buffer;
        int? holding;
        public int? Holding => holding;
        public interface IRc { double MoveMul(); bool BlocksAttack(); void OnDash(); bool Aiming(); }
        public IRc Rc;
        double MoveMul() => Rc?.MoveMul() ?? 1;
        public int SwingCount, CastCount;
        double lastAttackAt = -9;
        public bool RangeShown, RangeOut;
        public readonly AttackFacingLock FacingLock = new AttackFacingLock();

        readonly World w;
        public Settings Settings => w.Settings;
        public RunState Run => w.Run;
        public Player P => w.Player;
        public bool IsActionMode => Settings.ControlMode == "action";

        public event Action<string, string, double?> SkillFail;
        public event Action PlayerDashed;

        public PlayerController(World w)
        {
            this.w = w;
            Runner = new SkillRunner(w, this);
            UpdatePointerHook = DefaultUpdatePointer;
        }

        // ---- 입력 이벤트 (Runtime이 호출) ----
        public void PointerDownEvent(bool shift)
        {
            if (InputBlocked()) return;
            PointerDown = true;
            UpdatePointerHook();
            Click(shift);
        }
        public void PointerUpEvent() { PointerDown = false; PressKind = null; }

        /// <summary>공격·조준 중이면 플레이어 → 커서(또는 대상) 화면 벡터</summary>
        public Vec AimFaceVec()
        {
            var p = P;
            var strafe = (Settings.MoveFacing ?? "move") == "cursor" && KeyMoveDir() != null;
            var aiming = strafe || (PointerDown && (PressKind == "attack" || PressKind == "inplace")) || holding != null || p.Swing != null || w.Time - lastAttackAt < (double)Facing.RIG["aimHoldSec"] || w.Time < p.ChannelUntil;
            if (!aiming || InputBlocked()) return null;
            var t = p.Pending?.Target != null && !p.Pending.Target.Dead ? p.Pending.Target : null;
            var to = t != null ? t.Pos : PointerTile;
            var s = Iso.TileToScreen(to.X - p.X, to.Y - p.Y);
            return JsMath.Hypot(s.X, s.Y) > 0.5 ? s : null;
        }

        public void SkillDown(int i, string physicalKey)
        {
            if (InputBlocked() || AttackBlocked()) return;
            if (KeyInterceptor != null && KeyInterceptor(physicalKey)) return;
            if (Settings.CastMode == "release" && Run.Slots[i] != null) { holding = i; return; }
            CastSlot(i);
        }
        public void SkillUp(int i)
        {
            if (holding != i) return;
            holding = null;
            if (InputBlocked() || AttackBlocked()) return;
            CastSlot(i);
        }
        public void DashKey() { if (!InputBlocked()) Dash(); }
        public void CancelPickup() { if (OnArrive != null) { OnArrive = null; P.Path = new List<Vec>(); } }

        public Vec KeyMoveDir()
        {
            if (!IsActionMode || InputBlocked()) return null;
            double x = 0, y = 0;
            foreach (var k in new[] { "W", "A", "S", "D" }) if (MoveKeys[k]) { x += SCREEN_DIRS[k].X; y += SCREEN_DIRS[k].Y; }
            var l = JsMath.Hypot(x, y);
            return l > 0.01 ? new Vec(x / l, y / l) : null;
        }

        public Vec AimDir() => SkillRunner.NormDir(P.Pos, PointerTile);

        public Monster AimTarget(double range)
        {
            var p = P; var dir = AimDir();
            if (Hovered != null && !Hovered.Dead && Iso.Dist(p.Pos, Hovered.Pos) <= range + Hovered.Radius) return Hovered;
            Monster best = null; var bestScore = double.PositiveInfinity;
            foreach (var m in w.Monsters)
            {
                if (m.Dead) continue;
                var d = Iso.Dist(p.Pos, m.Pos);
                if (d > range + m.Radius) continue;
                var ang = Math.Acos(Math.Max(-1, Math.Min(1, ((m.X - p.X) * dir.X + (m.Y - p.Y) * dir.Y) / (d == 0 ? 1 : d))));
                if (ang > 0.9 && d > 0.8) continue;
                var score = d + ang * 1.5 + (m.Breakable != null ? 3 : 0);
                if (score < bestScore) { bestScore = score; best = m; }
            }
            return best;
        }

        public void Dash()
        {
            var p = P;
            if (p.Dead || p.Motion != null || w.Time < p.ChannelUntil || w.Time < p.DashCd) { if (w.Time < p.DashCd) SkillFail?.Invoke("__dash", "cd", null); return; }
            var dir = KeyMoveDir() ?? AimDir();
            var s = p.Stats; var dist0 = DASH.Distance * (1 + s.DashDistancePct / 100);
            var teleport = p.EquipCards.Get("__dash_teleport", 0) > 0;
            var to = LastWalkableOnLine(p.Pos, new Vec(p.X + dir.X * dist0, p.Y + dir.Y * dist0));
            p.Swing = null; p.Pending = null; p.Path = new List<Vec>(); OnArrive = null; buffer = null;
            Rc?.OnDash(); FacingLock.Release();
            p.DashCd = w.Time + DASH.Cooldown * (1 - s.DashCdPct / 100);
            p.InvulnUntil = Math.Max(p.InvulnUntil, w.Time + DASH.Invuln);
            p.View.FacingSx = Iso.TileToScreen(dir.X, dir.Y).X;
            w.Fx.Dust(p.X, p.Y, 4, 0.8);
            w.EmitSkillCast("__dash");
            if (teleport) { w.Fx.Afterimage(p, 0xc8a0ff, 320); w.Fx.Ring(p.X, p.Y, 0.8, 0xc8a0ff, 260, true); }
            p.Motion = new Motion
            {
                FromX = p.X, FromY = p.Y, ToX = to.X, ToY = to.Y, T = 0, Dur = teleport ? 0.03 : DASH.Duration, Arc = teleport ? 0 : 10,
                OnStep = (_, __) => { if (!teleport) w.Fx.Afterimage(p, 0xa0c0ff, 200); },
                OnEnd = () =>
                {
                    w.Fx.Dust(p.X, p.Y, 3, 0.6);
                    if (teleport) w.Fx.Ring(p.X, p.Y, 0.8, 0xc8a0ff, 260, true);
                    if (s.DashEmpowerPct > 0) { p.EmpowerUntil = w.Time + 1; p.EmpowerPct = s.DashEmpowerPct; }
                    if (Run.PassiveOn("roll_reload"))
                    {
                        var rp = Run.PassiveParams("roll_reload");
                        p.Mana = Math.Min(s.MaxMana, p.Mana + rp["mana"]); p.ReloadUntil = w.Time + rp["window"];
                        w.Fx.FloatingText(p.X, p.Y, p.View.Height + 8, $"기력 +{JsFmt.Num(JsMath.Round(rp["mana"]))}", "#9fc8ff", 12);
                    }
                    if (s.DashShockwave > 0)
                    {
                        w.Fx.Ring(p.X, p.Y, 1.7, 0xd8b070, 300, true); w.Fx.Shake(0.006, 100);
                        foreach (var m in w.MonstersInRadius(p.X, p.Y, 1.7)) w.PlayerHit(m, s.DashShockwave / 100, new HitOptions { Skill = true, FromProc = true, Knockback = 0.8, Color = "#d8b070" });
                    }
                    PlayerDashed?.Invoke();
                },
            };
        }

        void DefaultUpdatePointer()
        {
            PointerTile = Iso.ScreenToTile(PointerWorld.X, PointerWorld.Y);
            Hovered = w.MonsterAtScreen(PointerWorld.X, PointerWorld.Y);
        }

        void Click(bool shift)
        {
            if (P.Dead) return;
            OnArrive = null; buffer = null;
            double wx = PointerWorld.X, wy = PointerWorld.Y;
            var first = AttackBlocked() ? null : ClickResolver?.Invoke(wx, wy, false);
            if (first != null) { PressKind = "item"; first(); return; }
            if (AttackBlocked()) { PressKind = null; return; }
            if (Hovered == null)
            {
                var hidden = ClickResolver?.Invoke(wx, wy, true);
                if (hidden != null) { PressKind = "item"; hidden(); return; }
            }
            if (Rc?.Aiming() == true) { PressKind = "inplace"; P.Path = new List<Vec>(); P.Pending = null; return; }
            if (IsActionMode) { ActionPress(shift); return; }
            if (shift) { PressKind = "inplace"; P.Path = new List<Vec>(); P.Pending = null; return; }
            if (Hovered != null)
            {
                PressKind = "attack";
                P.Pending = PlayerAction.Basic(Hovered, SkillRunner.NormDir(P.Pos, Hovered.Pos)); P.Path = new List<Vec>();
                w.Fx.GroundMarker(Hovered.X, Hovered.Y, 0xff5050);
            }
            else
            {
                PressKind = "move";
                P.Pending = null; MoveTo(PointerTile); w.Fx.GroundMarker(PointerTile.X, PointerTile.Y);
            }
        }

        List<Monster> Enemies() => w.Monsters.Where(m => !m.Dead && m.Breakable == null).ToList();
        Monster EnemyAhead() { var t = AimTarget(Runner.MainReach() + CTRL("aheadPad")); return t != null && t.Breakable == null ? t : null; }
        Monster Assist() => Controls.AssistTarget(Enemies(), PointerTile, m => m.Pos);
        static bool InReach(Actor p, Actor t, double reach) => JsMath.Hypot(t.X - p.X, t.Y - p.Y) <= reach + t.Radius + p.Radius * 0.5;

        void ActionPress(bool shift)
        {
            var p = P; p.Path = new List<Vec>();
            var assist = Hovered != null ? null : Assist();
            var target = Hovered ?? assist;
            var kind = Controls.ActionClick(shift, target != null, target == null && EnemyAhead() != null, Settings.WhiffGuard);
            if (kind == "chase" && target != null)
            {
                PressKind = "attack";
                p.Pending = PlayerAction.Basic(target, SkillRunner.NormDir(p.Pos, target.Pos));
                if (!InReach(p, target, Runner.MainReach())) w.Fx.GroundMarker(target.X, target.Y, 0xff5050);
            }
            else if (kind == "walk")
            {
                PressKind = "move"; p.Pending = null;
                MoveTo(PointerTile); w.Fx.GroundMarker(PointerTile.X, PointerTile.Y);
            }
            else { PressKind = kind == "inplace" ? "inplace" : "attack"; p.Pending = null; }
        }

        Vec arriveAt; double arriveWithin; bool hasArrive;
        public void MoveTo(Vec t, Action onArrive = null, double within = 1.1)
        {
            var p = P;
            hasArrive = onArrive != null; if (hasArrive) { arriveAt = new Vec(t.X, t.Y); arriveWithin = within; }
            if (Pathfinding.LineWalkable(w.Map, p.Pos, t, p.Radius * 0.8) && w.Map.Walkable(t.X, t.Y)) p.Path = new List<Vec> { new Vec(t.X, t.Y) };
            else p.Path = Pathfinding.FindPath(w.Map, p.Pos, t) ?? new List<Vec>();
            if (onArrive != null) { OnArrive = onArrive; P.Pending = null; }
        }

        public bool SlotLocked(int i) { var id = Run.Slots[i]; return id != null && !Weapons.SkillUsable(id, Weapons.WeaponTag(Run.Equipment)); }
        void Fail(string id, string reason, double? extra = null) => SkillFail?.Invoke(id, reason, extra);
        bool Busy { get { var p = P; return p.Swing != null || p.Motion != null || w.Time < p.ChannelUntil; } }

        public void CastSlot(int i, bool fromBuffer = false)
        {
            var id = Run.Slots[i];
            if (id == null || P.Dead) return;
            var p = P;
            CancelPickup();
            if (SlotLocked(i)) { Fail(id, "locked"); return; }
            var buf = CTRL("inputBufferSec");
            if (Busy) { buffer = new Buf { Slot = i, Expire = w.Time + buf }; return; }
            UpdatePointerHook();
            var def = GameData.GetSkill(id);
            var can = Runner.CanCast(id);
            if (can == "cd")
            {
                var left = p.SkillCd.Get(id, 0) - w.Time;
                if (!fromBuffer && left <= buf) { buffer = new Buf { Slot = i, Expire = w.Time + buf }; return; }
                if (fromBuffer) return;
                Fail(id, "cd", left); return;
            }
            if (can == "mana") { Fail(id, "mana"); return; }
            var q = Runner.Params(id);
            var target = def.Target == "single" ? (IsActionMode ? AimTarget(Math.Max(3, q.Get("range", 3))) : Hovered) : Hovered;
            var point = target != null ? new Vec(target.X, target.Y) : PointerTile.Copy();
            if (def.Target == "single")
            {
                var t = target ?? NearestMonster(Math.Max(2.2, q.Get("range", 2.2)));
                if (t == null) { Fail(id, "target"); return; }
                p.Pending = PlayerAction.Skill(id, t, point);
                p.Path = new List<Vec>();
            }
            else Execute(PlayerAction.Skill(id, target, point));
        }

        void UpdateRange()
        {
            var mode = Settings.RangeDisplay; var p = P;
            var reach = Runner.MainReach();
            var h = Hovered != null && !Hovered.Dead ? Hovered : null;
            var outR = h != null && !InReach(p, h, reach) && !InputBlocked() && !AttackBlocked();
            var pressing = PointerDown && (PressKind == "attack" || PressKind == "inplace");
            var show = mode != "off" && !p.Dead && !InputBlocked() && (mode == "always" || pressing || outR);
            RangeShown = show; RangeOut = show && outR;
        }

        Monster NearestMonster(double r)
        {
            Monster best = null; var bd = r;
            foreach (var m in w.Monsters) { var d = Iso.Dist(m.Pos, P.Pos); if (!m.Dead && m.Breakable == null && d < bd) { bd = d; best = m; } }
            return best;
        }

        public void Update(double dt)
        {
            var p = P;
            if (p.Dead) return;
            UpdatePointerHook();
            var s = p.Stats;
            p.Hp = Math.Min(p.MaxHp, p.Hp + s.HpRegen * dt);
            p.Mana = Math.Min(s.MaxMana, p.Mana + s.ManaRegen * dt);
            p.AttackCd -= dt;
            if (p.Buffs.Any(b => b.Until <= w.Time)) { p.Buffs = p.Buffs.Where(b => b.Until > w.Time).ToList(); w.MarkStatsDirty(); }
            if (p.RageStacks > 0 && w.Time > p.RageUntil) p.RageStacks = 0;
            UpdateRange();
            if (buffer != null && Busy) buffer.Expire = w.Time + CTRL("inputBufferSec");
            if (w.Time < p.ChannelUntil) return;
            if (p.Motion != null) { UpdateMotion(dt); return; }
            if (p.Swing != null) { UpdateSwing(dt); return; }
            if (buffer != null)
            {
                var b = buffer; buffer = null;
                if (w.Time <= b.Expire) { CastSlot(b.Slot, true); if (buffer != null || p.Swing != null || p.Motion != null) return; }
            }
            if (IsActionMode)
            {
                if (PointerDown && (PressKind == "attack" || PressKind == "inplace") && !AttackBlocked() && p.Pending == null && Rc?.BlocksAttack() != true)
                {
                    var t = AimTarget(Runner.MainReach() + CTRL("aheadPad"));
                    var usable = PressKind == "inplace" || (t != null && t.Breakable == null) || (t != null && t == Hovered) || !Settings.WhiffGuard;
                    if (usable)
                    {
                        if (p.AttackCd <= 0) { OnArrive = null; p.Path = new List<Vec>(); StartSwing(PlayerAction.Basic(t, t != null ? SkillRunner.NormDir(p.Pos, t.Pos) : AimDir())); return; }
                    }
                    else
                    {
                        var near = Hovered ?? Assist();
                        if (near != null) p.Pending = PlayerAction.Basic(near, SkillRunner.NormDir(p.Pos, near.Pos));
                        else { holdRepath -= dt; if (holdRepath <= 0) { holdRepath = 0.12; MoveTo(PointerTile); } }
                    }
                }
                if (PointerDown && PressKind == "move" && !AttackBlocked() && OnArrive == null)
                {
                    var near = Hovered ?? Assist();
                    if (near != null) { PressKind = "attack"; p.Pending = PlayerAction.Basic(near, SkillRunner.NormDir(p.Pos, near.Pos)); }
                    else { holdRepath -= dt; if (holdRepath <= 0) { holdRepath = 0.12; MoveTo(PointerTile); } }
                }
                var mv = KeyMoveDir();
                if (mv != null)
                {
                    p.Path = new List<Vec>(); OnArrive = null;
                    if (p.Pending?.Kind == "skill") p.Pending = null;
                    var step = p.Stats.MoveSpeed * dt * (w.Time < p.SlowUntil ? 0.6 : 1) * MoveMul();
                    if (step > 0) w.MoveActor(p, mv.X * step, mv.Y * step, true);
                    p.View.FacingSx = Iso.TileToScreen(mv.X, mv.Y).X;
                    return;
                }
            }
            if (!IsActionMode && PointerDown && (PressKind == "inplace" || (PressKind == "attack" && ShiftDown)) && !AttackBlocked() && p.Pending == null && p.AttackCd <= 0)
            {
                var t = Hovered != null && Iso.Dist(p.Pos, Hovered.Pos) <= Runner.MainReach() + Hovered.Radius + 0.4 ? Hovered : null;
                StartSwing(PlayerAction.Basic(t, t != null ? SkillRunner.NormDir(p.Pos, t.Pos) : AimDir()));
                return;
            }
            if (!IsActionMode && PointerDown && (PressKind == "move" || PressKind == "attack") && !AttackBlocked() && p.Pending == null && OnArrive == null)
            {
                holdRepath -= dt;
                if (holdRepath <= 0)
                {
                    holdRepath = 0.12;
                    if (Hovered != null) p.Pending = PlayerAction.Basic(Hovered, SkillRunner.NormDir(p.Pos, Hovered.Pos));
                    else MoveTo(PointerTile);
                }
            }
            var act = p.Pending;
            if (act != null && Rc?.BlocksAttack() == true) { FollowPath(dt); return; }
            if (act != null)
            {
                if (act.Kind == "skill" && GameData.GetSkill(act.SkillId).Target != "single") { Execute(act); p.Pending = null; return; }
                var t = act.Target;
                if (t == null || t.Dead) { p.Pending = null; return; }
                var reach = act.Kind == "skill" ? Runner.Params(act.SkillId).Get("range", 1.4) : Runner.MainReach();
                if (Iso.Dist(p.Pos, t.Pos) <= reach + t.Radius + p.Radius * 0.5)
                {
                    if (act.Kind == "basic" && p.AttackCd > 0) return;
                    if (act.Kind == "skill" && Runner.CanCast(act.SkillId) != "ok") { p.Pending = null; return; }
                    StartSwing(act);
                    if (!PointerDown || act.Kind == "skill") p.Pending = null;
                }
                else
                {
                    p.RepathT -= dt;
                    if (p.RepathT <= 0 || p.Path.Count == 0) { p.RepathT = 0.25; MoveTo(t.Pos); }
                    FollowPath(dt);
                }
                return;
            }
            FollowPath(dt);
        }

        void FollowPath(double dt)
        {
            var p = P;
            if (OnArrive != null && hasArrive && Iso.Dist(p.Pos, arriveAt) <= arriveWithin) p.Path = new List<Vec>();
            if (p.Path.Count == 0)
            {
                if (OnArrive != null) { var f = OnArrive; OnArrive = null; f(); }
                return;
            }
            var goal = p.Path[0];
            var d = Iso.Dist(p.Pos, goal);
            var step = p.Stats.MoveSpeed * dt * (w.Time < p.SlowUntil ? 0.6 : 1) * MoveMul();
            if (step <= 0) return;
            if (d <= step) { p.X = goal.X; p.Y = goal.Y; p.Path.RemoveAt(0); return; }
            double dx = ((goal.X - p.X) / d) * step, dy = ((goal.Y - p.Y) / d) * step;
            if (!w.MoveActor(p, dx, dy, true))
            {
                var last = p.Path.Count > 0 ? p.Path[p.Path.Count - 1] : null;
                p.Path = last != null ? Pathfinding.FindPath(w.Map, p.Pos, last) ?? new List<Vec>() : new List<Vec>();
            }
            p.View.FacingSx = Iso.TileToScreen(dx, dy).X;
        }

        public double AttackRate()
        {
            var p = P;
            var aps = p.Stats.AttacksPerSecond * (1 + (p.RageStacks * RageBonus()) / 100);
            if (Run.PassiveMod("berserker", "berserkSpeed") != null) aps *= 1 + (Run.PassiveParams("berserker")["maxBonus"] * (1 - p.Hp / p.MaxHp)) / 200;
            return aps;
        }

        void StartSwing(PlayerAction act)
        {
            var p = P;
            var aps = AttackRate();
            double total;
            lastAttackAt = w.Time;
            if (act.Kind == "basic") { total = 1 / (aps * Runner.MainSpeed()); p.AttackCd = total; }
            else { total = Math.Max(0.3, 0.85 / aps); Runner.Pay(act.SkillId); Announce(act.SkillId); p.AttackCd = 1 / aps; }
            var anim = w.AttackAnim;
            var impactAt = (double?)World.FXCFG["weaponTiming"]?[anim]?["impactAt"] ?? 0.45;
            var lockDir = act.Target != null && !act.Target.Dead ? SkillRunner.NormDir(p.Pos, act.Target.Pos) : act.Kind == "basic" ? act.Dir : AimDir();
            p.Swing = new Swing { T = 0, Total = total, ImpactAt = total * (act.Kind == "basic" ? impactAt : 0.45), Impacted = false, Action = act, LockDir = lockDir };
            SwingCount++;
            if (lockDir != null) p.View.FacingSx = Iso.TileToScreen(lockDir.X, lockDir.Y).X;
            w.Fx.Windup(p, total * 450);
            var ws = SfxRules.WeaponSounds(Weapons.WeaponTypeOf(Run.Equipment.Weapon), Run.Equipment.Weapon?.BaseId);
            if (Weapons.WeaponTypeOf(Run.Equipment.Weapon) != "firearm" || act.Kind != "basic") w.Fx.Sfx(act.Kind == "basic" ? ws.swing : "swing", delay: Math.Max(0, p.Swing.ImpactAt - 0.08));
        }

        void Announce(string id)
        {
            var p = P; var def = GameData.GetSkill(id);
            w.Fx.Callout(p.X, p.Y, p.View.Height, def.Name + "!", def.Color ?? "#ffffff");
            w.EmitSkillCast(id);
            CastCount++;
            w.Fx.Sfx(SfxRules.SkillSound(id, def.Tag));
        }

        public double RageBonus() => Run.PassiveOn("rage") ? Run.PassiveParams("rage")["attackSpeedPerStack"] : 0;

        void UpdateSwing(double dt)
        {
            var p = P; var sw = p.Swing;
            sw.T += dt;
            if (!sw.Impacted && sw.T >= sw.ImpactAt)
            {
                sw.Impacted = true;
                var act = sw.Action;
                if (act.Kind == "basic")
                {
                    var dir = sw.LockDir ?? (act.Target != null && !act.Target.Dead ? SkillRunner.NormDir(p.Pos, act.Target.Pos) : act.Dir ?? AimDir());
                    Runner.MainAttack(dir, act.Target);
                }
                else
                {
                    var t = act.Target;
                    if (t != null) { var sp = Iso.TileToScreen(t.X - p.X, t.Y - p.Y); var l = JsMath.Hypot(sp.X, sp.Y); if (l == 0) l = 1; w.Fx.AttackLunge(p, sp.X / l, sp.Y / l, 22, 80); }
                    if (t != null && !t.Dead) Runner.CastSingle(act.SkillId, t);
                }
            }
            if (sw.T >= sw.Total) { p.Swing = null; lastAttackAt = w.Time; }
        }

        void Execute(PlayerAction act)
        {
            if (act.Kind != "skill") return;
            var p = P;
            if (Runner.CanCast(act.SkillId) != "ok") return;
            Runner.Pay(act.SkillId);
            p.Path = new List<Vec>(); p.Pending = null;
            Announce(act.SkillId);
            Runner.CastActive(act.SkillId, act.Target, act.Point);
        }

        public Vec LastWalkableOnLine(Vec from, Vec to)
        {
            var d = Iso.Dist(from, to); var steps = (int)Math.Ceiling(d / 0.2);
            var last = new Vec(from.X, from.Y);
            for (int i = 1; i <= steps; i++)
            {
                double x = from.X + ((to.X - from.X) * i) / steps, y = from.Y + ((to.Y - from.Y) * i) / steps;
                if (!w.Map.WalkableR(x, y, P.Radius * 0.8)) break;
                last = new Vec(x, y);
            }
            return last;
        }

        /// <summary>구르기 등 모션 중 들림 높이(px) — 뷰가 읽는다</summary>
        public double Lift;
        void UpdateMotion(double dt)
        {
            var p = P; var mo = p.Motion;
            mo.T += dt;
            var k = Math.Min(1, mo.T / mo.Dur);
            p.X = mo.FromX + (mo.ToX - mo.FromX) * k;
            p.Y = mo.FromY + (mo.ToY - mo.FromY) * k;
            Lift = Math.Sin(k * Math.PI) * mo.Arc;
            mo.OnStep?.Invoke(p.X, p.Y);
            if (k >= 1) { Lift = 0; p.Motion = null; mo.OnEnd?.Invoke(); }
        }
    }
}
