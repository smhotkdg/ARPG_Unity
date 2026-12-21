// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>알림: 화면 위쪽 배너 하나 + 아래에서 쌓이는 토스트</summary>
    public class NotifyView : ViewBase
    {
        [SerializeField] RectTransform banner;
        [SerializeField] CanvasGroup bannerGroup;
        [SerializeField] TMP_Text bannerBig;
        [SerializeField, Optional] TMP_Text bannerSmall;
        [SerializeField, Optional] Image bannerBack;   // u0.19.2 보스 리본 (ui_banner_boss), 없으면 글자만
        [SerializeField] LabelView toastTemplate;
        UiPool<LabelView> toasts; Color bigColor; bool colorSet;
        public void ShowBanner(string big, string small, Color? color)
        {
            if (!Has(banner, "banner")) return;
            if (!colorSet && bannerBig) { bigColor = bannerBig.color; colorSet = true; }
            UiText.Show(banner, true); UiText.Set(bannerBig, big); if (bannerBig) bannerBig.color = color.HasValue ? InkStyle.ForUi(color.Value) : bigColor;
            if (bannerSmall) { UiText.Show(bannerSmall, !string.IsNullOrEmpty(small)); UiText.Set(bannerSmall, small); }
        }
        /// <summary>배너 등장·퇴장 연출 값 (투명도·배율·아래로 밀림 px)</summary>
        public void SetBannerAnim(float alpha, float scale, float dy)
        {
            if (bannerGroup) bannerGroup.alpha = alpha;
            if (banner) { banner.localScale = new Vector3(scale, scale, 1); banner.anchoredPosition = new Vector2(banner.anchoredPosition.x, -150 * UiRoot.K - dy * UiRoot.K); }
        }
        public void SetBannerBack(Sprite sp) { if (!bannerBack) return; bannerBack.sprite = sp; bannerBack.gameObject.SetActive(sp != null); }
        public void HideBanner() { if (banner) UiText.Show(banner, false); }
        public LabelView AddToast(string text)
        {
            if (!Has(toastTemplate, "toastTemplate")) return null;
            toasts ??= new UiPool<LabelView>(toastTemplate);
            var t = toasts.Get(); t.Set(text); t.SetAlpha(1); return t;
        }
        public void ReleaseToast(LabelView t) => toasts?.Release(t);
        /// <summary>토스트 세로 위치 (웹 px, 위에서)</summary>
        public static void PlaceToast(LabelView t, float top) { if (t) t.Rect.anchoredPosition = new Vector2(t.Rect.anchoredPosition.x, -top * UiRoot.K); }
        public override void PreviewSample() { ShowBanner("지하 2층", "부서진 성소", null); AddToast("반입 장비가 없어 기본 보급을 장착했습니다"); }
    }
}
