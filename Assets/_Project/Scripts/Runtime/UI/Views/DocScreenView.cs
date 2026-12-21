// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>문서형 화면 (제목 + 내용 문서 + 아래 버튼 줄 + 닫기): 결과·일괄 정리·확인 창·일시정지·도감·스킬 정보가 이 View를 쓴다(프리팹 변형).
    /// state: 화면마다 자유 (예: 결과 Extract·Death)</summary>
    public class DocScreenView : ViewBase
    {
        [SerializeField] TMP_Text title;
        [SerializeField, Optional] TMP_Text subtitle;
        [SerializeField, Optional] ButtonView closeButton;
        [SerializeField, Optional] ButtonView helpButton;
        [SerializeField] DocView body;
        [SerializeField, Optional] ButtonRowView footer;
        [SerializeField, Optional] UiStateSwitch state;
        [SerializeField, Optional] ScrollRect scroll;
        [SerializeField, Optional] Image stamp;   // u0.19.2 결과 도장 (사망·탈출·신기록)
        public event Action CloseClicked, HelpClicked;
        void Awake() { if (closeButton) closeButton.Clicked += () => CloseClicked?.Invoke(); if (helpButton) helpButton.Clicked += () => HelpClicked?.Invoke(); }
        /// <summary>도장 그림. null이면 숨긴다</summary>
        public void SetStamp(Sprite sp) { if (!stamp) return; stamp.sprite = sp; stamp.gameObject.SetActive(sp != null); }
        public void SetTitle(string t, string st = null) { if (Has(title, "title")) UiText.Set(title, t); if (state && st != null) state.Set(st); }
        public void SetSubtitle(string s) { if (subtitle) { UiText.Show(subtitle, !string.IsNullOrEmpty(s)); UiText.Set(subtitle, s); } }
        public void SetBody(IReadOnlyList<Blk> doc, bool scrollTop = false) { if (Has(body, "body")) body.Set(doc); if (scrollTop && scroll) scroll.verticalNormalizedPosition = 1; }
        public void SetFooter(IReadOnlyList<BtnData> btns) { if (footer) { UiText.Show(footer, btns != null && btns.Count > 0); footer.Set(btns); } }
        public void ShowHelp(bool on) { if (helpButton) UiText.Show(helpButton, on); }
        public override void PreviewSample()
        {
            SetTitle("탈출 성공", "Extract");
            var d = new Doc(); d.Kv("가져온 것 총 가치", "<b><color=#e8d070><size=18>3,250 골드</size></color></b>"); d.Kv("도달한 층", "지하 3층"); d.Kv("플레이 시간", "12분 04초");
            SetBody(d); SetFooter(new[] { new BtnData("감정하기 (3) ▶", null, null, "go"), new BtnData("일괄 정리 ▶", null) });
        }
        public override void ApplySample(UiSample s)
        {
            SetTitle(s.Title); SetSubtitle(s.Sub); SetBody(s.Doc(), true); SetFooter(s.Buttons());
        }
    }
}
