// u0.12.0 전리품 프리팹: 바닥 그림 + 이름표(글자) + 이름표 바탕. 세 개의 위치는 EntityViews가 따로 정한다 (이름표는 겹치지 않게 배치).
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class LootParts : ViewBase
    {
        [SerializeField] SpriteRenderer icon;
        [SerializeField] TMPro.TextMeshPro label;
        [SerializeField] SpriteRenderer labelBg;
        public SpriteRenderer Icon => icon;
        public TMPro.TextMeshPro Label => label;
        public SpriteRenderer LabelBg => labelBg;

        /// <summary>이름표가 없는 전리품(골드 등)은 글자·바탕을 끈다</summary>
        public void SetLabel(string text, Color color)
        {
            var on = !string.IsNullOrEmpty(text);
            label.gameObject.SetActive(on); labelBg.gameObject.SetActive(on);
            if (on) WorldText.Set(label, text, color);
        }
    }
}
