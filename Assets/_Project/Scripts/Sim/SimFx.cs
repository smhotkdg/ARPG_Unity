// view/fx.ts · audio/sfx.ts 호출을 이벤트로 바꾼 것. Sim은 그리지 않고 이벤트만 쌓는다 → Runtime이 매 프레임 꺼내 그린다.
// 좌표는 타일 좌표(tx, ty) + 높이(px). 색은 0xRRGGBB. (web Fx 메서드와 같은 이름·기본값)
using System.Collections.Generic;

namespace Game.Sim
{
    public enum FxKind
    {
        DamageNumber, BumpNumber, FloatingText, HitSpark, DeathBurst, Ring, TelegraphCircle, TelegraphLine, Crack, LightBeam,
        Shake, Slash, Sparks, ScreenFlash, ZoomPunch, Afterimage, Callout, GroundMarker, Dust, Spikes, Streak, Trail, MuzzleFlash,
        ShellCasing, StuckArrow, Beam,
        // ActorView 연출
        Flash, HitReact, FallDown, Corpse, Rubble, Lunge, Windup, ClearTelegraph, Pool, ViewAnim,
        // 소리
        Sfx,
        // 리그 (몸체 동작 재생)
        RigPlay, RigFire, RigPlayRc,
        // u0.15.0 연쇄 연출 (화면만: Sim은 u0.16.0부터 보낸다)
        CascadeHop, Combo,
        // u0.18.1 낙뢰 (화면만: 하늘 번개 + 땅 균열 + 그을음)
        Strike, SkyDrop, Blast,
    }

    public class FxEvent
    {
        public FxKind Kind;
        public double X, Y, H, X2, Y2, R, Ms, A, Scale = 1, Power = 1;
        public uint Color = 0xffffff;
        public string Text, Css;
        public int Count, Key;
        public bool Flag, Flag2;
        public Actor Actor;
        // 소리
        public double Vol = 1, Pitch = 1, Delay;
        public string Bus;
    }

    public class SimFx
    {
        public readonly List<FxEvent> Events = new List<FxEvent>();
        /// <summary>봇·테스트: false면 이벤트를 쌓지 않는다</summary>
        public bool Enabled = true;
        /// <summary>검증용: 소리별 재생 횟수 (web sfxStats)</summary>
        public readonly Dictionary<string, int> SfxStats = new Dictionary<string, int>();
        FxEvent E(FxKind k) { var e = new FxEvent { Kind = k }; if (Enabled) Events.Add(e); return e; }

        public void DamageNumber(double tx, double ty, double h, double amount, bool crit = false, string color = null, bool player = false, bool reaction = false, int key = 0)
        { var e = E(FxKind.DamageNumber); e.X = tx; e.Y = ty; e.H = h; e.A = amount; e.Flag = crit; e.Css = color; e.Flag2 = player; e.Count = reaction ? 1 : 0; e.Key = key; }
        public void BumpNumber(int key, double total, bool crit) { var e = E(FxKind.BumpNumber); e.Key = key; e.A = total; e.Flag = crit; }
        public void FloatingText(double tx, double ty, double h, string text, string color = "#ffffff", double size = 16) { var e = E(FxKind.FloatingText); e.X = tx; e.Y = ty; e.H = h; e.Text = text; e.Css = color; e.Scale = size; }
        public void HitSpark(double tx, double ty, double h, uint color = 0xffffff) { var e = E(FxKind.HitSpark); e.X = tx; e.Y = ty; e.H = h; e.Color = color; }
        public void DeathBurst(double tx, double ty, double h, uint color, int count = 14) { var e = E(FxKind.DeathBurst); e.X = tx; e.Y = ty; e.H = h; e.Color = color; e.Count = count; }
        public void Ring(double tx, double ty, double r, uint color, double ms = 260, bool fill = false) { var e = E(FxKind.Ring); e.X = tx; e.Y = ty; e.R = r; e.Color = color; e.Ms = ms; e.Flag = fill; }
        public void TelegraphCircle(double tx, double ty, double r, double ms, uint color = 0xff3030) { var e = E(FxKind.TelegraphCircle); e.X = tx; e.Y = ty; e.R = r; e.Ms = ms; e.Color = color; }
        public void TelegraphLine(double ax, double ay, double bx, double by, double width, uint color = 0xff3030, double ms = 0, int key = 0) { var e = E(FxKind.TelegraphLine); e.Key = key; e.X = ax; e.Y = ay; e.X2 = bx; e.Y2 = by; e.R = width; e.Color = color; e.Ms = ms; }
        public void Crack(double tx, double ty, uint color = 0xd08a3a) { var e = E(FxKind.Crack); e.X = tx; e.Y = ty; e.Color = color; }
        /// <summary>u0.18.1 낙뢰 연출 (반경 r). 그림 시트가 없으면 화면이 빛기둥으로 대신한다</summary>
        public void Strike(double tx, double ty, double r, uint color) { var e = E(FxKind.Strike); e.X = tx; e.Y = ty; e.R = r; e.Color = color; }
        /// <summary>u0.18.1 하늘에서 떨어지는 것 (유성·혜성·우박·두꺼비 비, 화면만). delay초 뒤 (tx,ty)에 닿는다. kind = 스킬 id</summary>
        public void SkyDrop(double tx, double ty, double r, double delay, string kind) { var e = E(FxKind.SkyDrop); e.X = tx; e.Y = ty; e.R = r; e.Ms = delay * 1000; e.Text = kind; }
        /// <summary>u0.18.1 폭발 (화면만: blast_0~3)</summary>
        public void Blast(double tx, double ty, double r, string element) { var e = E(FxKind.Blast); e.X = tx; e.Y = ty; e.R = r; e.Text = element; }
        public void LightBeam(double tx, double ty, uint color) { var e = E(FxKind.LightBeam); e.X = tx; e.Y = ty; e.Color = color; }
        public void Shake(double intensity = 0.004, double ms = 90) { var e = E(FxKind.Shake); e.A = intensity; e.Ms = ms; }
        public void Slash(double tx, double ty, double h, double angle, uint color = 0xffffff, double scale = 1, double ms = 170, double sweep = 1) { var e = E(FxKind.Slash); e.X = tx; e.Y = ty; e.H = h; e.A = angle; e.Color = color; e.Scale = scale; e.Ms = ms; e.Power = sweep; }
        public void Sparks(double tx, double ty, double h, uint color = 0xffe0a0, int count = 8, double power = 1) { var e = E(FxKind.Sparks); e.X = tx; e.Y = ty; e.H = h; e.Color = color; e.Count = count; e.Power = power; }
        public void ScreenFlash(uint color = 0xffffff, double alpha = 0.15, double ms = 120) { var e = E(FxKind.ScreenFlash); e.Color = color; e.A = alpha; e.Ms = ms; }
        public void ZoomPunch(double amount = 0.03, double ms = 80) { var e = E(FxKind.ZoomPunch); e.A = amount; e.Ms = ms; }
        public void Afterimage(Actor a, uint color = 0x80b0ff, double ms = 260) { var e = E(FxKind.Afterimage); e.Actor = a; if (a != null) { e.X = a.X; e.Y = a.Y; } e.Color = color; e.Ms = ms; }
        /// <summary>월드 외침 글자. combo = 연쇄 반응·상호작용 이름 (u0.19.1 잉크 화면에서는 위 배너에만 보이고 월드에는 띄우지 않는다 — 화면 전용 표시)</summary>
        public void Callout(double tx, double ty, double h, string text, string color = "#ffffff", bool combo = false) { var e = E(FxKind.Callout); e.X = tx; e.Y = ty; e.H = h; e.Text = text; e.Css = color; e.Flag = combo; }
        public void GroundMarker(double tx, double ty, uint color = 0x9fd0ff) { var e = E(FxKind.GroundMarker); e.X = tx; e.Y = ty; e.Color = color; }
        public void Dust(double tx, double ty, int count = 6, double spread = 1, uint color = 0x8a7a66) { var e = E(FxKind.Dust); e.X = tx; e.Y = ty; e.Count = count; e.R = spread; e.Color = color; }
        public void Spikes(double tx, double ty, int count = 3) { var e = E(FxKind.Spikes); e.X = tx; e.Y = ty; e.Count = count; }
        public void Streak(double tx, double ty, double angle, uint color = 0x9fc8ff) { var e = E(FxKind.Streak); e.X = tx; e.Y = ty; e.A = angle; e.Color = color; }
        public void Trail(double tx, double ty, double rot, uint color = 0xfff4d0) { var e = E(FxKind.Trail); e.X = tx; e.Y = ty; e.A = rot; e.Color = color; }
        public void MuzzleFlash(double tx, double ty, double rot, Game.Core.Vec at = null) { var e = E(FxKind.MuzzleFlash); e.X = tx; e.Y = ty; e.A = rot; if (at != null) { e.X2 = at.X; e.Y2 = at.Y; e.Flag = true; } }
        public void ShellCasing(double tx, double ty, double rot, Game.Core.Vec from = null) { var e = E(FxKind.ShellCasing); e.X = tx; e.Y = ty; e.A = rot; if (from != null) { e.X2 = from.X; e.Y2 = from.Y; e.Flag = true; } }
        public void StuckArrow(double tx, double ty, double h, double rot) { var e = E(FxKind.StuckArrow); e.X = tx; e.Y = ty; e.H = h; e.A = rot; }
        public void Beam(double ax, double ay, double bx, double by, uint color = 0xfff0a0, double width = 6, double ms = 220, double height = 30) { var e = E(FxKind.Beam); e.X = ax; e.Y = ay; e.X2 = bx; e.Y2 = by; e.Color = color; e.R = width; e.Ms = ms; e.H = height; }

        /// <summary>u0.15.0 연쇄 한 번: a → b, depth(1~), 원소, 종류(lightning·chain·bounce·split·spread·detonate·tether·echo·pull), order = 같은 프레임 안 순서(연출 지연)</summary>
        public void CascadeHop(double ax, double ay, double bx, double by, double h, int depth, string element, string kind, int order = 0)
        { var e = E(FxKind.CascadeHop); e.X = ax; e.Y = ay; e.X2 = bx; e.Y2 = by; e.H = h; e.Count = depth; e.Text = element; e.Css = kind; e.Key = order; }
        /// <summary>u0.15.0 조합 발동 배너: 이름 · 처음 발견인가 · 색</summary>
        public void Combo(string name, bool first, string color) { var e = E(FxKind.Combo); e.Text = name; e.Flag = first; e.Css = color; }

        // ActorView
        public void Flash(Actor a, double ms = 0) { var e = E(FxKind.Flash); e.Actor = a; e.Ms = ms; }
        public void HitReact(Actor a, double dirX, bool strong) { var e = E(FxKind.HitReact); e.Actor = a; e.A = dirX; e.Flag = strong; }
        public void FallDown(Actor a, double ms) { var e = E(FxKind.FallDown); e.Actor = a; e.Ms = ms; }
        public void AttackLunge(Actor a, double sx, double sy, double px, double ms = 0) { var e = E(FxKind.Lunge); e.Actor = a; e.X = sx; e.Y = sy; e.R = px; e.Ms = ms; }
        /// <summary>몸체 연출 (spin 회전·knockup 띄우기)</summary>
        public void ViewAnim(Actor a, string name, double ms) { var e = E(FxKind.ViewAnim); e.Actor = a; e.Text = name; e.Ms = ms; }
        public void Windup(Actor a, double ms) { var e = E(FxKind.Windup); e.Actor = a; e.Ms = ms; }
        public void ClearTelegraph(int key) { var e = E(FxKind.ClearTelegraph); e.Key = key; }
        public void Pool(double tx, double ty, double r, double ms, uint color) { var e = E(FxKind.Pool); e.X = tx; e.Y = ty; e.R = r; e.Ms = ms; e.Color = color; }
        /// <summary>처치 시체 연출: over면 (X2,Y2)까지 날아가고 wall이면 벽 충돌</summary>
        public void Corpse(Monster m, bool over, double tx, double ty, double ms, bool wall, uint debris) { var e = E(FxKind.Corpse); e.Actor = m; e.X = m.X; e.Y = m.Y; e.Flag = over; e.X2 = tx; e.Y2 = ty; e.Ms = ms; e.Flag2 = wall; e.Color = debris; }
        public void Rubble(Monster m) { var e = E(FxKind.Rubble); e.Actor = m; e.X = m.X; e.Y = m.Y; e.Text = m.Breakable?.Type; }

        // 소리
        public void Sfx(string name, double vol = 1, double pitch = 1, string bus = null, double delay = 0)
        {
            SfxStats[name] = (SfxStats.TryGetValue(name, out var n) ? n : 0) + 1;
            var e = E(FxKind.Sfx); e.Text = name; e.Vol = vol; e.Pitch = pitch; e.Bus = bus; e.Delay = delay;
        }
        /// <summary>타격 = 충격음 + 재질음 (+ 치명타 고음) — sfx.ts playHit</summary>
        public void PlayHit(string impact, string material, bool crit = false, bool big = false)
        {
            var v = big ? 1.35 : 1;
            Sfx(impact, v, big ? 0.85 : 1);
            if (material != null) Sfx("mat_" + material, 0.8 * v);
            if (crit) Sfx("crit");
        }
        public void RigPlay(string anim, double? dur = null) { var e = E(FxKind.RigPlay); e.Text = anim; e.Ms = dur ?? -1; }
        public void RigFire() { E(FxKind.RigFire); }
        public void RigPlayRc(string kind) { var e = E(FxKind.RigPlayRc); e.Text = kind; }
    }
}
