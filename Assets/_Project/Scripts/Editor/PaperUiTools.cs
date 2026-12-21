// u0.19.2 종이 UI 1회용 변환: UI 프리팹의 위치·크기·구조는 그대로 두고 그림·색·글꼴만 바꾼다.
//   어두운 판넬 → 종이(깊이마다 InkStyle.PanelPaper) · 금색·회색 테 → 잉크 테(흔들림) · 화면 판넬은 아래 4px 그림자
//   글자 색 → InkStyle.OnPaper · 그림자 재질 → 기본 재질 · 큰 글자(제목·배너) → 손글씨 Gaegu
//   버튼 UiHoverLook → 종이 버튼 상자 연결(호버 테·기울기·누름·비활성 빗금)
// 같은 값을 다시 넣어도 바뀌지 않게(멱등) 만들었다. 결과 수는 docs/reports/u0.19.2-paper-ui.json에 남긴다.
// 앞으로는 프리팹을 직접 고친다(AGENTS 2-1: 프리팹이 원본). 이 메뉴는 기록·재현용으로만 남긴다.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Runtime;
using Game.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor
{
    public static class PaperUiTools
    {
        const string PREFABS = "Assets/_Project/UI/Prefabs";
        const string FONTS = "Assets/_Project/Fonts/TMP";
        /// <summary>이 크기(캔버스 단위) 이상 글자는 손글씨 (스타일 규칙 제목 36 · 소제목 24 웹 px ≈ 캔버스 54 · 36)</summary>
        public const float HandFontMin = 34;

        public class Counts { public int Prefabs, Panels, Cells, Borders, Shadows, Texts, HandFont, ShadowMat, Images, Looks, Buttons, Overlays; }

        [MenuItem("Tools/UI/Apply Paper Look (u0.19.2)")]
        public static void Menu()
        {
            var c = Apply();
            var json = JsonUtility.ToJson(c, true);
            Directory.CreateDirectory("docs/reports");
            File.WriteAllText("docs/reports/u0.19.2-paper-ui.json", json);
            Debug.Log("[UI] 종이 UI 변환 끝\n" + json);
        }

        public static TMP_FontAsset Hand => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FONTS}/{InkStyle.FontHand}.asset");
        public static TMP_FontAsset Gothic => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FONTS}/{InkStyle.FontGothic}.asset");

        public static Counts Apply()
        {
            var c = new Counts();
            var hand = Hand; var gothic = Gothic;
            // 손글씨에 없는 글자(기호 등)는 고딕으로 (고딕 대체 표에 OS 기호 글꼴이 이어진다)
            if (hand && gothic && (hand.fallbackFontAssetTable == null || !hand.fallbackFontAssetTable.Contains(gothic)))
            {
                hand.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                hand.fallbackFontAssetTable.Add(gothic); EditorUtility.SetDirty(hand);
            }
            // 중첩 프리팹 원본부터 (의존이 적은 것 먼저) — 바깥 프리팹은 이미 바뀐 값을 물려받는다
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { PREFABS }).Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => AssetDatabase.GetDependencies(p, true).Count(d => d.EndsWith(".prefab"))).ThenBy(p => p).ToList();
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool widget = path.Contains("/Widgets/");
                    Convert(root.transform, widget ? 1 : 0, true, hand, c);
                    PrefabUtility.SaveAsPrefabAsset(root, path); c.Prefabs++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            return c;
        }

        static void Convert(Transform t, int depth, bool isRoot, TMP_FontAsset hand, Counts c)
        {
            var box = t.GetComponent<UiBox>();
            var nextDepth = depth;
            if (box)
            {
                var bg0 = box.color;
                var rt0 = (RectTransform)t;
                // 튜토리얼 스포트라이트 덮개(Dim0~3)는 실행 중 크기가 정해져 작아 보여도 화면 덮개다 — 종이로 바꾸면 화면을 다 가린다
                var overlay = rt0.rect.width >= 1200 || (rt0.anchorMin == Vector2.zero && rt0.anchorMax == Vector2.one && isRoot) || t.name.StartsWith("Dim");
                var bg = InkStyle.PanelOnPaper(bg0, depth, overlay);
                if (bg != bg0)
                {
                    if (bg.a < 0.5f) c.Overlays++; else if (depth == 0) c.Panels++; else c.Cells++;
                    box.color = bg;
                }
                if (bg.a >= 0.9f && InkStyle.IsPanelPaper(bg)) nextDepth = depth + 1;
                if (box.BorderColor.a > 0 && box.Border != Vector4.zero)
                {
                    var ink = InkStyle.C(InkStyle.Ink, Mathf.Max(0.85f, box.BorderColor.a));
                    if (box.BorderColor != ink && !IsAccent(box.BorderColor)) { box.BorderColor = ink; c.Borders++; }
                    var rt = (RectTransform)t; var big = rt.rect.width >= 240 && rt.rect.height >= 120;
                    if (depth == 0 && bg.a >= 0.9f && big)
                    {
                        var w = Mathf.Max(InkStyle.PanelBorder, box.Border.x, box.Border.y, box.Border.z, box.Border.w);
                        box.Border = new Vector4(w, w, w, w);
                        if (box.Shadow != InkStyle.PanelShadow) { box.Shadow = InkStyle.PanelShadow; c.Shadows++; }
                        box.Wobble = InkStyle.PanelWobble;
                    }
                    else box.Wobble = Mathf.Max(box.Wobble, 0.6f);
                }
                EditorUtility.SetDirty(box);
            }
            var img = t.GetComponent<Image>();
            if (img && (img.sprite == null || img.sprite.name == "white"))
            {
                var o = img.color; Color n;
                if (IsGold(o)) n = InkStyle.C(InkStyle.Ink, o.a);
                else n = InkStyle.PanelOnPaper(o, depth);
                if (n != o) { img.color = n; c.Images++; EditorUtility.SetDirty(img); }
            }
            var tx = t.GetComponent<TMP_Text>();
            if (tx)
            {
                var n = InkStyle.OnPaper(tx.color);
                if (n != tx.color) { tx.color = n; c.Texts++; }
                if (tx.fontSharedMaterial && tx.font && tx.fontSharedMaterial.name.Contains("Shadow")) { tx.fontSharedMaterial = tx.font.material; c.ShadowMat++; }
                if (hand && tx.fontSize >= HandFontMin && tx.font != hand) { tx.font = hand; tx.fontSharedMaterial = hand.material; c.HandFont++; }
                EditorUtility.SetDirty(tx);
            }
            foreach (var look in t.GetComponents<UiStateLook>())
            {
                var texts = look.Targets.Count(g => g is TMP_Text);
                var n = texts > 0 ? InkStyle.OnPaper(look.Color) : IsGold(look.Color) ? InkStyle.C(InkStyle.Ink, look.Color.a) : InkStyle.PanelOnPaper(look.Color, depth + 1);
                if (texts > 0 && texts < look.Targets.Length) n = look.Color.a > 0 ? n : look.Color;   // 글자·상자가 섞인 상태는 글자 기준
                if (n != look.Color) { look.Color = n; c.Looks++; EditorUtility.SetDirty(look); }
            }
            var hover = t.GetComponent<UiHoverLook>();
            if (hover && !hover.Box && t.GetComponent<Selectable>() && box) { hover.Box = box; c.Buttons++; EditorUtility.SetDirty(hover); }
            foreach (Transform ch in t) Convert(ch, nextDepth, false, hand, c);
        }
        /// <summary>금색 계열 (웹 테두리·구분선 #d4af37 등)</summary>
        static bool IsGold(Color c) { Color.RGBToHSV(c, out var h, out var s, out var v); return h > 0.09f && h < 0.17f && s > 0.3f && v > 0.55f; }
        /// <summary>뜻이 있는 색 테(등급·원소·위험)는 유지: 빨강·파랑·보라·초록</summary>
        static bool IsAccent(Color c) { Color.RGBToHSV(c, out var h, out var s, out var v); return s > 0.45f && v > 0.35f && !IsGold(c); }
    }
}
