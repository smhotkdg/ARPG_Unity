// U2 Sim(EditMode): 세션 생성·결정성·봇 진행·세이브 저장소·그림/소리 생성기.
using System.IO;
using System.Linq;
using Game.Art;
using Game.Core;
using NUnit.Framework;

namespace Game.Sim.Tests
{
    public class SimTests
    {
        [SetUp] public void Init() { Items.ResetUid(); Actor.ResetIds(); }

        [TestCase(1), TestCase(2), TestCase(3), TestCase(4)]
        public void 층마다_세션이_만들어진다(int depth)
        {
            var profile = Save.DefaultProfile();
            var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(depth * 31);
            run.Depth = depth;
            var s = new GameSession(run, profile);
            Assert.That(s.World.Player, Is.Not.Null);
            Assert.That(s.World.Monsters.Count, Is.GreaterThan(0));
            Assert.That(s.World.Map.IsFloor((int)System.Math.Round(s.World.Player.X), (int)System.Math.Round(s.World.Player.Y)), Is.True);
            for (int i = 0; i < 120; i++) s.Update(1.0 / 60);   // 2초
            Assert.That(s.World.Time, Is.GreaterThan(1.9));
        }

        [Test]
        public void 같은_시드면_봇_결과가_같다()
        {
            var a = BotRunner.Run("kit", 1, 3, 60); Items.ResetUid(); Actor.ResetIds();
            var b = BotRunner.Run("kit", 1, 3, 60);
            Assert.That(b, Is.EqualTo(a));
        }

        [Test]
        public void 봇이_1층에서_적을_처치한다()
        {
            var r = Newtonsoft.Json.Linq.JObject.Parse(BotRunner.Run("kit", 1, 1, 90));
            Assert.That((int)r["errors"], Is.EqualTo(0));
            Assert.That((double)r["kills"], Is.GreaterThan(5));
        }

        [Test]
        public void 그리기용_바닥은_장식_칸도_포함하고_벽은_바닥과_닿는다()
        {
            var profile = Save.DefaultProfile();
            var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(7);
            var s = new GameSession(run, profile); var w = s.World;
            foreach (var d in w.Decorations) Assert.That(w.ViewFloor(d.X, d.Y), Is.True);
            for (int y = 0; y < w.Map.Height; y++) for (int x = 0; x < w.Map.Width; x++)
                    if (w.ViewWall(x, y)) Assert.That(w.ViewFloor(x, y), Is.False);
        }

        [Test]
        public void 파일_세이브는_원자적으로_쓰고_백업을_남긴다()
        {
            var dir = Path.Combine(Path.GetTempPath(), "arpg-save-test-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var st = new FileSaveStore(dir);
                st.SetItem(Save.SAVE_KEY, "{\"a\":1}"); st.SetItem(Save.SAVE_KEY, "{\"a\":2}");
                Assert.That(st.GetItem(Save.SAVE_KEY), Is.EqualTo("{\"a\":2}"));
                Assert.That(Directory.GetFiles(dir).Any(f => f.EndsWith(".bak")), Is.True);
                var p = Save.DefaultProfile(); p.Gold = 123;
                Save.SaveProfile(p, st);
                Assert.That(Save.LoadProfile(st).Gold, Is.EqualTo(123));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void 코드_그림_크기와_피벗()
        {
            var wall = Textures.Get("wall");
            Assert.That(wall.W, Is.EqualTo(64)); Assert.That(wall.H, Is.EqualTo(62));
            Assert.That(wall.PivotY, Is.EqualTo(46.0 / 62).Within(1e-9));
            var c = Textures.Render(Textures.Get("floor0"));
            // 마름모 가운데는 칠해지고 모서리는 비어 있다
            Assert.That(c.Px[(16 * 64 + 32) * 4 + 3], Is.GreaterThan(0.99f));
            Assert.That(c.Px[(0 * 64 + 0) * 4 + 3], Is.EqualTo(0f));
        }

        [Test]
        public void Phaser_darken은_HSV_명도()
        {
            Assert.That(ColorUtil.Darken(0xffffff, 20), Is.EqualTo(0xccccccu));
            Assert.That(ColorUtil.Lighten(0x808080, 10), Is.EqualTo(0x999999u));
        }

        [Test]
        public void ZzFX_노이즈_없는_소리는_결정적이고_길이가_맞다()
        {
            var p = new double[] { 1, 0, 220, 0, 0, 0.1 };
            var a = Zzfx.Generate(p); var b = Zzfx.Generate(p);
            Assert.That(a.Length, Is.EqualTo((int)(9 + 0.1 * Zzfx.RATE)));
            Assert.That(a, Is.EqualTo(b));
        }
    }
}
