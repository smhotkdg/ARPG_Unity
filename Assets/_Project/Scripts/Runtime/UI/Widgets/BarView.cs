// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>채움 막대 (Image Filled의 fillAmount) + 글자. 구슬·경험치·보스 체력 등</summary>
    public class BarView : ViewBase
    {
        [SerializeField] Image fill;
        [SerializeField, Optional] TMP_Text text;
        [SerializeField, Optional] UiStateSwitch state;
        [SerializeField, Tooltip("u0.19.2 값 0~1을 채움 그림의 이 구간에 맞춘다 (잉크 구슬: 병목 위·바닥 여백을 빼고 몸통만)")] Vector2 fillRange = new Vector2(0, 1);
        public void Set(float v)
        {
            if (!Has(fill, "fill")) return;
            v = Mathf.Clamp01(float.IsNaN(v) ? 0 : v);
            if (v > 0 && fillRange != new Vector2(0, 1)) v = Mathf.Lerp(fillRange.x, fillRange.y, v);
            if (Mathf.Abs(fill.fillAmount - v) > 0.001f) fill.fillAmount = v;
        }
        public void SetText(string s) { if (text) UiText.Set(text, s); }
        public void SetState(string s) { if (state) state.Set(s); }
        public override void PreviewSample() { Set(0.62f); SetText("62 / 100"); }
    }
}
