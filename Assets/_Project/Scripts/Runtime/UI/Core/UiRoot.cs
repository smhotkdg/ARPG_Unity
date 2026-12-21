// UI 뿌리 (UiRoot 프리팹): 층마다 캔버스(HUD·패널·모달·툴팁·알림·튜토리얼) + EventSystem. 화면은 UiScreens 목록에서 처음 열 때 Instantiate하고 재사용.
// 좌표: 캔버스 기준 1920×1080(Scale With Screen Size, Match 0.5). 코드가 다루는 "패널 좌표"는 웹과 같은 1280×720 단위(왼쪽 위 0) — 캔버스 단위 = 패널 × K.
using System.Collections.Generic;
using Game.Core;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Runtime.UI
{
    public class UiRoot : MonoBehaviour
    {
        /// <summary>캔버스 단위 / 웹 px (1920/1280)</summary>
        public const float K = 1.5f;
        [field: ResetOnPlay] public static UiRoot Instance { get; private set; }

        [SerializeField] UiScreens screens;
        [SerializeField, Optional] UiColors colors;
        [SerializeField, Optional] TMP_FontAsset worldFont;
        [SerializeField] RectTransform hudLayer, panelLayer, modalLayer, tooltipLayer, notifyLayer, tutorialLayer;
        [SerializeField] EventSystem eventSystem;

        readonly Dictionary<string, ViewBase> open = new Dictionary<string, ViewBase>();
        readonly List<RaycastResult> hits = new List<RaycastResult>();
        PointerEventData ped;

        void Awake() { Instance = this; if (colors != null) UiColors.Current = colors; if (worldFont != null) WorldText.Font = worldFont; }
        /// <summary>화면 목록이 있는가</summary>
        public bool HasScreens => screens != null && screens.Screens.Count > 0;
        /// <summary>화면 목록에 이 ID가 있는가 (u0.15.0: 새 화면은 없어도 경고 없이 끈다)</summary>
        public bool Has(string id) => screens != null && screens.Find(id)?.Prefab != null;

        /// <summary>씬에 UiRoot가 있으면 그것, 없으면 Resources/UiRoot 프리팹을 만든다 (씬에는 UiRoot 프리팹 하나만 둔다)</summary>
        public static UiRoot Create(Transform parent)
        {
            var r = FindAnyObjectByType<UiRoot>();
            if (r) return r;
            var prefab = Resources.Load<GameObject>("UiRoot");
            if (!prefab) { Debug.LogWarning("[UI] Resources/UiRoot 프리팹이 없습니다 — Tools/UI/Build Prefabs"); return null; }
            var go = Instantiate(prefab); go.name = "UiRoot";
            r = go.GetComponent<UiRoot>();
            if (r && !r.isActiveAndEnabled) return r;
            if (r) { Instance = r; if (r.colors != null) UiColors.Current = r.colors; if (r.worldFont != null) WorldText.Font = r.worldFont; }
            return r;
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public RectTransform Layer(UiLayer l) => l switch
        {
            UiLayer.Hud => hudLayer, UiLayer.Panel => panelLayer, UiLayer.Modal => modalLayer,
            UiLayer.Tooltip => tooltipLayer, UiLayer.Notify => notifyLayer, _ => tutorialLayer,
        };

        GameObject Make(string id, out UiScreens.Entry e)
        {
            e = screens != null ? screens.Find(id) : null;
            if (e == null || e.Prefab == null) { Debug.LogWarning($"[UI] UiScreens에 '{id}' 화면이 없습니다"); return null; }
            var go = Instantiate(e.Prefab, Layer(e.Layer), false);
            go.name = e.Prefab.name;
            return go;
        }
        /// <summary>한 번 만들어 두고 다시 쓰는 화면 (HUD·가방·도감…)</summary>
        public T Get<T>(string id) where T : ViewBase
        {
            if (open.TryGetValue(id, out var v) && v) return v as T;
            var go = Make(id, out _); if (go == null) return null;
            var t = go.GetComponent<T>();
            if (t == null) { Debug.LogWarning($"[UI] '{id}' 프리팹 루트에 {typeof(T).Name}가 없습니다"); Destroy(go); return null; }
            go.SetActive(false);
            open[id] = t; return t;
        }
        public T Show<T>(string id) where T : ViewBase { var v = Get<T>(id); if (v) { v.gameObject.SetActive(true); v.transform.SetAsLastSibling(); } return v; }
        public void Hide(string id) { if (open.TryGetValue(id, out var v) && v) v.gameObject.SetActive(false); }
        /// <summary>u0.19.2: 패널·모달 층에 켜진 화면이 있는가 (알림 층 배너가 그 위에 겹치지 않게). 할당 없음</summary>
        public bool Covered => AnyActive(panelLayer) || AnyActive(modalLayer);
        static bool AnyActive(RectTransform l) { if (!l) return false; for (int i = 0; i < l.childCount; i++) if (l.GetChild(i).gameObject.activeSelf) return true; return false; }
        public bool IsShown(string id) => open.TryGetValue(id, out var v) && v && v.gameObject.activeSelf;
        /// <summary>매번 새로 만드는 화면 (확인 창·감정 등). 닫을 때 Destroy</summary>
        public T Spawn<T>(string id) where T : ViewBase
        {
            var go = Make(id, out _); if (go == null) return null;
            var t = go.GetComponent<T>(); if (t == null) { Destroy(go); return null; }
            go.transform.SetAsLastSibling(); return t;
        }
        public void DestroyAll()
        {
            foreach (var v in open.Values) if (v) Destroy(v.gameObject);
            open.Clear();
        }

        // ---------------- 좌표 ----------------
        RectTransform Ref => hudLayer;
        /// <summary>패널(웹 1280×720 단위) 크기 — 화면 비율이 16:9가 아니면 한쪽이 길어진다</summary>
        public Vector2 PanelSize { get { var r = Ref.rect; return new Vector2(r.width / K, r.height / K); } }
        /// <summary>화면 좌표(아래 0) → 패널 좌표(왼쪽 위 0, 웹 단위)</summary>
        public Vector2 ScreenToPanel(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Ref, screen, null, out var l);
            var r = Ref.rect;
            return new Vector2((l.x - r.xMin) / K, (r.yMax - l.y) / K);
        }
        public Vector2 MousePanel => Mouse.current != null ? ScreenToPanel(Mouse.current.position.ReadValue()) : Vector2.zero;
        /// <summary>왼쪽 위에 고정된(anchor 0,1) 요소를 패널 좌표에 놓는다</summary>
        public static void Place(RectTransform rt, Vector2 panel) { if (rt) rt.anchoredPosition = new Vector2(panel.x * K, -panel.y * K); }
        /// <summary>요소의 화면 위치 → 패널 좌표 사각형</summary>
        public Rect PanelRect(RectTransform rt)
        {
            var c = new Vector3[4]; rt.GetWorldCorners(c);
            var a = ScreenToPanel(RectTransformUtility.WorldToScreenPoint(null, c[1])); var b = ScreenToPanel(RectTransformUtility.WorldToScreenPoint(null, c[3]));
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        // ---------------- 클릭 대상 ----------------
        /// <summary>화면 좌표 아래 클릭을 받는 UI가 있는가 (월드 클릭 막기). 입력 콜백 안에서도 쓸 수 있게 직접 레이캐스트</summary>
        public bool PointerOver(Vector2 screen) { Raycast(screen); return hits.Count > 0; }
        public bool PointerOver() => Mouse.current != null && PointerOver(Mouse.current.position.ReadValue());
        /// <summary>화면 좌표 아래 가장 위 UI에서 위로 올라가며 찾은 T</summary>
        public T Under<T>(Vector2 screen) where T : Component
        {
            Raycast(screen);
            foreach (var h in hits) { var t = h.gameObject.GetComponentInParent<T>(); if (t) return t; }
            return null;
        }
        public GameObject TopUnder(Vector2 screen) { Raycast(screen); return hits.Count > 0 ? hits[0].gameObject : null; }
        void Raycast(Vector2 screen)
        {
            hits.Clear();
            var es = eventSystem != null ? eventSystem : EventSystem.current; if (es == null) return;
            ped ??= new PointerEventData(es);
            ped.position = screen;
            es.RaycastAll(ped, hits);
        }
    }

    /// <summary>글자 넣기 도우미: 웹 리치 텍스트의 &lt;size=N&gt;(웹 px)을 캔버스 단위로, 같은 글자면 건너뛴다</summary>
    public static class UiText
    {
        static readonly Regex SIZE = new Regex(@"<size=(\d+(?:\.\d+)?)>", RegexOptions.Compiled);
        public static string Fix(string s) => string.IsNullOrEmpty(s) || s.IndexOf("<size=", System.StringComparison.Ordinal) < 0 ? s ?? "" :
            SIZE.Replace(s, m => $"<size={(float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) * UiRoot.K).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}>");
        public static void Set(TMP_Text t, string s) { if (t == null) return; s = Fix(s); s = Paper(s); if (t.text != s) t.text = s; }
        static readonly Regex COLOR = new Regex(@"<color=#([0-9a-fA-F]{6})([0-9a-fA-F]{2})?>", RegexOptions.Compiled);
        /// <summary>u0.19.2 종이 UI: 리치 텍스트 색(어두운 바탕용)을 종이 위에서 읽히는 색으로 (InkStyle.OnPaper). (UI는 그림 스타일과 상관없이 종이)</summary>
        public static string Paper(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf("<color=#", System.StringComparison.Ordinal) < 0) return s;
            return COLOR.Replace(s, m =>
            {
                var rgb = System.Convert.ToUInt32(m.Groups[1].Value, 16);
                var o = InkStyle.ForUi(Coords.Col(rgb, 1));
                return "<color=#" + ColorUtility.ToHtmlStringRGB(o) + m.Groups[2].Value + ">";
            });
        }
        public static void Show(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }
        public static void Show(Component c, bool on) { if (c != null) Show(c.gameObject, on); }
    }
}
