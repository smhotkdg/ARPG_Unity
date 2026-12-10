// view/handAnims.ts의 순수 부분 — v0.19.0 손 분리형 리그의 코드 애니메이션 규칙
// 자세(Pose) = 손 두 개의 위치(조준 기준 각도·반경·들어 올림) + 무기 각도 + 몸 기울기·찌그러짐·밀림·회전.
// 동작 = 단계(phases) 키프레임을 이징으로 보간. 공격은 게임의 타격 시점에 strike 단계 끝을 맞춘다.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    /// <summary>자세. 키: ma mr mz oa or oz w lean sq push spin hide dark glow flash offFlash</summary>
    public class Pose
    {
        public static string[] KEYS = { "ma", "mr", "mz", "oa", "or", "oz", "w", "lean", "sq", "push", "spin", "hide", "dark", "glow", "flash", "offFlash" };
        static Dictionary<string, int> idx = KEYS.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i);
        public readonly double[] V = new double[KEYS.Length];
        public double this[string k] { get => V[idx[k]]; set => V[idx[k]] = value; }
        public static bool IsKey(string k) => idx.ContainsKey(k);
        public Pose Copy() { var p = new Pose(); Array.Copy(V, p.V, V.Length); return p; }
        public JObject ToJson() { var o = new JObject(); for (int i = 0; i < KEYS.Length; i++) o[KEYS[i]] = Json.From(V[i]); return o; }
    }
    public class Phase { public string Name, Ease; public double Dur; public bool? Strike, Trail; public JsDict<double> Pose; }
    public class AnimDef { public string Label; public bool? Loop; public List<Phase> Phases = new List<Phase>(); }
    public class AnimSample { public Pose Pose; public int Phase; public double PhaseT; public bool Done, Trail; }
    public class WeaponFrameInfo { public int Frame; public bool FlipX; }

    public static class HandAnims
    {
        public static JObject HAND = WithOverrides(Db.Raw("handAnims"));
        /// <summary>u0.3.0 Data/Overrides/handAnims.json이 있으면 깊게 덮어쓴다 (동기화본 Data/를 고치지 않고 손 리그 조정)</summary>
        static JObject WithOverrides(JObject baseJ)
        {
            string raw = null;
            try { raw = Db.Reader("Overrides/handAnims"); } catch (Exception) { }
            if (string.IsNullOrEmpty(raw)) return baseJ;
            var o = (JObject)baseJ.DeepClone();
            o.Merge(JObject.Parse(raw), new JsonMergeSettings { MergeArrayHandling = MergeArrayHandling.Replace });
            return o;
        }
        static double Rig(string k, double def = double.NaN) => HAND["rig"][k] is JToken t && t.Type != JTokenType.Null ? (double)t : def;

        public static Pose ZERO_POSE => FromParts(new Pose(), new JsDict<double> { ["ma"] = 30, ["mr"] = 9, ["mz"] = 0, ["oa"] = 120, ["or"] = 8, ["oz"] = 0, ["w"] = 0, ["lean"] = 0, ["sq"] = 1, ["push"] = 0, ["spin"] = 0, ["hide"] = 0, ["dark"] = 0, ["glow"] = 0, ["flash"] = 0, ["offFlash"] = 0 });
        static Pose FromParts(Pose p, JsDict<double> d) { foreach (var kv in d) if (Pose.IsKey(kv.Key)) p[kv.Key] = kv.Value; return p; }

        public static AnimDef Anim(string name) => Json.To<AnimDef>(HAND["anims"][name]);
        public static JsDict<double> PartOf(JToken t) => Json.To<JsDict<double>>(t);

        // ---------- 이징 ----------
        public static double Ease(string name, double t)
        {
            var x = Math.Max(0, Math.Min(1, t));
            switch (name)
            {
                case "quadIn": return x * x;
                case "quadOut": return 1 - (1 - x) * (1 - x);
                case "cubicIn": return x * x * x;
                case "cubicOut": return 1 - Math.Pow(1 - x, 3);
                case "sineInOut": return 0.5 - Math.Cos(Math.PI * x) / 2;
                case "bounceOut":
                    {
                        double n = 7.5625, d = 2.75, v = x;
                        if (v < 1 / d) return n * v * v;
                        if (v < 2 / d) { v -= 1.5 / d; return n * v * v + 0.75; }
                        if (v < 2.5 / d) { v -= 2.25 / d; return n * v * v + 0.9375; }
                        v -= 2.625 / d; return n * v * v + 0.984375;
                    }
                default: return x;
            }
        }
        public static Pose LerpPose(Pose a, Pose b, double t)
        {
            var o = new Pose();
            for (int i = 0; i < Pose.KEYS.Length; i++) o.V[i] = a.V[i] + (b.V[i] - a.V[i]) * t;
            return o;
        }
        /// <summary>부분 자세를 기준 자세 위에 덮는다</summary>
        public static Pose WithPose(Pose b, JsDict<double> part) { var p = b.Copy(); if (part != null) FromParts(p, part); return p; }

        // ---------- 쉬는 자세 ----------
        /// <summary>one | two | pistol | rifle | none</summary>
        public static string GripClass(bool hasWeapon, bool twoHanded = false, string attackAnim = null)
        {
            if (!hasWeapon) return "none";
            if (attackAnim == "shoot") return twoHanded ? "rifle" : "pistol";
            return twoHanded ? "two" : "one";
        }
        /// <summary>무기 종류 + 보조구(shield·lantern) → 쉬는 자세</summary>
        public static Pose RestPose(string cls, string offhand)
        {
            var p = WithPose(ZERO_POSE, PartOf(HAND["rest"][cls]));
            if (offhand != null && cls != "two" && cls != "rifle") p = WithPose(p, PartOf(HAND["rest"][offhand]));
            return p;
        }

        // ---------- 동작 고르기 ----------
        public static string AnimFor(string anim, bool twoHanded = false)
        {
            var a = HAND["map"][anim] is JValue v && v.Type == JTokenType.String ? (string)v : (HAND["anims"][anim] != null ? anim : "cast");
            if (a == "shoot" && twoHanded && HAND["anims"]["shoot_rifle"] != null) return "shoot_rifle";
            return a;
        }

        // ---------- 시간 배분 ----------
        public static double BaseDuration(AnimDef def) => def.Phases.Aggregate(0.0, (s, p) => s + p.Dur);
        /// <summary>공격 단계 길이: strike 단계 끝 = 타격 순간, 전체 = totalSec</summary>
        public static List<double> AttackSchedule(AnimDef def, double totalSec, double impactSec)
        {
            var si = def.Phases.FindIndex(p => p.Strike == true);
            if (si < 0) { var k = totalSec / Math.Max(1e-6, BaseDuration(def)); return def.Phases.Select(p => p.Dur * k).ToList(); }
            var impact = Math.Max(0, Math.Min(totalSec, impactSec));
            var share = Rig("minWindupShare", 0.3);
            var prod = impact * (1 - share);
            var strikeDur = Math.Min(def.Phases[si].Dur, prod != 0 && !double.IsNaN(prod) ? prod : def.Phases[si].Dur);
            var pre = def.Phases.Take(si).ToList(); var post = def.Phases.Skip(si + 1).ToList();
            var preBase = pre.Aggregate(0.0, (s, p) => s + p.Dur); var postBase = post.Aggregate(0.0, (s, p) => s + p.Dur);
            var preAvail = Math.Max(0, impact - strikeDur); var postAvail = Math.Max(0, totalSec - impact);
            return def.Phases.Select((p, i) =>
            {
                if (i == si) return Math.Min(strikeDur, impact);
                if (i < si) return preBase > 0 ? p.Dur / preBase * preAvail : 0;
                return postBase > 0 ? p.Dur / postBase * postAvail : 0;
            }).ToList();
        }
        /// <summary>한 번 재생 동작 길이를 dur에 맞춤 (비율 유지)</summary>
        public static List<double> ScaledSchedule(AnimDef def, double? dur = null)
        {
            if (dur == null || dur.Value == 0 || double.IsNaN(dur.Value)) return def.Phases.Select(p => p.Dur).ToList();
            var k = dur.Value / Math.Max(1e-6, BaseDuration(def));
            return def.Phases.Select(p => p.Dur * k).ToList();
        }
        /// <summary>동작의 t초 자세. start = 시작 자세, rest = 빠진 값의 기준. loop면 반복</summary>
        public static AnimSample SampleAnim(AnimDef def, IList<double> durs, double t, Pose start, Pose rest)
        {
            var total = durs.Aggregate(0.0, (s, d) => s + d);
            var tt = t;
            var loop = def.Loop == true;
            if (loop && total > 0) tt = ((t % total) + total) % total;
            var from = start; double acc = 0;
            for (int i = 0; i < def.Phases.Count; i++)
            {
                var ph = def.Phases[i]; var to = WithPose(rest, ph.Pose); var d = JsList.At(durs, i, double.NaN);
                if (tt < acc + d || (i == def.Phases.Count - 1 && !loop && tt <= acc + d))
                {
                    var k = d > 0 ? (tt - acc) / d : 1;
                    return new AnimSample { Pose = LerpPose(from, to, Ease(ph.Ease, k)), Phase = i, PhaseT = k, Done = false, Trail = ph.Trail == true };
                }
                acc += d; from = to;
                if (loop && i == def.Phases.Count - 1) from = start;
            }
            return new AnimSample { Pose = from, Phase = def.Phases.Count - 1, PhaseT = 1, Done = !loop, Trail = false };
        }

        // ---------- 각도 ----------
        public static double NormDeg(double a) { var x = ((a % 360) + 360) % 360; if (x > 180) x -= 360; return x; }
        /// <summary>손·무기를 몸 앞에 그릴지: 조준이 아래쪽 절반이면 앞. 경계에서 hyst만큼 버틴다</summary>
        public static bool HandsInFront(double aimDeg, bool prevFront, double? hyst = null)
        {
            var h = hyst ?? Rig("layerHystDeg");
            var a = NormDeg(aimDeg);
            if (prevFront) return !(a < -h && a > -180 + h);
            return a > h && a < 180 - h;
        }
        /// <summary>왼쪽을 조준하면 무기를 상하 반전. 경계(수직)에서 hyst만큼 버틴다</summary>
        public static bool WeaponFlipped(double aimDeg, bool prevFlip, double? hyst = null)
        {
            var h = hyst ?? Rig("flipHystDeg");
            var a = Math.Abs(NormDeg(aimDeg));
            if (prevFlip) return a > 90 - h;
            return a > 90 + h;
        }
        /// <summary>32방향 회전본 프레임 번호</summary>
        public static int RotFrame(double angle, int dirs = 32) => (int)(((JsMath.Round(angle / (360.0 / dirs)) % dirs) + dirs) % dirs);
        /// <summary>회전본 d 안에서 무기 그림 한 점(원본 좌표)의 위치</summary>
        public static Vec RotPoint(double sizeW, double sizeH, double cell, double dirs, double d, Vec pt)
        {
            var a = d * (360 / dirs) * Math.PI / 180;
            double gx = pt.X + 0.5 - sizeW / 2, gy = pt.Y + 0.5 - sizeH / 2;
            return new Vec(cell / 2 + gx * Math.Cos(a) - gy * Math.Sin(a), cell / 2 + gx * Math.Sin(a) + gy * Math.Cos(a));
        }
        /// <summary>무기 화면 각도 → 그릴 프레임과 반전</summary>
        public static WeaponFrameInfo WeaponFrame(double angleDeg, bool flipped, int dirs = 32) =>
            flipped ? new WeaponFrameInfo { Frame = RotFrame(180 - angleDeg, dirs), FlipX = true } : new WeaponFrameInfo { Frame = RotFrame(angleDeg, dirs), FlipX = false };
        /// <summary>v0.19.1 내려 든 무기의 화면 각도. 0이면 null(조준 각도 그대로)</summary>
        public static double? CarryAngle(string cls, bool mirrored, string form = null)
        {
            // u0.17.0 무기 형태별 각도가 먼저 (음수 = 위로 든다)
            var fd = form != null ? HAND["rig"]["carry"]?["forms"]?[form] : null;
            if (fd != null && fd.Type != JTokenType.Null && fd.Type != JTokenType.Object) { var f = (double)fd; return mirrored ? 180 - f : f; }
            var dd = HAND["rig"]["carry"]?["downDeg"]?[cls];
            var d = dd != null && dd.Type != JTokenType.Null ? (double)dd : 0;
            if (d == 0 || double.IsNaN(d)) return null;
            return mirrored ? 180 - d : d;
        }
        /// <summary>각도 보간 (짧은 쪽으로)</summary>
        public static double LerpDeg(double a, double b, double k) => a + NormDeg(b - a) * k;
        /// <summary>조준 기준 자세 각도 → 화면 각도 (왼쪽 조준이면 거울)</summary>
        public static double PoseAngle(double aimDeg, double off, bool mirrored) => aimDeg + (mirrored ? -off : off);
        /// <summary>가슴 기준 손 위치(px, 화면)</summary>
        public static Vec HandPos(double aimDeg, double offDeg, double r, double z, bool mirrored, double? ySquash = null)
        {
            var ys = ySquash ?? Rig("ySquash");
            var a = PoseAngle(aimDeg, offDeg, mirrored) * Math.PI / 180;
            return new Vec(Math.Cos(a) * r, Math.Sin(a) * r * ys - z);
        }
    }
}
