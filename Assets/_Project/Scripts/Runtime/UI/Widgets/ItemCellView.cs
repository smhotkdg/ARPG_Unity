// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>아이템 칸 그림: 아이콘(코드 그림 텍스처) + 문양 글자 + 각인 홈 + 고대 주문 선 + 잠금 표시. 희귀도 색은 데이터.
    /// 상태: Normal·Selected·Dragging·Flash·SockTarget·SockBad</summary>
    public class ItemCellView : ViewBase
    {
        [SerializeField] RawImage icon;
        [SerializeField, Optional] UiBox frame;
        [SerializeField, Optional] TMP_Text glyphTemplate;
        [SerializeField, Optional] SocketHoleView holeTemplate;
        [SerializeField, Optional] Image lineTemplate;
        [SerializeField, Optional] GameObject lockBadge;
        [SerializeField, Optional] CanvasGroup socketLayer;
        [SerializeField, Optional] UiStateSwitch state;
        [SerializeField, Optional] UiPointer pointer;
        [SerializeField, Optional, Range(0, 1)] float frameAlpha = 0.55f, fillAlpha = 0.12f;
        UiPool<TMP_Text> glyphs; UiPool<SocketHoleView> holes; UiPool<Image> lines;
        public UiPointer Pointer => pointer;
        public RectTransform Rect => (RectTransform)transform;
        /// <summary>이 칸이 보여 주는 아이템 (Presenter가 넣음)</summary>
        [NonSerialized] public object Item;
        bool hoverSockets;

        public void Set(ItemCellData d)
        {
            Rect.sizeDelta = new Vector2(d.W * d.Cell * UiRoot.K, d.H * d.Cell * UiRoot.K);
            if (Has(icon, "icon")) { icon.texture = d.Icon; icon.enabled = d.Icon != null; aspect = d.H > 0 ? d.W / (float)d.H : 1; FitAspect(); }
            if (frame) { var c = d.Rarity; frame.Set(new Color(c.r, c.g, c.b, fillAlpha), d.RwGlow ? new Color(0.83f, 0.69f, 0.22f) : new Color(c.r, c.g, c.b, frameAlpha), frame.Border, frame.Radius); }
            var k = d.Cell / ItemArt.CELL;
            if (glyphTemplate)
            {
                glyphs ??= new UiPool<TMP_Text>(glyphTemplate);
                glyphs.Sync(d.Glyphs, (t, g, _) =>
                {
                    var s = g.Size * k * UiRoot.K;
                    t.fontSize = s; t.color = InkStyle.ForUi(g.Color); t.fontStyle = g.Bold ? FontStyles.Bold : FontStyles.Normal; UiText.Set(t, g.Text);
                    var rt = t.rectTransform; rt.sizeDelta = new Vector2(s * 2, s * 1.3f);
                    rt.anchoredPosition = new Vector2(g.Pos.x * k * UiRoot.K, -g.Pos.y * k * UiRoot.K);
                });
            }
            if (holeTemplate)
            {
                holes ??= new UiPool<SocketHoleView>(holeTemplate);
                holes.Sync(d.Sockets, (h, s, _) => h.Set(new SocketData { Pos = s.Pos * k, D = s.D * k, Glyph = s.Glyph, Border = s.Border, Full = s.Full }));
            }
            if (lineTemplate)
            {
                lines ??= new UiPool<Image>(lineTemplate);
                lines.ReleaseAll();
                if (d.RwLine != null)
                    for (int i = 1; i < d.RwLine.Count; i++)
                    {
                        var a = d.RwLine[i - 1] * k * UiRoot.K; var b = d.RwLine[i] * k * UiRoot.K; a.y = -a.y; b.y = -b.y;
                        var l = lines.Get(); var rt = l.rectTransform; var v = b - a;
                        rt.anchoredPosition = a; rt.sizeDelta = new Vector2(v.magnitude, rt.sizeDelta.y); rt.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
                    }
            }
            if (lockBadge) UiText.Show(lockBadge, d.Locked);
            hoverSockets = d.SocketsOnHover;
            if (socketLayer) socketLayer.alpha = hoverSockets ? 0 : 1;
            if (state) state.Set("Normal");
        }
        float aspect = 1;
        /// <summary>u0.17.2 칸 비율(W:H)과 상자 비율이 다르면(예: 툴팁의 네모 자리) 그림을 늘이지 않고 가운데 맞춤 (uvRect, 텍스처는 Clamp·가장자리 투명)</summary>
        void FitAspect()
        {
            if (!icon) return;
            var r = icon.rectTransform.rect; if (r.width <= 0 || r.height <= 0) return;
            var box = r.width / r.height;
            if (Mathf.Abs(box - aspect) < 0.01f) { icon.uvRect = new Rect(0, 0, 1, 1); return; }
            if (box > aspect) { var w = box / aspect; icon.uvRect = new Rect((1 - w) / 2, 0, w, 1); }
            else { var h = aspect / box; icon.uvRect = new Rect(0, (1 - h) / 2, 1, h); }
        }
        protected void OnRectTransformDimensionsChange() => FitAspect();
        public void SetState(string s) { if (state) state.Set(s); }
        public void SetHover(bool on) { if (socketLayer && hoverSockets) socketLayer.alpha = on ? 1 : 0; }
        /// <summary>석판 미리보기: 다음 홈에 번호</summary>
        public void ShowNextHole(int index, string number) { if (holes != null && index < holes.Live.Count) holes.Live[index].SetNext(number); }
    }
}
