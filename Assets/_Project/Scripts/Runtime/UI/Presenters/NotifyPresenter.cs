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

        public NotifyPresenter(NotifyView view) { v = view; }

        public void Banner(string big, string small = "", double ms = 2600, string color = null)
        {
            if (!v) return;
            v.ShowBanner(big, small, string.IsNullOrEmpty(color) ? (Color?)null : Coords.Css(color));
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
                if (now > bannerKill) ClearBanner();
                else if (now > bannerOut) { var k = (now - bannerOut) / 0.5f; v.SetBannerAnim(1 - k, 1, 0); }
                else { var k = Mathf.Clamp01((now - bannerIn) / 0.26f); v.SetBannerAnim(k, Mathf.Lerp(0.9f, 1, k), 10 * (1 - k)); }
            }
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var t = toasts[i];
                if (now > t.Kill) { v.ReleaseToast(t.E); toasts.RemoveAt(i); toastStack = Mathf.Max(0, toastStack - 1); continue; }
                if (now > t.Out) t.E.SetAlpha(1 - (now - t.Out) / 0.4f);
            }
        }
    }
}
