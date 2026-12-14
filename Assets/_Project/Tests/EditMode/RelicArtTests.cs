// u0.18.1 새 유물 14종(무기 6 · 장비 8): 그림(또는 바탕 그림 대체) · 아이템창 아이콘 · 쥐는 점 · 손 수.
// weapons_relic2 시트가 없으면 무기 6종은 바탕 무기 그림(wpn_<바탕>)과 그 쥐는 점으로 대체된다 (보고서 "사용자가 할 일").
using System.IO;
using System.Linq;
using Game.EditorTools;
using Game.Runtime;
using Game.Runtime.UI;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class RelicArtTests
    {
        // 이 어셈블리는 GoldenData 고정 사본을 읽는다(GoldenDataFixture). 그림·이펙트 값은 실제 Data/를 본다.
        string prevDir;
        [OneTimeSetUp] public void UseLiveData() { prevDir = Db.DataDir; Db.DataDir = Path.GetFullPath(Path.Combine(GoldenDataFixture.GoldenDir, "..", "..", "Data")); DataReload.ReloadAll(); }
        [OneTimeTearDown] public void Restore() { Db.DataDir = prevDir; DataReload.ReloadAll(); }

        public static readonly string[] WEAPONS = { "shu_whirl_harpoon", "set_storm_pick", "locust_khopesh", "ra_prism_gun", "hail_shotgun", "blood_river_trident" };
        public static readonly string[] GEAR = { "eye_of_storm_helm", "lightning_rod_coat", "plague_scroll", "thundercloud_boots", "oil_belt", "prism_gloves", "void_lantern", "storm_ring" };
        static JObject Layout => JObject.Parse(File.ReadAllText(CartoonTools.LAYOUT));
        static JObject Entry(string file) => (JObject)((JArray)Layout["sheets"]).First(s => (string)s["file"] == file);

        [Test]
        public void 이름표_칸_순서()
        {
            CollectionAssert.AreEqual(WEAPONS.Select(i => "relic_" + i), ((JArray)Entry("weapons/weapons_relic2")["names"]).Select(x => (string)x));
            CollectionAssert.AreEqual(GEAR.Select(i => "icon_" + i), ((JArray)Entry("icons/uniques_c")["names"]).Select(x => (string)x));
            Assert.IsTrue((bool?)Entry("weapons/weapons_relic2")["magenta"] == true, "무기 쥐는 점 = 마젠타");
        }

        [Test]
        public void 유물_14종이_데이터에_있고_무기는_손_수가_맞다()
        {
            foreach (var id in WEAPONS.Concat(GEAR))
            {
                var u = GameData.UNIQUES.FirstOrDefault(x => x.Id == id); Assert.IsNotNull(u, id);
                Assert.IsTrue(u.Relic == true, id + " 유물");
            }
            foreach (var id in WEAPONS)
            {
                var b = GameData.GetBase(GameData.UNIQUES.First(x => x.Id == id).Base);
                Assert.AreEqual("weapon", b.Slot, id);
                Assert.AreEqual(id == "locust_khopesh" ? 1 : 2, WeaponForms.HandsOf(b), id + " 손 수 (khopesh만 한 손)");
            }
        }

        [Test]
        public void 그림_아이콘_쥐는_점()
        {
            if (!File.Exists(Path.Combine(CartoonTools.OUT, "icons", "icon_eye_of_storm_helm.png"))) Assert.Ignore("처리 결과 없음 (Process Cartoon Sources 먼저)");
            var was = ArtLib.Style;
            try
            {
                ArtLib.SetStyle(ArtStyleKind.Cartoon);
                foreach (var it in CartoonIcons.Catalog().Where(c => c.group == "유물" && (WEAPONS.Contains(c.label) || GEAR.Contains(c.label))))
                {
                    var src = CartoonIcons.Resolve(it.item);
                    if (GEAR.Contains(it.label)) { Assert.AreEqual("그림", src.Kind, it.label); Assert.AreEqual("icon_" + it.label, src.Key, it.label); }
                    else
                    {
                        // 무기: 유물 그림(relic_<id>)이 있으면 그것, 없으면 바탕 무기 그림 자동
                        Assert.AreEqual("자동(무기)", src.Kind, it.label);
                        var e = (EquipItem)it.item; var b = GameData.GetBase(e.BaseId);
                        Assert.AreEqual(ArtLib.HasCartoon("relic_" + it.label) ? "relic_" + it.label : "wpn_" + e.BaseId, src.Key, it.label);
                        var art = ArtLib.CartoonWeapon(e.BaseId, b.WeaponType, it.label, 40);
                        Assert.IsNotNull(art, it.label + " 월드 무기 그림");
                        Assert.That(art.Grip.x, Is.InRange(0f, 1f)); Assert.That(art.Grip.y, Is.InRange(0f, 1f));
                        Assert.Greater(art.Tip.x, art.Grip.x, it.label + " 끝이 쥐는 점보다 오른쪽");
                    }
                    Assert.IsNotNull(CartoonIcons.Texture(it.item), it.label + " 아이콘 텍스처");
                }
            }
            finally { ArtLib.SetStyle(was); }
        }

        [Test]
        public void 유물_장비_그림은_색을_그대로_둔다()
        {
            // 유물 포인트 색은 그림 그대로 (InkTint 적용 안 함): 처리 결과에 색 픽셀이 남아 있다
            var p = Path.Combine(CartoonTools.OUT, "icons", "icon_eye_of_storm_helm.png");
            if (!File.Exists(p)) Assert.Ignore("처리 결과 없음");
            var img = CartoonTools.Load(p); int colored = 0;
            for (int i = 0; i < img.W * img.H; i++)
            {
                int r = img.Px[i * 4], g = img.Px[i * 4 + 1], b = img.Px[i * 4 + 2], a = img.Px[i * 4 + 3];
                if (a > 128 && System.Math.Max(r, System.Math.Max(g, b)) - System.Math.Min(r, System.Math.Min(g, b)) > 40) colored++;
            }
            Assert.Greater(colored, 50, "색 픽셀");
        }
    }
}
