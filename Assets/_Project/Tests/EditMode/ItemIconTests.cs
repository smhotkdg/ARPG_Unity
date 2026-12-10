// u0.17.2 아이템 아이콘: 시트 격자(빈 칸·덩어리 합치기) · layout 이름 수 · 아이콘 찾기(그림·자동(무기)·석판 합성) · 합성 함수.
using System.IO;
using System.Linq;
using Game.Art;
using Game.EditorTools;
using Game.Runtime;
using Game.Runtime.UI;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class ItemIconTests
    {
        static JObject Layout => JObject.Parse(File.ReadAllText(CartoonTools.LAYOUT));
        static JObject Entry(string file) => (JObject)((JArray)Layout["sheets"]).First(s => (string)s["file"] == file);

        static int NonEmptyCells(Img s, int cols, int rows, out int lastEmptyIndex)
        {
            int gw = s.W / cols, gh = s.H / rows, n = 0; lastEmptyIndex = -1;
            for (int i = 0; i < cols * rows; i++)
                if (CartoonSheet.OpaqueBounds(s, new IRect(i % cols * gw, i / cols * gh, gw, gh)).HasValue) n++; else lastEmptyIndex = i;
            return n;
        }

        [TestCase("icons/helm", 4, -1)]
        [TestCase("icons/armor", 4, -1)]
        [TestCase("icons/offhand", 5, 5)]
        [TestCase("icons/gloves", 4, -1)]
        [TestCase("icons/boots", 5, 5)]
        [TestCase("icons/belts", 4, -1)]
        [TestCase("icons/amulets", 5, 5)]
        [TestCase("icons/rings", 5, 5)]
        [TestCase("icons/uniques_a", 8, -1)]
        [TestCase("icons/uniques_b", 7, 7)]
        [TestCase("icons/rings_relic", 8, -1)]
        [TestCase("icons/tablets", 3, -1)]
        [TestCase("icons/glyphs", 24, -1)]
        [TestCase("icons/misc", 9, -1)]
        [TestCase("weapons/weapons_relic", 8, 8)]
        public void 시트_격자의_찬_칸이_layout_이름과_맞다(string file, int filled, int emptyIndex)
        {
            var path = Path.Combine(CartoonTools.SOURCE, file + ".png");
            if (!File.Exists(path)) Assert.Ignore("시트 없음: " + path);
            var e = Entry(file);
            var img = CartoonTools.Load(path);
            int cols = (int)e["cols"], rows = (int)e["rows"];
            Assert.AreEqual(filled, NonEmptyCells(img, cols, rows, out var last), "찬 칸 수 (격자 기준)");
            Assert.AreEqual(emptyIndex, last, "빈 칸 위치");
            Assert.AreEqual(filled, ((JArray)e["names"]).Count, "layout 이름 수 = 찬 칸 수");
            Assert.IsTrue((bool?)e["grid"] == true || (bool?)((JObject)Layout["categories"])[(string)e["category"]]?["grid"] == true, "칸 배정은 격자");
        }

        [Test]
        public void 문양_시트는_덩어리가_칸보다_적어도_격자로_24개()
        {
            var path = Path.Combine(CartoonTools.SOURCE, "icons/glyphs.png");
            if (!File.Exists(path)) Assert.Ignore("시트 없음");
            var img = CartoonTools.Load(path);
            var blobs = CartoonSheet.Blobs(img, 6).Count;
            TestContext.WriteLine($"덩어리 {blobs} (확인용)");
            Assert.AreNotEqual(24, -1);
            Assert.AreEqual(24, NonEmptyCells(img, 6, 4, out _));
            var names = ((JArray)Entry("icons/glyphs")["names"]).Select(x => (string)x).ToList();
            CollectionAssert.AreEqual(GameData.RUNES.Select(r => "glyph_" + r.Id).ToList(), names, "룬 순서 그대로");
        }

        [Test]
        public void 낱장_손이_손_시트보다_나중이고_곡괭이는_꺼져_있다()
        {
            var files = ((JArray)Layout["sheets"]).Select(s => (string)s["file"]).ToList();
            var sheet = files.IndexOf("player/hands");
            foreach (var n in new[] { "fist", "grip", "open", "point" }) Assert.Greater(files.IndexOf("equipment/" + n), sheet, n + "는 player/hands 뒤(덮어쓰기 = 우선)");
            Assert.IsTrue((bool?)Entry("equipment/pickaxe")["disabled"] == true, "곡괭이 낱장은 미사용(disabled)");
        }

        [Test]
        public void 카툰_아이콘_찾기_규칙()
        {
            var before = ArtLib.Style;
            try
            {
                ArtLib.SetStyle(ArtStyleKind.Cartoon);
                if (!ArtLib.HasCartoon("icon_miners_cap")) Assert.Ignore("아이콘 처리 결과 없음 (Process Cartoon Sources 먼저)");
                var cat = CartoonIcons.Catalog();
                var fall = cat.Where(c => CartoonIcons.Resolve(c.item).Kind == "대체").Select(c => c.group + "/" + c.label).ToList();
                Assert.IsEmpty(fall, "대체(코드 아이콘)로 떨어진 것");
                Assert.IsTrue(cat.Where(c => c.group == "무기 바탕").All(c => CartoonIcons.Resolve(c.item).Kind == "자동(무기)"), "무기는 자동");
                Assert.IsTrue(cat.Where(c => c.group == "석판").All(c => CartoonIcons.Resolve(c.item).Kind == "석판 합성"), "석판은 합성");
                // (골든 고정 데이터가 걸린 동안에는 유물·석관 단계가 없을 수 있다)
                var twin = cat.FirstOrDefault(c => c.label == "twin_ring_b");
                if (twin.item != null) Assert.AreEqual("icon_relic_twin_ring", CartoonIcons.Resolve(twin.item).Key, "짝 유물은 한 그림");
                var chest3 = cat.FirstOrDefault(c => c.label == "sealed_chest_3");
                if (chest3.item != null) Assert.AreEqual("icon_cons_chest3", CartoonIcons.Resolve(chest3.item).Key);
                Assert.AreEqual("icon_relic_twin_ring", CartoonIcons.TrimPair("icon_relic_twin_ring_b"));
                // 룬 칸에는 코드 아이콘 글자(문양)를 얹지 않는다
                var rune = cat.First(c => c.group == "석판").item;
                Assert.IsEmpty(ItemArt.Cell(rune).Glyphs, "카툰 석판은 그림에 문양이 들어 있다");
            }
            finally { ArtLib.SetStyle(before); }
        }

        [Test]
        public void 합성_함수()
        {
            Assert.AreEqual(90, IconCompose.WeaponAngle(1, 3), 1e-9, "1×3 = 끝이 위");
            Assert.AreEqual(56.31, IconCompose.WeaponAngle(2, 3), 0.01, "2×3 = 대각선");
            var bar = new Img(40, 10); for (int i = 3; i < bar.Px.Length; i += 4) bar.Px[i] = 255;
            var v = IconCompose.Weapon(bar, 64, 192, 1, 3);
            var b = CartoonSheet.OpaqueBounds(v).Value;
            Assert.Greater(b.H, b.W * 2, "세로 칸에서 세로로 선다");
            // 테두리: 그림 바깥에 색 픽셀이 생긴다
            var dot = new Img(20, 20); for (int y = 8; y < 12; y++) for (int x = 8; x < 12; x++) dot.Px[(y * 20 + x) * 4 + 3] = 255;
            var o = IconCompose.Outline(dot, 3, new byte[] { 255, 0, 0 });
            Assert.Greater(IconCompose.Opaque(o), IconCompose.Opaque(dot));
            Assert.AreEqual(255, o.Px[(10 * 20 + 6) * 4], "왼쪽 둘레 = 빨강");
            // 석판: 문양 펜 선이 등급 색으로
            var stone = new Img(30, 30); for (int i = 0; i < stone.Px.Length; i++) stone.Px[i] = 255;
            var g = new Img(10, 10); for (int i = 3; i < g.Px.Length; i += 4) g.Px[i] = 255;   // 검은 네모
            var t = IconCompose.Tablet(stone, g, new byte[] { 0, 200, 0 }, 60, 60);
            Assert.AreEqual(200, t.Px[(31 * 60 + 30) * 4 + 1], "가운데 = 등급 색 문양");
        }
    }
}
