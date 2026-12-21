// 갤러리 씬 만들기 · 화면 프리팹 캡처 (세 해상도, 샘플 값).
// Tools/UI/Gallery Scene   — Scenes/UI_Gallery.unity (UiRoot 프리팹 + UiGallery). 이미 있으면 그대로 둔다.
// Tools/UI/Capture Gallery — docs/screenshots/u0.11.0/<해상도>/<화면>.png. 플레이 없이 카메라로 그린다.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Runtime;
using Game.Runtime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Game.EditorTools
{
    public static class UiGalleryTools
    {
        public const string SCENE = "Assets/_Project/Scenes/UI_Gallery.unity";
        public const string SHOTS = "docs/screenshots/u0.11.0";

        [MenuItem("Tools/UI/Gallery Scene")]
        public static void MakeScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var prev = EditorSceneManager.GetActiveScene().path;
            UnityEngine.SceneManagement.Scene scene; UiGallery g;
            if (File.Exists(SCENE))
            {
                // 이미 있으면 목록(화면·위젯·샘플)만 새로 채운다 — 씬에서 손으로 꾸민 것은 그대로
                scene = EditorSceneManager.OpenScene(SCENE);
                g = Object.FindAnyObjectByType<UiGallery>();
                if (!g) g = new GameObject("Gallery").AddComponent<UiGallery>();
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera";
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.16f, 0.14f, 0.13f); cam.orthographic = true;
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabPaths.ROOT), scene);
                g = new GameObject("Gallery").AddComponent<UiGallery>();
            }
            var so = new SerializedObject(g);
            so.FindProperty("screens").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UiScreens>(UiPrefabPaths.SCREENS);
            Fill(so.FindProperty("widgets"), AssetDatabase.FindAssets("t:Prefab", new[] { UiPrefabPaths.WIDGETS }).Select(x => (Object)AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(x))).OrderBy(o => o.name));
            Fill(so.FindProperty("samples"), UiSamples.All().Cast<Object>());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SCENE);
            if (!string.IsNullOrEmpty(prev) && prev != SCENE) EditorSceneManager.OpenScene(prev);
        }
        static void Fill(SerializedProperty list, IEnumerable<Object> items)
        {
            var arr = items.ToList(); list.arraySize = arr.Count;
            for (int i = 0; i < arr.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = arr[i];
        }

        [MenuItem("Tools/UI/Capture Gallery")]
        public static void CaptureAll() => CaptureAll(SHOTS);
        /// <summary>u0.19.2 종이 UI 전후 비교 (뒤 배경 = 지금 그림 스타일의 맵 바깥 색)</summary>
        [MenuItem("Tools/UI/Capture Gallery - Before (u0.19.2)")] public static void CaptureBefore() => CaptureAll("docs/screenshots/u0.19.2/gallery_before");
        [MenuItem("Tools/UI/Capture Gallery - After (u0.19.2)")] public static void CaptureAfter() => CaptureAll("docs/screenshots/u0.19.2/gallery_after");
        public static void CaptureAll(string SHOTS)
        {
            var screens = AssetDatabase.LoadAssetAtPath<UiScreens>(UiPrefabPaths.SCREENS);
            var samples = UiSamples.All();
            int n = 0;
            foreach (var (w, h) in new[] { (1280, 720), (1920, 1080), (2560, 1440) })
            {
                var dir = $"{SHOTS}/{w}x{h}"; Directory.CreateDirectory(dir);
                foreach (var e in screens.Screens)
                {
                    if (Capture(e.Prefab, w, h, $"{dir}/{e.Id}.png")) n++;
                    var v = e.Prefab ? e.Prefab.GetComponent<ViewBase>() : null;
                    if (v) foreach (var s in samples.Where(s => !string.IsNullOrEmpty(s.View) && s.Fits(v)))
                            if (Capture(e.Prefab, w, h, $"{dir}/{e.Id}__{s.name}.png", s)) n++;
                }
            }
            Debug.Log($"[UI] 갤러리 캡처 {n}장 → {SHOTS}");
        }

        /// <summary>화면 프리팹 하나를 샘플 값으로 그려 PNG로</summary>
        public static bool Capture(GameObject prefab, int w, int h, string path, UiSample sample = null)
        {
            if (!prefab) return false;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var camGo = new GameObject("UiShotCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = ArtLib.IsCartoon ? InkStyle.C(InkStyle.OutsidePaper) : new Color(0.16f, 0.14f, 0.13f, 1);
            cam.orthographic = true; cam.targetTexture = rt; cam.cullingMask = 1 << 5; cam.transform.position = new Vector3(0, 0, -10);
            var cvGo = new GameObject("UiShotCanvas", typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave, layer = 5 };
            var cv = cvGo.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 5;
            var sc = cvGo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // u0.19.2: UiRoot와 같게 — 기준(1920×1080)보다 작아지지 않는다
            var prevRt = RenderTexture.active;
            try
            {
                var go = (GameObject)Object.Instantiate(prefab, cvGo.transform, false);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
                // 실행 중과 같게: 화면 크기를 캔버스에 맞춘 뒤 샘플 값
                RenderTexture.active = rt;
                cvGo.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
                SetGameViewLike(cv, w, h);
                var v = go.GetComponent<ViewBase>(); if (v) { if (sample) v.ApplySample(sample); else v.PreviewSample(); }
                for (int i = 0; i < 3; i++) { Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)go.transform); }
                cam.Render();
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                return true;
            }
            finally
            {
                RenderTexture.active = prevRt;
                Object.DestroyImmediate(cvGo); Object.DestroyImmediate(camGo); rt.Release(); Object.DestroyImmediate(rt);
            }
        }
        /// <summary>CanvasScaler는 Game 뷰 크기를 보므로, 캡처 크기에 맞춰 배율을 직접 넣는다 (1920×1080 기준, 가로·세로 반반)</summary>
        static void SetGameViewLike(Canvas cv, int w, int h)
        {
            var sc = cv.GetComponent<CanvasScaler>(); sc.enabled = false;
            var s = Mathf.Pow(2, Mathf.Lerp(Mathf.Log(w / 1920f, 2), Mathf.Log(h / 1080f, 2), 0.5f));
            cv.scaleFactor = s;
            var rt = (RectTransform)cv.transform; rt.sizeDelta = new Vector2(w / s, h / s);
        }
    }

    /// <summary>샘플 에셋 (UI/Samples/*.asset) 찾기·처음 만들기</summary>
    public static class UiSamples
    {
        public const string DIR = "Assets/_Project/UI/Samples";
        public static List<UiSample> All() =>
            AssetDatabase.FindAssets("t:UiSample", new[] { DIR }).Select(g => AssetDatabase.LoadAssetAtPath<UiSample>(AssetDatabase.GUIDToAssetPath(g))).Where(x => x).OrderBy(x => x.name).ToList();
        public static List<UiSample> For(ViewBase v) => All().Where(s => s.Fits(v)).ToList();
        static string L(params string[] lines) => string.Join("\n", lines);

        /// <summary>깨지기 쉬운 경우들. 이미 있는 에셋은 건드리지 않는다 (사용자가 고친 샘플 보존)</summary>
        [MenuItem("Tools/UI/Make Missing Samples")]
        public static void MakeMissing()
        {
            Directory.CreateDirectory(DIR);
            const string LONG = "아주아주 긴 이름의 고대 왕가의 저주받은 의식용 흑요석 단검 — 줄바꿈과 잘림 확인";
            var list = new (string file, string view, string title, string sub, string lines, int count, float value, double number)[]
            {
                ("Bag_Full", "InventoryView", "바닥의 아이템", "", L("Section|능력치", "레벨=99", "피해=9,999 - 12,345", "이동 속도=+300%", "골드 (이번 판)=1,234,567"), 60, 1, 1234567),
                ("Bag_Empty", "InventoryView", "", "", "", 0, 0, 0),
                ("Town_FullStash", "TownView", "저주받은 원정대", "석판 보관함", L("Section|석판 80/80", "키=값", LONG), 80, 1, 99999999),
                ("Town_Empty", "TownView", "저주받은 원정대", "빈 시설", "Hint|아직 아무것도 없다", 0, 0, 0),
                ("Tooltip_LongName", "TooltipView", "", "", L("Name|" + LONG, "Sub|양손 무기 · 고유", "Base|피해 120 - 340", "Mod|+250% 피해", "Mod|+99% 공격 속도",
                    "Unique|고유: 처치 시 3초 동안 무적", "Flavor|“왕은 잠들지 않는다”", "Hint|끌기: 옮기기 · 우클릭: 메뉴"), 4, 1, 0),
                ("Tooltip_Short", "TooltipView", "", "", L("Name|돌", "Hint|재료"), 0, 0, 0),
                ("Result_Max", "DocScreenView", "탈출 성공", "", L("가져온 것 총 가치=<b>99,999,999 골드</b>", "도달한 층=지하 99층", "처치 수 · 레벨=9,999 · Lv 99", "플레이 시간=99분 59초",
                    "Section|가져온 것", LONG, LONG, "[베이스캠프로]", "[일괄 정리 ▶]"), 0, 1, 0),
                ("Confirm_Long", "DocScreenView", "버리기", "", L("<b>" + LONG + "</b>을(를) 완전히 버립니다. 되돌릴 수 없습니다.", "[버리기]", "[취소]"), 0, 0, 0),
                ("Menu_Long", "ContextMenuView", LONG, "", L("반입 장비로", "판매  9,999,999 골드", "분해 → 정제 부품 ×12", "잠금", "버리기"), 4, 0, 0),
                ("Identify_Many", "IdentifyView", "감정 (12)", "카드를 눌러 하나씩 뒤집는다", L("Name|" + LONG, "Mod|+12% 피해"), 12, 0, 0),
            };
            int n = 0;
            foreach (var x in list)
            {
                var path = $"{DIR}/{x.file}.asset";
                if (File.Exists(path)) continue;
                var a = ScriptableObject.CreateInstance<UiSample>();
                a.View = x.view; a.Title = x.title; a.Sub = x.sub; a.Lines = x.lines; a.Count = x.count; a.Value = x.value; a.Number = x.number;
                AssetDatabase.CreateAsset(a, path); n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[UI] 샘플 {n}개 만듦 → {DIR}");
        }
    }

    /// <summary>UI 자산 경로 (생성기를 지운 뒤에도 쓰는 곳)</summary>
    public static class UiPrefabPaths
    {
        public const string SCREENS = "Assets/_Project/UI/UiScreens.asset", COLORS = "Assets/_Project/UI/UiColors.asset", ROOT = "Assets/_Project/Resources/UiRoot.prefab",
            WIDGETS = "Assets/_Project/UI/Prefabs/Widgets", SCREEN_PREFABS = "Assets/_Project/UI/Prefabs/Screens";
    }
}
