// u0.14.0 카툰(잉크 낙서풍) 그림 처리·스타일 전환 확인
using System.IO;
using System.Linq;
using Game.Art;
using Game.EditorTools;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Core.Tests
{
    public class CartoonArtTests
    {
        /// <summary>w×h 시트에 (x,y,w,h) 검은 테두리·흰 속 사각형들을 그린다</summary>
        static Img Sheet(int w, int h, params (int x, int y, int w, int h)[] boxes)
        {
            var o = new Img(w, h);
            foreach (var b in boxes)
                for (int y = b.y; y < b.y + b.h; y++)
                    for (int x = b.x; x < b.x + b.w; x++)
                    {
                        var i = (y * w + x) * 4; var edge = x - b.x < 3 || y - b.y < 3 || b.x + b.w - x <= 3 || b.y + b.h - y <= 3;
                        byte v = edge ? (byte)20 : (byte)250; o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = v; o.Px[i + 3] = 255;
                    }
            return o;
        }

        [Test]
        public void 덩어리_수가_같으면_읽는_순서대로_이름()
        {
            var s = Sheet(300, 200, (10, 10, 60, 80), (110, 20, 60, 70), (210, 10, 60, 80), (10, 110, 60, 80), (110, 110, 60, 80), (210, 110, 60, 80));
            var a = CartoonSheet.Assign(s, 3, 2, new[] { "a", "b", "c", "d", "e", "f" });
            Assert.AreEqual(6, a.found.Count); Assert.IsEmpty(a.missing);
            Assert.AreEqual("b", a.found[1].name); Assert.Less(a.found[1].rect.X, 115); Assert.Greater(a.found[1].rect.X, 100);
        }

        [Test]
        public void 칸이_빠지면_격자로_어느_키가_빠졌는지_안다()
        {
            // 3×2 중 5번째(총)가 빠진 시트
            var s = Sheet(300, 200, (10, 10, 60, 80), (110, 10, 60, 80), (210, 10, 60, 80), (10, 110, 60, 80), (210, 110, 60, 80));
            var a = CartoonSheet.Assign(s, 3, 2, new[] { "a", "b", "c", "d", "gun", "f" });
            Assert.AreEqual(5, a.found.Count);
            CollectionAssert.AreEqual(new[] { "gun" }, a.missing);
            Assert.AreEqual("f", a.found[4].name);
        }

        [Test]
        public void 여백_자르기와_발_피벗()
        {
            var s = Sheet(100, 100, (30, 20, 40, 60));
            var c = CartoonSheet.ProcessCell(s, new IRect(0, 0, 100, 100), "height", 200, 120, "foot", 2);
            Assert.IsFalse(c.Empty);
            Assert.AreEqual(120, c.Image.H);
            Assert.AreEqual(0.5, c.PivotX, 0.05);
            Assert.Greater(c.PivotY, 0.9);   // 발 = 아래쪽
        }

        [Test]
        public void 줄이기는_알파_테두리에_검은_띠가_없다()
        {
            var s = new Img(4, 4);
            for (int i = 0; i < 16; i++) if (i % 4 < 2) { s.Px[i * 4] = 255; s.Px[i * 4 + 1] = 255; s.Px[i * 4 + 2] = 255; s.Px[i * 4 + 3] = 255; }
            var o = CartoonSheet.Resize(s, 2, 2);
            Assert.AreEqual(255, o.Px[0]); Assert.AreEqual(255, o.Px[3]);
            Assert.AreEqual(0, o.Px[7]);   // 오른쪽 칸은 투명
        }

        [Test]
        public void 부드러운_4배와_잉크_필터는_흑백()
        {
            var s = new Img(8, 8);
            for (int y = 2; y < 7; y++) for (int x = 1; x < 7; x++) { var i = (y * 8 + x) * 4; s.Px[i] = 200; s.Px[i + 1] = 120; s.Px[i + 2] = 40; s.Px[i + 3] = 255; }
            var up = CartoonSheet.Smooth4x(s);
            Assert.AreEqual(32, up.W); Assert.AreEqual(32, up.H);
            var ink = InkArt.InkFilter(up);
            Assert.IsTrue(InkArt.IsGrayscale(ink));
            Assert.AreEqual(24, ink.Px[(16 * 32 + 5) * 4]);   // 왼쪽 가장자리 = 펜 선
        }

        [Test]
        public void 종이는_이음새가_없다()
        {
            var p = InkArt.Paper(128, 3);
            double diff = 0;
            for (int y = 0; y < 128; y++) diff += System.Math.Abs(p.Px[(y * 128) * 4] - p.Px[(y * 128 + 127) * 4]);
            Assert.Less(diff / 128, 6);
        }

        [Test]
        public void 선_굵기_재기와_굵게()
        {
            var s = Sheet(60, 60, (5, 5, 50, 50));
            Assert.AreEqual(3, InkStroke.Measure(s), 0.01);
            Assert.AreEqual(5, InkStroke.Measure(InkStroke.Thicken(s, 1)), 1.01);
        }

        [Test]
        public void 처리_도구는_시트를_잘라_상태표를_쓴다()
        {
            var root = Path.Combine(Path.GetTempPath(), "cartoon_test_" + System.Guid.NewGuid().ToString("N"));
            var src = Path.Combine(root, "src"); var outDir = Path.Combine(root, "out");
            Directory.CreateDirectory(Path.Combine(src, "player"));
            File.WriteAllText(Path.Combine(src, "layout.json"), "{\"categories\":{\"player\":{\"fit\":\"height\",\"target\":[64,64]}},\"sheets\":[{\"file\":\"player/hands\",\"category\":\"player\",\"cols\":2,\"rows\":2,\"names\":[\"hand_open\",\"hand_fist\",\"hand_grip\",\"hand_point\"]},{\"file\":\"player/nothing\",\"category\":\"player\",\"names\":[\"x\"]}]}");
            var s = Sheet(200, 200, (10, 10, 70, 70), (110, 10, 70, 70), (10, 110, 70, 70));
            File.WriteAllBytes(Path.Combine(src, "player", "hands.png"), Png.Encode(s.W, s.H, s.Px));
            try
            {
                var rows = CartoonTools.Process(src, outDir, false);
                Assert.AreEqual("있음", rows.First(r => r.Key == "hand_open").State);
                Assert.AreEqual("없음(빠짐)", rows.First(r => r.Key == "hand_point").State);
                Assert.AreEqual("없음", rows.First(r => r.Key == "x").State);
                Assert.IsTrue(File.Exists(Path.Combine(outDir, "player", "hand_fist.png")));
                Assert.IsTrue(File.Exists(Path.Combine(outDir, "player", "hand_fist.json")));
            }
            finally { Directory.Delete(root, true); }
        }

        [Test]
        public void 스타일_전환_그림_크기는_월드_단위가_같다()
        {
            var before = ArtLib.Style;
            try
            {
                ArtLib.SetStyle(ArtStyleKind.Pixel);
                var p = ArtLib.Code("mummy_laborer"); var ps = p.bounds.size;
                Assert.AreEqual(64, p.pixelsPerUnit);
                ArtLib.SetStyle(ArtStyleKind.Cartoon);
                var c = ArtLib.Code("mummy_laborer");
                Assert.AreEqual(ps.y, c.bounds.size.y, 0.02f);
                Assert.AreEqual(FilterMode.Bilinear, c.texture.filterMode);
                var sh = ArtLib.Code("shadow"); Assert.IsNotNull(sh);
                // 몸체도 4배·PPU 256
                var body = ArtLib.Chibi("idle_se_0"); Assert.AreEqual(256, body.pixelsPerUnit); Assert.AreEqual(192, body.rect.width);
            }
            finally { ArtLib.SetStyle(before); }
        }
    }
}
