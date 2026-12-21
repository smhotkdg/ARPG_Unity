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
        [SerializeField, Optional] Image paperFrame;   // u0.19.2 카툰 종이 테 (ui_frame_minimap) — 안쪽이 종이라 지도 뒤에 둔다
        [SerializeField, Optional] UiBox frameFill;    // 틀 바탕 채움 (종이 테가 있으면 끈다)
        public event Action<float> Zoomed;
        public MapIconLayer Icons => icons;
        void Awake() { if (wheel) wheel.Scrolled += d => Zoomed?.Invoke(d); }
        /// <summary>틀 안쪽 크기 (웹 px)</summary>
        public Vector2 InnerSize => frame ? frame.rect.size / UiRoot.K : new Vector2(200, 200);
        public void SetVisible(bool on) { UiText.Show(frame, on); if (paperFrame && paperFrame.sprite) paperFrame.gameObject.SetActive(on); }
        public void SetSize(float px) { if (Has(frame, "frame")) { frame.sizeDelta = new Vector2(px, px) * UiRoot.K; FitPaper(); } }
        /// <summary>종이 테 그림 안쪽 창(512 중 315)이 틀과 겹치게 — 틀은 RectMask2D라 테는 형제로 두고 여기서 맞춘다</summary>
        [SerializeField] float paperInner = 408f / 512f;   // 여백을 잘라 낸 그림(512 폭)에서 안쪽 선 사이
        void FitPaper()
        {
            if (!paperFrame || !frame) return;
            var rt = paperFrame.rectTransform; rt.anchorMin = rt.anchorMax = frame.anchorMin; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = frame.anchoredPosition + Vector2.Scale(new Vector2(0.5f, 0.5f) - frame.pivot, frame.sizeDelta);
            rt.sizeDelta = frame.sizeDelta / paperInner;
        }
        public void SetAccent(Color c) { if (frameBox) { frameBox.BorderColor = c; frameBox.SetVerticesDirty(); } }
        /// <summary>종이 테 그림. null이면 숨기고 원래 테(UiBox)를 쓴다</summary>
        /// <param name="keepFill">그림 테 안쪽이 비어 있을 때 바탕 채우기를 남긴다 (다크 UI: 밝은 월드 위로 지도가 비쳤다)</param>
        public void SetPaperFrame(Sprite sp, bool keepFill = false)
        {
            if (!paperFrame) return;
            paperFrame.sprite = sp; paperFrame.gameObject.SetActive(sp != null); FitPaper();
            if (frameBox) frameBox.enabled = sp == null;
            if (frameFill) frameFill.enabled = sp == null || keepFill;
        }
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
