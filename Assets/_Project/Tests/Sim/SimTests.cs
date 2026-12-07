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
    
        static GameSession Session(int depth, double seed, int mapIndex = 0)
        {
            var profile = Save.DefaultProfile(); var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(seed); run.Depth = depth; run.MapIndex = mapIndex;
            return new GameSession(run, profile);
        }

        [Test]
        public void 필드엔_함정과_파괴_오브젝트_보스방엔_없음()
        {
            var s = Session(2, 11);
            Assert.That(s.Traps, Is.Not.Null); Assert.That(s.Breakables, Is.Not.Null);
            Assert.That(s.Traps.Defs.Count, Is.GreaterThan(0));
            Assert.That(s.Breakables.Objects.Count, Is.GreaterThan(0));
            var b = Session(2, 11, GameSession.BOSS_MAP);
            Assert.That(b.Traps, Is.Null); Assert.That(b.Breakables, Is.Null); Assert.That(b.Dig.Sites.Count, Is.EqualTo(0));
        }

        [Test]
        public void 함정은_작동하면_경고_뒤_피해를_준다()
        {
            var s = Session(1, 5); s.World.Monsters.Clear();
            s.Traps.TriggerAll();
            for (int i = 0; i < 300; i++) s.Update(1.0 / 60);
            Assert.That(s.Traps.Pits.Any(p => p.State != "armed") || s.Traps.Boulders.Any(b => b.State != "idle") || s.Traps.Holes.Count > 0, Is.True);
        }

        [Test]
        public void 발굴은_3회_뒤_끝나고_결과가_나온다()
        {
            var s = Session(1, 9); s.World.Monsters.Clear();
            var p = s.World.Player; var site = s.Dig.Add(p.X, p.Y, false);
            for (int r = 0; r < 3; r++)
            {
                s.Dig.Press(site); s.Dig.Update(0.02); s.Dig.Release();
                for (int i = 0; i < 40 && !site.Done; i++) s.Dig.Update(0.05);
            }
            Assert.That(site.Done, Is.True);
            Assert.That(site.Results.Count, Is.EqualTo(3));
            Assert.That(s.Dig.Log.Finished.Count, Is.EqualTo(1));
        }

        [Test]
        public void 우클릭_행동은_장비로_정해지고_밀쳐내기는_쿨다운()
        {
            var s = Session(1, 4);
            var a = s.Rc.EquipAction();
            Assert.That(RightClick.RC_NAMES.ContainsKey(a), Is.True);
            if (a == "kick")
            {
                s.Rc.Down(); s.Rc.Down();
                Assert.That(s.Rc.C.Kicks, Is.EqualTo(1));
            }
        }
            // ---------------- u0.5.0 미니맵·확인창 ----------------
        [Test]
        public void 미니맵_밝히기와_아이콘()
        {
            var s = Session(1, 7);
            s.Minimap.Update(0.2);
            var n = 0; foreach (var b in s.Run.Revealed) n += b;
            Assert.That(n, Is.GreaterThan(20), "시작 지점 주변이 밝혀진다");
            Assert.That(s.Minimap.NewTiles.Count, Is.EqualTo(n));
            var p = s.World.Player;
            Assert.That(s.Minimap.IsRevealed(p.X, p.Y), Is.True);
            Assert.That(s.Minimap.Icons(), Is.Not.Null);
        }

        [Test]
        public void 확인창_정보()
        {
            var s = Session(1, 7);
            var z = s.BuildGateInfo("zone");
            Assert.That(z.HasZone, Is.True);
            Assert.That(z.ZoneNextName, Is.EqualTo(GameSession.MAP_NAMES[1]));
            var d = s.BuildGateInfo("deeper");
            Assert.That(d.NextDepth, Is.EqualTo(2));
            Assert.That(d.NextMonsterMul, Is.GreaterThan(1));
            var e = s.BuildGateInfo("extract");
            Assert.That(e.Summary, Is.Not.Null);
        }
    }
}
