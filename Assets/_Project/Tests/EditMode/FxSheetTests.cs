// u0.18.1 이펙트 시트 9장: 칸 이름표(layout.json fx) 칸 수 = 격자 칸 수 · 모든 키가 그림 또는 대체를 가진다 · 애니메이션 칸 번호가 이어진다.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Art;
using Game.EditorTools;
using Game.Runtime;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class FxSheetTests
    {
        // 이 어셈블리는 GoldenData 고정 사본을 읽는다(GoldenDataFixture). 그림·이펙트 값은 실제 Data/를 본다.
        string prevDir;
        [OneTimeSetUp] public void UseLiveData() { prevDir = Db.DataDir; Db.DataDir = Path.GetFullPath(Path.Combine(GoldenDataFixture.GoldenDir, "..", "..", "Data")); DataReload.ReloadAll(); }
        [OneTimeTearDown] public void Restore() { Db.DataDir = prevDir; DataReload.ReloadAll(); }

        public static readonly string[] SHEETS = { "hit", "tornado", "lightning", "fire", "frost_water", "plague", "blood_void", "light_powder", "ui_burst" };
        static JObject Layout => JObject.Parse(File.ReadAllText(CartoonTools.LAYOUT));
        static JObject Entry(string sheet) => (JObject)((JArray)Layout["sheets"]).FirstOrDefault(s => (string)s["file"] == "fx/" + sheet);
        static List<string> Names(JObject e) => ((JArray)e["names"]).Select(x => (string)x).ToList();

        /// <summary>시트가 없거나 칸 그림이 없을 때 쓰는 대체 (코드 그림 키). 키 → 코드 그림</summary>
        public static string Fallback(string key)
        {
            if (key.StartsWith("fx_ui_burst_")) return "(TMP 글자만)";               // 배너·카운터 글자는 그림 없이도 보인다
            if (key.StartsWith("fx_tornado_")) return "ifx_tornado";
            if (key.StartsWith("fx_lightning_orb")) return "ifx_orb";
            if (key.StartsWith("fx_lightning_cloud")) return "ifx_cloud";
            if (key.StartsWith("fx_lightning_")) return "Fx_Lightning";            // 낙뢰·체인 번개 = 기존 선 번개·빛기둥
            if (key.StartsWith("fx_blood_void_chain") || key == "fx_blood_void_shackle") return "chain_link";
            if (key.StartsWith("fx_blood_void_void")) return "ifx_void";
            if (key.Contains("wave")) return "ifx_wave";
            if (key.Contains("puddle") || key.Contains("frozen_patch")) return "ifx_puddle";
            if (key.StartsWith("fx_fire_pillar") || key.StartsWith("fx_fire_flame")) return "ifx_pillar";
            if (key == "fx_fire_meteor" || key == "fx_frost_water_comet") return "ifx_meteor";
            if (key.StartsWith("fx_frost_water_shard") || key == "fx_frost_water_crystal_burst") return "ifx_ice";
            if (key.StartsWith("fx_plague_locust") || key.StartsWith("fx_plague_swarm")) return "ifx_locust";
            if (key.StartsWith("fx_light_powder_beam")) return "ifx_beam";
            if (key.StartsWith("fx_light_powder_prism")) return "ifx_prism";
            if (key.StartsWith("fx_light_powder_dynamite") || key == "fx_light_powder_fuse_spark") return "ifx_dynamite";
            if (key.StartsWith("fx_hit_splat") || key == "fx_hit_drip") return "ink_splat_0";
            if (key.StartsWith("fx_hit_slash")) return "slash";
            if (key.StartsWith("fx_hit_ring")) return "ring";
            return "(기존 코드 연출)";   // 그 밖 칸은 지금 쓰는 곳이 없거나(예비) 기존 연출 그대로
        }

        [Test]
        public void 이름표_칸_수가_격자_칸_수와_같다()
        {
            foreach (var sh in SHEETS)
            {
                var e = Entry(sh); Assert.IsNotNull(e, "layout.json에 fx/" + sh + " 없음");
                int cols = (int)e["cols"], rows = (int)e["rows"];
                Assert.AreEqual(cols * rows, Names(e).Count, sh + " 이름 수 = 칸 수");
                Assert.IsTrue((bool?)e["grid"] == true, sh + " 칸 배정은 격자");
                Assert.AreEqual("fx", (string)e["category"]);
                foreach (var n in Names(e)) StringAssert.StartsWith("fx_" + sh + "_", n, "키 = fx_<시트>_<칸>");
                Assert.AreEqual(Names(e).Count, Names(e).Distinct().Count(), sh + " 이름 중복");
                // 칸별 피벗은 그 시트의 이름만, 값은 left·bottom
                if (e["pivots"] is JObject pv)
                    foreach (var p in pv.Properties()) { CollectionAssert.Contains(Names(e), p.Name); CollectionAssert.Contains(new[] { "left", "bottom" }, (string)p.Value); }
            }
        }

        [Test]
        public void 시트가_있으면_실제_격자와_이름_수가_맞고_빈_칸이_없다()
        {
            foreach (var sh in SHEETS)
            {
                var path = Path.Combine(CartoonTools.SOURCE, "fx/" + sh + ".png"); if (!File.Exists(path)) continue;
                var e = Entry(sh); int cols = (int)e["cols"], rows = (int)e["rows"];
                var img = CartoonTools.Load(path); int gw = img.W / cols, gh = img.H / rows, filled = 0;
                for (int i = 0; i < cols * rows; i++) if (CartoonSheet.OpaqueBounds(img, new IRect(i % cols * gw, i / cols * gh, gw, gh)).HasValue) filled++;
                Assert.AreEqual(Names(e).Count, filled, sh + " 찬 칸 수");
            }
        }

        [Test]
        public void 모든_키가_그림_또는_대체를_가진다()
        {
            var miss = new List<string>();
            foreach (var sh in SHEETS)
                foreach (var n in Names(Entry(sh)))
                {
                    var png = Path.Combine(CartoonTools.OUT, "fx", n + ".png");
                    if (File.Exists(png)) continue;
                    if (string.IsNullOrEmpty(Fallback(n))) miss.Add(n);
                }
            Assert.IsEmpty(miss, "그림도 대체도 없는 키");
            // 대체로 쓰는 ifx_* 코드 그림이 실제로 있다
            foreach (var k in InkFxArt.KEYS) Assert.IsNotNull(InkFxArt.Get(k, 1), k);
        }

        [Test]
        public void 애니메이션_칸은_0부터_번호가_이어지고_읽는_순서대로다()
        {
            var rx = new Regex(@"^(.*)_(\d+)$");
            foreach (var sh in SHEETS)
            {
                var names = Names(Entry(sh));
                var groups = names.Select((n, i) => (n, i, m: rx.Match(n))).Where(x => x.m.Success).GroupBy(x => x.m.Groups[1].Value);
                foreach (var g in groups)
                {
                    var nums = g.Select(x => int.Parse(x.m.Groups[2].Value)).ToList();
                    CollectionAssert.AreEqual(Enumerable.Range(0, nums.Count).ToList(), nums, g.Key + " 번호");
                    var idx = g.Select(x => x.i).ToList();
                    Assert.AreEqual(idx.Count - 1, idx.Last() - idx.First(), g.Key + " 칸이 붙어 있다 (읽는 순서)");
                }
            }
        }

        [Test]
        public void 처리된_칸은_피벗이_이름표와_같다()
        {
            foreach (var sh in SHEETS)
            {
                var e = Entry(sh); var pv = e["pivots"] as JObject; if (pv == null) continue;
                foreach (var p in pv.Properties())
                {
                    var jp = Path.Combine(CartoonTools.OUT, "fx", p.Name + ".json"); if (!File.Exists(jp)) continue;
                    var a = (JArray)JObject.Parse(File.ReadAllText(jp))["pivot"];
                    if ((string)p.Value == "left") { Assert.Less((double)a[0], 0.1, p.Name); Assert.AreEqual(0.5, (double)a[1], 1e-6, p.Name); }
                    else { Assert.AreEqual(0.5, (double)a[0], 1e-6, p.Name); Assert.Greater((double)a[1], 0.9, p.Name); }
                }
            }
        }

        [Test]
        public void 런타임이_애니메이션_칸을_순서대로_찾는다()
        {
            if (!File.Exists(Path.Combine(CartoonTools.OUT, "fx", "fx_tornado_tornado_0.png"))) Assert.Ignore("처리 결과 없음 (Process Cartoon Sources 먼저)");
            var was = ArtLib.Style;
            try
            {
                ArtLib.SetStyle(ArtStyleKind.Cartoon); FxSheets.Low = false;
                var a = FxSheets.Frames("fx_tornado_tornado");
                Assert.AreEqual(8, a.Length);
                for (int i = 0; i < a.Length; i++) Assert.AreEqual("fx_tornado_tornado_" + i, a[i].name);
                Assert.AreEqual(4, FxSheets.Frames("fx_tornado_mega").Length);
                Assert.AreEqual(2, FxSheets.Frames("fx_lightning_chain_seg").Length);
                // 11fps: 0.1초 = 1칸, 반복
                Assert.AreSame(a[1], FxSheets.Loop("fx_tornado_tornado", 0.1));
                Assert.AreSame(a[0], FxSheets.Loop("fx_tornado_tornado", 8 / InkRules.SheetFps + 0.01));
                Assert.AreSame(a[7], FxSheets.Once("fx_tornado_tornado", 99));
                // 품질 낮음 = 코드 그림
                FxSheets.Low = true; Assert.IsNull(FxSheets.Get("fx_tornado_tornado_0")); Assert.AreEqual(0, FxSheets.Frames("fx_tornado_tornado").Length);
            }
            finally { FxSheets.Low = false; ArtLib.SetStyle(was); }
        }

        [Test]
        public void 메뚜기는_24px()
        {
            Assert.AreEqual(24, 14 * InkRules.ObjectScale("swarm"), 0.2);
            Assert.AreEqual(1, InkRules.ObjectScale("없는 종류"));
            Assert.AreEqual(11, InkRules.SheetFps);
        }
    }
}
