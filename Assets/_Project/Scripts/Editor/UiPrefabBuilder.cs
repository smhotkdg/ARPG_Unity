// UI 프리팹 생성기 (일회용): 옛 UI Toolkit USS 값(웹 px)을 × UiRoot.K 로 옮겨 위젯·화면·UiRoot 프리팹을 만든다.
// 프리팹이 굳으면 이 파일은 지운다 (u0.11.0) — 이후 모양은 프리팹에서 직접 고친다.
// 메뉴: Tools/UI/Build Prefabs  (같은 경로의 프리팹을 덮어쓴다 — GUID는 유지)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    public static partial class UiPrefabBuilder
    {
        public const string DIR = "Assets/_Project/UI/Prefabs", WDIR = DIR + "/Widgets", SDIR = DIR + "/Screens";
        public const string SCREENS = "Assets/_Project/UI/UiScreens.asset", COLORS = "Assets/_Project/UI/UiColors.asset", ROOT = "Assets/_Project/Resources/UiRoot.prefab";
        const float K = UiRoot.K;
        static TMP_FontAsset font; static Material shadowMat;
        static readonly Dictionary<string, GameObject> W = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, GameObject> S = new Dictionary<string, GameObject>();

        // ================= 색 =================
        static Color H(string hex, float a = 1) { ColorUtility.TryParseHtmlString(hex, out var c); c.a = a; return c; }
        static Color A(int r, int g, int b, float a) => new Color(r / 255f, g / 255f, b / 255f, a);
        static readonly Color TEXT = H("#e8e0cc"), MUTED = H("#9a917e"), GOLD = H("#d4af37"), PANEL = A(16, 13, 18, 0.94f), PB = H("#5a4a32"),
            CLEAR = new Color(0, 0, 0, 0), SUBT = H("#c8bfa8"), YEL = H("#ffe08a"), DIM = A(0, 0, 0, 0.6f), WHITE = Color.white;

        // ================= 기본 도구 =================
        static float P(float px) => px * K;
        static float Bw(float px) => px <= 0 ? 0 : Mathf.Max(1, Mathf.Round(px * K));
        static int Pi(float px) => Mathf.RoundToInt(px * K);
        static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(0.5f, 1), TR = new Vector2(1, 1), MC = new Vector2(0.5f, 0.5f),
            BC = new Vector2(0.5f, 0), BL = new Vector2(0, 0), BR = new Vector2(1, 0), ML = new Vector2(0, 0.5f), MR = new Vector2(1, 0.5f);

        static GameObject New(string name, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            if (parent) go.transform.SetParent(parent, false);
            return go;
        }
        static GameObject New(string name, GameObject parent) => New(name, parent ? parent.transform : null);
        static RectTransform R(GameObject g) => (RectTransform)g.transform;
        static RectTransform R(Component c) => (RectTransform)c.transform;

        /// <summary>부모를 채움 (안쪽 여백 웹 px: 왼·위·오른·아래)</summary>
        static RectTransform Stretch(GameObject g, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            var rt = R(g); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = MC;
            rt.offsetMin = new Vector2(P(l), P(b)); rt.offsetMax = new Vector2(-P(r), -P(t)); return rt;
        }
        /// <summary>한 점에 고정: x·y = 웹 px (y는 아래로 +), w·h = 웹 px</summary>
        static RectTransform At(GameObject g, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h)
        {
            var rt = R(g); rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = new Vector2(P(x), -P(y)); rt.sizeDelta = new Vector2(P(w), P(h)); return rt;
        }
        /// <summary>가로로 늘이고 위에 고정 (왼·오른 여백, 위에서 y, 높이 h)</summary>
        static RectTransform TopBand(GameObject g, float l, float r, float y, float h)
        {
            var rt = R(g); rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(P(l), -P(y + h)); rt.offsetMax = new Vector2(-P(r), -P(y)); return rt;
        }
        /// <summary>CSS absolute (left·top·right·bottom 중 null 아닌 것) — 웹 px</summary>
        static RectTransform Abs(GameObject g, float? left, float? top, float? right, float? bottom, float w = 0, float h = 0)
        {
            var rt = R(g);
            float ax0, ax1, px, x0, x1, ay0, ay1, py, y0, y1;
            if (left.HasValue && right.HasValue) { ax0 = 0; ax1 = 1; px = 0.5f; x0 = P(left.Value); x1 = -P(right.Value); }
            else if (left.HasValue) { ax0 = ax1 = 0; px = 0; x0 = P(left.Value); x1 = x0 + P(w); }
            else if (right.HasValue) { ax0 = ax1 = 1; px = 1; x1 = -P(right.Value); x0 = x1 - P(w); }
            else { ax0 = ax1 = 0.5f; px = 0.5f; x0 = -P(w) / 2; x1 = P(w) / 2; }
            if (top.HasValue && bottom.HasValue) { ay0 = 0; ay1 = 1; py = 0.5f; y0 = P(bottom.Value); y1 = -P(top.Value); }
            else if (top.HasValue) { ay0 = ay1 = 1; py = 1; y1 = -P(top.Value); y0 = y1 - P(h); }
            else if (bottom.HasValue) { ay0 = ay1 = 0; py = 0; y0 = P(bottom.Value); y1 = y0 + P(h); }
            else { ay0 = ay1 = 0.5f; py = 0.5f; y0 = -P(h) / 2; y1 = P(h) / 2; }
            rt.anchorMin = new Vector2(ax0, ay0); rt.anchorMax = new Vector2(ax1, ay1); rt.pivot = new Vector2(px, py);
            rt.offsetMin = new Vector2(x0, y0); rt.offsetMax = new Vector2(x1, y1);
            return rt;
        }

        static UiBox Box(GameObject g, Color bg, Color border = default, float bw = 0, float radius = 0, bool ray = false)
        {
            var b = g.GetComponent<UiBox>(); if (!b) b = g.AddComponent<UiBox>();
            b.color = bg; b.BorderColor = border; var w = Bw(bw); b.Border = new Vector4(w, w, w, w); b.Radius = radius >= 999 ? 9999 : P(radius); b.raycastTarget = ray;
            return b;
        }
        /// <summary>테두리 한 변만 (위·오른·아래·왼 웹 px)</summary>
        static UiBox Edges(GameObject g, Color bg, Color border, float t, float r, float b, float l, bool ray = false)
        {
            var x = Box(g, bg, border, 0, 0, ray); x.Border = new Vector4(Bw(t), Bw(r), Bw(b), Bw(l)); return x;
        }
        static Image Img(GameObject g, string sprite, Color c, bool ray = false)
        {
            var i = g.AddComponent<Image>(); i.sprite = UiSetup.Sprite(sprite); i.color = c; i.raycastTarget = ray; return i;
        }

        static TextMeshProUGUI T(GameObject parent, string name, float px, Color c, TextAlignmentOptions al = TextAlignmentOptions.TopLeft,
            bool bold = false, bool wrap = true, bool sh = false, float ls = 0, bool ray = false)
        {
            var go = New(name, parent);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = font; if (sh && shadowMat) t.fontSharedMaterial = shadowMat;
            t.fontSize = P(px); t.color = c; t.alignment = al; t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
            t.characterSpacing = ls > 0 ? ls / px * 100 : 0; t.richText = true; t.raycastTarget = ray; t.text = "";
            return t;
        }

        static RectOffset Pad(float t, float r, float b, float l) => new RectOffset(Pi(l), Pi(r), Pi(t), Pi(b));
        static RectOffset Pad(float v, float h) => Pad(v, h, v, h);
        static VerticalLayoutGroup V(GameObject g, float spacing = 0, RectOffset pad = null, TextAnchor al = TextAnchor.UpperLeft, bool expandW = true)
        {
            var l = g.AddComponent<VerticalLayoutGroup>(); l.spacing = P(spacing); l.padding = pad ?? new RectOffset(); l.childAlignment = al;
            l.childControlWidth = true; l.childControlHeight = true; l.childForceExpandWidth = expandW; l.childForceExpandHeight = false; return l;
        }
        static HorizontalLayoutGroup Hz(GameObject g, float spacing = 0, RectOffset pad = null, TextAnchor al = TextAnchor.MiddleLeft, bool expandH = false)
        {
            var l = g.AddComponent<HorizontalLayoutGroup>(); l.spacing = P(spacing); l.padding = pad ?? new RectOffset(); l.childAlignment = al;
            l.childControlWidth = true; l.childControlHeight = true; l.childForceExpandWidth = false; l.childForceExpandHeight = expandH; return l;
        }
        /// <summary>LayoutElement (웹 px, 음수 = 그대로). flex는 배율 그대로</summary>
        static LayoutElement LE(GameObject g, float w = -1, float h = -1, float fw = -1, float fh = -1, float minW = -1, float minH = -1, bool ignore = false)
        {
            var l = g.GetComponent<LayoutElement>(); if (!l) l = g.AddComponent<LayoutElement>();
            if (w >= 0) { l.preferredWidth = P(w); if (minW < 0) l.minWidth = P(w); }
            if (h >= 0) { l.preferredHeight = P(h); if (minH < 0) l.minHeight = P(h); }
            if (fw >= 0) l.flexibleWidth = fw; if (fh >= 0) l.flexibleHeight = fh;
            if (minW >= 0) l.minWidth = P(minW); if (minH >= 0) l.minHeight = P(minH);
            l.ignoreLayout = ignore; return l;
        }
        /// <summary>가로로 늘어나는 글자: 선호 폭을 0으로 눌러 남은 자리를 받는다</summary>
        static void Flex(Component c) { var l = LE(c.gameObject, fw: 1); l.preferredWidth = 0; l.minWidth = 0; }
        static ContentSizeFitter Fit(GameObject g, bool w, bool h)
        {
            var f = g.AddComponent<ContentSizeFitter>();
            f.horizontalFit = w ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            f.verticalFit = h ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained; return f;
        }
        static CanvasGroup Group(GameObject g, float alpha = 1, bool blocks = true)
        {
            var c = g.GetComponent<CanvasGroup>(); if (!c) c = g.AddComponent<CanvasGroup>(); c.alpha = alpha; c.blocksRaycasts = blocks; c.interactable = blocks; return c;
        }

        /// <summary>상태 겹침 (꽉 채움, 레이아웃 무시, 처음엔 꺼짐)</summary>
        static GameObject Ov(GameObject parent, string name, Color bg, Color border = default, float bw = 0, float radius = 0)
        {
            var go = New(name, parent); Stretch(go); LE(go, ignore: true);
            Box(go, bg, border, bw, radius); go.SetActive(false); return go;
        }
        /// <summary>상태 모양 (켜질 때 색·투명도 적용)</summary>
        static GameObject Look(GameObject parent, string name, Graphic[] targets, Color? color, CanvasGroup g = null, float alpha = 1)
        {
            var go = New("Look" + name, parent); LE(go, ignore: true);
            var l = go.AddComponent<UiStateLook>();
            l.Targets = color.HasValue ? targets ?? Array.Empty<Graphic>() : Array.Empty<Graphic>(); if (color.HasValue) l.Color = color.Value;
            l.Group = g; l.Alpha = g ? alpha : 1;
            go.SetActive(false); return go;
        }
        static UiStateSwitch States(GameObject host, string initial, params (string n, GameObject[] on)[] st)
        {
            var sw = host.AddComponent<UiStateSwitch>();
            sw.States = st.Select(s => new UiStateSwitch.State { Name = s.n, On = s.on ?? Array.Empty<GameObject>() }).ToArray();
            var so = new SerializedObject(sw); so.FindProperty("current").stringValue = initial; so.ApplyModifiedPropertiesWithoutUndo();
            var init = st.FirstOrDefault(s => s.n == initial).on ?? Array.Empty<GameObject>();
            foreach (var s in st) foreach (var o in s.on ?? Array.Empty<GameObject>()) if (o) o.SetActive(init.Contains(o));
            return sw;
        }
        static GameObject[] O(params GameObject[] g) => g;
        static readonly GameObject[] NONE = Array.Empty<GameObject>();

        static void Bind(Object c, params (string f, object v)[] kv)
        {
            var so = new SerializedObject(c);
            foreach (var (f, v) in kv)
            {
                var p = so.FindProperty(f) ?? throw new Exception($"{c.GetType().Name}.{f} 필드 없음");
                switch (v)
                {
                    case null: p.objectReferenceValue = null; break;
                    case Object o: p.objectReferenceValue = o; break;
                    case string s: p.stringValue = s; break;
                    case float x: p.floatValue = x; break;
                    case Object[] arr: p.arraySize = arr.Length; for (int i = 0; i < arr.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = arr[i]; break;
                    default: throw new Exception("Bind: 모르는 값 " + v.GetType());
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        static void BindList(Object c, string field, IList<(string name, Object tpl)> items)
        {
            var so = new SerializedObject(c); var p = so.FindProperty(field); p.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++) { var e = p.GetArrayElementAtIndex(i); e.FindPropertyRelative("Name").stringValue = items[i].name; e.FindPropertyRelative("Template").objectReferenceValue = items[i].tpl; }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        static void Target(GameObject g, string key) { var t = g.GetComponent<TutorialTarget>(); if (!t) t = g.AddComponent<TutorialTarget>(); t.Key = key; }

        static GameObject I(string widget, GameObject parent, string name = null)
        {
            if (!W.TryGetValue(widget, out var pf)) throw new Exception("위젯 프리팹 없음: " + widget);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent ? parent.transform : null);
            if (name != null) g.name = name;
            return g;
        }
        static Transform F(GameObject g, string path) => g.transform.Find(path) ?? throw new Exception($"{g.name}/{path} 없음");
        static TextMeshProUGUI Tx(GameObject g, string path) => F(g, path).GetComponent<TextMeshProUGUI>();

        static void Record(GameObject root)
        {
            foreach (var c in root.GetComponentsInChildren<Component>(true))
                if (c && PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }
        static GameObject Save(GameObject go, string path)
        {
            foreach (var g in go.GetComponentsInChildren<Graphic>(true))
                if (!g.GetComponent<CanvasRenderer>() && !PrefabUtility.IsPartOfPrefabInstance(g)) g.gameObject.AddComponent<CanvasRenderer>();
            foreach (var g in go.GetComponentsInChildren<Graphic>(true))
                if (!g.GetComponent<CanvasRenderer>()) g.gameObject.AddComponent<CanvasRenderer>();
            Record(go);
            var p = PrefabUtility.SaveAsPrefabAsset(go, path, out var ok);
            if (!ok) throw new Exception("저장 실패: " + path);
            Object.DestroyImmediate(go);
            return p;
        }
        static void SaveW(GameObject go, string name) => W[name] = Save(go, $"{WDIR}/{name}.prefab");
        static void SaveS(GameObject go, string name) => S[name] = Save(go, $"{SDIR}/{name}.prefab");
        static void Variant(string baseName, string name, Action<GameObject> mod) { var g = I(baseName, null, name); mod(g); SaveW(g, name); }

        // ================= 메뉴 =================
        [MenuItem("Tools/UI/Build Prefabs")]
        public static void BuildAll()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiSetup.NOTO);
            shadowMat = AssetDatabase.LoadAssetAtPath<Material>(UiSetup.NOTO_SHADOW);
            if (!font || !UiSetup.Sprite("white")) { Debug.LogError("[UiPrefabBuilder] 먼저 Tools/UI/Setup 2·3 (글꼴·스프라이트)"); return; }
            Directory.CreateDirectory(WDIR); Directory.CreateDirectory(SDIR); Directory.CreateDirectory("Assets/_Project/Resources");
            W.Clear(); S.Clear();
            try
            {
                BuildWidgets();
                BuildScreens();
                BuildRoot();
                AssetDatabase.SaveAssets();
                Debug.Log($"[UiPrefabBuilder] 위젯 {W.Count}개 · 화면 {S.Count}개 · UiRoot 완료");
            }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
