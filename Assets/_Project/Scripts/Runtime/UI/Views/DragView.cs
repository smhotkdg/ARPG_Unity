// 화면 View — 끌고 있는 아이템 그림(유령) + 석판 미리보기 글자. 레이캐스트를 막지 않는다(프리팹 CanvasGroup).
using UnityEngine;

namespace Game.Runtime.UI
{
    public class DragView : ViewBase
    {
        [SerializeField] ItemCellView ghost;
        [SerializeField, Optional] LabelView preview;
        public void SetGhost(ItemCellData d) { UiText.Show(gameObject, true); if (Has(ghost, "ghost")) { UiText.Show(ghost, true); ghost.Set(d); } }
        public void MoveGhost(Vector2 panelTopLeft) { if (ghost) UiRoot.Place(ghost.Rect, panelTopLeft); }
        /// <summary>state: Good·Bad·Known·Hint (Runewords.SocketPreview 종류)</summary>
        public void SetPreview(string text, string state, Vector2 panel)
        {
            if (!preview) return;
            UiText.Show(preview, text != null); if (text == null) return;
            preview.Set(text); preview.SetState(state); UiRoot.Place(preview.Rect, panel);
        }
        public void Hide() { if (ghost) UiText.Show(ghost, false); if (preview) UiText.Show(preview, false); }
        public override void PreviewSample() { SetGhost(new ItemCellData { W = 1, H = 3, Rarity = new Color(0.49f, 0.59f, 1f) }); MoveGhost(new Vector2(600, 300)); SetPreview("소켓 2/3 → 룬 박기", "Progress", new Vector2(640, 420)); }
    }
}
