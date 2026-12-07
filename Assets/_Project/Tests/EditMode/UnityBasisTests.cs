// u0.9.0 U4b: 웹(TS) 버그를 Unity 쪽에서 고친 동작 — "Unity 기준" 테스트. 웹 골든과 다른 곳은 여기와 Tests/Golden/Unity/ 에만 있다.
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class UnityBasisTests
    {
        // 수정 1: rng 상태 32비트 자르기. 시드 1에서 4,917,760번째 호출부터 웹(상태가 2^53을 넘어 반올림)과 달라진다.
        [Test]
        public void Rng_상태는_32비트_안에_머문다()
        {
            var r = new Rng(1);
            for (int i = 0; i < 5_000_000; i++) { r.Next(); }
            Assert.LessOrEqual(r.State, 4294967295.0);
            // 기대값: 32비트 mulberry32 (python 참조 구현으로 계산). 웹(버그)은 0.41491548670455813, 0.27427606703713536 …
            Assert.AreEqual(0.40637528290972114, r.Next(), 1e-15);
            Assert.AreEqual(0.559682612773031, r.Next(), 1e-15);
            Assert.AreEqual(0.7020467321854085, r.Next(), 1e-15);
            Assert.AreEqual(0.5820808550342917, r.Next(), 1e-15);
        }
        [Test]
        public void Rng_처음_2000개는_웹과_같다()
        {
            // 웹 골든 rng.seq_1 과 같은지 (32비트 자르기가 2^53 전에는 결과를 바꾸지 않음)
            var r = new Rng(1);
            Assert.AreEqual(0.6270739405881613, r.Next(), 0);
            Assert.AreEqual(0.002735721180215478, r.Next(), 0);
        }

        // 수정 2: 유물 연결은 항상 켜짐 (훅·SetRelicHooks 없음)
        [Test]
        public void 유물_이름은_import_없이도_유물_규칙()
        {
            Items.ResetUid();
            var it = Relic.CreateRelic(new Rng(5), 2);
            Assert.AreEqual(Relic.RelicName(it), Items.ItemDisplayName(it));
        }

        // 수정 3: describeRange 부호
        [Test]
        public void 범위_문구에_부호()
        {
            Assert.AreEqual("피해 +8~14%", StatCalc.DescribeRange("damagePct", 8, 14));
            Assert.AreEqual("최대 체력 +8~14", StatCalc.DescribeRange("maxHp", 8, 14));
            Assert.AreEqual("방어도 -5~-2", StatCalc.DescribeRange("armor", -5, -2));
            Assert.AreEqual("화염 피해 +8~14", StatCalc.DescribeRange("fireDamage", 8, 14));   // 원래 '+'가 글자에 박힌 문구는 그대로
        }

        // 수정 4: 설정 null 병합
        [Test]
        public void 저장된_설정의_null은_기본값을_지운다_아님()
        {
            var d = Save.DefaultProfile();
            var saved = Save.ToSaved(d);
            saved["settings"]["shake"] = JValue.CreateNull();
            saved["settings"]["autoPickup"] = JValue.CreateNull();
            var p = Save.FromSaved(saved);
            Assert.AreEqual(d.Settings.Shake, p.Settings.Shake);
            Assert.AreEqual(d.Settings.AutoPickup, p.Settings.AutoPickup);
        }

        // 수정 5: pullPlan 모르는 종류
        [Test]
        public void 모르는_종류는_끌어오지_않는다()
        {
            var plan = RightClick.PullPlan(5, "swarm");
            Assert.AreEqual("target", plan.Who);
            Assert.AreEqual(0, plan.Dist);
            Assert.Greater(RightClick.PullPlan(5, "normal").Dist, 0);
        }
    }
}
