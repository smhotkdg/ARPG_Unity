// u0.15.0 연쇄 HUD 화면 (UI/Prefabs/Screens/Cascade): 스킬바 위 "연쇄 ×N" 카운터 + 화면 위 가운데 조합 이름 배너.
// 참조 + Set 함수만. 시간·단계 계산은 CascadePresenter.
using TMPro;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class CascadeView : ViewBase
    {
        [SerializeField] RectTransform counter;
        [SerializeField] CanvasGroup counterGroup;
        [SerializeField] TMP_Text counterText;
        [SerializeField] RectTransform banner;
        [SerializeField] CanvasGroup bannerGroup;
        [SerializeField] TMP_Text bannerName;
        [SerializeField, Optional] TMP_Text bannerSmall;
        Color counterBase; bool baseSet;

        /// <summary>연쇄 카운터: 글자 · 투명도 · 배율 · 색(단계, null = 프리팹 색)</summary>
        public void SetCounter(string text, float alpha, float scale, Color? color)
        {
            if (!Has(counter, "counter")) return;
            if (!baseSet && counterText) { counterBase = counterText.color; baseSet = true; }
            UiText.Show(counter, alpha > 0.001f);
            UiText.Set(counterText, text);
            if (counterText) counterText.color = color ?? counterBase;
            if (counterGroup) counterGroup.alpha = alpha;
            counter.localScale = new Vector3(scale, scale, 1);
        }
        /// <summary>조합 배너: 이름 · 작은 글 · 투명도 · 배율 · 색</summary>
        public void SetBanner(string name, string small, float alpha, float scale, Color color)
        {
            if (!Has(banner, "banner")) return;
            UiText.Show(banner, alpha > 0.001f);
            UiText.Set(bannerName, name); if (bannerName) bannerName.color = color;
            if (bannerSmall) { UiText.Show(bannerSmall, !string.IsNullOrEmpty(small)); UiText.Set(bannerSmall, small); }
            if (bannerGroup) bannerGroup.alpha = alpha;
            banner.localScale = new Vector3(scale, scale, 1);
        }
        public override void PreviewSample()
        {
            SetCounter("연쇄 ×7", 1, 1.15f, new Color(1f, 0.82f, 0.1f));
            SetBanner("천둥 사슬", "새 조합 발견!", 1, 1.1f, new Color(1f, 0.8f, 0.2f));
        }
    }
}
