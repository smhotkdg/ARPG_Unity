// web ui/Notify.ts: 화면 가운데 위 배너 하나 · 아래에서 쌓이는 토스트 (시간·연출 값 계산 → NotifyView)
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class NotifyPresenter
    {
        readonly NotifyView v;
        bool banner; float bannerIn, bannerOut, bannerKill;
        class ToastE { public LabelView E; public float Out, Kill; public int Index; }
        readonly List<ToastE> toasts = new List<ToastE>();
        int toastStack;

        /// <summary>패널·모달이 열려 있는가 (배너를 숨긴다). 비면 늘 보인다</summary>
        public System.Func<bool> Covered;
        public NotifyPresenter(NotifyView view) { v = view; }

        /// <summary>back = 배너 뒤 그림 키(카툰 보스 리본 등), 없으면 글자만</summary>
        public void Banner(string big, string small = "", double ms = 2600, string color = null, string back = null)
        {
            if (!v) return;
            v.ShowBanner(big, small, string.IsNullOrEmpty(color) ? (Color?)null : Coords.Css(color));
            v.SetBannerBack(back != null && ArtLib.IsCartoon ? ArtLib.UiSprite(back) ?? (InkStyle.UiDark ? ArtLib.DarkBand() : null) : InkStyle.UiDark ? ArtLib.DarkBand() : null);   // u0.19.2 다크 UI: 그림이 없으면 어두운 띠 (밝은 월드 위 글자)
            banner = true; bannerIn = Time.unscaledTime; bannerOut = bannerIn + (float)ms / 1000; bannerKill = bannerOut + 0.5f;
            v.SetBannerAnim(0, 0.9f, 10);
        }
        public void ClearBanner() { banner = false; if (v) v.HideBanner(); }

        public void Toast(string text, double ms = 2200)
        {
            if (!v) return;
            var t = v.AddToast(text); if (t == null) return;
            NotifyView.PlaceToast(t, 560 - toastStack * 28);
            toastStack++;
            var now = Time.unscaledTime;
            toasts.Add(new ToastE { E = t, Out = now + (float)ms / 1000, Kill = now + (float)ms / 1000 + 0.4f });
        }

        public void Update()
        {
            if (!v) return;
            var now = Time.unscaledTime;
            if (banner)
            {
                // 등장 0.25초 (커졌다 제자리), 퇴장 0.5초 (흐려지며 아래로)
                // u0.19.2 A9: 패널·모달이 열려 있으면 숨긴다 (알림 층이 패널 위라 인벤토리 위에 제목이 겹쳤다). 시간은 그대로 흐른다
                var hide = Covered != null && Covered() ? 0f : 1f;
                if (now > bannerKill) ClearBanner();
                else if (now > bannerOut) { var k = (now - bannerOut) / 0.5f; v.SetBannerAnim((1 - k) * hide, 1, 0); }
                else { var k = Mathf.Clamp01((now - bannerIn) / 0.26f); v.SetBannerAnim(k * hide, Mathf.Lerp(0.9f, 1, k), 10 * (1 - k)); }
            }
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var t = toasts[i];
                if (now > t.Kill) { v.ReleaseToast(t.E); toasts.RemoveAt(i); toastStack = Mathf.Max(0, toastStack - 1); continue; }
                // u0.19.2 패널·모달이 열려 있으면 토스트도 숨긴다 (일시정지 버튼 위에 "도감 등록" 줄이 겹쳤다). 시간은 그대로 흐른다
                var hideT = Covered != null && Covered() ? 0f : 1f;
                t.E.SetAlpha(hideT * (now > t.Out ? 1 - (now - t.Out) / 0.4f : 1));
            }
        }
    }
}
