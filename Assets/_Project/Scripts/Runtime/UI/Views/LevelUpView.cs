// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>레벨업 3지선다 (+ 슬롯 교체). 0.9초 잠금 동안 흐리게 + 아래 막대. 닫을 수 없는 창 → Esc에 흔들림</summary>
    public class LevelUpView : ViewBase
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] ChoiceCardView cardTemplate;
        [SerializeField] ButtonView refreshButton;
        [SerializeField] ButtonView backButton;
        [SerializeField, Optional] BarView armBar;
        [SerializeField, Optional] CanvasGroup armDim;
        [SerializeField, Optional] RectTransform shakeTarget;
        UiPool<ChoiceCardView> cards;
        public event Action<int> CardPressed, CardClicked;
        public ButtonView Refresh => refreshButton;
        public ButtonView Back => backButton;
        public void SetTitle(string t, string sub) { if (Has(title, "title")) UiText.Set(title, t); if (Has(subtitle, "subtitle")) UiText.Set(subtitle, sub); }
        public void SetCards(IReadOnlyList<ChoiceCardData> list)
        {
            if (!Has(cardTemplate, "cardTemplate")) return;
            cards ??= new UiPool<ChoiceCardView>(cardTemplate);
            cards.Sync(list, (v, d, i) =>
            {
                v.Set(d);
                v.Pointer.ClearHandlers();
                v.Pointer.Down += e => { if (e.Button == 0) CardPressed?.Invoke(i); };
                v.Pointer.Click += e => { if (e.Button == 0) CardClicked?.Invoke(i); };
            });
        }
        public void SetFooter(bool refresh, string refreshLabel, bool refreshOn, bool back)
        {
            if (refreshButton) { UiText.Show(refreshButton, refresh); refreshButton.SetLabel(refreshLabel); refreshButton.SetInteractable(refreshOn); }
            if (backButton) UiText.Show(backButton, back);
        }
        /// <summary>잠금 진행 0~1 (1 = 풀림)</summary>
        public void SetArm(float k)
        {
            if (armBar) { UiText.Show(armBar, k < 1); armBar.Set(k); }
            if (armDim) armDim.alpha = k < 1 ? 0.45f : 1;
        }
        public void Shake() { if (shakeTarget && isActiveAndEnabled) StartCoroutine(ShakeCo()); }
        IEnumerator ShakeCo()
        {
            var p0 = shakeTarget.anchoredPosition;
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime) { shakeTarget.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * 60) * 8 * (1 - t / 0.3f), 0); yield return null; }
            shakeTarget.anchoredPosition = p0;
        }
        public override void PreviewSample()
        {
            SetTitle("레벨 5", "하나를 선택하세요");
            var c = new ChoiceCardData { Glyph = "⚔", IconColor = new Color(0.5f, 0.3f, 0.2f), Cat = "주력 강화", Title = "가르기", CardName = "깊은 상처 <color=#9a917e><size=11>1/3</size></color>", Desc = "출혈 확률 +20%", Key = "[1]", Kind = "Main" };
            SetCards(new[] { c, c, c }); SetFooter(true, "↻ 새로고침 (남은 2)", true, false); SetArm(1);
        }
    }
}
