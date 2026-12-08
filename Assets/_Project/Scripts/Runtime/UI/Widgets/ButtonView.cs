// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>버튼 위젯: 글자 · 켜짐(On/Off) 상태 · 꺼진 이유 툴팁</summary>
    public class ButtonView : ViewBase
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text label;
        [SerializeField, Optional] UiStateSwitch state;
        [SerializeField, Optional] UiPointer pointer;
        public event Action Clicked;
        /// <summary>누른 순간 (레벨업 잠금 규칙용)</summary>
        public event Action Pressed;
        Action bound;
        void Awake()
        {
            if (button) button.onClick.AddListener(() => { Clicked?.Invoke(); bound?.Invoke(); });
            if (pointer) pointer.Down += e => { if (e.Button == 0) Pressed?.Invoke(); };
        }
        public void Set(BtnData d)
        {
            SetLabel(d.Label); bound = d.OnClick;
            SetInteractable(d.Disabled == null); SetTip(d.Disabled ?? d.Tip); SetOn(d.On);
        }
        public void SetLabel(string s) { if (Has(label, "label")) UiText.Set(label, s); }
        public void SetInteractable(bool v) { if (Has(button, "button") && button.interactable != v) button.interactable = v; }
        public void SetOn(bool on) { if (state) state.Set(on ? "On" : "Off"); }
        public void SetTip(string t) { if (pointer) pointer.Tip = t; }
        public void Bind(Action a) => bound = a;
        public override void PreviewSample() => SetLabel("버튼 예시");
    }
}
