// 월드 공용 그림 검사 (u0.13.2): 1×1 흰 점의 피벗이 왼쪽 가운데인지.
// 화면 번쩍임(ScreenFlash x=-20, 폭 40)·체력바·라벨 바탕이 이 피벗을 가정한다. 가운데로 바뀌면 번쩍임이 화면 왼쪽 절반만 덮었다.
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Core.Tests
{
    public class WorldSpriteTests
    {
        [Test]
        public void 흰_점_피벗은_왼쪽_가운데()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<WorldConfig>("Assets/_Project/Resources/WorldConfig.asset");
            Assert.NotNull(cfg, "WorldConfig.asset");
            var s = cfg.WhitePixel;
            Assert.NotNull(s, "WorldConfig.WhitePixel");
            var p = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
            Assert.AreEqual(0f, p.x, 1e-4, "피벗 x (0 = 왼쪽)");
            Assert.AreEqual(0.5f, p.y, 1e-4, "피벗 y (0.5 = 가운데)");
        }
    }
}
