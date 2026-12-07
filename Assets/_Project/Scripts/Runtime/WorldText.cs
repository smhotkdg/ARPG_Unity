// 월드 글자 (피해 숫자·라벨·전리품 이름). TextMeshPro(com.unity.ugui)가 매니페스트에 없어 기본 TextMesh + 검은 그림자 1벌로 그린다 (blocked.md #2).
// 크기는 웹 px(fontSize) 기준: 1줄 높이 ≈ px/64 유닛.
using UnityEngine;

namespace Game.Runtime
{
    public static class WorldText
    {
        static Font font;
        public static Font Font { get { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; } set { font = value; } }
        const int FS = 48;
        /// <summary>줄 높이 보정 (TextMesh: characterSize 1 · fontSize 10 ≈ 1유닛)</summary>
        public static float Scale = 1f;

        public static TextMesh Make(Transform parent, string text, double px, Color color, int order, bool shadow = true)
        {
            var go = new GameObject("text"); go.transform.SetParent(parent, false);
            var tm = Setup(go, text, px, color, order);
            if (shadow)
            {
                var sh = new GameObject("shadow"); sh.transform.SetParent(go.transform, false);
                var off = 1.5f / 64f / go.transform.localScale.x;   // 그림자 1.5px 오른쪽 아래 (부모 배율을 받으므로 나눈다)
                sh.transform.localPosition = new Vector3(off, -off, 0.001f);
                var s = Setup(sh, text, px, new Color(0, 0, 0, color.a * 0.9f), order - 1);
                sh.transform.localScale = Vector3.one;
            }
            return tm;
        }
        static TextMesh Setup(GameObject go, string text, double px, Color color, int order)
        {
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font; tm.fontSize = FS; tm.text = text; tm.color = color;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.characterSize = 1;
            go.transform.localScale = Vector3.one * (float)(px / 64f * 10f / FS * Scale);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = Font.material; mr.sortingOrder = order;
            return tm;
        }
        /// <summary>풀에서 다시 쓸 때: 크기·색·순서를 Make와 같게 되돌린다</summary>
        public static void Reset(TextMesh tm, string text, double px, Color color, int order)
        {
            tm.transform.localScale = Vector3.one * (float)(px / 64f * 10f / FS * Scale);
            tm.GetComponent<MeshRenderer>().sortingOrder = order;
            if (tm.transform.childCount > 0) tm.transform.GetChild(0).GetComponent<MeshRenderer>().sortingOrder = order - 1;
            Set(tm, text, color);
        }
        /// <summary>글자와 그림자를 함께 바꾼다</summary>
        public static void Set(TextMesh tm, string text, Color? color = null)
        {
            tm.text = text; if (color.HasValue) tm.color = color.Value;
            if (tm.transform.childCount > 0) { var s = tm.transform.GetChild(0).GetComponent<TextMesh>(); if (s) { s.text = text; var a = tm.color.a; s.color = new Color(0, 0, 0, a * 0.9f); } }
        }
    }
}
