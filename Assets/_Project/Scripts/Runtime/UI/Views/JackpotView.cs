// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>잭팟: 금색 섬광 + 큰 글씨 (커졌다 작아짐, 흔들림, 사라짐)</summary>
    public class JackpotView : ViewBase
    {
        [SerializeField] CanvasGroup flash;
        [SerializeField] RectTransform textBox;
        [SerializeField, Optional] CanvasGroup textGroup;
        [SerializeField] TMP_Text big;
        [SerializeField, Optional] TMP_Text sub;
        public event Action Done;
        public void Play(string title, string subText)
        {
            UiText.Show(gameObject, true);
            if (Has(big, "big")) UiText.Set(big, title);
            if (sub) { UiText.Show(sub, !string.IsNullOrEmpty(subText)); UiText.Set(sub, subText); }
            StopAllCoroutines(); StartCoroutine(Run());
        }
        IEnumerator Run()
        {
            var t0 = Time.unscaledTime; var p0 = textBox ? textBox.anchoredPosition : Vector2.zero;
            while (true)
            {
                var t = Time.unscaledTime - t0;
                if (flash) flash.alpha = Mathf.Clamp01(1 - t / 0.7f);
                var sh = t < 0.5f ? (1 - t / 0.5f) * 8 * UiRoot.K : 0;
                if (textBox)
                {
                    textBox.anchoredPosition = p0 + new Vector2(UnityEngine.Random.Range(-sh, sh), UnityEngine.Random.Range(-sh, sh));
                    var s = t < 0.25f ? Mathf.Lerp(1.6f, 1, t / 0.25f) : 1; textBox.localScale = new Vector3(s, s, 1);
                }
                if (textGroup) textGroup.alpha = t > 1.8f ? Mathf.Clamp01((2.2f - t) / 0.4f) : 1;
                if (t > 2.2f) break;
                yield return null;
            }
            if (textBox) textBox.anchoredPosition = p0;
            UiText.Show(gameObject, false); Done?.Invoke();
        }
        public override void PreviewSample() { if (big) UiText.Set(big, "잭팟!"); if (sub) UiText.Set(sub, "고대 왕의 반지"); if (flash) flash.alpha = 0.5f; }
    }
}
