// u0.19.1 이펙트 잉크 규율: 피해 숫자 3줄 · 얼룩 24개 · 외곽선 없는 줄 이펙트 0 · 큰 이펙트 12개 예산 · 크기 단계.
using Game.Runtime;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class InkDisciplineTests
    {
        // 이 어셈블리는 GoldenData 고정 사본을 읽는다. 화면 규율 값은 실제 Data/를 본다 (FxSheetTests와 같음)
        string prevDir;
        [OneTimeSetUp] public void UseLiveData() { prevDir = Db.DataDir; Db.DataDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(GoldenDataFixture.GoldenDir, "..", "..", "Data")); DataReload.ReloadAll(); InkRules.Reset(); }
        [OneTimeTearDown] public void Restore() { Db.DataDir = prevDir; DataReload.ReloadAll(); InkRules.Reset(); }

        [Test]
        public void 같은_대상_피해_숫자는_3줄까지만_쌓인다()
        {
            var st = new NumberStacks<object>();
            NumberStacks<object>.Line first = null;
            for (int i = 0; i < 10; i++) { var l = st.Push(7, new object(), i * 0.1); if (i == 0) first = l; }
            Assert.AreEqual(3, st.Count(7));
            Assert.GreaterOrEqual(first.KilledAt, 0, "넘친 가장 오래된 줄은 사라지는 중이어야 한다");
            Assert.AreEqual(0, st.Count(8), "다른 대상은 따로 센다");
            var a = st.Push(8, new object(), 0); var b = st.Push(8, new object(), 0);
            Assert.AreEqual(st.LineH, a.LiftTo, 1e-9, "이전 숫자는 한 줄 위로 밀린다"); Assert.AreEqual(0, b.LiftTo, 1e-9);
            st.Remove(a); st.Remove(b); Assert.AreEqual(0, st.Count(8));
        }

        [Test]
        public void 같은_대상_합치기_창은_0점25초()
        {
            Assert.AreEqual(0.25, (double)Combat.COMBAT_CFG["damageNumbers"]["mergeWindow"], 1e-9);
            var m = new DamageMerger();
            Assert.AreEqual("new", m.Add(1, 10, 0).Action);
            Assert.AreEqual("update", m.Add(1, 10, 0.24).Action);
            Assert.AreEqual("new", m.Add(1, 10, 0.3).Action);
        }

        [Test]
        public void 바닥_얼룩은_화면에_24개_이하_수명_4초()
        {
            foreach (var q in new[] { "low", "med", "high" }) Assert.LessOrEqual(InkRules.SplatMax(q), 24, q);
            Assert.AreEqual(4, InkRules.SplatFade, 1e-9);
            Assert.AreEqual(1, InkRules.SplatKillDrops, "처치 = 큰 얼룩 1 + 작은 방울 1 (u0.19.2 2 → 1)");
            Assert.IsFalse(InkRules.SplatOnHit, "맞을 때는 바닥 얼룩 없음");
            Assert.AreEqual(0.5, InkRules.SplatSpread, 1e-9);
        }

        [Test]
        public void 얼룩_색은_채도를_70퍼센트로_낮춘다()
        {
            uint fire = 0xff4010, s = InkRules.Saturate(fire), m = InkRules.StainColor(fire);
            double Sat(uint c) { double r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255, mx = System.Math.Max(r, System.Math.Max(g, b)), mn = System.Math.Min(r, System.Math.Min(g, b)); return mx <= 0 ? 0 : (mx - mn) / mx; }
            Assert.Less(Sat(m), Sat(s));
            Assert.AreEqual(InkRules.StainColor(0x808080), InkRules.StainColor(0xa0a0a0), "무채색 피격은 같은 피 색");
        }

        [Test]
        public void 외곽선_없는_줄_이펙트는_0개()
        {
            int bad = 0;
            foreach (var name in InkRules.LineEffects)
                foreach (var w in new[] { 1.0, 1.5, 4, 12 })
                {
                    var l = InkRules.LineFor(name, w);
                    if (!(l.Outline > l.Body && l.Body >= l.Core && l.Core > 0)) bad++;
                }
            Assert.AreEqual(0, bad);
            var bolt = InkRules.BoltInk(1); Assert.AreEqual(4, bolt.Outline, 1e-9); Assert.AreEqual(2, bolt.Core, 1e-9);
        }

        [Test]
        public void 큰_이펙트는_8개까지_넘치면_오래된_것부터_사라진다()
        {
            var b = new BigFxBudget<object> { Max = InkRules.BigMax, FadeSec = InkRules.BigFade };
            Assert.AreEqual(8, b.Max);   // u0.19.2 12 → 8 (플레이 점검: 난잡) Assert.AreEqual(0.15, b.FadeSec, 1e-9);
            var items = new object[20]; for (int i = 0; i < 20; i++) { items[i] = new object(); b.Add(items[i]); }
            Assert.AreEqual(8, b.Live); Assert.AreEqual(12, b.Dying);
            Assert.IsTrue(b.Fading(items[0], out var k0)); Assert.AreEqual(1, k0, 1e-6);
            Assert.IsFalse(b.Fading(items[19], out _), "새 것은 사라지지 않는다");
            b.Tick(0.075); b.Fading(items[0], out var k1); Assert.AreEqual(0.5, k1, 1e-3);
            b.Tick(0.1); b.Fading(items[0], out var k2); Assert.AreEqual(0, k2, 1e-6);
            b.Gone(items[0]); Assert.IsFalse(b.Fading(items[0], out _)); Assert.AreEqual(11, b.Dying);
        }

        [Test]
        public void 크기_단계_값()
        {
            // u0.19.2 한 단계 작게: 타격 0.6 → 0.45, 화면 상한 35% → 25%, 시트 그림 0.75배 (범위 그림은 그대로)
            Assert.AreEqual(0.45, InkRules.HitBodyShare, 1e-9);
            Assert.AreEqual(0.25, InkRules.MaxScreenShare, 1e-9);
            Assert.AreEqual(0.75, InkRules.SheetScale("spark"), 1e-9);
            Assert.AreEqual(1, InkRules.SheetScale("ring"), 1e-9, "고리는 판정 범위라 줄이지 않는다");
            // 연쇄 단계는 크기보다 색·외곽선으로: 굵기 배율 1.5 이하, 가장자리 낙서는 폭주 단계만
            foreach (var t in InkRules.Tiers)
            {
                Assert.LessOrEqual(t.Width, 1.5, t.Name);
                Assert.AreEqual(t.Glow, t.EdgeScribble, t.Name + " 가장자리 낙서는 폭주(glow) 단계만");
            }
        }
    }
}
