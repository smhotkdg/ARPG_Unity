// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>큰 지도 (M): 텍스처를 영역에 맞춰 + 아이콘 층</summary>
    public class BigMapView : ViewBase
    {
        [SerializeField] RectTransform area;
        [SerializeField] RawImage map;
        [SerializeField] MapIconLayer icons;
        [SerializeField, Optional] TMP_Text title;
        public MapIconLayer Icons => icons;
        public Vector2 AreaSize => area ? area.rect.size / UiRoot.K : new Vector2(840, 560);
        public void SetTitle(string s) { if (title) UiText.Set(title, s); }
        public void SetMap(Texture t, Vector2 offset, Vector2 size)
        {
            if (!Has(map, "map")) return;
            map.texture = t;
            map.rectTransform.anchoredPosition = new Vector2(offset.x, -offset.y) * UiRoot.K; map.rectTransform.sizeDelta = size * UiRoot.K;
        }
        public override void PreviewSample() => SetTitle("지하 2층 — 부서진 성소  ·  M 닫기");
    }
}
