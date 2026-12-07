// 웹 tests/*.test.ts 이식 (12): v019 (view/handAnims 순수 부분)
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/v019.test.ts</summary>
    public class V019Tests
    {
        [SetUp] public void Init() => T.Reset();
        static AnimDef SLASH => HandAnims.Anim("slash");
        static Pose Rest => HandAnims.RestPose("one", null);
        static List<double> Durs(AnimDef d) => d.Phases.Select(p => p.Dur).ToList();
        static double H => (double)HandAnims.HAND["rig"]["layerHystDeg"];

        [Test] public void 이징_끝점과_클램프()
        {
            foreach (var e in new[] { "linear", "quadIn", "quadOut", "cubicIn", "cubicOut", "sineInOut", "bounceOut" })
            {
                T.Close(0, HandAnims.Ease(e, 0), 5); T.Close(1, HandAnims.Ease(e, 1), 5);
                T.Close(0, HandAnims.Ease(e, -1), 5); T.Close(1, HandAnims.Ease(e, 2), 5);
            }
            Assert.Greater(HandAnims.Ease("quadOut", 0.5), 0.5);
            Assert.Less(HandAnims.Ease("cubicIn", 0.5), 0.5);
        }
        [Test] public void lerpPose_양_끝과_중간()
        {
            var a = HandAnims.ZERO_POSE; var b = HandAnims.WithPose(HandAnims.ZERO_POSE, new JsDict<double> { ["ma"] = 90, ["push"] = 4 });
            Assert.AreEqual(a["ma"], HandAnims.LerpPose(a, b, 0)["ma"]);
            Assert.AreEqual(90, HandAnims.LerpPose(a, b, 1)["ma"]);
            T.Close(2, HandAnims.LerpPose(a, b, 0.5)["push"]);
        }
        [Test] public void 단계_경계에서_자세에_닿는다()
        {
            var s = SLASH; var durs = Durs(s); var rest = Rest;
            T.Close(s.Phases[0].Pose["w"], HandAnims.SampleAnim(s, durs, durs[0] - 1e-9, rest, rest).Pose["w"], 2);
            T.Close(s.Phases[1].Pose["w"], HandAnims.SampleAnim(s, durs, durs[0] + durs[1] - 1e-9, rest, rest).Pose["w"], 2);
            var done = HandAnims.SampleAnim(s, durs, 10, rest, rest);
            Assert.IsTrue(done.Done);
            T.Close(rest["w"], done.Pose["w"]);
        }
        [Test] public void 베기_궤적()
        {
            var s = SLASH; var durs = Durs(s); var rest = Rest;
            Assert.AreEqual(-110, s.Phases[0].Pose["w"]);
            Assert.AreEqual(70, s.Phases[1].Pose["w"]);
            Assert.IsFalse(HandAnims.SampleAnim(s, durs, durs[0] * 0.5, rest, rest).Trail);
            Assert.IsTrue(HandAnims.SampleAnim(s, durs, durs[0] + durs[1] * 0.5, rest, rest).Trail);
        }
        [Test] public void 반복_동작은_돈다()
        {
            var d = HandAnims.Anim("dig"); var durs = Durs(d); var tot = durs.Sum(); var rest = Rest;
            var a = HandAnims.SampleAnim(d, durs, 0.05, rest, rest); var b = HandAnims.SampleAnim(d, durs, 0.05 + tot * 3, rest, rest);
            Assert.IsFalse(b.Done);
            T.Close(a.Pose["w"], b.Pose["w"], 4);
        }
        [Test] public void 찌르기_손_반경()
        {
            Assert.LessOrEqual(HandAnims.RestPose("two", null)["mr"], 9);
            Assert.AreEqual(18, HandAnims.Anim("thrust").Phases.First(p => p.Strike == true).Pose["mr"]);
        }
        [Test] public void strike_단계_끝은_타격_시점()
        {
            var fx = Db.Raw("fx");
            foreach (var name in new[] { "slash", "heavy", "thrust", "shoot" })
            {
                var def = HandAnims.Anim(name); double total = 0.5, impact = total * (double)fx["weaponTiming"][name]["impactAt"];
                var d = HandAnims.AttackSchedule(def, total, impact); var si = def.Phases.FindIndex(p => p.Strike == true);
                T.Close(impact, d.Take(si + 1).Sum(), 6);
                T.Close(total, d.Sum(), 6);
            }
        }
        [Test] public void 빨라지면_준비부터_준다()
        {
            var slow = HandAnims.AttackSchedule(SLASH, 0.6, 0.6 * 0.42); var fast = HandAnims.AttackSchedule(SLASH, 0.36, 0.36 * 0.42);
            T.Close(slow[1], fast[1], 6);
            T.Close(SLASH.Phases[1].Dur, fast[1], 6);
            Assert.Less(fast[0], slow[0]);
            Assert.Greater(slow[0] - fast[0], Math.Abs(slow[1] - fast[1]));
        }
        [Test] public void 최소_준비_비율()
        {
            var d = HandAnims.AttackSchedule(SLASH, 0.12, 0.12 * 0.42);
            Assert.GreaterOrEqual(d[0], 0.12 * 0.42 * (double)HandAnims.HAND["rig"]["minWindupShare"] - 1e-9);
            Assert.IsTrue(d.All(x => x >= 0));
        }
        [Test] public void 한_번_재생_비율()
        {
            var d = HandAnims.ScaledSchedule(SLASH, 0.32);
            T.Close(0.32, d.Sum());
            T.Close(SLASH.Phases[0].Dur / SLASH.Phases[1].Dur, d[0] / d[1]);
        }
        [Test] public void 아래쪽은_앞_위쪽은_뒤()
        {
            Assert.IsTrue(HandAnims.HandsInFront(90, false));
            Assert.IsFalse(HandAnims.HandsInFront(-90, true));
        }
        [Test] public void 수평_경계_근처는_직전_유지()
        {
            Assert.IsTrue(HandAnims.HandsInFront(-H / 2, true));
            Assert.IsFalse(HandAnims.HandsInFront(H / 2, false));
            Assert.IsFalse(HandAnims.HandsInFront(180 - H / 2, false));
            Assert.IsTrue(HandAnims.HandsInFront(-180 + H / 2, true));
        }
        [Test] public void 경계_흔들림에도_바뀌는_횟수가_적다()
        {
            bool f = true; int swaps = 0;
            for (int i = 0; i < 200; i++) { var a = Math.Sin(i * 0.7) * (H * 0.8); var n = HandAnims.HandsInFront(a, f); if (n != f) swaps++; f = n; }
            Assert.AreEqual(0, swaps);
            for (int i = 0; i < 200; i++) { var a = Math.Sin(i * 0.7) * (H * 3); var n = HandAnims.HandsInFront(a, f); if (n != f) swaps++; f = n; }
            Assert.Greater(swaps, 0);
        }
        [Test] public void 무기_반전_규칙()
        {
            Assert.IsTrue(HandAnims.WeaponFlipped(180, false));
            Assert.IsFalse(HandAnims.WeaponFlipped(0, true));
            Assert.IsFalse(HandAnims.WeaponFlipped(95, false));
            Assert.IsTrue(HandAnims.WeaponFlipped(85, true));
        }
        [Test] public void 반전_프레임()
        {
            double sw = 32, sh = 6, cell = Math.Ceiling(JsMath.Hypot(32, 6)) + 4; int D = 32;
            var grip = new Vec(5, 2); var tip = new Vec(31, 0);
            foreach (var ang in new double[] { 135, 180, 200, 225, -150 })
            {
                var f = HandAnims.WeaponFrame(ang, true, D);
                Vec Pt(Vec q) { var r = HandAnims.RotPoint(sw, sh, cell, D, f.Frame, q); return new Vec(cell - r.X, r.Y); }
                var g = Pt(grip); var t = Pt(tip);
                var a = Math.Atan2(t.Y - g.Y, t.X - g.X) * 180 / Math.PI;
                var diff = ((a - ang) % 360 + 540) % 360 - 180;
                Assert.Less(Math.Abs(diff), 11.25);
            }
            T.Eq(new { frame = HandAnims.RotFrame(30), flipX = false }, HandAnims.WeaponFrame(30, false));
        }
        [Test] public void 왼쪽_조준_자세_거울()
        {
            var r = HandAnims.HandPos(0, -90, 9, 0, false); var l = HandAnims.HandPos(180, -90, 9, 0, true);
            Assert.Less(r.Y, 0); Assert.Less(l.Y, 0);
        }
        [Test] public void 양손_무기_supportGrip()
        {
            foreach (var kv in (JObject)Db.Raw("weaponAnchors")["weapons"])
            {
                var w = kv.Value;
                if (w["offhand"]?.Value<bool>() == true || w["twoHanded"]?.Value<bool>() != true) continue;
                Assert.IsNotNull(w["supportGrip"], kv.Key);
                Assert.Less((double)w["supportGrip"]["x"], (double)w["size"][0]); Assert.Less((double)w["supportGrip"]["y"], (double)w["size"][1]);
            }
        }
        [Test] public void 스킬_anim_값은_동작으로_이어진다()
        {
            foreach (var a in new[] { "slash", "heavy", "thrust", "shoot", "cast", "hit", "roll", "death" }) Assert.IsNotNull(HandAnims.HAND["anims"][HandAnims.AnimFor(a)], a);
            Assert.AreEqual("shoot_rifle", HandAnims.AnimFor("shoot", true));
            Assert.AreEqual("cast", HandAnims.AnimFor("없는동작"));
            var custom = new AnimDef { Phases = new List<Phase> { new Phase { Name = "x", Dur = 0.1, Pose = new JsDict<double> { ["ma"] = 1 } } } };
            var rest = Rest;
            var mid = HandAnims.SampleAnim(custom, new List<double> { 0.1 }, 0.05, rest, rest).Pose["ma"];
            Assert.Less(mid, rest["ma"]); Assert.Greater(mid, 1);
        }
        [Test] public void 쉬는_자세()
        {
            Assert.AreEqual("none", HandAnims.GripClass(false));
            Assert.AreEqual("rifle", HandAnims.GripClass(true, true, "shoot"));
            Assert.AreEqual("pistol", HandAnims.GripClass(true, false, "shoot"));
            Assert.AreEqual((double)HandAnims.HAND["rest"]["shield"]["oa"], HandAnims.RestPose("one", "shield")["oa"]);
            Assert.AreEqual(HandAnims.RestPose("two", null)["oa"], HandAnims.RestPose("two", "shield")["oa"]);
        }
        [Test] public void 회전본_프레임_번호()
        {
            for (int a = -720; a <= 720; a += 7) { var f = HandAnims.RotFrame(a); Assert.GreaterOrEqual(f, 0); Assert.Less(f, 32); }
            Assert.AreEqual(0, HandAnims.RotFrame(0)); Assert.AreEqual(8, HandAnims.RotFrame(90)); Assert.AreEqual(31, HandAnims.RotFrame(-11.25));
        }
    }
}
