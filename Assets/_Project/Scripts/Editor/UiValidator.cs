// UI 프리팹 검사기 (Tools/UI/Validate · EditMode 테스트 UiPrefabTests가 같은 규칙을 쓴다).
// 규칙: 필수 참조 / 스크립트 누락 / 계층 깊이 ≤ 6 (중첩 프리팹 안쪽은 그 프리팹이 따로 검사) / PascalCase 이름 /
//       장식 글자 Raycast Target 끔 / 투명 글자 없음 / View 스크립트 300줄 이하 / UiScreens 항목이 모두 프리팹 + 루트 View
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.EditorTools
{
    public static class UiValidator
    {
        public const string PREFABS = "Assets/_Project/UI/Prefabs";
        public const int MAX_DEPTH = 6, MAX_VIEW_LINES = 300;
        static readonly Regex Pascal = new Regex("^[A-Z][A-Za-z0-9_]*$");

        [MenuItem("Tools/UI/Validate")]
        public static void Menu()
        {
            var errs = Run();
            if (errs.Count == 0) Debug.Log("[UI Validate] 문제 없음");
            else { foreach (var e in errs) Debug.LogWarning("[UI Validate] " + e, Locate(e)); Debug.LogWarning($"[UI Validate] 문제 {errs.Count}개 (줄을 클릭하면 해당 오브젝트가 Project 창에서 표시됨)"); }
        }
        /// <summary>"파일: '경로' …" → 프리팹 에셋 안의 그 오브젝트 (콘솔 클릭 시 선택)</summary>
        static Object Locate(string e)
        {
            int c = e.IndexOf(':'); if (c <= 0) return null;
            var file = e.Substring(0, c);
            var guid = AssetDatabase.FindAssets(file + " t:Prefab", new[] { PREFABS }).FirstOrDefault(g => System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == file);
            if (guid == null) return null;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            const char Q = (char)39;   // 작은따옴표
            int a = e.IndexOf(Q), b = a >= 0 ? e.IndexOf(Q, a + 1) : -1;
            var t = a >= 0 && b > a ? go.transform.Find(e.Substring(a + 1, b - a - 1)) : null;
            return t ? t.gameObject : go;
        }
        static readonly HashSet<string> DefaultNames = new HashSet<string> { "GameObject", "Image", "RawImage", "Text", "TextTMP", "Canvas", "New", "Object" };

        public static List<string> Run()
        {
            hangul.Clear();
            var errs = new List<string>();
            foreach (var path in AllPrefabs()) errs.AddRange(CheckPrefab(path));
            errs.AddRange(CheckScreens());
            errs.AddRange(CheckViewScripts());
            return errs;
        }
        public static IEnumerable<string> AllPrefabs() =>
            AssetDatabase.FindAssets("t:Prefab", new[] { PREFABS }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p);

        public static List<string> CheckPrefab(string path)
        {
            var errs = new List<string>();
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var file = System.IO.Path.GetFileNameWithoutExtension(path);
                foreach (var v in root.GetComponentsInChildren<ViewBase>(true))
                {
                    if (v.gameObject != root && !OwnPart(root.transform, v.transform)) continue;
                    foreach (var m in v.MissingRequired()) errs.Add($"{file}: {Path(root.transform, v.transform)} ({v.GetType().Name}) 필수 참조 '{m}' 비어 있음");
                }
                Walk(root.transform, root.transform, 0, file, errs);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            return errs;
        }
        static void Walk(Transform t, Transform root, int depth, string file, List<string> errs)
        {
            foreach (var c in t.GetComponents<Component>()) if (c == null) errs.Add($"{file}: {Path(root, t)} 스크립트 누락");
            // 중첩 프리팹 인스턴스 안쪽은 원본 프리팹이 검사한다 (이름·깊이 규칙은 인스턴스 루트까지만)
            bool nestedRoot = t != root && PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject);
            if (!Pascal.IsMatch(t.name)) errs.Add($"{file}: '{Path(root, t)}' 이름이 PascalCase가 아님");
            else if (DefaultNames.Contains(t.name)) errs.Add($"{file}: '{Path(root, t)}' 기본 이름 — 역할이 드러나는 이름으로");
            if (depth > MAX_DEPTH) errs.Add($"{file}: '{Path(root, t)}' 깊이 {depth} > {MAX_DEPTH}");
            if (nestedRoot) return;
            if (t.GetComponent<Text>()) errs.Add($"{file}: '{Path(root, t)}' 레거시 Text — TextMeshPro를 쓴다");
            var tx = t.GetComponent<TMP_Text>();
            if (tx && !HasHangul(tx.font)) errs.Add($"{file}: '{Path(root, t)}' 글꼴 {(tx.font ? tx.font.name : "없음")}에 한글(또는 한글 대체 글꼴)이 없음");
            if (tx && tx.color.a <= 0.001f) errs.Add($"{file}: '{Path(root, t)}' 글자 색이 완전히 투명함");
            if (tx && tx.raycastTarget && !Interactive(t)) errs.Add($"{file}: '{Path(root, t)}' 장식 글자의 Raycast Target이 켜져 있음");
            foreach (Transform ch in t) Walk(ch, root, depth + 1, file, errs);
        }
        static readonly Dictionary<TMP_FontAsset, bool> hangul = new Dictionary<TMP_FontAsset, bool>();
        /// <summary>글꼴이나 대체 글꼴 중 하나가 한글을 가지는가 (동적 글꼴은 원본 글꼴 파일에서 확인)</summary>
        public static bool HasHangul(TMP_FontAsset f)
        {
            if (!f) return false;
            if (hangul.TryGetValue(f, out var v)) return v;
            hangul[f] = false;
            v = f.HasCharacter('가', false, true) || (f.fallbackFontAssetTable?.Any(HasHangul) ?? false);
            return hangul[f] = v;
        }
        /// <summary>자신이나 부모가 포인터를 받는가 (버튼·토글·UiPointer…)</summary>
        static bool Interactive(Transform t)
        {
            for (var x = t; x != null; x = x.parent)
                if (x.GetComponent<Selectable>() || x.GetComponent<UiPointer>() || x.GetComponent<IPointerClickHandler>() != null) return true;
            return false;
        }
        /// <summary>중첩 프리팹 인스턴스 안쪽이 아닌가 (인스턴스 루트 자체는 이 프리팹 몫)</summary>
        static bool OwnPart(Transform root, Transform t)
        {
            for (var x = t.parent; x != null && x != root; x = x.parent) if (PrefabUtility.IsAnyPrefabInstanceRoot(x.gameObject)) return false;
            return true;
        }
        static string Path(Transform root, Transform t)
        {
            var parts = new List<string>();
            for (var x = t; x != null && x != root; x = x.parent) parts.Add(x.name);
            parts.Reverse(); return parts.Count == 0 ? root.name : string.Join("/", parts);
        }

        static List<string> CheckScreens()
        {
            var errs = new List<string>();
            var s = AssetDatabase.LoadAssetAtPath<UiScreens>("Assets/_Project/UI/UiScreens.asset");
            if (!s) { errs.Add("UiScreens.asset 없음"); return errs; }
            foreach (var e in s.Screens)
            {
                if (!e.Prefab) { errs.Add($"UiScreens: '{e.Id}' 프리팹 비어 있음"); continue; }
                if (!e.Prefab.GetComponent<ViewBase>()) errs.Add($"UiScreens: '{e.Id}' 프리팹 루트에 View 없음");
            }
            var dup = s.Screens.GroupBy(e => e.Id).Where(g => g.Count() > 1).Select(g => g.Key);
            foreach (var d in dup) errs.Add($"UiScreens: '{d}' 중복");
            return errs;
        }
        static List<string> CheckViewScripts()
        {
            var errs = new List<string>();
            foreach (var dir in new[] { "Assets/_Project/Scripts/Runtime/UI/Views", "Assets/_Project/Scripts/Runtime/UI/Widgets" })
                foreach (var f in Directory.GetFiles(dir, "*.cs"))
                {
                    var lines = File.ReadAllLines(f).Length;
                    if (lines > MAX_VIEW_LINES) errs.Add($"{System.IO.Path.GetFileName(f)}: {lines}줄 > {MAX_VIEW_LINES}");
                    var src = File.ReadAllText(f);
                    foreach (var bad in new[] { "transform.Find(", "new GameObject(", "AddComponent<", "Game.Sim", "GameObject.Find(" })
                        if (src.Contains(bad)) errs.Add($"{System.IO.Path.GetFileName(f)}: View에 '{bad}' 금지");
                }
            return errs;
        }
    }

    /// <summary>View 검사기: 기본 Inspector 아래에 필수 참조 상태 + Auto Bind · Preview Sample 버튼</summary>
    [CustomEditor(typeof(ViewBase), true)]
    public class ViewBaseInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var v = (ViewBase)target;
            var miss = v.MissingRequired();
            EditorGUILayout.Space();
            var old = GUI.color;
            if (miss.Count > 0) { GUI.color = new Color(1f, 0.55f, 0.5f); EditorGUILayout.HelpBox("필수 참조가 비어 있음: " + string.Join(", ", miss) + "\n(실행 중엔 그 기능만 꺼지고 경고 한 번)", MessageType.Warning); }
            else { GUI.color = new Color(0.6f, 1f, 0.6f); EditorGUILayout.HelpBox("필수 참조 모두 연결됨", MessageType.None); }
            GUI.color = old;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Auto Bind")) v.AutoBind();
                if (GUILayout.Button("Preview Sample")) UiSamplePreview.Apply(v, null);
                if (GUILayout.Button("참조 선택")) Selection.objects = v.References().Select(o => o is Component c ? (Object)c.gameObject : o).ToArray();
            }
            var samples = UiSamples.For(v);
            if (samples.Count > 0)
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("샘플:", GUILayout.Width(40));
                    foreach (var s in samples) if (GUILayout.Button(s.name, EditorStyles.miniButton)) UiSamplePreview.Apply(v, s);
                }
        }
    }
}
