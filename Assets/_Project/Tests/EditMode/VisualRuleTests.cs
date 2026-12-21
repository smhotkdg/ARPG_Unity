// u0.19.0 화면 규칙 (docs/art/style-guide.md): 기본 줌 플레이어 키 비율 · 검은 띠 0 · 벽 높이 비율 · 층 순서.
using System.Linq;
using Game.Art;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Core.Tests
{
    public class VisualRuleTests
    {
        ArtStyleKind prev;
        [SetUp] public void Cartoon() { prev = ArtLib.Style; ArtLib.SetStyle(ArtStyleKind.Cartoon); }
        [TearDown] public void Back() { ArtLib.SetStyle(prev); }

        /// <summary>기본 줌(0번)에서 플레이어 키 / 화면 높이 = 6.5~7.5% (u0.19.2). 키 = 게임과 같은 측정(ActorView.RefreshHeight 기준 프레임, 기본 설정 배율)</summary>
        public static double PlayerScreenRatio(float zoom, float aspect = 16f / 9)
        {
            ArtLib.LoadChibi();
            var sp = ArtLib.CartoonBody("s", 0) ?? ArtLib.Chibi("idle_s_0") ?? ArtLib.Code("warrior");   // GameRunner.MakePlayerView와 같은 기준 프레임
            var h = ActorView.MeasureHeightPx(sp, new Game.Core.Settings().PixelCrisp ? 4.0 / 3 : 1.5);   // 기본 설정의 플레이어 배율 (MakePlayerView)
            var screenPx = 540.0 / zoom * CameraRig.WideFit(aspect);   // 화면 세로가 담는 웹 px
            return h / screenPx;
        }
        [Test] public void 기본_줌_플레이어_키는_화면_높이의_9에서_10퍼센트()
        {
            var r = PlayerScreenRatio(Tune.Feel.FreeZoom[0]);
            TestContext.WriteLine($"플레이어 키 비율 {r:P2} (FreeZoom[0] = {Tune.Feel.FreeZoom[0]})");
            Assert.That(r, Is.InRange(InkStyle.PlayerScreenMin, InkStyle.PlayerScreenMax));
            Assert.That(PlayerScreenRatio(Tune.Feel.FreeZoom[1]), Is.GreaterThan(r), "크게 단계는 더 가깝다");
        }

        [Test] public void 검은_띠_없음_화면_전체를_쓰고_바탕은_종이()
        {
            var go = new GameObject("CamTest"); var cam = go.AddComponent<Camera>(); cam.rect = new Rect(0, 0.12f, 1, 0.76f);   // u0.18 화면에 남아 있던 잘린 칸
            try
            {
                var rig = go.AddComponent<CameraRig>(); rig.Setup();
                Assert.That(rig.FreeZoomMode, Is.True, "카툰은 자유 배율");
                Assert.That(cam.rect, Is.EqualTo(new Rect(0, 0, 1, 1)), "띠 0px");
                Assert.That((Vector4)cam.backgroundColor, Is.EqualTo((Vector4)InkStyle.C(InkStyle.OutsidePaper)), "맵 바깥 = 진한 종이");
            }
            finally { Object.DestroyImmediate(go); }
            // 16:9보다 좁은 화면은 세로를 늘려 가로 시야를 지킨다, 넓은 화면은 그대로(가로로 더 보임)
            Assert.That(CameraRig.WideFit(16f / 9), Is.EqualTo(1).Within(1e-4));
            Assert.That(CameraRig.WideFit(21f / 9), Is.EqualTo(1).Within(1e-4));
            Assert.That(CameraRig.WideFit(4f / 3) * 4f / 3, Is.EqualTo(16f / 9).Within(1e-3), "4:3도 가로 시야는 16:9와 같다");
        }

        [Test] public void 벽_높이는_이전의_45퍼센트()
        {
            int th = Textures.TILE_H * 4, oldFace = Textures.WALL_H * 4;
            foreach (var mask in new[] { 0, 5, 10, 15 })
            {
                var sp = ArtLib.InkWall(0, mask, false, false);
                var face = sp.rect.height - th;
                Assert.That(face / oldFace, Is.EqualTo(InkStyle.WallHeightK).Within(0.02), $"mask {mask}");
                Assert.That(sp.rect.width, Is.EqualTo(Textures.TILE_W * 4), "폭(월드 단위) 그대로");
            }
        }

        [Test] public void 이웃_벽_쪽_테는_그리지_않는다()
        {
            // 윗면 오른쪽 위 변 가운데 픽셀: 이웃 없음 = 잉크, y−1 이웃 = 종이
            int w = Textures.TILE_W * 4, th = Textures.TILE_H * 4, h = th + 54;
            Img Wall(int mask) => InkArt.WallInk(w, h, th, mask, false, false, 4.5, InkStyle.Paper, 1);
            byte R(Img o, int x, int y) => o.Px[(y * w + x) * 4];
            int px = w * 3 / 4, py = th / 4;   // 윗면 오른쪽 위 변 가운데
            Assert.That(R(Wall(0), px, py), Is.LessThan(80), "혼자 선 벽은 테가 있다");
            Assert.That(R(Wall(2), px, py), Is.GreaterThan(200), "이어진 쪽은 테 없음 (한 덩어리)");
        }

        [Test] public void 층_순서가_스타일_규칙과_같다()
        {
            var o = InkStyle.Layers.Select(l => l.order).ToArray();
            for (int i = 1; i < o.Length; i++) Assert.That(o[i], Is.GreaterThan(o[i - 1]), $"{InkStyle.Layers[i - 1].name} < {InkStyle.Layers[i].name}");
            Assert.That(InkStyle.Floor, Is.EqualTo(Coords.FLOOR_ORDER));
            Assert.That(Coords.Order(-1e9), Is.GreaterThanOrEqualTo(InkStyle.EntityMin), "개체 깊이 순서는 바닥 장식 위");
            Assert.That(Coords.OrderAt(100, 100, 2), Is.LessThan(InkStyle.MyFx), "큰 맵(100×100)의 개체도 내 이펙트 아래");
            Assert.That(InkStyle.WorldText, Is.GreaterThan(InkStyle.EnemyWarn + 2), "적 경고(선·채움) 위에 글자");
        }

        [Test] public void 바닥_종이_칸에_검은_테두리_없음()
        {
            // 투명 픽셀이 검정이면 필터링 때 칸마다 점선 마름모가 비쳤다
            var img = ArtLib.PaperTile(256, 128, "floor_b0_0"); int clear = 0, dark = 0;
            for (int i = 0; i < img.Px.Length; i += 4) { if (img.Px[i + 3] == 255) continue; clear++; if (img.Px[i] < 200) dark++; }
            Assert.That(clear, Is.GreaterThan(0)); Assert.That(dark, Is.Zero);
        }
    }
}
