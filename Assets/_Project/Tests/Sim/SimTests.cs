using System;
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
            // ---------------- u0.6.0 아이템 규칙·아이콘 ----------------
        [Test]
        public void 양손_무기_장착시_보조구는_가방으로()
        {
            var eq = new Equipment(); var inv = new Inventory(10, 6);
            eq["weapon"] = Items.CreateItem("rusty_machete");
            eq["shield"] = Items.CreateItem("leather_shield");
            var cleaver = Items.CreateItem("rusty_cleaver");
            Assert.That(inv.Add(cleaver), Is.True);
            var g = new BoardGrid { Id = "bag", Inv = inv };
            Assert.That(EquipRules.EquipFrom(eq, g, cleaver, null), Is.True);
            Assert.That(eq.Get("weapon"), Is.SameAs(cleaver));
            Assert.That(eq.Get("shield"), Is.Null);
            Assert.That(inv.Entries.Count, Is.EqualTo(2), "보조구와 이전 무기가 가방에");
            // 양손 무기를 든 상태로 보조구 장착은 거부
            var sh = (EquipItem)inv.Entries.First(e => e.Item is EquipItem ei && ei.BaseId == "leather_shield").Item;
            var msg = "";
            Assert.That(EquipRules.EquipFrom(eq, g, sh, t => msg = t), Is.False);
            Assert.That(msg, Does.Contain("양손"));
            Assert.That(EquipRules.UnequipTo(eq, "weapon", g), Is.True);
            Assert.That(eq.Get("weapon"), Is.Null);
        }

        [Test]
        public void 바닥_장비_바로_장착과_주변_목록()
        {
            var s = Session(1, 7);
            var p = s.World.Player;
            var it = Items.CreateItem("field_machete");
            var gi = s.Loot.Spawn(Drop.Of("item", it), new Vec(p.X + 0.3, p.Y));
            gi.Landed = true;
            var rows = s.NearbyRows();
            Assert.That(rows.Any(r => r.Id == gi.Id && r.Equip), Is.True);
            Assert.That(s.EquipFromGroundId(gi.Id), Is.True);
            Assert.That(s.Run.Equipment.Get("weapon"), Is.SameAs(it));
            Assert.That(s.Loot.ById(gi.Id), Is.Null);
        }

        [Test]
        public void 석판_박기()
        {
            var s = Session(1, 7);
            var it = Items.CreateItem("rusty_machete", "normal", 2);
            var ok = s.Socket(new RuneItem { RuneId = "scarab" }, it);
            Assert.That(ok, Is.True);
            Assert.That(it.Socketed.Count, Is.EqualTo(1));
            var magic = Items.CreateItem("rusty_machete", "magic");
            Assert.That(s.Socket(new RuneItem { RuneId = "scarab" }, magic), Is.False);
        }

        [Test]
        public void 아이콘_모든_베이스_그려짐()
        {
            foreach (var b in GameData.BASES)
            {
                var art = Game.Art.Icons.Of(Items.CreateItem(b.Id));
                Assert.That(art.Canvas.W, Is.EqualTo(b.W * Game.Art.Icons.CELL));
                double alpha = 0; for (int i = 3; i < art.Canvas.Px.Length; i += 4) alpha += art.Canvas.Px[i];
                Assert.That(alpha, Is.GreaterThan(10), b.Id + " 아이콘이 비었다");
            }
            var rune = Game.Art.Icons.Of(new RuneItem { RuneId = "scarab" });
            Assert.That(rune.Texts.Count, Is.EqualTo(1), "석판 문양은 글자로");
        }

        [Test]
        public void Ctx2D_원_채우기_면적()
        {
            var c = new Game.Art.Canvas(40, 40); var x = new Game.Art.Ctx2D(c);
            x.FillStyle = "#ff0000"; x.BeginPath(); x.Arc(20, 20, 10, 0, Math.PI * 2); x.Fill();
            double a = 0; for (int i = 3; i < c.Px.Length; i += 4) a += c.Px[i];
            Assert.That(a, Is.EqualTo(Math.PI * 100).Within(8));
            // 반원 (π → 0, 시계 방향 = 위쪽 반)
            var c2 = new Game.Art.Canvas(40, 40); var y = new Game.Art.Ctx2D(c2);
            y.FillStyle = "#00ff00"; y.BeginPath(); y.Ellipse(20, 20, 10, 10, 0, Math.PI, 0); y.Fill();
            Assert.That(c2.Px[(15 * 40 + 20) * 4 + 3], Is.GreaterThan(0.9f), "위쪽");
            Assert.That(c2.Px[(25 * 40 + 20) * 4 + 3], Is.LessThan(0.1f), "아래쪽은 비어야");
        }
            // ---------------- u0.7.0 아웃게임 ----------------
        [Test]
        public void 원정_포기는_사망_처리()
        {
            var s = Session(1, 7);
            RunResultData res = null; s.Finished += r => res = r;
            s.AbandonRun();
            Assert.That(s.World.Player.Dead, Is.True);
            for (int i = 0; i < 60 && res == null; i++) s.Update(0.05);
            Assert.That(res, Is.Not.Null);
            Assert.That(res.Outcome, Is.EqualTo("death"));
            s.AbandonRun();   // 두 번 불러도 한 번만
        }

        [Test]
        public void 임시_보관함이_차면_출발_불가()
        {
            var p = Save.DefaultProfile();
            p.Overflow.Add(Items.CreateItem("rusty_machete"));
            Assert.That(Departure.Depart(p, out _), Is.Null);
            p.Overflow.Clear();
            var run = Departure.Depart(p, out var kit);
            Assert.That(run, Is.Not.Null);
            Assert.That(kit, Is.True, "반입 장비가 없으면 기본 보급");
            Assert.That(p.Stats.Runs, Is.EqualTo(1));
        }

        [Test]
        public void 튜토리얼_데이터_읽기()
        {
            var t = (Newtonsoft.Json.Linq.JObject)Db.Raw("tutorials")["tutorials"];
            foreach (var id in new[] { "camp", "stash", "tablets", "run_start", "levelup", "death", "boss_choice", "cleanup" })
                Assert.That(t[id], Is.Not.Null, id);
        }

        [Test] public void 출구_확인창이_떠_있으면_레벨업_창을_미룬다()
        {
            // u0.19.2 A4: 확인창(Gate) 위에 레벨업 창이 겹쳐 떴다
            Items.ResetUid(); Actor.ResetIds();
            var profile = Save.DefaultProfile(); var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(11);
            var s = new GameSession(run, profile); int asked = 0;
            s.LevelUpRequested += (l, ch) => asked++;
            s.Gate = true;
            s.GainXp(StatCalc.XpToNext(s.Run.Level) - s.Run.Xp + 0.01);
            s.Update(0.016);
            Assert.AreEqual(0, asked, "확인창이 떠 있는 동안은 열지 않는다");
            Assert.IsFalse(s.Modal);
            s.Gate = false; s.Update(0.016);
            Assert.AreEqual(1, asked, "확인창이 닫히면 연다");
            Assert.IsTrue(s.Modal);
        }
    }
}
