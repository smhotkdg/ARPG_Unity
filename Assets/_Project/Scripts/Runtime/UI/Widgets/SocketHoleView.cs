// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>각인 홈 하나: 빈 홈 / 박힌 석판(문양 + 등급색 테두리) / 다음 홈 미리보기(Next)</summary>
    public class SocketHoleView : ViewBase
    {
        [SerializeField] UiBox ring;
        [SerializeField, Optional] TMP_Text glyph;
        [SerializeField, Optional] UiStateSwitch state;
        Color baseBorder; bool baseSet;
        public RectTransform Rect => (RectTransform)transform;
        public void Set(SocketData s)
        {
            var rt = Rect; var d = s.D * UiRoot.K;
            rt.anchoredPosition = new Vector2(s.Pos.x * UiRoot.K, -s.Pos.y * UiRoot.K); rt.sizeDelta = new Vector2(d, d);
            if (Has(ring, "ring"))
            {
                if (!baseSet) { baseBorder = ring.BorderColor; baseSet = true; }
                ring.Radius = d / 2; ring.BorderColor = s.Full ? s.Border : baseBorder; ring.SetVerticesDirty();
            }
            if (glyph) { glyph.fontSize = Mathf.Max(7, s.D * 0.62f) * UiRoot.K; UiText.Set(glyph, s.Full ? s.Glyph : ""); }
            if (state) state.Set(s.Full ? "Full" : "Empty");
        }
        /// <summary>석판을 끌고 있을 때 다음에 박힐 홈</summary>
        public void SetNext(string number) { if (state) state.Set("Next"); if (glyph) UiText.Set(glyph, number); }
    }
}
