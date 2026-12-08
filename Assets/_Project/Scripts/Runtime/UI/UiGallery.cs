// UI 갤러리 (Scenes/UI_Gallery.unity): 모든 화면·위젯 프리팹을 샘플 데이터로 띄워 본다. 게임 데이터·Sim 없이 동작.
// 왼쪽 목록에서 화면/위젯 선택 · 위쪽: 샘플 고르기(기본 + UI/Samples 중 그 View에 맞는 것) · 해상도 1280/1920/2560
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class UiGallery : MonoBehaviour
    {
        [SerializeField] UiScreens screens;
        [SerializeField] List<GameObject> widgets = new List<GameObject>();
        [SerializeField] List<UiSample> samples = new List<UiSample>();
        GameObject widget; string screenId; ViewBase view; string label = ""; int sampleIx; Vector2 scroll;
        List<UiSample> fitting = new List<UiSample>();

        void Start() { if (screens && screens.Screens.Count > 0) ShowScreen(screens.Screens[0]); }

        UiRoot Root => UiRoot.Instance ? UiRoot.Instance : FindAnyObjectByType<UiRoot>();

        void ShowScreen(UiScreens.Entry e)
        {
            Clear(); var root = Root; if (!root) return;
            view = root.Spawn<ViewBase>(e.Id); if (!view) return;
            screenId = e.Id; view.gameObject.SetActive(true);
            label = $"화면 {e.Id} ({e.Layer})"; Prepare();
        }
        void ShowWidget(GameObject prefab)
        {
            Clear(); var root = Root; if (!root || !prefab) return;
            widget = Instantiate(prefab, root.Layer(UiLayer.Panel), false);
            var rt = (RectTransform)widget.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero;
            view = widget.GetComponent<ViewBase>();
            label = "위젯 " + prefab.name; Prepare();
        }
        void Prepare()
        {
            fitting = view ? samples.Where(s => s && !string.IsNullOrEmpty(s.View) && s.Fits(view)).ToList() : new List<UiSample>();
            sampleIx = 0; Apply();
        }
        void Apply()
        {
            if (!view) return;
            if (sampleIx == 0) view.PreviewSample(); else view.ApplySample(fitting[sampleIx - 1]);
        }
        void Clear()
        {
            if (screenId != null && Root) Root.Hide(screenId);
            if (widget) Destroy(widget);
            screenId = null; widget = null; view = null;
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(8, 8, 1400, 26));
            GUILayout.BeginHorizontal();
            foreach (var (w, h) in new[] { (1280, 720), (1920, 1080), (2560, 1440) })
                if (GUILayout.Button($"{w}×{h}", GUILayout.Width(96))) SetRes(w, h);
            if (GUILayout.Button("기본 샘플", GUILayout.Width(80))) { sampleIx = 0; Apply(); }
            for (int i = 0; i < fitting.Count; i++) if (GUILayout.Button(fitting[i].name, GUILayout.Width(130))) { sampleIx = i + 1; Apply(); }
            GUILayout.Label($"{label}   화면 {Screen.width}×{Screen.height}");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(8, 40, 170, Screen.height - 48), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("화면");
            if (screens) foreach (var e in screens.Screens) if (GUILayout.Button(e.Id)) ShowScreen(e);
            GUILayout.Label("위젯");
            foreach (var w in widgets) if (w && GUILayout.Button(w.name)) ShowWidget(w);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void SetRes(int w, int h)
        {
#if UNITY_EDITOR
            label = $"에디터: Game 뷰 해상도 목록에서 {w}×{h}를 고르세요 (Tools/UI/Capture Gallery는 세 해상도 PNG를 만든다)";
#else
            Screen.SetResolution(w, h, FullScreenMode.Windowed);
#endif
        }
    }
}
