// 월드 글자 (피해 숫자·라벨·전리품 이름): TextMeshPro(월드) + 검은 그림자 1벌. 글꼴은 UiRoot가 넣는 TMP 글꼴(없으면 TMP 기본).
// 크기는 웹 px 기준: 1줄 높이 ≈ px/64 유닛 (TMP 월드 글자는 fontSize 10 ≈ 1유닛).
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    public static class WorldText
    {
        static TMP_FontAsset font;
        public static TMP_FontAsset Font { get { if (font == null) font = TMP_Settings.defaultFontAsset; return font; } set { font = value; } }
        /// <summary>줄 높이 보정</summary>
        public static float Scale = 1f;
        static float Size(double px) => (float)(px / 64f * 10f * Scale);

        public static TextMeshPro Make(Transform parent, string text, double px, Color color, int order, bool shadow = true)
        {
            var go = new GameObject("text"); go.transform.SetParent(parent, false);
            var tm = Setup(go, text, px, color, order);
            if (shadow)
            {
                var sh = new GameObject("shadow"); sh.transform.SetParent(go.transform, false);
                var off = 1.5f / 64f;   // 그림자 1.5px 오른쪽 아래
                sh.transform.localPosition = new Vector3(off, -off, 0.001f);
                Setup(sh, text, px, new Color(0, 0, 0, color.a * 0.9f), order - 1);
            }
            return tm;
        }
        static TextMeshPro Setup(GameObject go, string text, double px, Color color, int order)
        {
            var tm = go.AddComponent<TextMeshPro>();
            if (Font != null) tm.font = Font;
            tm.fontSize = Size(px); tm.text = text; tm.color = color;
            tm.alignment = TextAlignmentOptions.Center; tm.textWrappingMode = TextWrappingModes.NoWrap; tm.overflowMode = TextOverflowModes.Overflow;
            tm.richText = true; tm.raycastTarget = false;
            tm.rectTransform.sizeDelta = new Vector2(8, 1);
            tm.sortingOrder = order;
            return tm;
        }
        /// <summary>풀에서 다시 쓸 때: 크기·색·순서를 Make와 같게 되돌린다</summary>
        public static void Reset(TextMeshPro tm, string text, double px, Color color, int order)
        {
            tm.fontSize = Size(px); tm.sortingOrder = order;
            if (tm.transform.childCount > 0) { var s = tm.transform.GetChild(0).GetComponent<TextMeshPro>(); if (s) { s.fontSize = tm.fontSize; s.sortingOrder = order - 1; } }
            Set(tm, text, color);
        }
        /// <summary>글자와 그림자를 함께 바꾼다</summary>
        public static void Set(TextMeshPro tm, string text, Color? color = null)
        {
            if (tm.text != text) tm.text = text;
            if (color.HasValue) tm.color = color.Value;
            if (tm.transform.childCount > 0) { var s = tm.transform.GetChild(0).GetComponent<TextMeshPro>(); if (s) { if (s.text != text) s.text = text; var a = tm.color.a; s.color = new Color(0, 0, 0, a * 0.9f); } }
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
