// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>지도 아이콘 층: 모양별 템플릿(dot·square·diamond·up·tri·ring) + 플레이어 표시. 색·위치는 데이터(웹 px, 왼쪽 위 0)</summary>
    public class MapIconLayer : ViewBase
    {
        [Serializable] public class Shape { public string Name; public Image Template; }
        [SerializeField] List<Shape> shapes = new List<Shape>();
        [SerializeField, Optional] RectTransform player;
        [SerializeField, Optional] RectTransform playerArrow;
        Dictionary<string, UiPool<Image>> pools;
        public RectTransform Rect => (RectTransform)transform;
        public void Set(IReadOnlyList<MapIconData> icons)
        {
            if (pools == null) { pools = new Dictionary<string, UiPool<Image>>(); foreach (var s in shapes) if (s.Template) pools[s.Name] = new UiPool<Image>(s.Template); }
            foreach (var p in pools.Values) p.ReleaseAll();
            foreach (var ic in icons)
            {
                if (!pools.TryGetValue(ic.Shape, out var p)) continue;
                var img = p.Get(); img.color = ic.Color;
                var rt = img.rectTransform; rt.anchoredPosition = new Vector2(ic.Pos.x, -ic.Pos.y) * UiRoot.K; rt.sizeDelta = new Vector2(ic.Size, ic.Size) * 2 * UiRoot.K;
            }
            if (player) player.SetAsLastSibling();
        }
        public void SetPlayer(Vector2 pos, float angleDeg, float r)
        {
            if (!player) return;
            player.anchoredPosition = new Vector2(pos.x, -pos.y) * UiRoot.K; player.sizeDelta = new Vector2(r, r) * 2 * UiRoot.K;
            if (playerArrow) playerArrow.localEulerAngles = new Vector3(0, 0, angleDeg);
        }
    }
}
