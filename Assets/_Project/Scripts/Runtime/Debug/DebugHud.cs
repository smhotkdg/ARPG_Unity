// 디버그 패널 호스트 (u0.13.0~): 화면은 uGUI 프리팹 Screens/DebugPanel.prefab(DebugPanelView) + DebugPresenter + DevConsole.
// 이 컴포넌트는 씬(Game 오브젝트)에 붙어 있어 이름을 그대로 둔다 — UI 루트가 준비되면 Presenter를 만들고 매 프레임 돌린다.
// u0.12.0까지의 IMGUI 그리기는 없앴다.
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class DebugHud : MonoBehaviour
    {
        [field: Game.Core.ResetOnPlay] public static DebugPresenter Panel { get; private set; }
        /// <summary>콘솔에 글자를 치는 중 (이번 프레임에 닫은 것 포함) — 게임 단축키를 건너뛴다</summary>
        public static bool Typing => Panel != null && Panel.Typing;

        void Update()
        {
            var g = GameRunner.Instance; var r = UiRoot.Instance;
            if (g == null || r == null || !r.HasScreens) return;
            if (Panel == null || !Panel.Alive) Panel = new DebugPresenter(r, g);
            Panel.Update();
        }

        void OnDestroy() { Panel?.Destroy(); Panel = null; }
    }
}
