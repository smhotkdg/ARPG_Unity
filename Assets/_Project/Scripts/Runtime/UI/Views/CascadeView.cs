// u0.15.0 연쇄 HUD 화면 (UI/Prefabs/Screens/Cascade): 스킬바 위 "연쇄 ×N" 카운터 + 화면 위 가운데 조합 이름 배너.
// 참조 + Set 함수만. 시간·단계 계산은 CascadePresenter.
// u0.18.1 이펙트 시트 그림(ui_burst): 배너 = burst 위에 ribbon(+ 처음 발견 wind_wreath, 번개 조합 crossed_bolts), 카운터 = badge 안에 숫자 + star_chain(단계만큼 채움).
//   그림은 프리팹 Image에 연결(Art/Cartoon/fx/fx_ui_burst_*). 비어 있으면 그 장식만 꺼진다([Optional]).
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
        [SerializeField, Optional] Image counterBadge;
        [SerializeField, Optional] Image counterStars;
        [SerializeField, Optional] Image bannerBurst;
        [SerializeField, Optional] Image bannerRibbon;
        [SerializeField, Optional] Image bannerWreath;
        [SerializeField, Optional] Image bannerBolts;
        [SerializeField, Optional] Image bannerTag;   // u0.19.2 이미 아는 조합 = 작은 번개 꼬리표 (ui_banner_combo_small), 처음 = 원래 리본
        [SerializeField] Color inkText = new Color(0.08f, 0.08f, 0.08f, 1);
        Color counterBase; bool baseSet; bool art;

        /// <summary>연쇄 카운터: 글자 · 투명도 · 배율 · 색(단계, null = 프리팹 색)</summary>
        public void SetCounter(string text, float alpha, float scale, Color? color, float stars = 0)
        {
            if (!Has(counter, "counter")) return;
            if (!baseSet && counterText) { counterBase = counterText.color; baseSet = true; }
            UiText.Show(counter, alpha > 0.001f);
            UiText.Set(counterText, text);
            if (counterText) counterText.color = color ?? counterBase;
            if (counterStars) { counterStars.fillAmount = stars; if (color.HasValue) counterStars.color = color.Value; }
            if (counterGroup) counterGroup.alpha = alpha;
            counter.localScale = new Vector3(scale, scale, 1);
        }
        /// <summary>조합 배너: 이름 · 작은 글 · 투명도 · 배율 · 색</summary>
        public void SetBanner(string name, string small, float alpha, float scale, Color color)
        {
            if (!Has(banner, "banner")) return;
            UiText.Show(banner, alpha > 0.001f);
            UiText.Set(bannerName, name); if (bannerName) bannerName.color = art && bannerRibbon ? inkText : color;
            if (bannerRibbon) bannerRibbon.color = color;
            if (bannerBurst) bannerBurst.color = Color.Lerp(Color.white, color, 0.35f);
            if (bannerSmall) { UiText.Show(bannerSmall, !string.IsNullOrEmpty(small)); UiText.Set(bannerSmall, small); }
            if (bannerGroup) bannerGroup.alpha = alpha;
            banner.localScale = new Vector3(scale, scale, 1);
        }
        /// <summary>그림 장식 켜기(카툰 스타일) · 처음 발견(wind_wreath) · 번개 조합(crossed_bolts)</summary>
        /// <summary>작은 꼬리표 그림. null이면 원래 리본</summary>
        public void SetTagArt(Sprite sp) { if (bannerTag) bannerTag.sprite = sp; }
        public void SetArt(bool on, bool first, bool lightning)
        {
            art = on;
            var small = bannerTag && bannerTag.sprite && !first;
            void Show(Image i, bool v) { if (i && i.gameObject.activeSelf != v) i.gameObject.SetActive(v); }
            Show(counterBadge, on); Show(counterStars, on); Show(bannerBurst, on && !small); Show(bannerRibbon, on && !small); Show(bannerTag, on && small);
            Show(bannerWreath, on && first); Show(bannerBolts, on && lightning && !small);
        }
        public override void PreviewSample()
        {
            SetArt(true, true, true);
            SetCounter("연쇄 ×7", 1, 1.15f, new Color(1f, 0.82f, 0.1f), 1);
            SetBanner("천둥 사슬", "새 조합 발견!", 1, 1.1f, new Color(1f, 0.8f, 0.2f));
        }
    }
}
