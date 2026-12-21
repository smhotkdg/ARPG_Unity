// 화면 View — 프리팹 Screens/Title. 참조 + Set 함수 + 이벤트만 (값은 TitlePresenter).
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Game.Runtime.UI
{
    /// <summary>u0.20.0 제목 화면: 걷는 베이스캠프 위에 제목·메뉴만 겹친다 (docs/design/ux-polish-u0.20.md §5)</summary>
    public class TitleView : ViewBase
    {
        [SerializeField] TMP_Text title;
        [SerializeField, Optional] TMP_Text sub;
        [SerializeField] ButtonView[] items = Array.Empty<ButtonView>();
        [SerializeField, Optional] TMP_Text version;
        [SerializeField, Optional] TMP_Text hint;
        [SerializeField] CanvasGroup group;
        public event Action<int> ItemClicked;
        void Awake() { for (int i = 0; i < items.Length; i++) { var k = i; if (items[i]) items[i].Clicked += () => ItemClicked?.Invoke(k); } }

        public void SetTitle(string t, string s) { if (Has(title, "title")) UiText.Set(title, t); if (sub) UiText.Set(sub, s); }
        public void SetMenu(IReadOnlyList<string> labels)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (!items[i]) continue;
                var on = i < labels.Count && labels[i] != null; items[i].gameObject.SetActive(on);
                if (on) items[i].SetLabel(labels[i]);
            }
        }
        public void SetInfo(string ver, string h) { if (version) UiText.Set(version, ver); if (hint) UiText.Set(hint, h); }
        public void SetAlpha(float a) { if (!Has(group, "group")) return; group.alpha = a; group.blocksRaycasts = a > 0.5f; group.interactable = a > 0.5f; }
        public override void PreviewSample() { SetTitle("저주받은 원정대", "다크 고고학 핵앤슬래시"); SetMenu(new[] { "원정 계속", "설정", "게임 종료" }); SetInfo("u0.20.0", "아무 키나 누르면 시작"); }
    }
}
