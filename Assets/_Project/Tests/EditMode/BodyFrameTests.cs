// u0.16.2 카툰 몸통 프레임 자동 (한 벌 같은 배율·같은 발 기준선·걷기 N−1 프레임) · 표정 규칙
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Art;
using Game.Runtime;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Game.Core.Tests
{
    public class BodyFrameTests : ViewTestBase
    {
        /// <summary>발 기준점(ay)에 아랫변이 닿는 검은 테두리 + 흰 속 사각형</summary>
        static FrameIn Box(int canvasW, int canvasH, int x, int w, int h, int ay)
        {
            var img = new Img(canvasW, canvasH);
            for (int y = ay - h; y < ay; y++) for (int xx = x; xx < x + w; xx++)
            {
                var edge = y < ay - h + 3 || y >= ay - 3 || xx < x + 3 || xx >= x + w - 3; var p = (y * canvasW + xx) * 4;
                byte c = edge ? (byte)0 : (byte)255; img.Px[p] = c; img.Px[p + 1] = c; img.Px[p + 2] = c; img.Px[p + 3] = 255;
            }
            return new FrameIn { Image = img, AnchorX = x + w / 2.0, AnchorY = ay };
        }
        static int Bottom(Img s) { for (int y = s.H - 1; y >= 0; y--) for (int x = 0; x < s.W; x++) if (s.Px[(y * s.W + x) * 4 + 3] > 128) return y + 1; return 0; }

        [Test]
        public void 한_벌은_같은_배율이고_발_기준선이_1px_안에서_같다()
        {
            // 키가 다른 프레임 3개 (100·80·120 px), 발 기준점 위치도 다르다
            var frames = new List<FrameIn> { Box(256, 256, 40, 60, 100, 220), Box(256, 256, 70, 90, 80, 200), Box(256, 256, 30, 50, 120, 240) };
            var k = 0.37;
            var outs = BodyFrames.ProcessSet(frames, k, 2, false);
            for (int i = 0; i < outs.Count; i++)
            {
                var o = outs[i]; var srcH = new[] { 100, 80, 120 }[i];
                // 같은 배율: 결과 키 = 원래 키 × k (±1px)
                var vis = Bottom(o.Image) - CartoonSheet.OpaqueBounds(o.Image).Value.Y;
                Assert.AreEqual(srcH * k, vis, 1.0, $"프레임 {i} 키");
                // 발 기준선: 피벗 y × 높이 = 그림 아랫변 (±1px)
                Assert.AreEqual(Bottom(o.Image), o.PivotY * o.Image.H, 1.0, $"프레임 {i} 발 기준선");
            }
        }

        [Test]
        public void 실제_몸통_세트는_같은_배율_같은_발_기준선()
        {
            ArtLib.SetStyle(ArtStyleKind.Cartoon);
            var set = CartoonBody.Current;
            if (set == null) Assert.Ignore("카툰 몸통 세트 없음 (body_index.json)");
            var dir = Path.Combine(ArtLib.CartoonDir, "player");
            var idx = JObject.Parse(File.ReadAllText(Path.Combine(dir, "body_index.json")));
            var name = set.Name; var scale = (double)idx["sets"][name]["scale"];
            Assert.Greater(scale, 0);
            int n = 0;
            foreach (var st in set.States)
                foreach (var d in st.Value.Frames)
                    for (int i = 0; i < d.Value; i++)
                    {
                        var key = set.Key(d.Key, st.Key, i); var jp = Path.Combine(dir, key + ".json");
                        Assert.IsTrue(File.Exists(jp), key);
                        var j = JObject.Parse(File.ReadAllText(jp));
                        Assert.AreEqual(name, (string)j["set"], key + " 세트");
                        // 같은 배율 → 같은 PPU (세트 안 모든 키)
                        var sp = CartoonBody.Sprite(key); Assert.IsNotNull(sp, key);
                        Assert.AreEqual(CartoonBody.Sprite(set.RefKey).pixelsPerUnit, sp.pixelsPerUnit, 1e-4, key + " PPU");
                        // 발 기준선: 원본 발 기준점(512² 프레임 448)과 결과 피벗이 같은 자리 → 결과 발 y ≥ 보이는 아랫변 − 1px
                        var a = (JObject)j["anchors"]; var footY = (double)a["foot"][1];
                        var tex = sp.texture; Assert.LessOrEqual(Math.Abs(footY - (double)j["pivot"][1] * tex.height), 1.0, key);
                        n++;
                    }
            Assert.Greater(n, 0);
            // 대기 0번 키는 방향마다 ±3% 안 (5방향 같은 높이로 맞춘 그림)
            var tops = new[] { "s", "se", "e", "ne", "n" }.Select(d => CartoonBody.Anchor(CartoonBody.RestKey(d))).Where(a => a != null).Select(a => -a.Top).ToList();
            Assert.Less(tops.Max() / tops.Min(), 1.06, "방향별 키 차이");
        }

        [Test]
        public void 걷기는_모든_걷기_프레임을_쓴다()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, BodyFrames.WalkCycle(9, false), "기본 시트: 0 = 대기, 1…N−1 = 걷기");
            CollectionAssert.AreEqual(Enumerable.Range(0, 9).ToArray(), BodyFrames.WalkCycle(9, true), "걷기 전용 시트");
            CollectionAssert.AreEqual(new[] { 1, 2 }, BodyFrames.WalkCycle(3, false), "옛 3칸 시트");
            // 거리 기반: 보폭마다 한 칸, 한 바퀴에 모든 칸
            var seen = new HashSet<int>();
            for (int s = 0; s < 8; s++) seen.Add(BodyFrames.WalkIndex(s * 7.0 + 0.1, 7, 8));
            Assert.AreEqual(8, seen.Count);

            // 실제 세트로 CartoonBodyAnim을 돌려 본다
            ArtLib.SetStyle(ArtStyleKind.Cartoon);
            var set = CartoonBody.Current; if (set == null) Assert.Ignore("카툰 몸통 세트 없음");
            foreach (var d in new[] { "s", "se", "e", "ne", "n" })
            {
                var anim = new CartoonBodyAnim(); var keys = new HashSet<string>(); int steps = 0; anim.OnStep = () => steps++;
                var stride = Tune.Rig.CartoonStridePx;
                for (int f = 0; f < 200; f++) keys.Add(anim.Pick(set, d, 0.016, true, stride, false, 0, 0.45, false));
                var walkState = set.Has("walk") ? "walk" : "default";
                var cyc = BodyFrames.WalkCycle(set.Count(d, walkState), set.Has("walk"));
                Assert.AreEqual(cyc.Length, keys.Count, $"{d}: 걷기 프레임 {keys.Count}/{cyc.Length}");
                Assert.Greater(steps, 0, $"{d}: 발소리");
                // 멈추면 양발 붙은 프레임을 잠깐 거쳐 대기로
                anim.Pick(set, d, 0.016, false, 0, false, 0, 0.45, false);
                Assert.AreEqual(walkState, anim.State, $"{d}: 멈춤 직후 양발 붙은 프레임");
                for (int f = 0; f < 20; f++) anim.Pick(set, d, 0.016, false, 0, false, 0, 0.45, false);
                Assert.AreEqual("idle", anim.State, $"{d}: 대기로 돌아옴");
            }
        }

        [Test]
        public void 공격_프레임은_타격_순간에_hit_프레임()
        {
            Assert.AreEqual(4, BodyFrames.AttackFrame(0.45, 0.45, 9, 4));
            Assert.AreEqual(0, BodyFrames.AttackFrame(0, 0.45, 9, 4));
            Assert.AreEqual(8, BodyFrames.AttackFrame(1, 0.45, 9, 4));
            int prev = -1; for (int i = 0; i <= 20; i++) { var f = BodyFrames.AttackFrame(i / 20.0, 0.3, 9, 4); Assert.GreaterOrEqual(f, prev); prev = f; }
        }

        [Test]
        public void 기준점이_몸_안에_있다()
        {
            ArtLib.SetStyle(ArtStyleKind.Cartoon);
            var set = CartoonBody.Current; if (set == null) Assert.Ignore("카툰 몸통 세트 없음");
            foreach (var d in new[] { "s", "se", "e", "ne", "n" })
            {
                var a = CartoonBody.Anchor(CartoonBody.RestKey(d)); Assert.IsNotNull(a, d);
                Assert.Less(a.Top, a.ChestY, d); Assert.Less(a.ChestY, 0, d + " 가슴은 발 위");
                Assert.Less(a.SideL, a.SideR, d);
                if (d != "ne" && d != "n") { Assert.IsNotNull(a.Face, d + " 얼굴"); Assert.Less(a.Face.Value.yMax, 0, d); Assert.Greater(a.Face.Value.yMin, a.Top, d + " 얼굴이 머리 위로"); }
            }
        }

        [Test]
        public void 표정과_머플러는_방향과_세트를_따른다()
        {
            ArtLib.SetStyle(ArtStyleKind.Cartoon);
            if (CartoonBody.Current == null || !CartoonOverlay.FacesAvailable) Assert.Ignore("표정·몸통 그림 없음");
            var go = Spawn("Player"); var fx = new GameObject("~fx"); made.Add(fx);
            var v = new ActorView(go.GetComponent<ActorParts>(), ArtLib.Chibi("idle_se_0"), 1.5);
            var parts = go.GetComponent<HandRigParts>();
            Assert.IsNotNull(parts.Face, "프리팹에 Face"); Assert.IsNotNull(parts.FaceMask, "프리팹에 FaceMask"); Assert.IsNotNull(parts.Scarf, "프리팹에 Scarf");
            var rig = new HandRigView(v, parts, fx.transform); rig.SetEquipment(null, null, null);
            foreach (var (dx, dy, show) in new[] { (0.0, 1.0, true), (1.0, 1.0, true), (1.0, 0.0, true), (1.0, -1.0, false), (0.0, -1.0, false) })
            {
                var st = new RigState { Face = new Vec(dx, dy), Aim = new Vec(dx, dy) };
                for (int k = 0; k < 8; k++) rig.Update(0.25, st);
                Assert.AreEqual(show, parts.Face.enabled, $"({dx},{dy}) {rig.Draw} 표정");
                Assert.AreEqual(show, parts.FaceMask.enabled, $"({dx},{dy}) 가리개");
                Assert.Greater(parts.Face.sortingOrder, parts.FaceMask.sortingOrder);
            }
            if (CartoonBody.Current.Scarf) Assert.IsTrue(parts.Scarf.enabled, "빨강이 있으면 머플러 꼬리");
            rig.FaceEvent("hit"); rig.Update(0.01, new RigState { Face = new Vec(0, 1), Aim = new Vec(0, 1) });
            Assert.AreEqual("hurt", rig.Overlay.CurrentFace);
            // 도트 스타일이면 모두 꺼진다
            ArtLib.SetStyle(ArtStyleKind.Pixel); rig.Update(0.01, new RigState { Face = new Vec(0, 1), Aim = new Vec(0, 1) });
            Assert.IsFalse(parts.Face.enabled); Assert.IsFalse(parts.Scarf.enabled);
        }
    }

    public class FaceRuleTests
    {
        static FaceRules Rules() => FaceRules.Load(Path.Combine(Application.dataPath, "_Project", "Data"));

        [Test]
        public void 기본은_neutral_공격은_determined()
        {
            var r = Rules();
            Assert.AreEqual("neutral", r.Pick(new FaceRules.State { HpFrac = 1 }, 0));
            Assert.AreEqual("determined", r.Pick(new FaceRules.State { HpFrac = 1, Attacking = true }, 0));
        }

        [Test]
        public void 이벤트는_정해진_시간만큼()
        {
            var r = Rules(); var s = new FaceRules.State { HpFrac = 1 };
            foreach (var (ev, face, sec) in new[] { ("hit", "hurt", 0.3), ("pickup", "happy", 0.6), ("levelUp", "excited", 1.0), ("crit", "smug", 0.4) })
            {
                r.Reset(); r.Trigger(ev, 10);
                Assert.AreEqual(face, r.Pick(s, 10 + sec - 0.01), ev);
                Assert.AreEqual("neutral", r.Pick(s, 10 + sec + 0.01), ev + " 끝");
            }
        }

        [Test]
        public void 우선순위()
        {
            var r = Rules();
            r.Trigger("hit", 0); r.Trigger("pickup", 0); r.Trigger("crit", 0); r.Trigger("levelUp", 0);
            Assert.AreEqual("knocked_out", r.Pick(new FaceRules.State { Dead = true, Stunned = true, Attacking = true, HpFrac = 0.1 }, 0.1));
            Assert.AreEqual("dizzy", r.Pick(new FaceRules.State { Stunned = true, Attacking = true, HpFrac = 0.1 }, 0.1));
            Assert.AreEqual("hurt", r.Pick(new FaceRules.State { Attacking = true, HpFrac = 0.1 }, 0.1));
            Assert.AreEqual("excited", r.Pick(new FaceRules.State { Attacking = true, HpFrac = 0.1 }, 0.35));
            Assert.AreEqual("scared", r.Pick(new FaceRules.State { Attacking = true, HpFrac = 0.2 }, 2));
            Assert.AreEqual("determined", r.Pick(new FaceRules.State { Attacking = true, HpFrac = 0.3 }, 2));
        }

        [Test]
        public void 규칙의_표정_그림이_모두_있다()
        {
            var r = Rules();
            var faces = r.Rules.Select(x => x.Face).Concat(new[] { r.Default }).Distinct();
            var dir = Path.Combine(ArtLib.CartoonDir, "faces");
            if (!Directory.Exists(dir)) Assert.Ignore("표정 그림 없음");
            foreach (var f in faces) Assert.IsTrue(File.Exists(Path.Combine(dir, "face_" + f + ".png")), f);
        }
    }
}
