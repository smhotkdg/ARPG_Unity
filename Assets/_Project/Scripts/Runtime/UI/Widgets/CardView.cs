// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>카드: 상태(Normal·Done·Known·Locked…) + 안쪽 문서</summary>
    public class CardView : ViewBase
    {
        [SerializeField] DocView body;
        [SerializeField, Optional] UiStateSwitch state;
        [SerializeField, Optional] UiPointer pointer;
        Blk d;
        void Awake() { if (pointer) { pointer.Enter += p => d?.Hover?.Invoke(p); pointer.Exit += () => d?.Leave?.Invoke(); pointer.Click += e => { if (e.Button == 0) d?.Click?.Invoke(); }; } }
        public void Set(Blk b)
        {
            d = b;
            if (state) state.Set(string.IsNullOrEmpty(b.Style) ? "Normal" : b.Style);
            if (pointer) pointer.Tip = b.Tip;
            if (Has(body, "body")) body.Set(b.Children);
        }
        public override void PreviewSample() => Set(Blk.Card("Normal", Blk.T("의뢰: 정예 10마리 처치", "Title"), Blk.T("보상: 골드 300 · 해독 노트 1", "Hint")));
    }
}
