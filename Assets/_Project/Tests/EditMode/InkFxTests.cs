// u0.15.0 잉크 이펙트: 규칙(단계·색·예산·반음) · 설정 저장 · HUD 카운터 시간 · 코드 그림 · 등록표 · 연쇄 이벤트가 Sim 결과를 바꾸지 않음.
using System;
using System.Linq;
using Game.Art;
using Game.Core;
using Game.Runtime;
using Game.Runtime.UI;
using Game.Sim;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace Game.Core.Tests
{
    public class InkFxTests
    {
        // 이 어셈블리는 골든 고정 사본을 읽는다 — 잉크 설정(fx.json ink·sfx.json 새 소리)은 원본 Data/에서 확인한다
        string prevDir;
        [SetUp] public void UseUnityData() { prevDir = Db.DataDir; Db.DataDir = System.IO.Path.Combine(Application.dataPath, "_Project", "Data"); DataReload.ReloadAll(); InkRules.Reset(); }
        [TearDown] public void Restore() { Db.DataDir = prevDir; DataReload.ReloadAll(); InkRules.Reset(); }

        [Test]
        public void TiersFollowFxJson()
        {
            InkRules.Reset();
            Assert.AreEqual(0, InkRules.Tier(1).Index);
            Assert.AreEqual(0, InkRules.Tier(2).Index);
            Assert.AreEqual(1, InkRules.Tier(3).Index);
            Assert.AreEqual(1, InkRules.Tier(5).Index);
            Assert.AreEqual(2, InkRules.Tier(6).Index);
            Assert.AreEqual(3, InkRules.Tier(9).Index);
            Assert.AreEqual(3, InkRules.Tier(40).Index);
            Assert.IsTrue(InkRules.Tier(9).Glow, "폭주 단계만 빛남(가산)");
            Assert.IsFalse(InkRules.Tier(8).Glow);
            Assert.AreEqual(1.15, InkRules.Tier(3).Width, 1e-9, "3~5단계 선 굵기 ×1.15 (u0.19.1 크기 대신 색·외곽선)");
            Assert.IsFalse(InkRules.Tier(6).EdgeScribble, "u0.19.1 가장자리 낙서는 폭주 단계만");
            Assert.IsTrue(InkRules.Tier(9).EdgeScribble);
        }

        [Test]
        public void PitchRisesOneSemitonePerDepthCapped()
        {
            Assert.AreEqual(1, InkRules.Pitch(1), 1e-9);
            Assert.AreEqual(Math.Pow(2, 1 / 12.0), InkRules.Pitch(2), 1e-9);
            Assert.AreEqual(2, InkRules.Pitch(13), 1e-9, "+12반음 = 한 옥타브");
            Assert.AreEqual(2, InkRules.Pitch(50), 1e-9, "최대 +12");
        }

        [Test]
        public void ElementColorsAndBudget()
        {
            Assert.AreEqual(0xff6a1au, InkRules.ElementColor("fire"));
            Assert.AreEqual(0xffd21au, InkRules.ElementColor("lightning"));
            Assert.AreEqual(InkRules.ElementColor("physical"), InkRules.ElementColor("없는원소"));
            Assert.AreEqual(2500, InkRules.Budget("high")); Assert.AreEqual(1200, InkRules.Budget("med")); Assert.AreEqual(500, InkRules.Budget("low"));
            Assert.AreEqual(2500, InkRules.Budget("이상한값"), "모르는 품질 = 높음");
            Assert.Less(InkRules.SplatMax("low"), InkRules.SplatMax("high"));
            Assert.AreEqual(3, InkRules.Overflow(51, 48)); Assert.AreEqual(0, InkRules.Overflow(10, 48));
            Assert.IsFalse(InkRules.ImpactAllowed("low")); Assert.IsTrue(InkRules.ImpactAllowed("high"));
        }

        [Test]
        public void SaturateKeepsGraysAndPushesColors()
        {
            Assert.AreEqual(0x808080u, InkRules.Saturate(0x808080), "회색은 그대로");
            var c = InkRules.Saturate(0xffc8a0);   // 옅은 주황 → 진하게
            double S(uint v) { double r = v >> 16 & 255, g = v >> 8 & 255, b = v & 255, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)); return (mx - mn) / mx; }
            Assert.Greater(S(c), S(0xffc8a0));
            Assert.IsTrue(InkRules.IsPale(0xffffff)); Assert.IsTrue(InkRules.IsPale(0xf0f4ff)); Assert.IsFalse(InkRules.IsPale(0xd8202a));
        }

        [Test]
        public void PrefsLiveInSettingsExtraAndRoundTrip()
        {
            var s = new Settings();
            Assert.AreEqual(1, FxPrefs.Opacity(s)); Assert.AreEqual("high", FxPrefs.Quality(s)); Assert.IsTrue(FxPrefs.ImpactFrame(s));
            FxPrefs.SetOpacity(s, 0.5); FxPrefs.SetQuality(s, "low"); FxPrefs.SetImpactFrame(s, false);
            var json = JsonConvert.SerializeObject(s);
            var back = JsonConvert.DeserializeObject<Settings>(json);
            Assert.AreEqual(0.5, FxPrefs.Opacity(back), 1e-9); Assert.AreEqual("low", FxPrefs.Quality(back)); Assert.IsFalse(FxPrefs.ImpactFrame(back));
            StringAssert.Contains("\"fxOpacity\"", json, "Settings 확장 칸에 저장 (웹 세이브 필드는 그대로)");
        }

        [Test]
        public void CascadeCounterPopsOnTierUpAndHidesAfterGap()
        {
            var c = new CascadeCounter();
            Assert.IsFalse(c.Look().show);
            Assert.IsTrue(c.Hop(1, 0)); Assert.IsFalse(c.Look().show, "깊이 1(첫 타격)은 숨긴다");
            c.Tick(0.1); Assert.IsFalse(c.Hop(2, 0), "같은 단계는 튀지 않음");
            var (show, a, _) = c.Look(); Assert.IsTrue(show, "깊이 2부터 보인다"); Assert.AreEqual(1, a, 1e-9);
            c.Tick(0.05); Assert.Greater(c.Look().scale, 1.0, "처음 보일 때 튄다");
            c.Tick(0.1); Assert.IsTrue(c.Hop(3, 1), "단계가 오르면 튄다");
            Assert.AreEqual(3, c.Depth);
            c.Tick(0.05); Assert.Greater(c.Look().scale, 1.0);
            c.Tick(0.79); Assert.IsTrue(c.Look().show, "0.8초 안에는 보인다");
            c.Tick(0.4); Assert.IsFalse(c.Look().show, "0.8초 끊기면 사라진다");
            c.Hop(1, 0); Assert.AreEqual(1, c.Depth, "새 연쇄는 처음부터");
        }

        [Test]
        public void InkCodeArtExistsAndIsWhiteToTint()
        {
            var sp = InkArt.Splat(96, 3); int opaque = 0; for (int i = 3; i < sp.Px.Length; i += 4) if (sp.Px[i] > 0) opaque++;
            Assert.Greater(opaque, 96 * 96 / 8, "얼룩이 비어 있지 않다");
            var d = InkArt.InkDot(40); Assert.AreEqual(255, d.Px[(20 * 40 + 20) * 4], "방울 가운데는 흰색(물들일 수 있게)");
            Assert.AreEqual(20, d.Px[(20 * 40 + 1) * 4], "방울 테는 검은 펜");
            var src = new Img(16, 16); for (int y = 5; y < 11; y++) for (int x = 5; x < 11; x++) { var i = (y * 16 + x) * 4; src.Px[i] = src.Px[i + 1] = src.Px[i + 2] = src.Px[i + 3] = 255; }
            var o = InkArt.OutlineFx(src, 2); Assert.AreEqual(20, o.Px[(8 * 16 + 4) * 4]); Assert.AreEqual(255, o.Px[(8 * 16 + 8) * 4], "안쪽 색은 그대로");
        }

        [Test]
        public void NewFxKindsRegistered()
        {
            var reg = WorldConfig.I.Prefabs;
            foreach (var k in new[] { "Fx_Lightning", "Fx_InkParticles", "Fx_Invert" })
            {
                Assert.IsTrue(WorldPrefabs.KINDS.Contains(k)); Assert.IsTrue(reg.HasKind(k), k);
            }
            Assert.IsNotNull(reg.Kind("Fx_Lightning").GetComponent<LightningParts>());
            Assert.IsNotNull(reg.Kind("Fx_InkParticles").GetComponent<ParticleSystem>());
            Assert.IsNotNull(WorldConfig.I.InkFont, "손글씨 글꼴 (Gaegu SDF)");
            Assert.IsNotNull(Shader.Find("Game/InkInvert"));
        }

        [Test]
        public void CascadeEventsDoNotTouchSim()
        {
            // 연출 이벤트는 쌓이기만 하고 rng·상태를 건드리지 않는다
            var fx = new SimFx();
            fx.CascadeHop(0, 0, 1, 1, 30, 3, "lightning", "lightning", 2); fx.Combo("천둥 사슬", true, "#ffd21a");
            Assert.AreEqual(2, fx.Events.Count);
            Assert.AreEqual(FxKind.CascadeHop, fx.Events[0].Kind); Assert.AreEqual(3, fx.Events[0].Count); Assert.AreEqual(2, fx.Events[0].Key);
            var off = new SimFx { Enabled = false }; off.CascadeHop(0, 0, 1, 1, 0, 1, "fire", "chain"); Assert.AreEqual(0, off.Events.Count, "봇은 연출 이벤트를 쌓지 않는다");
        }

        [Test]
        public void SfxHasNewSounds()
        {
            var snd = (Newtonsoft.Json.Linq.JObject)Db.Raw("sfx")["sounds"];
            foreach (var k in new[] { "zap_hop", "chain_bind", "spread", "overload", "combo_found" }) Assert.IsNotNull(snd[k], k);
        }

        [Test] public void 경고_영역_안에_선_플레이어를_찾는다()
        {
            // u0.19.2 C5: 원·줄 경고 영역, 시간이 지나면 빠지고 key로 지운다
            var z = new WarnZones();
            z.Circle(5, 5, 2, 1.0);
            Assert.IsTrue(z.Contains(6, 5, 0)); Assert.IsFalse(z.Contains(7.5, 5, 0)); Assert.IsTrue(z.Contains(7.2, 5, 0.3), "몸 반폭만큼 넓혀 본다");
            z.Line(7, 0, 0, 10, 0, 1, double.PositiveInfinity);
            Assert.IsTrue(z.Contains(9, 0.4, 0)); Assert.IsFalse(z.Contains(9, 0.8, 0)); Assert.IsFalse(z.Contains(11, 0, 0), "줄 끝 밖");
            z.Line(7, 0, 3, 10, 3, 1, double.PositiveInfinity);
            Assert.IsFalse(z.Contains(9, 0.4, 0), "같은 key는 바꾼다"); Assert.AreEqual(2, z.Count);
            z.Tick(1.0); Assert.IsFalse(z.Contains(6, 5, 0), "시간이 지난 원은 빠진다");
            z.Clear(7); Assert.AreEqual(0, z.Count);
            Assert.That(InkStyle.PlayerOverWarn, Is.GreaterThan(InkStyle.EnemyWarn + 2), "경고 테두리(+2) 위");
            Assert.That(InkStyle.PlayerOverWarn + 4, Is.LessThan(InkStyle.WorldText), "손 궤적(+4)까지 월드 글자 아래");
        }
    }
}
