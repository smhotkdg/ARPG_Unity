// web ui/Notify.ts: 화면 가운데 위 배너 하나 · 아래에서 쌓이는 토스트
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class NotifyView
    {
        readonly VisualElement layer;
        VisualElement banner; float bannerOut, bannerKill;
        class ToastE { public Label E; public float Out, Kill; }
        readonly List<ToastE> toasts = new List<ToastE>();
        int toastStack;

        public NotifyView(UiRoot ui) { layer = ui.NotifyLayer; }

        public void Banner(string big, string small = "", double ms = 2600, string color = null)
        {
            banner?.RemoveFromHierarchy();
            var b = El.Div("banner enter", layer);
            var t = El.Text("big", b, big);
            if (!string.IsNullOrEmpty(color)) t.style.color = El.Css(color);
            if (!string.IsNullOrEmpty(small)) El.Text("small", b, small);
            b.schedule.Execute(() => b.RemoveFromClassList("enter")).StartingIn(16);
            banner = b; bannerOut = Time.unscaledTime + (float)ms / 1000; bannerKill = bannerOut + 0.5f;
        }
        public void ClearBanner() { banner?.RemoveFromHierarchy(); banner = null; }

        public void Toast(string text, double ms = 2200)
        {
            var t = El.Text("toast", layer, text);
            t.style.top = 560 - toastStack * 28;
            toastStack++;
            toasts.Add(new ToastE { E = t, Out = Time.unscaledTime + (float)ms / 1000, Kill = Time.unscaledTime + (float)ms / 1000 + 0.4f });
        }

        public void Update()
        {
            var now = Time.unscaledTime;
            if (banner != null)
            {
                if (now > bannerOut) banner.AddToClassList("leave");
                if (now > bannerKill) { banner.RemoveFromHierarchy(); banner = null; }
            }
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var t = toasts[i];
                if (now > t.Out) t.E.AddToClassList("leave");
                if (now > t.Kill) { t.E.RemoveFromHierarchy(); toasts.RemoveAt(i); toastStack = Mathf.Max(0, toastStack - 1); }
            }
        }
    }
}
