// u0.19.2 다크 그런지 UI 변환 (사용자 결정: 월드는 흑백 잉크 그대로, UI만 어두운 돌·쇠·낡은 양피지 — 장르 공통 분위기, 특정 게임 그림을 베끼지 않음).
// 종이 UI 변환(PaperUiTools)과 짝: 위치·크기·구조는 그대로 두고 색·테·글꼴만 바꾼다. 같은 값을 다시 넣어도 바뀌지 않는다(멱등).
//   종이 판넬 단계 → 돌 단계(InkStyle.PanelDark) · 옅은 잉크 덮개 → 검은 덮개 · 잉크 테 → 청동 테(바깥 판넬은 탁한 금), 흔들림·그림자 끔
//   글자 → InkStyle.OnDark (잉크 = 양피지, 등급 잉크 = 원래 등급 색) · 손글씨 제목 → 세리프(Noto Serif KR) + 탁한 금
// 되돌리기: Tools/UI/Apply Paper Look (어두운 색을 종이로 바꾼다) 또는 Backups/ui-paper-u0.19.2 (변환 전 프리팹 사본).
// 결과 수는 docs/reports/u0.19.2-dark-ui.json에 남긴다. 실행 중 색은 InkStyle.UiDark·ForUi가 고른다.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Runtime;
using Game.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Game.Editor
{
    public static class GrungeUiTools
    {
        const string PREFABS = "Assets/_Project/UI/Prefabs";
        const string FONTS = "Assets/_Project/Fonts/TMP";
        const string SERIF_TTF = "Assets/_Project/Fonts/NotoSerifKR-VF.ttf";

        public class Counts { public int Prefabs, Panels, Overlays, Borders, Texts, TitleFont, Images, Looks, FloatTexts; }

        [MenuItem("Tools/UI/Apply Dark Grunge Look (u0.19.2)")]
        public static void Menu()
        {
            var c = Apply();
            var json = JsonUtility.ToJson(c, true);
            Directory.CreateDirectory("docs/reports");
            File.WriteAllText("docs/reports/u0.19.2-dark-ui.json", json);
            Debug.Log("[UI] 다크 그런지 UI 변환 끝\n" + json);
        }

        /// <summary>세리프 TMP 글꼴 (없으면 만든다). 없는 글자는 고딕 → OS 기호 글꼴로</summary>
        public static TMP_FontAsset Serif()
        {
            var path = $"{FONTS}/{InkStyle.FontSerif}.asset";
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (fa == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(SERIF_TTF);
                if (font == null) { Debug.LogWarning($"[UI] 세리프 글꼴 파일 없음: {SERIF_TTF}"); return null; }
                fa = TMP_FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                fa.name = InkStyle.FontSerif;
                AssetDatabase.CreateAsset(fa, path);
                for (int i = 0; i < fa.atlasTextures.Length; i++)
                    if (fa.atlasTextures[i]) { fa.atlasTextures[i].name = fa.name + " Atlas" + (i > 0 ? " " + i : ""); AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa); }
                if (fa.material) { fa.material.name = fa.name + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
            }
            var gothic = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FONTS}/{InkStyle.FontGothic}.asset");
            if (gothic && (fa.fallbackFontAssetTable == null || !fa.fallbackFontAssetTable.Contains(gothic)))
            {
                fa.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                fa.fallbackFontAssetTable.Add(gothic);
            }
            EditorUtility.SetDirty(fa);
            return fa;
        }

        public static Counts Apply()
        {
            var c = new Counts();
            var serif = Serif();
            var hand = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FONTS}/{InkStyle.FontHand}.asset");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { PREFABS }).Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => AssetDatabase.GetDependencies(p, true).Count(d => d.EndsWith(".prefab"))).ThenBy(p => p).ToList();
            paths.Add("Assets/_Project/Resources/UiRoot.prefab");
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try { Convert(root.transform, 0, true, serif, hand, c); PrefabUtility.SaveAsPrefabAsset(root, path); c.Prefabs++; }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            FloatTexts(c);
            AssetDatabase.SaveAssets();
            return c;
        }

        /// <summary>월드 위에 바로 뜨는 글자(배너·토스트·머리 위 알림·연쇄)는 밝은 종이 월드 위라 어두운 밑깔기 재질로 (글자색은 그대로)</summary>
        static readonly (string prefab, string[] fields)[] FLOAT =
        {
            ("Screens/Notify.prefab", new[] { "bannerBig", "bannerSmall", "toastTemplate" }),
            ("Screens/Hud.prefab", new[] { "feedTemplate", "buffTemplate", "failMessage", "potionTemplate", "rangeText" }),
            ("Screens/Cascade.prefab", new[] { "counterText", "bannerName", "bannerSmall" }),
        };
        static void FloatTexts(Counts c)
        {
            foreach (var (prefab, fields) in FLOAT)
            {
                var path = $"{PREFABS}/{prefab}"; if (!File.Exists(path)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var view = root.GetComponents<ViewBase>().FirstOrDefault(); if (view == null) continue;
                    var so = new SerializedObject(view);
                    foreach (var f in fields)
                    {
                        var o = so.FindProperty(f)?.objectReferenceValue as Component; if (!o) continue;
                        foreach (var tx in o.GetComponentsInChildren<TMP_Text>(true))
                        {
                            var m = Shadow(tx.font); if (!m || tx.fontSharedMaterial == m) continue;
                            tx.fontSharedMaterial = m; EditorUtility.SetDirty(tx); c.FloatTexts++;
                        }
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }
        /// <summary>글꼴별 밑깔기 재질 "&lt;글꼴&gt; - Float" (없으면 만든다): 검은 번진 밑깔기</summary>
        static Material Shadow(TMP_FontAsset font)
        {
            if (!font || !font.material) return null;
            var path = $"{FONTS}/{font.name} - Float.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            m = new Material(font.material) { name = font.name + " - Float" };
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(0.03f, 0.025f, 0.02f, 1f));
            m.SetFloat("_UnderlayDilate", 0.5f); m.SetFloat("_UnderlaySoftness", 0.3f);   // 더 크면 아틀라스 옆 글자가 비친다
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void Convert(Transform t, int depth, bool isRoot, TMP_FontAsset serif, TMP_FontAsset hand, Counts c)
        {
            var box = t.GetComponent<UiBox>();
            if (box)
            {
                var rt = (RectTransform)t;
                var overlay = rt.rect.width >= 1200 || (rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one && isRoot) || t.name.StartsWith("Dim");
                var bg0 = box.color; var bg = InkStyle.PanelOnDark(bg0, overlay);
                if (bg != bg0) { if (bg.a < 0.9f) c.Overlays++; else c.Panels++; box.color = bg; }
                if (box.BorderColor.a > 0 && box.Border != Vector4.zero && IsInk(box.BorderColor))
                {
                    var big = rt.rect.width >= 240 && rt.rect.height >= 120 && bg.a >= 0.9f && InkStyle.IsPanelDark(bg) && bg == InkStyle.C(InkStyle.PanelDark[0]);
                    box.BorderColor = InkStyle.C(big ? InkStyle.DarkEdgeHi : InkStyle.DarkEdge, 1); c.Borders++;
                }
                box.Wobble = 0; box.Shadow = 0;
                EditorUtility.SetDirty(box);
            }
            var img = t.GetComponent<Image>();
            if (img && (img.sprite == null || img.sprite.name == "white"))
            {
                var o = img.color; var n = IsInk(o) ? InkStyle.C(InkStyle.DarkEdge, o.a) : InkStyle.PanelOnDark(o);
                if (n != o) { img.color = n; c.Images++; EditorUtility.SetDirty(img); }
            }
            var tx = t.GetComponent<TMP_Text>();
            if (tx)
            {
                var title = hand && tx.font == hand;
                var n = title ? InkStyle.C(InkStyle.DarkTitle, tx.color.a) : InkStyle.OnDark(tx.color);
                if (n != tx.color) { tx.color = n; c.Texts++; }
                if (title && serif) { tx.font = serif; tx.fontSharedMaterial = serif.material; c.TitleFont++; }
                EditorUtility.SetDirty(tx);
            }
            foreach (var look in t.GetComponents<UiStateLook>())
            {
                var texts = look.Targets.Count(g => g is TMP_Text);
                Color n;
                if (texts > 0) n = InkStyle.OnDark(look.Color);
                else if (IsInk(look.Color)) n = InkStyle.C(InkStyle.DarkEdgeHi, look.Color.a);
                else n = InkStyle.PanelOnDark(look.Color);
                if (n != look.Color) { look.Color = n; c.Looks++; EditorUtility.SetDirty(look); }
            }
            foreach (Transform ch in t) Convert(ch, depth + 1, false, serif, hand, c);
        }
        /// <summary>잉크(검정 계열 무채색) — 종이 UI의 테·구분선</summary>
        static bool IsInk(Color c) { Color.RGBToHSV(c, out _, out var s, out var v); return s < 0.3f && v < 0.25f; }
    }
}
