// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>튜토리얼: 대상 둘레만 밝게(어두운 사각형 4장) + 노란 테두리 + 설명 카드</summary>
    public class TutorialView : ViewBase
    {
        [SerializeField] RectTransform[] dims = Array.Empty<RectTransform>();
        [SerializeField, Optional] RectTransform spot;
        [SerializeField] RectTransform card;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text text;
        [SerializeField, Optional] ToggleView dontShow;
        [SerializeField] ButtonView skipButton;
        [SerializeField] ButtonView nextButton;
        public ButtonView Skip => skipButton;
        public ButtonView Next => nextButton;
        public ToggleView DontShow => dontShow;
        public void SetText(string t, string body, bool last, bool dontShowValue)
        {
            if (Has(title, "title")) UiText.Set(title, t);
            if (Has(text, "text")) UiText.Set(text, body);
            if (dontShow) { UiText.Show(dontShow, last); dontShow.Set(" 다시 보지 않기", dontShowValue); }
            if (skipButton) UiText.Show(skipButton, !last);
            nextButton?.SetLabel(last ? "알겠다" : "다음 ▶");
            if (card) LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        }
        static void R(RectTransform r, float x, float y, float w, float h)
        {
            if (!r) return;
            r.anchoredPosition = new Vector2(x, -y) * UiRoot.K; r.sizeDelta = new Vector2(Mathf.Max(0, w), Mathf.Max(0, h)) * UiRoot.K;
        }
        /// <summary>대상 사각형(패널 좌표)을 밝힌다. null이면 전체를 어둡게 하고 카드를 가운데</summary>
        public void Place(Rect? target, Vector2 panel)
        {
            float W = panel.x, Hh = panel.y;
            var ch = card ? card.rect.height / UiRoot.K : 150; var cw = card ? card.rect.width / UiRoot.K : 380;
            if (target is Rect r)
            {
                float x0 = r.xMin - 6, y0 = r.yMin - 6, x1 = r.xMax + 6, y1 = r.yMax + 6;
                if (spot) { UiText.Show(spot, true); R(spot, x0, y0, x1 - x0, y1 - y0); }
                if (dims.Length >= 4) { R(dims[0], 0, 0, W, y0); R(dims[1], 0, y1, W, Hh - y1); R(dims[2], 0, y0, x0, y1 - y0); R(dims[3], x1, y0, W - x1, y1 - y0); }
                var below = y1 + 10 + ch < Hh;
                UiRoot.Place(card, new Vector2(Mathf.Max(16, Mathf.Min(W - cw - 16, (x0 + x1) / 2 - cw / 2)), below ? y1 + 10 : Mathf.Max(16, y0 - 10 - ch)));
            }
            else
            {
                if (spot) UiText.Show(spot, false);
                if (dims.Length >= 4) { R(dims[0], 0, 0, W, Hh); for (int k = 1; k < 4; k++) R(dims[k], 0, 0, 0, 0); }
                UiRoot.Place(card, new Vector2(W / 2 - cw / 2, Hh / 2 - ch / 2 - 30));
            }
        }
        public override void PreviewSample() { SetText("베이스캠프 <color=#9a917e><size=11>1/3</size></color>", "여기서 장비를 정리하고 원정을 떠난다. 아주 긴 설명이 들어가도 카드가 늘어나야 한다.", false, true); }
    }
}
