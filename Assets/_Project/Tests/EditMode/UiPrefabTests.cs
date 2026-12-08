// UI 프리팹 검사 (u0.11.0): Tools/UI/Validate 규칙 + 화면마다 샘플 채우기가 예외 없이 되는지.
using System.Linq;
using Game.EditorTools;
using Game.Runtime.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Core.Tests
{
    public class UiPrefabTests
    {
        static UiScreens Screens => AssetDatabase.LoadAssetAtPath<UiScreens>(UiPrefabPaths.SCREENS);

        [Test]
        public void 검사기_규칙을_모두_지킨다()
        {
            var errs = UiValidator.Run();
            Assert.That(errs, Is.Empty, string.Join("\n", errs.Take(40)));
        }

        [Test]
        public void 샘플이_깨지기_쉬운_경우를_가진다()
        {
            var all = UiSamples.All();
            Assert.GreaterOrEqual(all.Count, 6);
            Assert.That(all.Any(s => s.Count == 0), "빈 상태 샘플");
            Assert.That(all.Any(s => s.View == "InventoryView" && s.Count >= 60), "가방 가득 샘플");
            Assert.That(all.Any(s => s.Lines.Length > 0 && s.Lines.Split('\n').Any(l => l.Length > 40)), "긴 이름 샘플");
        }

        [Test]
        public void 화면_목록이_게임이_여는_ID를_모두_가진다()
        {
            var ids = Screens.Screens.Select(e => e.Id).ToList();
            foreach (var id in new[] { "hud", "minimap", "bigmap", "notify", "levelup", "gate", "result", "bulk", "confirm", "pause", "codex", "skillInfo",
                "inventory", "town", "tooltip", "context-menu", "identify", "tutorial", "jackpot", "drag" })
                Assert.Contains(id, ids);
        }

        [Test]
        public void UiRoot_프리팹에_레이어_캔버스와_EventSystem이_있다()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabPaths.ROOT);
            Assert.NotNull(root);
            var ui = root.GetComponent<UiRoot>(); Assert.IsTrue(ui.HasScreens);
            foreach (UiLayer l in System.Enum.GetValues(typeof(UiLayer))) Assert.NotNull(ui.Layer(l), l.ToString());
            Assert.AreEqual(6, root.GetComponentsInChildren<Canvas>(true).Length);
            Assert.NotNull(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true));
        }

        [Test]
        public void 모든_화면이_샘플_값으로_채워진다()
        {
            foreach (var e in Screens.Screens)
            {
                var go = Object.Instantiate(e.Prefab);
                try
                {
                    var v = go.GetComponent<ViewBase>();
                    Assert.NotNull(v, e.Id);
                    Assert.IsEmpty(v.MissingRequired(), e.Id + " 필수 참조");
                    Assert.DoesNotThrow(() => v.PreviewSample(), e.Id);
                    foreach (var s in UiSamples.All()) if (!string.IsNullOrEmpty(s.View) && s.Fits(v)) Assert.DoesNotThrow(() => v.ApplySample(s), e.Id + " / " + s.name);
                }
                finally { Object.DestroyImmediate(go); }
            }
        }
    }
}
