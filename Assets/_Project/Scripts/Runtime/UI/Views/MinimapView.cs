// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>오른쪽 위 미니맵: 밝혀진 칸 텍스처(RawImage)를 옮기고 확대 + 아이콘 층. 휠로 확대 단계</summary>
    public class MinimapView : ViewBase
    {
        [SerializeField] RectTransform frame;
        [SerializeField, Optional] UiBox frameBox;
        [SerializeField] RawImage map;
        [SerializeField] MapIconLayer icons;
        [SerializeField, Optional] UiWheel wheel;
        [SerializeField, Optional] LayoutElement sizeLayout;
        public event Action<float> Zoomed;
        public MapIconLayer Icons => icons;
        void Awake() { if (wheel) wheel.Scrolled += d => Zoomed?.Invoke(d); }
        /// <summary>틀 안쪽 크기 (웹 px)</summary>
        public Vector2 InnerSize => frame ? frame.rect.size / UiRoot.K : new Vector2(200, 200);
        public void SetVisible(bool on) => UiText.Show(frame, on);
        public void SetSize(float px) { if (Has(frame, "frame")) frame.sizeDelta = new Vector2(px, px) * UiRoot.K; }
        public void SetAccent(Color c) { if (frameBox) { frameBox.BorderColor = c; frameBox.SetVerticesDirty(); } }
        public void SetTexture(Texture t) { if (Has(map, "map")) { map.texture = t; map.rectTransform.sizeDelta = new Vector2(t.width, t.height) * UiRoot.K; } }
        /// <summary>텍스처 왼쪽 위를 (x, y) 웹 px에 두고 z배</summary>
        public void SetTransform(Vector2 offset, float z)
        {
            if (!map) return;
            map.rectTransform.anchoredPosition = new Vector2(offset.x, -offset.y) * UiRoot.K; map.rectTransform.localScale = new Vector3(z, z, 1);
        }
        public override void PreviewSample() { SetVisible(true); SetSize(200); SetAccent(new Color(1f, 0.55f, 0.2f)); }
    }
}
