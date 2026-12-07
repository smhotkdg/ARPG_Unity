// view/HandRig.ts 이식 — 손 분리형 플레이어 리그: 팔 없는 칩 몸체(대기·달리기 5방향 + 반전 3) + 떠 있는 주먹 2개 + 무기 32방향 회전본.
// 자세·동작은 Core/HandAnims(data/handAnims.json + Overrides)에서. 그리는 순서는 ActorView.Root의 SortingGroup 안에서 sortingOrder로.
// 좌우 반전: 몸 = SpriteRenderer.flipX 하나만, 무기 = 회전본 프레임 거울(왼쪽 위 피벗 + x배율 −1)로 하나만.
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
    }

    public class HandRigView
    {
        class Playing { public string Name; public AnimDef Def; public List<double> Durs; public double T; public Pose Start; public bool Driven; }
        class WDef { public Vec Grip, Tip, Support; public bool TwoHanded; public string AttackAnim; public double W, H; }
        static readonly HashSet<string> DRAWN = new HashSet<string> { "s", "se", "e", "ne", "n" };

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

        public HandRigView(ActorView view, Transform fxParent)
        {
            v = view;
            ArtLib.LoadChibi(); meta = ArtLib.ChibiMeta;
            Game.Art.Textures.EnsureFist((int)(double)R["handSize"], (string)R["outline"], (string)R["skin"], (string)R["skinShade"]);
            weaponImg = Child("weapon"); offImg = Child("offhand"); offHand = Child("offHand"); mainHand = Child("mainHand"); glowImg = Child("glow");
            offHand.sprite = mainHand.sprite = ArtLib.Code("hand_fist");
            glowImg.sprite = ArtLib.Code("glow"); glowImg.enabled = false; weaponImg.enabled = false; offImg.enabled = false;
            v.Extras.AddRange(new[] { weaponImg, offImg, offHand, mainHand });
            trailA = Line(fxParent, "trail"); trailB = Line(fxParent, "trailCore");
            cur = HandAnims.RestPose("none", null);
        }
        SpriteRenderer Child(string n) { var go = new GameObject(n); go.transform.SetParent(v.Root.transform, false); var sr = go.AddComponent<SpriteRenderer>(); if (ActorView.FlashMat) sr.sharedMaterial = ActorView.FlashMat; return sr; }
        static LineRenderer Line(Transform parent, string n)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false);
            var l = go.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.sharedMaterial = ArtLib.SpriteMat; l.positionCount = 0;
            l.numCapVertices = 2; l.alignment = LineAlignment.TransformZ; return l;
        }

        // ---------------- 장비 ----------------
        static string Str(JToken t) => t != null && t.Type == JTokenType.String ? (string)t : null;
        public void SetEquipment(string weaponBase, string weaponType, string offBase)
        {
            var A = ArtLib.Anchors;
            string w = null;
            if (weaponBase != null && Str(A["byBase"]?[weaponBase]) is string b) w = b;
            else if (weaponType != null && Str(A["weaponTypes"]?[weaponType]) is string t) w = t;
            var o = offBase != null ? Str(A["offhands"]?[offBase]) : null;
            if (w != WeaponId) Counters["weaponSwaps"]++;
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
                wdefCache = new WDef { Grip = P(j["grip"]), Tip = P(j["tip"]), Support = P(j["supportGrip"]) ?? P(j["foreGrip"]), TwoHanded = (bool?)j["twoHanded"] ?? false, AttackAnim = Str(j["attackAnim"]), W = (double)j["size"][0], H = (double)j["size"][1] };
                wdefFor = WeaponId; return wdefCache;
            }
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

        static bool Has(Vec q) => q != null && (Math.Abs(q.X) > 0.01 || Math.Abs(q.Y) > 0.01);
        double Rd(string k) => (double)R[k];

        // ---------------- 매 프레임 ----------------
        public void Update(double dt, RigState s)
        {
            clock += dt; sinceTurn += dt;
            recoil = Math.Max(0, recoil - dt / 0.09);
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
                const int N = 6;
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
            Apply(s, trailPoses, dt);
        }

        void UpdateBody(double dt, RigState s)
        {
            var anim = s.Moving && !s.Dead && !s.Rolling ? "run" : "idle";
            if (anim != lastBodyAnim) { bodyT = 0; lastBodyAnim = anim; }
            bodyT += dt;
            var n = (int)meta["anims"][anim]; var fps = anim == "run" ? (double)R["run"]["fps"] : (double)R["idle"]["fps"];
            bodyFrame = (int)Math.Floor(bodyT * fps) % n;
            if (anim == "run" && bodyFrame != lastStep && R["run"]["stepFrames"].Any(x => (int)x == bodyFrame)) OnStep?.Invoke();
            lastStep = anim == "run" ? bodyFrame : -1;
        }

        double S => v.BaseScale;
        // 화면 px(루트 기준, y 아래 +) → 로컬 유닛
        static Vector3 L(double x, double y) => Coords.Screen(x, y);

        double rigSx = 1, rigSy = 1, rigAng;
        public double BodySx => rigSx; public double BodySy => rigSy; public double BodyAngle => rigAng;

        void Apply(RigState s, List<Pose> trailPoses, double dt)
        {
            var b = v.Body; var P = cur;
            Counters["frames"]++;
            var key = $"{lastBodyAnim}_{draw}_{bodyFrame}";
            var sp = ArtLib.Chibi(key); if (sp != null) b.sprite = sp;
            b.flipX = flip;
            var foot = meta["foot"]; double footX = (double)foot[0], footY = (double)foot[1];
            var chestJ = meta["chest"]?[draw]; double chX = chestJ != null ? (double)chestJ["x"] : 24, chY = chestJ != null ? (double)chestJ["y"] : 27;
            var aimR = aimDeg * Math.PI / 180;
            double ux = Math.Cos(aimR), uy = Math.Sin(aimR) * Rd("ySquash");
            var side = Math.Cos(aimR) < 0 ? -1 : 1;
            var run = lastBodyAnim == "run";
            var bounce = run ? -(bodyFrame % 2 == 1 ? (double)R["run"]["bouncePx"] : 0) : 0;
            double bx = JsMath.Round(ux * P["push"]), by = JsMath.Round(uy * P["push"] + bounce);
            var prevOff = v.RigOffset;
            v.RigOffset = new Vector2((float)(bx * S), (float)(by * S));
            var sq = P["sq"];
            rigSx = 1 + (1 - sq) * 0.6; rigSy = sq; rigAng = P["lean"] * side + P["spin"] * side;
            if (P["flash"] > 0.5) { v.TintFill(b, true); tinted = true; }
            else if (P["dark"] > 0.02) { var c = (float)Math.Round(255 * (1 - P["dark"])) / 255f; v.TintFill(b, false); v.SetBodyRgb(new Color(c, c, Mathf.Round(c * 255 * 0.95f) / 255f)); tinted = true; }
            else if (tinted) { v.TintFill(b, false); v.SetBodyRgb(Color.white); tinted = false; }
            // 몸 위치(px): ActorView 돌진·띄우기 + 리그 밀림 (이번 프레임 값)
            var bodyPx = v.BodyLocalPx;
            double bodyX = bodyPx.x - prevOff.x + v.RigOffset.x, bodyY = bodyPx.y - prevOff.y + v.RigOffset.y;
            var cx = JsMath.Round(bodyX / S) + (chX - footX) * (flip ? -1 : 1);
            var cy = JsMath.Round(bodyY / S) + JsMath.Round((chY - footY) * sq);
            var hide = P["hide"] > 0.5 || dropped || DebugBodyOnly;
            var t = clock;
            var mainP = HandAnims.HandPos(aimDeg, P["ma"], P["mr"], P["mz"], mirrored);
            var offP = HandAnims.HandPos(aimDeg, P["oa"], P["or"], P["oz"], mirrored);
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
            var wAng = HandAnims.PoseAngle(aimDeg, P["w"], mirrored) - recoil * 8 * (mirrored ? -1 : 1);
            if (idleMode && !run) wAng += Math.Sin(t * Math.PI * 2 * (double)R["idle"]["breathHz"] + 1) * (double)R["idle"]["tipDeg"];
            var carryT = idleMode && playing == null && s.Aiming == false && !s.Dead ? 1 : 0;
            var csm = (double?)R["carry"]?["smooth"] ?? 14;
            carryK = carryT > carryK ? carryK + (carryT - carryK) * (1 - Math.Exp(-csm * dt)) : carryT;
            var ca = HandAnims.CarryAngle(GripCls, mirrored);
            if (ca.HasValue && carryK > 0.001) wAng = HandAnims.LerpDeg(wAng, ca.Value, carryK);
            var showW = wd != null && wm != null && !hide;
            weaponVisible = showW; weaponImg.enabled = showW;
            Vec supportLocal = null;
            if (showW)
            {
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
                    var c = Coords.Col(0xffd27a); c.a = (float)(Math.Min(1, P["glow"]) * (0.5 + 0.12 * s.RcStage)); glowImg.color = c;
                    glowImg.transform.localScale = Vector3.one * (float)(0.25 + 0.12 * s.RcStage);
                }
            }
            else { lastTipLocal = null; glowImg.enabled = false; }
            var useSup = supportLocal != null && Mode != "block" && Mode != "light";
            var ox = useSup ? JsMath.Round(supportLocal.X) : JsMath.Round(cx + offP.X + shakeX * 0.5);
            var oy = useSup ? JsMath.Round(supportLocal.Y) : JsMath.Round(cy + offP.Y + shakeY * 0.5);
            mainHand.enabled = !hide; offHand.enabled = !hide;
            // 주먹 그림 피벗 = 가운데
            mainHand.transform.localPosition = L(mx * S, my * S); mainHand.transform.localScale = Vector3.one * (float)S;
            offHand.transform.localPosition = L(ox * S, oy * S); offHand.transform.localScale = Vector3.one * (float)S;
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
            // 그리는 순서 (SortingGroup 안): 앞 = 무기 1 · 보조구 2 · 보조 손 3 · 주 손 4 · 빛 5 / 뒤 = 빛 −5 · 주 손 −4 · 보조 손 −3 · 보조구 −2 · 무기 −1
            if (front) { weaponImg.sortingOrder = 1; offImg.sortingOrder = 2; offHand.sortingOrder = 3; mainHand.sortingOrder = 4; glowImg.sortingOrder = 5; }
            else { glowImg.sortingOrder = -5; mainHand.sortingOrder = -4; offHand.sortingOrder = -3; offImg.sortingOrder = -2; weaponImg.sortingOrder = -1; }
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
        }

        static readonly JObject TRAIL = (JObject)Db.Raw("fx")["weaponTrail"];
        void DrawTrail()
        {
            var sec = Rd("trailSec"); var now = clock;
            trail.RemoveAll(p => now - p.t > sec);
            if (trail.Count < 2) { trailA.positionCount = 0; trailB.positionCount = 0; return; }
            var cfg = WeaponId != null ? TRAIL?[WeaponId] : null;
            var col = Coords.Css(cfg != null ? (string)cfg["color"] : "#fff0d0"); var width = cfg != null ? (double)cfg["width"] : 2;
            var order = v.Root.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder + 4;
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
            Fill(trailA, 1.6, col, 0.85f); Fill(trailB, 0.5, Color.white, 0.9f);
        }

        // ---------------- 조회 ----------------
        /// <summary>무기 끝 (웹 화면 px)</summary>
        public Vec TipWorld() { if (lastTipLocal == null || !weaponVisible) return null; var r = Coords.ToScreen(v.Root.transform.position); return new Vec(r.X + lastTipLocal.Value.x, r.Y + lastTipLocal.Value.y); }
        public Vec GripWorld() { if (!mainHand.enabled) return null; var r = Coords.ToScreen(v.Root.transform.position); var h = Coords.ToScreen(mainHand.transform.localPosition); return new Vec(r.X + h.X, r.Y + h.Y); }
        public double Aim => aimDeg;
        public bool Front => front; public bool Mirrored => mirrored; public bool Flip => flip; public string Draw => draw; public double Carry => carryK;
        public string FacingKey => $"{lastBodyAnim}_{draw}_{bodyFrame}";

        void DropWeapon()
        {
            if (WeaponId == null || dropped) return;
            dropped = true;
            var sp = ArtLib.Flat(WeaponId); if (sp == null) return;
            var go = new GameObject("droppedWeapon"); go.transform.position = weaponImg.transform.position;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sp; sr.sortingOrder = v.Root.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder + 2;
            var fl = mirrored ? -1 : 1;
            go.transform.localScale = new Vector3((float)(S * fl), (float)S, 1);
            var drop = go.AddComponent<TweenDrop>();
            drop.Init(go.transform.position, go.transform.position + new Vector3(Coords.U(22 * fl), 0, 0), v.Root.transform.position.y + Coords.U(2), fl);
            UnityEngine.Object.Destroy(go, 6);
        }

        public void Destroy()
        {
            foreach (var o in new[] { weaponImg, offImg, offHand, mainHand }) v.Extras.Remove(o);
            if (trailA) UnityEngine.Object.Destroy(trailA.gameObject); if (trailB) UnityEngine.Object.Destroy(trailB.gameObject);
        }
    }

    /// <summary>사망 시 떨어진 무기: 옆으로 미끄러지며 바닥에 튕겨 구른다</summary>
    public class TweenDrop : MonoBehaviour
    {
        Vector3 from, to; float groundY, t; int fl;
        public void Init(Vector3 f, Vector3 x, float gy, int flip) { from = f; to = x; groundY = gy; fl = flip; transform.rotation = ActorView.Rot(30 * flip); }
        static float Bounce(float x) { const float n = 7.5625f, d = 2.75f; if (x < 1 / d) return n * x * x; if (x < 2 / d) { x -= 1.5f / d; return n * x * x + 0.75f; } if (x < 2.5f / d) { x -= 2.25f / d; return n * x * x + 0.9375f; } x -= 2.625f / d; return n * x * x + 0.984375f; }
        void Update()
        {
            t += Time.deltaTime;
            float kx = Mathf.Min(1, t / 0.52f), ky = Mathf.Min(1, t / 0.36f);
            var qx = 1 - (1 - kx) * (1 - kx);
            var p = transform.position; p.x = Mathf.Lerp(from.x, to.x, qx); p.y = Mathf.Lerp(from.y, groundY, Bounce(ky)); transform.position = p;
            var c = 1 - Mathf.Pow(1 - kx, 3);
            transform.rotation = ActorView.Rot(Mathf.Lerp(30 * fl, 170 * fl, c));
        }
    }
}
