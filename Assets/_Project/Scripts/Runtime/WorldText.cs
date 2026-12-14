using Game.Core;
// 월드 글자 (피해 숫자·라벨·전리품 이름): TextMeshPro(월드) + 검은 그림자 1벌. 글꼴은 UiRoot가 넣는 TMP 글꼴(없으면 TMP 기본).
// 크기는 웹 px 기준: 1줄 높이 ≈ px/64 유닛 (TMP 월드 글자는 fontSize 10 ≈ 1유닛).
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    public static class WorldText
    {
        [ResetOnPlay] static TMP_FontAsset font;
        public static TMP_FontAsset Font { get { if (font == null) font = TMP_Settings.defaultFontAsset; return font; } set { font = value; } }
        /// <summary>줄 높이 보정</summary>
        public static float Scale = 1f;
        static float Size(double px) => (float)(px / 64f * 10f * Scale);

        /// <summary>월드 글자 하나 (u0.12.0: 프리팹 WorldLabel = 글자 + 그림자, PileLabel = 그림자 없음). 정렬·줄바꿈·글꼴은 프리팹에</summary>
        public static TextMeshPro Make(Transform parent, string text, double px, Color color, int order, bool shadow = true)
        {
            var tm = WorldConfig.I.Prefabs.Spawn(shadow ? "WorldLabel" : "PileLabel", parent, "text").GetComponent<TextMeshPro>();
            Reset(tm, text, px, color, order);
            return tm;
        }
        /// <summary>풀에서 다시 쓸 때: 크기·색·순서를 Make와 같게 되돌린다</summary>
        public static void Reset(TextMeshPro tm, string text, double px, Color color, int order)
        {
            if (Font != null && tm.font != Font) tm.font = Font;
            tm.fontSize = Size(px); tm.sortingOrder = order;
            if (tm.transform.childCount > 0) { var s = tm.transform.GetChild(0).GetComponent<TextMeshPro>(); if (s) { if (Font != null && s.font != Font) s.font = Font; s.fontSize = tm.fontSize; s.sortingOrder = order - 1; } }
            Set(tm, text, color);
        }
        /// <summary>글자와 그림자를 함께 바꾼다</summary>
        public static void Set(TextMeshPro tm, string text, Color? color = null, Color? shadow = null)
        {
            if (tm.text != text) tm.text = text;
            if (color.HasValue) tm.color = color.Value;
            if (tm.transform.childCount > 0) { var s = tm.transform.GetChild(0).GetComponent<TextMeshPro>(); if (s) { if (s.text != text) s.text = text; var a = tm.color.a; var sc = shadow ?? new Color(0, 0, 0, 0.9f); s.color = new Color(sc.r, sc.g, sc.b, a * sc.a); } }
        }
        /// <summary>u0.19.1 그림자 끄기 (종이 꼬리표 라벨)</summary>
        public static void ShadowOff(TextMeshPro tm) { if (tm != null && tm.transform.childCount > 0) tm.transform.GetChild(0).gameObject.SetActive(false); }
        /// <summary>u0.15.0 글꼴 바꾸기 (잉크 피해 숫자 = 손글씨). 다음 Reset 때 기본 글꼴로 돌아간다</summary>
        public static void UseFont(TextMeshPro tm, TMP_FontAsset f)
        {
            if (f == null || tm == null) return;
            if (tm.font != f) tm.font = f;
            if (tm.transform.childCount > 0) { var s = tm.transform.GetChild(0).GetComponent<TextMeshPro>(); if (s && s.font != f) s.font = f; }
        }
        /// <summary>글자 크기 (웹 px): 라벨 바탕 크기용</summary>
        public static Vector2 SizePx(TextMeshPro t)
        {
            var v = t.GetPreferredValues(t.text);
            var s = t.transform.lossyScale;
            return new Vector2(v.x * s.x * (float)Coords.PPU, v.y * s.y * (float)Coords.PPU);
        }
    }
}
