// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>체크 상자 + 글자</summary>
    public class ToggleView : ViewBase
    {
        [SerializeField] Toggle toggle;
        [SerializeField, Optional] TMP_Text label;
        public event Action<bool> Changed;
        void Awake() { if (toggle) toggle.onValueChanged.AddListener(v => Changed?.Invoke(v)); }
        public void Set(string text, bool on) { if (label) UiText.Set(label, text); if (Has(toggle, "toggle")) toggle.SetIsOnWithoutNotify(on); }
        public bool Value => toggle != null && toggle.isOn;
        public override void PreviewSample() => Set("다시 보지 않기", true);
    }
}
