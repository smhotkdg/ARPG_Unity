// view/HandRig.ts 이식 — 손 분리형 플레이어 리그: 팔 없는 칩 몸체(대기·달리기 5방향 + 반전 3) + 떠 있는 주먹 2개 + 무기 32방향 회전본.
// 자세·동작은 Core/HandAnims(data/handAnims.json + Overrides)에서. 그리는 순서는 ActorView.Root의 SortingGroup 안에서 sortingOrder로.
// 좌우 반전: 몸 = SpriteRenderer.flipX 하나만, 무기 = 회전본 프레임 거울(왼쪽 위 피벗 + x배율 −1)로 하나만.
// u0.14.0 카툰(ArtLib.IsCartoon): 몸통 5방향 × 3프레임(대기·걸음 A·B) 그림이 있으면 그것, 손은 4자세(handAnims rig.cartoonHands),
//   무기는 카툰 한 장을 쥐는 점 피벗으로 회전(왼쪽을 보면 y배율 −S 하나만 — flipX와 섞지 않는다). 튀기·늘어나기·찌그러짐은 코드(HandRigFeel).
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Pose = Game.Core.Pose;

namespace Game.Runtime
{
    public class RigState
    {
        public bool Dead, Rolling, Moving;
        public double? RollProgress;
        public string AttackAnim; public double AttackProgress, AttackTotal = 0.4; public double? AttackImpact;
        public Vec Face, Aim;
        public bool? Aiming;
        public string RcKind; public double RcStage;
        /// <summary>u0.16.2 이번 프레임 이동(화면 px) · 기절 · 체력 비율 (카툰 몸통 걷기·머플러·표정)</summary>
        public double MoveX, MoveY, HpFrac = 1; public bool Stunned;
    }

    public class HandRigView
    {
        class Playing { public string Name; public AnimDef Def; public List<double> Durs; public double T; public Pose Start; public bool Driven; }
        class WDef { public Vec Grip, Tip, Support; public bool TwoHanded; public string AttackAnim; public double W, H; }
        static HashSet<string> DRAWN = new HashSet<string> { "s", "se", "e", "ne", "n" };

        public string WeaponId, OffId;
        public Action OnTurn, OnStep;
        public Action<string, Vec> OnImpact;
        public readonly Dictionary<string, int> Counters = new Dictionary<string, int> { ["frames"] = 0, ["weaponSwaps"] = 0, ["turns"] = 0, ["shots"] = 0, ["layerSwaps"] = 0, ["flips"] = 0 };
        readonly ActorView v;
        readonly SpriteRenderer mainHand, offHand, weaponImg, offImg, glowImg;
        readonly LineRenderer trailA, trailB;
        readonly List<(Vector3 p, double t)> trail = new List<(Vector3, double)>();
        double clock;
        public string Dir8 = "se"; double sinceTurn = 99;
        string draw = "se"; bool flip;
        double aimDeg = 30; bool front = true, mirrored;
        Pose cur; Playing playing; (Playing p, double t)? prevPlay;
        public string Mode = "idle";
        int bodyFrame; double bodyT; int lastStep = -1; string lastBodyAnim = "idle";
        bool dropped, tinted, offTinted; double recoil, carryK;
        public bool DebugBodyOnly;
        Vector2? lastTipLocal; bool weaponVisible; int lastPhase = -1;
        readonly JObject R = (JObject)HandAnims.HAND["rig"];
        readonly JObject meta;

        static HandRigFeel F => Tune.Rig;
        readonly TrailParts trailParts;
        readonly CartoonBodyAnim cBody = new CartoonBodyAnim();
        readonly CartoonOverlay overlay;
        /// <summary>u0.16.2 지금 카툰 몸통 프레임 키 (세트가 없으면 null)</summary>
        public string CartoonKey { get; private set; }
        public CartoonOverlay Overlay => overlay;
        /// <summary>표정 이벤트 (hit·levelUp·crit·pickup)</summary>
        public void FaceEvent(string ev) => overlay?.Rules.Trigger(ev, clock);
        string shadowKey;
        readonly Transform fxParent;

        /// <summary>플레이어 프리팹의 손 리그(HandRigParts)에 붙인다. 궤적은 fxParent 아래 Fx_WeaponTrail 프리팹</summary>
        public HandRigView(ActorView view, HandRigParts parts, Transform fxParent)
        {
            v = view; this.fxParent = fxParent;
            ArtLib.LoadChibi(); meta = ArtLib.ChibiMeta;
            Game.Art.Textures.EnsureFist((int)(double)R["handSize"], (string)R["outline"], (string)R["skin"], (string)R["skinShade"]);
            weaponImg = parts.Weapon; offImg = parts.Offhand; offHand = parts.OffHand; mainHand = parts.MainHand; glowImg = parts.Glow;
            foreach (var sr in new[] { weaponImg, offImg, offHand, mainHand, glowImg }) if (ActorView.FlashMat && sr.sharedMaterial != ActorView.FlashMat) sr.sharedMaterial = ActorView.FlashMat;
            if (offHand.sprite == null) offHand.sprite = ArtLib.Code("hand_fist");
            if (mainHand.sprite == null) mainHand.sprite = ArtLib.Code("hand_fist");
            if (glowImg.sprite == null) glowImg.sprite = ArtLib.Code("glow");
            glowImg.enabled = false; weaponImg.enabled = false; offImg.enabled = false;
            v.Extras.AddRange(new[] { weaponImg, offImg, offHand, mainHand });
            trailParts = WorldConfig.I.Prefabs.Spawn("Fx_WeaponTrail", fxParent, "trail").GetComponent<TrailParts>();
            trailA = trailParts.Outer; trailB = trailParts.Core; trailA.positionCount = 0; trailB.positionCount = 0; trailMat0 = trailA.sharedMaterial; trailTex0 = trailA.textureMode;
            cur = HandAnims.RestPose("none", null);
            overlay = new CartoonOverlay(v, parts.Face, parts.FaceMask, parts.Scarf);
            if (parts.Face) v.Extras.Add(parts.Face);
            if (parts.FaceMask) v.Extras.Add(parts.FaceMask);
            cBody.OnStep = () => OnStep?.Invoke();
        }

        // ---------------- 장비 ----------------
        static string Str(JToken t) => t != null && t.Type == JTokenType.String ? (string)t : null;
        string baseId, wType, uniqueId; ArtLib.CartoonWeaponArt cw;
        // u0.17.0 무기 형태: 손 수 · 계열 공격 과장 · 길이 배율 · 바꿀 때 '뿅'
        string form, popFor; int? hands; string style = WeaponStyle.Swing; double lenMul = 1, popT, slamSq, holdAng, holdT; bool impactSeen;
        public string Style => style;
        public void SetEquipment(string weaponBase, string weaponType, string offBase, string unique = null)
        {
            baseId = weaponBase; wType = weaponType; uniqueId = unique; cw = null; cwFor = null;
            var A = ArtLib.Anchors;
            string w = null;
            if (weaponBase != null && Str(A["byBase"]?[weaponBase]) is string b) w = b;
            else if (weaponType != null && Str(A["weaponTypes"]?[weaponType]) is string t) w = t;
            var o = offBase != null ? Str(A["offhands"]?[offBase]) : null;
            if (w != WeaponId || weaponBase != popFor) { Counters["weaponSwaps"]++; if (popFor != null || WeaponId != null) popT = F.SwapPopSec; }
            popFor = weaponBase;
            var bd = weaponBase != null ? GameData.BASES.Find(x => x.Id == weaponBase) : null;
            form = bd?.Form; hands = bd?.Hands; style = WeaponStyle.Of(bd, weaponType);
            lenMul = 1;
            if (bd?.CartoonLength is double cl && weaponBase != null && Str(A["byBase"]?[weaponBase]) == null)
            {
                // 형태 바탕은 계열 기본 도트 그림 길이를 같이 쓰므로 cartoonLength 비율로 늘린다 (기준 = typeKeys 바탕)
                var rk = Str(ArtLib.Anchors["cartoon"]?["typeKeys"]?[weaponType ?? ""]); var rb = rk != null ? GameData.BASES.Find(x => x.Id == rk) : null;
                if (rb?.CartoonLength is double rl && rl > 0) lenMul = cl / rl;
            }
            WeaponId = w != null && ArtLib.Weapon32(w) != null ? w : null;
            OffId = o != null && ArtLib.Flat(o) != null ? o : null;
            if (OffId != null) offImg.sprite = ArtLib.Flat(OffId);
            wdefCache = null;
        }
        WDef wdefCache; string wdefFor;
        WDef Wd
        {
            get
            {
                if (WeaponId == null) return null;
                if (wdefCache != null && wdefFor == WeaponId) return wdefCache;
                var j = ArtLib.Anchors["weapons"]?[WeaponId]; if (j == null) return null;
                Vec P(JToken t) => t == null ? null : new Vec((double)t["x"], (double)t["y"]);
                wdefCache = new WDef { Grip = P(j["grip"]), Tip = P(j["tip"]), Support = P(j["supportGrip"]) ?? P(j["foreGrip"]), TwoHanded = hands.HasValue ? hands.Value == 2 : (bool?)j["twoHanded"] ?? false, AttackAnim = Str(j["attackAnim"]), W = (double)j["size"][0], H = (double)j["size"][1] };
                wdefFor = WeaponId; return wdefCache;
            }
        }
        string cwFor;
        /// <summary>카툰 무기 그림 (없으면 null → 도트 회전본)</summary>
        ArtLib.CartoonWeaponArt CW
        {
            get
            {
                if (!ArtLib.IsCartoon || Wd == null) return null;
                var k = WeaponId + baseId + uniqueId;
                if (cwFor != k) { cw = ArtLib.CartoonWeapon(baseId, wType, uniqueId, Math.Max(4, (Wd.Tip.X - Wd.Grip.X) * lenMul)); cwFor = k; }
                return cw;
            }
        }
        // ---------------- 카툰 몸 (용수철 찌그러짐) ----------------
        double cSq, cSqV, cStepT; bool wasMoving; string lastAttack;
        /// <summary>피격: 찌그러짐 (흰 번쩍임은 ActorView.Flash)</summary>
        public void CartoonHit() { if (ArtLib.IsCartoon) cSq = -F.CartoonStopSquash * 1.4; }
        void CartoonTick(double dt, RigState s)
        {
            if (!ArtLib.IsCartoon) { cSq = cSqV = 0; return; }
            var moving = s.Moving && !s.Dead && !s.Rolling;
            if (wasMoving && !moving) cSq = -F.CartoonStopSquash;
            if (s.AttackAnim != null && s.AttackAnim != lastAttack) cSq = F.CartoonAttackStretch;
            wasMoving = moving; lastAttack = s.AttackAnim;
            var acc = -F.CartoonSpring * cSq - F.CartoonDamping * cSqV;
            cSqV += acc * dt; cSq += cSqV * dt;
            if (moving) cStepT += dt; else cStepT = 0;
        }
        string HandPose(bool main, bool weapon, bool support)
        {
            var map = R["cartoonHands"]?[main ? "main" : "off"];
            if (map == null) return null;
            if (main && weapon && map["weapon"] != null && (Mode == "idle" || Mode == "run" || map[Mode] == null)) return (string)map["weapon"];
            if (!main && support && map["support"] != null) return (string)map["support"];
            return (string)(map[Mode] ?? map["default"]);
        }
        public string AttackAnim => Wd?.AttackAnim ?? "slash";
        string GripCls { get { var d = Wd; return HandAnims.GripClass(d != null, d?.TwoHanded ?? false, d?.AttackAnim); } }
        bool TwoHandGrip { get { var c = GripCls; return (c == "two" || c == "rifle") && Wd != null; } }
        Pose Rest() => HandAnims.RestPose(GripCls, OffId == "shield" || OffId == "lantern" ? OffId : null);

        // ---------------- 재생 ----------------
        static AnimDef AnimDef(string name) => HandAnims.HAND["anims"]?[name] == null ? null : HandAnims.Anim(name);
        void Start(string name, List<double> durs = null, bool driven = false)
        {
            var def = AnimDef(name); if (def == null) return;
            var st = cur.Copy(); st["hide"] = 0; st["flash"] = 0; st["offFlash"] = 0;
            playing = new Playing { Name = name, Def = def, Durs = durs ?? def.Phases.Select(p => p.Dur).ToList(), T = 0, Start = st, Driven = driven };
        }
        public void Play(string anim, double? dur = null)
        {
            if (playing?.Name == "death") return;
            var name = HandAnims.AnimFor(anim, Wd?.TwoHanded ?? false);
            var def = AnimDef(name); if (def == null) return;
            Start(name, HandAnims.ScaledSchedule(def, dur.HasValue && dur.Value > 0 && name != "cast" && name != "hit" ? dur : null));
        }
        public void PlayRc(string kind) => Start(kind);
        public void Fire() { Counters["shots"]++; recoil = 1; }

        double lastU = -1;
        /// <summary>u0.17.0 계열별 과장. 반환 = (길이 방향 배율, 두께 배율). wAng·손 위치를 바꾼다</summary>
        (double len, double thick) Exaggerate(RigState s, ref double wAng, ref double mx, ref double my)
        {
            double len = 1, thick = 1;
            if (!F.Exaggerate) return (len, thick);
            if (slamSq > 0) thick = 1 - (1 - F.SlamWeaponSquash) * slamSq;
            var sgn = mirrored ? -1 : 1; var a = wAng * Math.PI / 180;
            if (style == WeaponStyle.Gun && recoil > 0)
            {
                wAng -= recoil * F.RecoilDeg * (F.GunKickMul - 1) * sgn;
                if (TwoHandGrip) { mx -= Math.Cos(a) * F.GunBodyPushPx * recoil; my -= Math.Sin(a) * F.GunBodyPushPx * recoil; }
            }
            if (s.AttackAnim == null) { impactSeen = false; lastU = -1; return (len, thick); }
            var u = s.AttackProgress; var ui = (s.AttackImpact ?? s.AttackTotal * 0.45) / Math.Max(1e-6, s.AttackTotal);
            if (u + 0.15 < lastU) impactSeen = false;   // 새 공격
            lastU = u;
            var hit = u >= ui && !impactSeen; if (hit) impactSeen = true;
            if (style == WeaponStyle.Swing)
            {
                var aimBase = HandAnims.PoseAngle(aimDeg, 0, mirrored);
                wAng = aimBase + HandAnims.NormDeg(wAng - aimBase) * F.SwingArcMul;
                len *= 1 + (F.SwingSmear - 1) * (1 - Math.Min(1, Math.Abs(u - ui) / 0.12));
                if (hit) { holdT = F.SwingHoldSec; holdAng = wAng; }
                if (holdT > 0) wAng = holdAng;
            }
            else if (style == WeaponStyle.Slam)
            {
                if (u < ui) wAng -= F.SlamLiftDeg * Math.Sin(Math.PI * u / Math.Max(0.01, ui)) * sgn;
                if (hit)
                {
                    slamSq = 1; cSq = -F.SlamBodySquash;
                    if (playing?.Name != "heavy" && playing?.Name != "dig") OnImpact?.Invoke("slam", TipWorld());   // 잉크 먼지 (heavy는 원래 낸다)
                }
            }
            else if (style == WeaponStyle.Thrust)
            {
                if (u < ui) { var k = Math.Sin(Math.PI * 0.5 * u / Math.Max(0.01, ui)); mx -= Math.Cos(a) * F.ThrustPullPx * k; my -= Math.Sin(a) * F.ThrustPullPx * k; }
                else len *= 1 + (F.ThrustStretch - 1) * (1 - Math.Min(1, (u - ui) / Math.Max(0.05, 1 - ui)));
            }
            return (len, thick);
        }

        static bool Has(Vec q) => q != null && (Math.Abs(q.X) > 0.01 || Math.Abs(q.Y) > 0.01);
        double Rd(string k) => (double)R[k];

        // ---------------- 매 프레임 ----------------
        public void Update(double dt, RigState s)
        {
            clock += dt; sinceTurn += dt;
            recoil = Math.Max(0, recoil - dt / F.RecoilSec);
            popT = Math.Max(0, popT - dt); slamSq = Math.Max(0, slamSq - dt * 6); holdT = Math.Max(0, holdT - dt);
            var look = Has(s.Aim) ? s.Aim : Has(s.Face) ? s.Face : null;
            if (look != null && !s.Dead)
            {
                aimDeg = Facing.ScreenAngle(look.X, look.Y);
                var nd = Facing.PickDir(Facing.TileAngle(look.X, look.Y), Dir8, sinceTurn);
                if (nd != Dir8) { Dir8 = nd; sinceTurn = 0; Counters["turns"]++; if (!s.Rolling && (bool?)Facing.RIG["dust"]?["turn"] == true) OnTurn?.Invoke(); }
            }
            var nf = HandAnims.HandsInFront(aimDeg, front); if (nf != front) { front = nf; Counters["layerSwaps"]++; }
            var nm = HandAnims.WeaponFlipped(aimDeg, mirrored); if (nm != mirrored) { mirrored = nm; Counters["flips"]++; }
            var r = Facing.ResolveDir(Dir8, DRAWN); draw = r.Draw; flip = r.Flip;

            var rest = Rest();
            Pose target = null;
            if (s.Dead)
            {
                if (playing?.Name != "death") { Start("death"); DropWeapon(); }
                Mode = "death";
            }
            else
            {
                if (dropped) dropped = false;
                if (playing?.Name == "death") playing = null;
                if (s.Rolling)
                {
                    if (playing?.Name != "roll") Start("roll", null, true);
                    if (playing != null)
                    {
                        var tot = playing.Def.Phases.Sum(p => p.Dur);
                        playing.T = (s.RollProgress ?? Math.Min(1, playing.T / tot + dt / tot)) * tot;
                    }
                    Mode = "roll";
                }
                else if (s.AttackAnim != null)
                {
                    var name = HandAnims.AnimFor(s.AttackAnim, Wd?.TwoHanded ?? false);
                    double total = s.AttackTotal, impact = s.AttackImpact ?? total * 0.45;
                    if (playing == null || playing.Name != name || !playing.Driven || s.AttackProgress * total + 1e-4 < playing.T)
                    { var def = AnimDef(name); if (def != null) Start(name, HandAnims.AttackSchedule(def, total, impact), true); }
                    if (playing != null) playing.T = s.AttackProgress * total;
                    Mode = name;
                }
                else if (playing != null && playing.Driven) playing = null;
                if (s.AttackAnim == null && !s.Rolling && s.RcKind == "dig") { if (playing?.Name != "dig") Start("dig"); Mode = "dig"; }
                else if (playing?.Name == "dig" && s.RcKind != "dig") playing = null;
                var hold = s.RcKind != null ? HandAnims.HAND["holds"]?[s.RcKind] : null;
                if (s.AttackAnim == null && !s.Rolling && hold != null && hold.Type == JTokenType.Object && playing?.Name != "parry")
                { target = HandAnims.WithPose(rest, HandAnims.PartOf(hold["pose"])); Mode = s.RcKind; }
            }
            var trailPoses = new List<Pose>();
            if (playing != null)
            {
                var p = playing;
                var t0 = prevPlay.HasValue && prevPlay.Value.p == p ? prevPlay.Value.t : p.T;
                if (!p.Driven) p.T += dt;
                var N = Math.Max(1, F.TrailSamples);
                for (int k = 1; k <= N; k++) { var sm = HandAnims.SampleAnim(p.Def, p.Durs, t0 + (p.T - t0) * k / N, p.Start, rest); if (sm.Trail) trailPoses.Add(sm.Pose); }
                prevPlay = (p, p.T);
                var smp = HandAnims.SampleAnim(p.Def, p.Durs, p.T, p.Start, rest);
                var si = p.Def.Phases.FindIndex(ph => ph.Strike == true);
                if ((p.Name == "heavy" || p.Name == "dig") && si >= 0 && lastPhase == si && smp.Phase != si) OnImpact?.Invoke(p.Name, TipWorld());
                lastPhase = smp.Phase;
                if (smp.Done && p.Name != "death") { playing = null; cur = smp.Pose; }
                else { cur = smp.Pose; if (s.AttackAnim == null && !s.Rolling && !s.Dead) Mode = p.Name; }
            }
            if (playing == null)
            {
                var t = target ?? rest;
                if (target == null) Mode = s.Moving ? "run" : "idle";
                cur = HandAnims.LerpPose(cur, t, 1 - Math.Exp(-Rd("smooth") * dt));
            }
            UpdateBody(dt, s);
            CartoonTick(dt, s);
            Apply(s, trailPoses, dt);
        }

        void UpdateBody(double dt, RigState s)
        {
            var anim = s.Moving && !s.Dead && !s.Rolling ? "run" : "idle";
            if (anim != lastBodyAnim) { bodyT = 0; lastBodyAnim = anim; }
            bodyT += dt;
            var n = (int)meta["anims"][anim]; var fps = anim == "run" ? (double)R["run"]["fps"] : (double)R["idle"]["fps"];
            bodyFrame = (int)Math.Floor(bodyT * fps) % n;
            if (anim == "run" && bodyFrame != lastStep && R["run"]["stepFrames"].Any(x => (int)x == bodyFrame) && CartoonBody.Current == null) OnStep?.Invoke();
            lastStep = anim == "run" ? bodyFrame : -1;
        }

        double S => v.BaseScale;
        // 화면 px(루트 기준, y 아래 +) → 로컬 유닛
        static Vector3 L(double x, double y) => Coords.Screen(x, y);

        double rigSx = 1, rigSy = 1, rigAng;
        public double BodySx => rigSx; public double BodySy => rigSy; public double BodyAngle => rigAng;

        string keyAnim, keyDraw; int keyFrame = -1; Sprite keySprite;
        void Apply(RigState s, List<Pose> trailPoses, double dt)
        {
            var b = v.Body; var P = cur;
            Counters["frames"]++;
            if (keyAnim != lastBodyAnim || keyDraw != draw || keyFrame != bodyFrame)   // u0.13.0 바뀔 때만 키 글자를 만든다
            { keyAnim = lastBodyAnim; keyDraw = draw; keyFrame = bodyFrame; keySprite = ArtLib.Chibi($"{lastBodyAnim}_{draw}_{bodyFrame}"); }
            var sp = keySprite;
            var cset = ArtLib.IsCartoon ? CartoonBody.Current : null;
            CartoonBody.Anchors can = null; CartoonKey = null;
            if (cset != null)
            {
                // u0.16.2 카툰 몸통 한 벌: 프레임 수 자동, 걷기 = 거리, 공격 = attack 클립, 기준점 = 프레임마다
                var impact = s.AttackImpact.HasValue ? s.AttackImpact.Value / Math.Max(1e-6, s.AttackTotal) : 0.45;
                var key = cBody.Pick(cset, draw, dt, s.Moving && !s.Rolling, Math.Sqrt(s.MoveX * s.MoveX + s.MoveY * s.MoveY), s.AttackAnim != null, s.AttackProgress, impact, s.Dead);
                var cs = CartoonBody.Sprite(key);
                if (cs == null) { key = CartoonBody.RestKey(draw); cs = CartoonBody.Sprite(key); }
                if (cs != null) { sp = cs; CartoonKey = key; can = CartoonBody.Anchor(key); }
            }
            else if (ArtLib.IsCartoon)
            {
                // 옛 카툰 몸통 (body_index.json 없음): 대기 0 · 걸음 A 1 · 걸음 B 2 (그림이 없으면 칩 몸체를 부드럽게 키운 것)
                var cf = lastBodyAnim == "run" ? 1 + (int)(cStepT / Math.Max(0.02, F.CartoonStepSec)) % 2 : 0;
                var cb = ArtLib.CartoonBody(draw, cf); if (cb != null) sp = cb;
            }
            if (can != null && CartoonKey != shadowKey)
            {
                // 그림자 폭 = 몸 가슴 폭 ÷ 도트 칩 폭
                shadowKey = CartoonKey; var dotW = (double?)meta["width"]?[draw] ?? 23;
                v.ShadowWidth(Math.Max(0.85, Math.Min(1.25, (can.SideR - can.SideL) / dotW)));
            }
            else if (can == null && shadowKey != null) { shadowKey = null; v.ShadowWidth(1); }
            if (sp != null) b.sprite = sp;
            b.flipX = flip;
            var foot = meta["foot"]; double footX = (double)foot[0], footY = (double)foot[1];
            var chestJ = meta["chest"]?[draw]; double chX = chestJ != null ? (double)chestJ["x"] : F.ChestDefault.x, chY = chestJ != null ? (double)chestJ["y"] : F.ChestDefault.y;
            var aimR = aimDeg * Math.PI / 180;
            double ux = Math.Cos(aimR), uy = Math.Sin(aimR) * Rd("ySquash");
            var side = Math.Cos(aimR) < 0 ? -1 : 1;
            var run = lastBodyAnim == "run";
            var bounce = run ? -(bodyFrame % 2 == 1 ? (double)R["run"]["bouncePx"] : 0) : 0;
            double cStep = 0;
            if (ArtLib.IsCartoon && run) { cStep = Math.Abs(Math.Sin(cStepT / Math.Max(0.02, F.CartoonStepSec) * Math.PI)); bounce = -cStep * F.CartoonBouncePx; }
            double bx = JsMath.Round(ux * P["push"]), by = JsMath.Round(uy * P["push"] + bounce);
            var prevOff = v.RigOffset;
            v.RigOffset = new Vector2((float)(bx * S), (float)(by * S));
            var sq = P["sq"];
            rigSx = 1 + (1 - sq) * 0.6; rigSy = sq; rigAng = P["lean"] * side + P["spin"] * side;
            if (ArtLib.IsCartoon) { var k = cSq + cStep * F.CartoonStepStretch; rigSy *= 1 + k; rigSx *= 1 - k * 0.5; }
            if (P["flash"] > 0.5) { v.TintFill(b, true); tinted = true; }
            else if (P["dark"] > 0.02) { var c = (float)Math.Round(255 * (1 - P["dark"])) / 255f; v.TintFill(b, false); v.SetBodyRgb(new Color(c, c, Mathf.Round(c * 255 * 0.95f) / 255f)); tinted = true; }
            else if (tinted) { v.TintFill(b, false); v.SetBodyRgb(Color.white); tinted = false; }
            // 몸 위치(px): ActorView 돌진·띄우기 + 리그 밀림 (이번 프레임 값)
            var bodyPx = v.BodyLocalPx;
            double bodyX = bodyPx.x - prevOff.x + v.RigOffset.x, bodyY = bodyPx.y - prevOff.y + v.RigOffset.y;
            // 가슴: 도트 = 칩 메타 chest, 카툰 세트 = 몸 기준점 chest (meta.chest는 도트 스타일에서만)
            double chOffX = chX - footX, chOffY = chY - footY;
            if (can != null) { chOffX = 0; chOffY = can.ChestY; }
            var cx = JsMath.Round(bodyX / S) + chOffX * (flip ? -1 : 1);
            var cy = JsMath.Round(bodyY / S) + JsMath.Round(chOffY * sq);
            var hide = P["hide"] > 0.5 || dropped || DebugBodyOnly;
            var t = clock;
            var mainP = HandAnims.HandPos(aimDeg, P["ma"], P["mr"], P["mz"], mirrored);
            var offP = HandAnims.HandPos(aimDeg, P["oa"], P["or"], P["oz"], mirrored);
            if (can != null)
            {
                // HandAnims 키프레임은 도트 px → 도트/카툰 몸 키 비율로 환산
                var dr = CartoonBody.DotRatio; mainP = new Vec(mainP.X * dr, mainP.Y * dr); offP = new Vec(offP.X * dr, offP.Y * dr);
            }
            var idleMode = Mode == "idle" || Mode == "run";
            if (idleMode && !run) { var k = JsMath.Round(Math.Sin(t * Math.PI * 2 * (double)R["idle"]["breathHz"]) * (double)R["idle"]["handPx"]); mainP = new Vec(mainP.X, mainP.Y + k); offP = new Vec(offP.X, offP.Y + k); }
            if (idleMode && run)
            {
                var ph = bodyFrame / (double)(int)meta["anims"]["run"] * Math.PI * 2;
                var sw = Math.Sin(ph) * (double)R["run"]["swingPx"];
                mainP = new Vec(mainP.X + ux * sw, mainP.Y + uy * sw); offP = new Vec(offP.X - ux * sw, offP.Y - uy * sw);
            }
            double shakeX = 0, shakeY = 0;
            if (s.RcKind == "charge") { var a = (double)R["chargeShakePx"][(int)Math.Max(0, Math.Min(3, s.RcStage))]; shakeX = (UnityEngine.Random.value * 2 - 1) * a; shakeY = (UnityEngine.Random.value * 2 - 1) * a; }
            var mx = JsMath.Round(cx + mainP.X + shakeX); var my = JsMath.Round(cy + mainP.Y + shakeY);
            var wd = Wd; var wm = WeaponId != null ? ArtLib.Weapons32[WeaponId] : null;
            var wAng = HandAnims.PoseAngle(aimDeg, P["w"], mirrored) - recoil * F.RecoilDeg * (mirrored ? -1 : 1);
            if (idleMode && !run) wAng += Math.Sin(t * Math.PI * 2 * (double)R["idle"]["breathHz"] + 1) * (double)R["idle"]["tipDeg"];
            var carryT = idleMode && playing == null && s.Aiming == false && !s.Dead ? 1 : 0;
            var csm = (double?)R["carry"]?["smooth"] ?? F.CarrySmooth;
            carryK = carryT > carryK ? carryK + (carryT - carryK) * (1 - Math.Exp(-csm * dt)) : carryT;
            var ca = HandAnims.CarryAngle(GripCls, mirrored, form);
            if (ca.HasValue && carryK > 0.001) wAng = HandAnims.LerpDeg(wAng, ca.Value, carryK);
            var cwa = CW;
            var showW = wd != null && (wm != null || cwa != null) && !hide;
            weaponVisible = showW; weaponImg.enabled = showW;
            Vec supportLocal = null;
            if (showW && cwa != null)
            {
                // 카툰 무기: 한 장, 피벗 = 쥐는 점, 손 위치에 두고 각도만 돌린다. 왼쪽을 보면 y배율 −S (위아래 뒤집기) 하나만
                weaponImg.sprite = cwa.Sprite; weaponImg.flipX = false;
                weaponImg.transform.localPosition = L(mx * S, my * S);
                weaponImg.transform.localRotation = ActorView.Rot(wAng);
                // u0.17.0 계열별 과장 (휘두르기 호·스미어·멈춤 / 내려찍기 / 찌르기 / 총 반동) + 바꿀 때 '뿅'
                var ex = Exaggerate(s, ref wAng, ref mx, ref my);
                weaponImg.transform.localPosition = L(mx * S, my * S);
                weaponImg.transform.localRotation = ActorView.Rot(wAng);
                var pop = popT > 0 && F.SwapPopSec > 0 ? 1 + (F.SwapPopScale - 1) * Math.Sin(Math.PI * (1 - popT / F.SwapPopSec)) : 1;
                weaponImg.transform.localScale = new Vector3((float)(S * ex.len * pop), (float)((mirrored ? -S : S) * ex.thick * pop), 1);
                var wc = cwa.Tint; wc.a = weaponImg.color.a; weaponImg.color = wc;
                var a = wAng * Math.PI / 180; double len = (wd.Tip.X - wd.Grip.X) * lenMul * ex.len;
                var tip = new Vec(mx + Math.Cos(a) * len, my + Math.Sin(a) * len);
                lastTipLocal = new Vector2((float)(tip.X * S), (float)(tip.Y * S));
                if (TwoHandGrip && cwa.Support.HasValue)
                {
                    var ls = (cwa.Support.Value.x - cwa.Grip.x) / Math.Max(0.01, cwa.Tip.x - cwa.Grip.x) * len;
                    supportLocal = new Vec(mx + Math.Cos(a) * ls, my + Math.Sin(a) * ls);
                }
                else if (TwoHandGrip && wd.Support != null) { var ls = wd.Support.X - wd.Grip.X; supportLocal = new Vec(mx + Math.Cos(a) * ls, my + Math.Sin(a) * ls); }
                var gl = P["glow"] > 0.05; glowImg.enabled = gl;
                if (gl)
                {
                    glowImg.transform.localPosition = L(tip.X * S, tip.Y * S);
                    var c = F.GlowColor; c.a = (float)(Math.Min(1, P["glow"]) * (F.GlowAlpha + F.GlowAlphaPerStage * s.RcStage)); glowImg.color = c;
                    glowImg.transform.localScale = Vector3.one * (float)(F.GlowScale + F.GlowScalePerStage * s.RcStage);
                }
            }
            else if (showW)
            {
                weaponImg.transform.localRotation = Quaternion.identity;
                int cell = (int)wm["cell"], dirs = (int)wm["dirs"];
                var f = HandAnims.WeaponFrame(wAng, mirrored, dirs);
                var g = HandAnims.RotPoint(wd.W, wd.H, cell, dirs, f.Frame, wd.Grip);
                var gx = f.FlipX ? cell - g.X : g.X;
                weaponImg.sprite = ArtLib.Weapon32(WeaponId)[f.Frame];
                // 표시되는 그림의 왼쪽 위 = (mx − gx, my − gy)·S. 거울이면 피벗(왼쪽 위)을 칸 폭만큼 오른쪽에 두고 x배율 −S
                var left = (mx - gx) * S; var top = (my - g.Y) * S;
                weaponImg.transform.localPosition = L(f.FlipX ? left + cell * S : left, top);
                weaponImg.transform.localScale = new Vector3((float)(f.FlipX ? -S : S), (float)S, 1);
                weaponImg.flipX = false;
                Vec Pt(Vec q) { var rr = HandAnims.RotPoint(wd.W, wd.H, cell, dirs, f.Frame, q); var rx = f.FlipX ? cell - rr.X : rr.X; return new Vec(mx + (rx - gx), my + (rr.Y - g.Y)); }
                var tip = Pt(wd.Tip);
                lastTipLocal = new Vector2((float)(tip.X * S), (float)(tip.Y * S));
                if (TwoHandGrip && wd.Support != null) supportLocal = Pt(wd.Support);
                var gl = P["glow"] > 0.05; glowImg.enabled = gl;
                if (gl)
                {
                    glowImg.transform.localPosition = L(tip.X * S, tip.Y * S);
                    var c = F.GlowColor; c.a = (float)(Math.Min(1, P["glow"]) * (F.GlowAlpha + F.GlowAlphaPerStage * s.RcStage)); glowImg.color = c;
                    glowImg.transform.localScale = Vector3.one * (float)(F.GlowScale + F.GlowScalePerStage * s.RcStage);
                }
            }
            else { lastTipLocal = null; glowImg.enabled = false; }
            var useSup = supportLocal != null && Mode != "block" && Mode != "light";
            var ox = useSup ? JsMath.Round(supportLocal.X) : JsMath.Round(cx + offP.X + shakeX * 0.5);
            var oy = useSup ? JsMath.Round(supportLocal.Y) : JsMath.Round(cy + offP.Y + shakeY * 0.5);
            mainHand.enabled = !hide; offHand.enabled = !hide;
            if (ArtLib.IsCartoon)
            {
                // u0.16.1 카툰 손: 무기를 들면 늘 주먹(fist)을 쥐는 점 가운데에, 무기 각도로 회전 + 왼쪽 반원이면 y배율 −1 (엄지 위)
                // 맨손 = open (각도 0, 몸 좌우 방향) · 상호작용·조준 보조 = point. 크기 = 몸통 높이 × CartoonHandScale
                var mPose = showW ? "fist" : HandPose(true, false, false);
                var oPose = useSup ? "fist" : HandPose(false, showW, false);
                var mh = ArtLib.CartoonHand(mPose); var oh = ArtLib.CartoonHand(oPose);
                mainHand.sprite = mh ?? ArtLib.Code("hand_fist"); offHand.sprite = oh ?? ArtLib.Code("hand_fist");
                var bodyH = v.Height;
                if (!showW && idleMode)
                {
                    // 맨손 쉬는 자리: 몸통 옆 가장자리 바로 바깥, 몸통 높이 45~55%
                    var edge = (v.HalfWidth * 0.92 + bodyH * F.CartoonHandScale * 0.35) / S;
                    var hy = bodyY / S - bodyH * 0.5 / S;
                    var sw2 = run ? Math.Sin(bodyFrame / (double)Math.Max(1, (int)meta["anims"]["run"]) * Math.PI * 2) * bodyH * 0.05 / S : Math.Sin(t * Math.PI * 2 * (double)R["idle"]["breathHz"]) * bodyH * 0.02 / S;
                    mx = JsMath.Round(bodyX / S + side * edge); my = JsMath.Round(hy + sw2);
                    ox = JsMath.Round(bodyX / S - side * edge); oy = JsMath.Round(hy - sw2);
                }
                bool flipY = CartoonGrip.LeftHalf(wAng);   // 무기 자신의 각도로 (조준 반전 지연과 무관하게 엄지가 늘 위)
                void PlaceHand(SpriteRenderer sr, bool grip, double x, double y)
                {
                    var k = CartoonGrip.HandScale(bodyH, F.CartoonHandScale, sr.sprite);
                    sr.transform.localPosition = L(x * S, y * S);
                    if (grip) { sr.flipX = false; sr.transform.localRotation = ActorView.Rot(wAng); sr.transform.localScale = new Vector3(k, flipY ? -k : k, 1); }
                    else { sr.flipX = side < 0; sr.transform.localRotation = Quaternion.identity; sr.transform.localScale = new Vector3(k, k, 1); }
                }
                PlaceHand(mainHand, showW, mx, my);
                GripLocal = showW ? L(mx * S, my * S) : (Vector3?)null; SupportLocal = useSup ? L(ox * S, oy * S) : (Vector3?)null;
                PlaceHand(offHand, useSup, ox, oy);
            }
            else
            {
                // 주먹 그림 피벗 = 가운데
                mainHand.transform.localPosition = L(mx * S, my * S); mainHand.transform.localScale = Vector3.one * (float)S;
                offHand.transform.localPosition = L(ox * S, oy * S); offHand.transform.localScale = Vector3.one * (float)S;
                mainHand.transform.localRotation = Quaternion.identity; offHand.transform.localRotation = Quaternion.identity;
            }
            var showOff = OffId != null && !hide && !TwoHandGrip;
            offImg.enabled = showOff;
            if (showOff)
            {
                var od = ArtLib.Anchors["weapons"][OffId];
                double ogx = (double)od["grip"]["x"] + 0.5, ogy = (double)od["grip"]["y"] + 0.5, ow = (double)od["size"][0];
                // 쥐는 점이 손에 오도록: 그림 왼쪽 위 = 손 − 쥐는 점 (왼쪽을 보면 거울: 피벗을 폭만큼 옮기고 x배율 −S)
                double left = ox * S - (side < 0 ? (ow - ogx) : ogx) * S, top = oy * S - ogy * S;
                offImg.transform.localPosition = L(side < 0 ? left + ow * S : left, top);
                offImg.transform.localScale = new Vector3((float)(side < 0 ? -S : S), (float)S, 1);
                if (P["offFlash"] > 0.3) { v.TintFill(offImg, true); offTinted = true; } else if (offTinted) { v.TintFill(offImg, false); offTinted = false; }
            }
            // 그리는 순서 (SortingGroup 안, u0.16.1): 몸 앞·뒤는 그대로, 그 안에서 무기 → 손 (손이 늘 자기 무기 위) — CartoonGrip.Order
            var ord = CartoonGrip.Order(front);
            weaponImg.sortingOrder = ord.weapon; glowImg.sortingOrder = ord.glow; offImg.sortingOrder = ord.offImg; offHand.sortingOrder = ord.offHand; mainHand.sortingOrder = ord.mainHand;
            // 궤적 점
            if (wd != null && wm != null && !hide && trailPoses.Count > 0)
            {
                double vx = wd.Tip.X - wd.Grip.X, vy = (wd.Tip.Y - wd.Grip.Y) * (mirrored ? -1 : 1);
                var root = v.Root.transform.position;
                for (int i = 0; i < trailPoses.Count; i++)
                {
                    var q = trailPoses[i];
                    var hp = HandAnims.HandPos(aimDeg, q["ma"], q["mr"], q["mz"], mirrored);
                    var a = HandAnims.PoseAngle(aimDeg, q["w"], mirrored) * Math.PI / 180;
                    double x = cx + hp.X + vx * Math.Cos(a) - vy * Math.Sin(a), y = cy + hp.Y + vx * Math.Sin(a) + vy * Math.Cos(a);
                    trail.Add((root + L(x * S, y * S), clock - dt * (1 - (i + 1) / (double)trailPoses.Count)));
                }
            }
            DrawTrail();
            // u0.16.2 표정·머플러 (카툰 세트가 없으면 꺼진다)
            overlay?.Update(dt, CartoonKey, draw, flip, new FaceRules.State { Dead = s.Dead, Stunned = s.Stunned, Attacking = s.AttackAnim != null, HpFrac = s.HpFrac }, clock,
                can == null || DebugBodyOnly, new Vector2((float)s.MoveX, (float)s.MoveY), s.Rolling || Math.Sqrt(s.MoveX * s.MoveX + s.MoveY * s.MoveY) > 4);
        }

        static JObject TRAIL = (JObject)Db.Raw("fx")["weaponTrail"];
        Material trailMat0, inkTrailMat; LineTextureMode trailTex0;
        void DrawTrail()
        {
            var sec = Rd("trailSec"); var now = clock;
            trail.RemoveAll(p => now - p.t > sec);
            if (trail.Count < 2) { trailA.positionCount = 0; trailB.positionCount = 0; return; }
            var cfg = WeaponId != null ? TRAIL?[WeaponId] : null;
            var col = cfg != null ? Coords.Css((string)cfg["color"]) : F.TrailDefaultColor; var width = cfg != null ? (double)cfg["width"] : F.TrailDefaultWidth;
            var order = v.Parts.Group.sortingOrder + 4;
            // u0.19.2 잉크 모드: 붓 획 그림(fx_trail_*)을 띠에 입힌다. 새 끝(무기 끝)이 굵고 오래된 끝이 가늘다
            var inkSp = FxSheets.On ? FxSheets.Get(InkRules.TrailKey(WeaponId, width) ?? "") : null;
            if (inkSp != null) { InkTrail(inkSp, width, sec, now, order); trailB.positionCount = 0; return; }
            if (trailA.sharedMaterial == inkTrailMat && inkTrailMat != null) { trailA.sharedMaterial = trailMat0; trailA.textureMode = trailTex0; }
            void Fill(LineRenderer l, double wMul, Color c, float aMul)
            {
                l.sortingOrder = order;
                l.positionCount = trail.Count;
                var wc = new AnimationCurve(); var keys = new List<GradientAlphaKey>();
                for (int i = 0; i < trail.Count; i++)
                {
                    l.SetPosition(i, trail[i].p);
                    var k = 1 - (now - trail[i].t) / sec; var u = i / (float)(trail.Count - 1);
                    wc.AddKey(u, Coords.U(Math.Max(1, width * wMul * k)));
                }
                for (int i = 0; i < 8; i++) { var u = i / 7f; var idx = Mathf.Clamp(Mathf.RoundToInt(u * (trail.Count - 1)), 0, trail.Count - 1); var k = 1 - (now - trail[idx].t) / sec; keys.Add(new GradientAlphaKey((float)(aMul * k), u)); }
                l.widthCurve = wc; l.widthMultiplier = 1;
                var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) }, keys.ToArray()); l.colorGradient = gr;
            }
            Fill(trailA, F.TrailOuterWidth, col, F.TrailOuterAlpha); Fill(trailB, F.TrailCoreWidth, Color.white, F.TrailCoreAlpha);
        }

        void InkTrail(Sprite sp, double width, double sec, double now, int order)
        {
            if (inkTrailMat == null) inkTrailMat = new Material(Shader.Find("Sprites/Default")) { name = "InkTrail" };
            inkTrailMat.mainTexture = sp.texture;
            var l = trailA; if (l.sharedMaterial != inkTrailMat) l.sharedMaterial = inkTrailMat;
            l.textureMode = LineTextureMode.Stretch; l.sortingOrder = order;
            int n = trail.Count; l.positionCount = n;
            var wc = new AnimationCurve(); var keys = new List<GradientAlphaKey>(8);
            double mul = InkRules.TrailWidthMul, minK = InkRules.TrailMinK;
            for (int i = 0; i < n; i++)
            {
                var src = trail[n - 1 - i];   // 0 = 무기 끝(최신) = 그림 왼쪽(굵은 시작)
                l.SetPosition(i, src.p);
                var k = 1 - (now - src.t) / sec; var u = i / (float)(n - 1);
                wc.AddKey(u, Coords.U(Math.Max(1, width * mul * (minK + (1 - minK) * k))));
            }
            for (int i = 0; i < 8; i++) { var u = i / 7f; var idx = Mathf.Clamp(Mathf.RoundToInt(u * (n - 1)), 0, n - 1); var k = 1 - (now - trail[n - 1 - idx].t) / sec; keys.Add(new GradientAlphaKey((float)k, u)); }
            l.widthCurve = wc; l.widthMultiplier = 1;
            var ink = Coords.Col(InkStyle.Ink);
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(ink, 0), new GradientColorKey(ink, 1) }, keys.ToArray()); l.colorGradient = gr;
        }

        // ---------------- 조회 ----------------
        /// <summary>무기 끝 (웹 화면 px)</summary>
        public Vec TipWorld() { if (lastTipLocal == null || !weaponVisible) return null; var r = Coords.ToScreen(v.Root.transform.position); return new Vec(r.X + lastTipLocal.Value.x, r.Y + lastTipLocal.Value.y); }
        public Vec GripWorld() { if (!mainHand.enabled) return null; var r = Coords.ToScreen(v.Root.transform.position); var h = Coords.ToScreen(mainHand.transform.localPosition); return new Vec(r.X + h.X, r.Y + h.Y); }
        public double Aim => aimDeg;
        /// <summary>u0.16.1 이번 프레임 쥐는 점·보조 쥐는 점 (루트 로컬, 카툰일 때) — 검사용</summary>
        public Vector3? GripLocal, SupportLocal;
        public SpriteRenderer MainHandSr => mainHand; public SpriteRenderer OffHandSr => offHand; public SpriteRenderer WeaponSr => weaponImg;
        public bool Front => front; public bool Mirrored => mirrored; public bool Flip => flip; public string Draw => draw; public double Carry => carryK;
        public string FacingKey => $"{lastBodyAnim}_{draw}_{bodyFrame}";

        void DropWeapon()
        {
            if (WeaponId == null || dropped) return;
            dropped = true;
            var sp = ArtLib.Flat(WeaponId); if (sp == null) return;
            var go = WorldConfig.I.Prefabs.Spawn("Fx_DroppedWeapon", fxParent, "droppedWeapon"); go.transform.position = weaponImg.transform.position;
            var sr = go.GetComponent<SpriteRenderer>(); sr.sprite = sp; sr.sortingOrder = v.Parts.Group.sortingOrder + 2;
            var fl = mirrored ? -1 : 1;
            go.transform.localScale = new Vector3((float)(S * fl), (float)S, 1);
            var drop = go.GetComponent<TweenDrop>();
            drop.Init(go.transform.position, go.transform.position + new Vector3(Coords.U(F.DropSlidePx * fl), 0, 0), v.Root.transform.position.y + Coords.U(2), fl);
            UnityEngine.Object.Destroy(go, F.DropLife);
        }

        public void Destroy()
        {
            foreach (var o in new[] { weaponImg, offImg, offHand, mainHand }) v.Extras.Remove(o);
            if (trailParts) UnityEngine.Object.Destroy(trailParts.gameObject);
        }
    }
}
