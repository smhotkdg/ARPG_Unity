// u0.16.1 카툰 손 쥐기 · 체력바 높이 · 그림 번짐 지우기
using System;
using System.Collections.Generic;
using System.IO;
using Game.Art;
using Game.Runtime;
using Game.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Game.Core.Tests
{
    /// <summary>Unity 원본 데이터(Data/)와 그림 스타일을 쓰는 화면 테스트 공통</summary>
    public abstract class ViewTestBase
    {
        string prevDir; ArtStyleKind prevStyle; protected readonly List<GameObject> made = new List<GameObject>();
        [SetUp] public void UseUnityData() { prevDir = Db.DataDir; Db.DataDir = Path.Combine(Application.dataPath, "_Project", "Data"); DataReload.ReloadAll(); prevStyle = ArtLib.Style; }
        [TearDown]
        public void Restore()
        {
            foreach (var g in made) if (g) UnityEngine.Object.DestroyImmediate(g);
            made.Clear();
            ArtLib.SetStyle(prevStyle);
            Db.DataDir = prevDir; DataReload.ReloadAll();
        }
        protected GameObject Spawn(string kind) { var g = WorldConfig.I.Prefabs.Spawn(kind, null, kind); made.Add(g); return g; }
        protected GameObject SpawnPrefab(GameObject prefab) { var g = UnityEngine.Object.Instantiate(prefab); made.Add(g); return g; }
    }

    public class HpBarHeightTests : ViewTestBase
    {
        static readonly string[] MONS = { "mummy_laborer", "sand_jackal", "cursed_marksman", "scarab_swarm", "shield_mummy", "blast_scarab", "tomb_robber", "cursed_high_priest" };

        [Test]
        public void 체력바는_머리_위_고정_간격이고_프레임이_바뀌어도_같다([Values(ArtStyleKind.Cartoon, ArtStyleKind.Pixel)] ArtStyleKind style)
        {
            ArtLib.SetStyle(style);
            foreach (var id in MONS)
            {
                var parts = SpawnPrefab(WorldConfig.I.Prefabs.Monster(id, "Monster")).GetComponent<ActorParts>();
                var v = new ActorView(parts, ArtLib.Code(id) ?? ArtLib.Code("mummy_laborer"), 1, hpBar: true);
                Sprite reference = v.Body.sprite;
                if (ArtLib.HasMonsterFrames(id)) { reference = ArtLib.CartoonMonster(id, "se", 0); v.RefreshHeight(reference); }
                v.SetPosition(5, 5, 0);
                double Bar() => parts.HpBarHeightPx - parts.HpAuthoredPx;
                var top = ActorView.MeasureHeightPx(reference, 1);
                Assert.AreEqual(8, Bar() - top, 2, $"{id} ({style}) 체력바 - 몸 윗변");
                // 높이는 월드 단위(보이는 윗변): 칸 윗변을 넘지 않고, 너무 낮지 않다 (텍스처 px였다면 카툰에서 몇 배)
                var boundsTop = reference.bounds.max.y * Coords.PPU;
                Assert.LessOrEqual(top, boundsTop + 0.5, $"{id} 높이 {top}px > 칸 {boundsTop}");
                Assert.Greater(top, 8, $"{id} 높이 {top}px");
                var b0 = Bar();
                if (ArtLib.HasMonsterFrames(id))
                    foreach (var d in new[] { "se", "ne" })
                        for (int f = 0; f < 3; f++)
                        {
                            var sp = ArtLib.CartoonMonster(id, d, f); if (sp == null) continue;
                            v.Body.sprite = sp; v.SetPosition(5, 5, f * 100);
                            Assert.AreEqual(b0, Bar(), 0.01, $"{id} {d}_{f} 프레임에서 체력바가 움직임");
                        }
                // 그림이 바뀌어도(키가 다른 그림) 바는 고정
                v.Body.sprite = ArtLib.Code("cursed_high_priest"); v.SetPosition(5, 5, 50);
                Assert.AreEqual(b0, Bar(), 0.01, $"{id} 다른 키 그림에서 체력바가 움직임");
                // 몸 세로 이동(튀기)은 따라간다
                v.Bob = 6; v.SetPosition(5, 5, 0);
                Assert.AreEqual(b0 + 6, Bar(), 0.01, $"{id} 튀기를 따라가지 않음");
                v.Bob = 0;
            }
        }
    }

    public class SpriteTopTests
    {
        [Test]
        public void 위쪽_투명_여백을_뺀_윗변()
        {
            // 16×40, 피벗 = 아래, 불투명은 아래 24줄 → 윗변 24px (PPU 64 → 0.375)
            var t = new Texture2D(16, 40, TextureFormat.RGBA32, false);
            var px = new Color32[16 * 40]; for (int y = 0; y < 24; y++) for (int x = 4; x < 12; x++) px[y * 16 + x] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px); t.Apply(false, true);   // 읽을 수 없게 (실행 중 그림과 같게)
            var s = Sprite.Create(t, new Rect(0, 0, 16, 40), new Vector2(0.5f, 0), 64);
            Assert.AreEqual(24 / 64f, SpriteTop.Units(s), 1e-4);
            Assert.AreEqual(40 / 64f, s.bounds.max.y, 1e-4);   // 칸 윗변은 더 높다
            UnityEngine.Object.DestroyImmediate(s); UnityEngine.Object.DestroyImmediate(t);
        }
    }

    public class HandGripTests : ViewTestBase
    {
        static readonly string[] BASES = { "rusty_machete", "rusty_cleaver", "dig_pickaxe", "harpoon", "six_shooter" };

        HandRigView MakeRig(out ActorView v)
        {
            var go = Spawn("Player");
            ArtLib.LoadChibi();
            v = new ActorView(go.GetComponent<ActorParts>(), ArtLib.Chibi("idle_se_0"), 1.5);
            v.RefreshHeight(ArtLib.CartoonBody("s", 0) ?? ArtLib.Chibi("idle_s_0"));
            var fx = new GameObject("fx"); made.Add(fx);
            var rig = new HandRigView(v, go.GetComponent<HandRigParts>(), fx.transform);
            return rig;
        }

        /// <summary>주먹이 쥐는 점 위(≤1px), 엄지는 위쪽 반원, 손은 무기 위 — 0~350° 10° 간격</summary>
        public static void CheckAllAngles(HandRigView rig, string label)
        {
            for (int deg = 0; deg < 360; deg += 10)
            {
                var a = deg * Math.PI / 180;
                var st = new RigState { Aim = new Vec(Math.Cos(a), Math.Sin(a)), Aiming = true };
                for (int i = 0; i < 3; i++) rig.Update(0.05, st);
                if (!rig.WeaponSr.enabled) Assert.Fail($"{label} {deg}°: 무기가 안 보임");
                Assert.IsTrue(rig.GripLocal.HasValue, $"{label} {deg}°: 쥐는 점 없음");
                var d = (rig.MainHandSr.transform.localPosition - rig.GripLocal.Value).magnitude * Coords.PPU;
                Assert.LessOrEqual(d, 1.0, $"{label} {deg}°: 주먹-쥐는 점 {d:0.00}px");
                var thumb = rig.MainHandSr.transform.TransformVector(Vector3.up).normalized;   // 배율(y −1) 포함
                Assert.GreaterOrEqual(thumb.y, -0.02f, $"{label} {deg}°: 엄지가 아래 ({thumb})");
                Assert.Greater(rig.MainHandSr.sortingOrder, rig.WeaponSr.sortingOrder, $"{label} {deg}°: 손이 무기 밑");
                if (rig.SupportLocal.HasValue)
                {
                    var ds = (rig.OffHandSr.transform.localPosition - rig.SupportLocal.Value).magnitude * Coords.PPU;
                    Assert.LessOrEqual(ds, 1.0, $"{label} {deg}°: 보조 주먹-보조 쥐는 점");
                    Assert.Greater(rig.OffHandSr.sortingOrder, rig.WeaponSr.sortingOrder, $"{label} {deg}°: 보조 손이 무기 밑");
                }
            }
        }

        [Test]
        public void 주먹이_손잡이를_감싸고_엄지는_위_손은_무기_위()
        {
            ArtLib.SetStyle(ArtStyleKind.Cartoon);
            var rig = MakeRig(out _);
            foreach (var b in BASES)
            {
                var it = GameData.BASES.Find(x => x.Id == b); Assert.NotNull(it, b);
                rig.SetEquipment(b, it.WeaponType, null);
                CheckAllAngles(rig, b);
            }
        }

        [Test]
        public void 무기_100종과_유물_무기_모두_쥔다()
        {
            ArtLib.SetStyle(ArtStyleKind.Cartoon);
            var rig = MakeRig(out _);
            int n = 0;
            foreach (var it in GameData.BASES.FindAll(x => x.Slot == "weapon"))
            {
                rig.SetEquipment(it.Id, it.WeaponType, null);
                CheckAllAngles(rig, it.Id); n++;
                if (WeaponForms.HandsOf(it) == 2 && it.WeaponType != "firearm") Assert.IsTrue(rig.SupportLocal.HasValue, it.Id + ": 두 손 무기인데 보조 쥐는 점 없음");
            }
            Assert.AreEqual(100, n);
            int r = 0;
            foreach (var u in GameData.UNIQUES.FindAll(x => x.Relic == true && GameData.GetBase(x.Base).Slot == "weapon"))
            {
                var b = GameData.GetBase(u.Base);
                rig.SetEquipment(b.Id, b.WeaponType, null, u.Id);
                CheckAllAngles(rig, u.Id); r++;
            }
            Assert.AreEqual(14, r, "유물 무기 14종 (u0.16.0 8 + u0.18.0 6)");
        }

        [Test]
        public void 엄지_방향_규칙()
        {
            for (int deg = 0; deg < 360; deg += 10)
            {
                var flip = CartoonGrip.LeftHalf(deg);
                Assert.LessOrEqual(CartoonGrip.ThumbDir(deg, flip).y, 1e-6, $"{deg}°");   // y 아래 + → 위쪽 반원 = y ≤ 0
            }
            foreach (var front in new[] { true, false })
            {
                var o = CartoonGrip.Order(front);
                Assert.Greater(o.mainHand, o.weapon); Assert.Greater(o.offHand, o.weapon);
                Assert.AreEqual(front, o.weapon > 0);
            }
        }
    }

    public class HaloCleanTests
    {
        /// <summary>검은 외곽선(3px) + 흰 속 + 바깥 흰 번짐(알파 40~200, 4px)</summary>
        static Img Glowing(int w, int h)
        {
            var o = new Img(w, h);
            int x0 = 20, y0 = 20, x1 = w - 20, y1 = h - 20;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var i = (y * w + x) * 4;
                    int dOut = Math.Max(Math.Max(x0 - x, x - (x1 - 1)), Math.Max(y0 - y, y - (y1 - 1)));
                    if (dOut <= 0)
                    {
                        var edge = x - x0 < 3 || y - y0 < 3 || x1 - 1 - x < 3 || y1 - 1 - y < 3;
                        byte v = edge ? (byte)15 : (byte)250; o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = v; o.Px[i + 3] = 255;
                    }
                    else if (dOut <= 4) { o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = 255; o.Px[i + 3] = (byte)(200 - dOut * 40); }
                }
            return o;
        }

        [Test]
        public void 외곽선_바깥_반투명_픽셀이_0개()
        {
            var img = Glowing(80, 70);
            Assert.Greater(CartoonSheet.OuterSemiCount(img), 100);
            var removed = CartoonSheet.CleanHalo(img);
            Assert.Greater(removed, 0);
            Assert.AreEqual(0, CartoonSheet.OuterSemiCount(img));
            // 속(흰 면)과 선은 그대로
            Assert.AreEqual(255, img.A(40, 35)); Assert.AreEqual(250, img.Px[(35 * 80 + 40) * 4]);
            Assert.AreEqual(255, img.A(21, 35)); Assert.Less(img.Px[(35 * 80 + 21) * 4], 30);
        }

        [Test]
        public void 처리한_칸에도_바깥_번짐이_없다()
        {
            var img = Glowing(120, 100);
            var c = CartoonSheet.ProcessCell(img, new IRect(0, 0, 120, 100), "height", 120, 40, "foot", 2, true);
            // 줄여도 결과에 외곽선 바깥 반투명(선 옆 1px 제외)이 남지 않는다
            Assert.AreEqual(0, CartoonSheet.OuterSemiCount(c.Image));
        }

        [Test]
        public void 실제_몸통_시트_번짐()
        {
            var p = Path.Combine(Application.dataPath, "..", "ArtSource", "cartoon", "player", "body_s.png");
            if (!File.Exists(p)) Assert.Ignore("시트 없음");
            var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(p));
            var c = t.GetPixels32(); var b = new byte[c.Length * 4];
            for (int i = 0; i < c.Length; i++) { b[i * 4] = c[i].r; b[i * 4 + 1] = c[i].g; b[i * 4 + 2] = c[i].b; b[i * 4 + 3] = c[i].a; }
            var img = Img.FromBottomUp(t.width, t.height, b); UnityEngine.Object.DestroyImmediate(t);
            var before = CartoonSheet.OuterSemiCount(img);
            CartoonSheet.CleanHalo(img);
            Assert.AreEqual(0, CartoonSheet.OuterSemiCount(img), $"전 {before}");
            TestContext.WriteLine($"body_s 바깥 반투명: {before} → 0");
        }
    }
}

namespace Game.Core.Tests
{
    /// <summary>u0.17.0 카툰 무기 그림·쥐는 점 (Process Cartoon Sources 결과)</summary>
    public class WeaponAnchorTests : ViewTestBase
    {
        static JObject Grips => (JObject)Db.Raw("weaponAnchors")["cartoon"]["grips"];

        [Test]
        public void 모든_무기에_grip_두손은_support()
        {
            foreach (var b in GameData.BASES.FindAll(x => x.Slot == "weapon"))
            {
                var g = Grips["wpn_" + b.Id] as JObject;
                Assert.NotNull(g, b.Id + ": 쥐는 점 없음");
                Assert.NotNull(g["grip"], b.Id); Assert.NotNull(g["tip"], b.Id);
                var gx = (double)g["grip"][0]; var tx = (double)g["tip"][0];
                Assert.Less(gx, tx, b.Id + ": 쥐는 점이 끝보다 오른쪽");
                if (WeaponForms.HandsOf(b) == 2) Assert.NotNull(g["support"], b.Id + ": 두 손인데 support 없음");
            }
        }

        [Test]
        public void 결과_그림에_마젠타가_없다()
        {
            var dir = Path.Combine(Application.dataPath, "_Project", "Art", "Cartoon", "weapons");
            int files = 0;
            foreach (var f in Directory.GetFiles(dir, "wpn_*.png"))
            {
                var t = new Texture2D(2, 2); Assert.IsTrue(t.LoadImage(File.ReadAllBytes(f)), f);
                var px = t.GetPixels32(); var img = new Img(t.width, t.height);
                for (int i = 0; i < px.Length; i++) { var j = i * 4; img.Px[j] = px[i].r; img.Px[j + 1] = px[i].g; img.Px[j + 2] = px[i].b; img.Px[j + 3] = px[i].a; }
                UnityEngine.Object.DestroyImmediate(t);
                Assert.AreEqual(0, WeaponGrip.CountMagenta(img), Path.GetFileName(f));
                files++;
            }
            Assert.GreaterOrEqual(files, 100);
        }

        [Test]
        public void 마젠타_점_찾기와_지우기()
        {
            var img = new Img(60, 30);
            for (int y = 10; y < 20; y++) for (int x = 2; x < 58; x++) { var i = (y * 60 + x) * 4; img.Px[i] = img.Px[i + 1] = img.Px[i + 2] = 250; img.Px[i + 3] = 255; }
            void Dot(int cx, int cy) { for (int y = cy - 2; y <= cy + 2; y++) for (int x = cx - 2; x <= cx + 2; x++) { var i = (y * 60 + x) * 4; img.Px[i] = 255; img.Px[i + 1] = 0; img.Px[i + 2] = 200; } }
            Dot(40, 15); Dot(10, 15);
            var dots = WeaponGrip.FindAndErase(img, new IRect(0, 0, 60, 30));
            Assert.AreEqual(2, dots.Count);
            Assert.AreEqual(10.5, dots[0].X, 0.6, "왼쪽 점이 먼저 (grip)");
            Assert.AreEqual(0, WeaponGrip.CountMagenta(img));
            var d = WeaponGrip.Default(img, 0.18);
            Assert.AreEqual(0.5, d.y, 0.05);
        }
    }
}
