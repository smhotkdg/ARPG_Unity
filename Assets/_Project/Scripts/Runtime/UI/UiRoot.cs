// UI Toolkit 뿌리: PanelSettings(기준 1280×720 — 웹 #ui-root와 같은 좌표)를 코드로 만들고, 층(HUD·오버레이·알림)을 둔다.
// 마우스가 UI 위에 있는지(월드 클릭 막기)와 ESC 스택(UiStack)도 여기서.
using Game.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class UiRoot : MonoBehaviour
    {
        public static UiRoot Instance { get; private set; }
        public UIDocument Doc; public PanelSettings Panel;
        public VisualElement Root, HudLayer, WorldLayer, OverlayLayer, NotifyLayer;
        public UiAssets Assets;

        public static UiRoot Create(Transform parent)
        {
            var go = new GameObject("UI"); go.SetActive(false); go.transform.SetParent(parent, false);
            var ui = go.AddComponent<UiRoot>();
            ui.Assets = UiAssets.Load();
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.name = "GamePanel";
            if (ui.Assets != null && ui.Assets.Theme != null) ps.themeStyleSheet = ui.Assets.Theme;
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1280, 720);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; ps.match = 0.5f;
            ps.sortingOrder = 10;
            ui.Panel = ps;
            ui.Doc = go.AddComponent<UIDocument>(); ui.Doc.panelSettings = ps;
            go.SetActive(true);
            ui.Build();
            Instance = ui;
            return ui;
        }

        void Build()
        {
            Root = Doc.rootVisualElement;
            Root.pickingMode = PickingMode.Ignore;
            Root.AddToClassList("ui-root");
            if (Assets != null)
            {
                foreach (var s in Assets.Sheets) if (s != null) Root.styleSheets.Add(s);
                if (Assets.Body != null) Root.style.unityFontDefinition = FontDefinition.FromFont(Assets.Body);
            }
            WorldLayer = Layer("world-layer"); HudLayer = Layer("hud-layer"); OverlayLayer = Layer("overlay-layer"); NotifyLayer = Layer("notify-layer");
        }
        VisualElement Layer(string name)
        {
            var e = new VisualElement { name = name, pickingMode = PickingMode.Ignore }; e.AddToClassList("ui-layer");
            Root.Add(e); return e;
        }

        /// <summary>화면 좌표(마우스, 아래가 0)가 클릭을 받는 UI 요소 위인가</summary>
        public bool PointerOver(Vector2 screen)
        {
            var panel = Root?.panel; if (panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            var e = panel.Pick(p);
            return e != null && e != Root;
        }
        /// <summary>월드 px(웹 좌표) → 패널 좌표 (월드 위 라벨용)</summary>
        public Vector2 WorldToPanel(Camera cam, Vector3 world)
        {
            var sp = cam.WorldToScreenPoint(world);
            return RuntimePanelUtils.ScreenToPanel(Root.panel, new Vector2(sp.x, Screen.height - sp.y));
        }

        /// <summary>ESC: 맨 위 패널 하나를 닫는다. 닫은 게 없으면 false (→ 일시정지 메뉴)</summary>
        public bool Escape() => UiStack.Instance.CloseTop();

        void OnDestroy() { if (Instance == this) Instance = null; if (Panel != null) Destroy(Panel); }
    }

    /// <summary>web ui/dom.ts el() — 클래스·글자·부모를 한 번에</summary>
    public static class El
    {
        public static VisualElement Div(string cls = null, VisualElement parent = null, PickingMode pick = PickingMode.Ignore)
        {
            var e = new VisualElement { pickingMode = pick };
            if (!string.IsNullOrEmpty(cls)) foreach (var c in cls.Split(' ')) if (c.Length > 0) e.AddToClassList(c);
            parent?.Add(e); return e;
        }
        public static Label Text(string cls, VisualElement parent, string text, PickingMode pick = PickingMode.Ignore)
        {
            var e = new Label(text) { pickingMode = pick, enableRichText = true };
            if (!string.IsNullOrEmpty(cls)) foreach (var c in cls.Split(' ')) if (c.Length > 0) e.AddToClassList(c);
            parent?.Add(e); return e;
        }
        public static Button Btn(string cls, VisualElement parent, string text, System.Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("btn"); if (!string.IsNullOrEmpty(cls)) foreach (var c in cls.Split(' ')) if (c.Length > 0) b.AddToClassList(c);
            parent?.Add(b); return b;
        }
        /// <summary>요소의 tooltip 글자를 마우스를 올렸을 때 TooltipView로 보여준다 (런타임 패널은 기본 툴팁이 없다)</summary>
        public static void HoverTip(VisualElement e)
        {
            e.RegisterCallback<PointerEnterEvent>(ev => { if (!string.IsNullOrEmpty(e.tooltip)) { var l = new Label(e.tooltip) { enableRichText = true, pickingMode = PickingMode.Ignore }; TooltipView.Instance?.Show(l, ev.position); } });
            e.RegisterCallback<PointerMoveEvent>(ev => TooltipView.Instance?.Move(ev.position));
            e.RegisterCallback<PointerLeaveEvent>(_ => TooltipView.Instance?.Hide());
        }
        public static Color Css(string css, float a = 1) { if (string.IsNullOrEmpty(css)) css = "#ffffff"; return Coords.Css(css, a); }
        /// <summary>웹 radial-gradient(색 → #1a1418) 대신: 색과 바탕을 섞은 단색</summary>
        public static Color SkillBg(string css) => Color.Lerp(Css(css), new Color32(0x1a, 0x14, 0x18, 255), 0.45f);
    }

    /// <summary>재사용 대기 부채꼴 (web conic-gradient(rgba(0,0,0,.72) r*360deg, transparent 0))</summary>
    public class CooldownElement : VisualElement
    {
        float frac; public Color Shade = new Color(0, 0, 0, 0.72f);
        public float Frac { get => frac; set { var v = Mathf.Clamp01(value); if (Mathf.Abs(v - frac) < 0.002f) return; frac = v; MarkDirtyRepaint(); } }
        public CooldownElement()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute; style.left = 0; style.top = 0; style.right = 0; style.bottom = 0;
            generateVisualContent += Draw;
        }
        void Draw(MeshGenerationContext ctx)
        {
            if (frac <= 0) return;
            var r = contentRect; var c = r.center; var rad = Mathf.Max(r.width, r.height);
            var p = ctx.painter2D; p.fillColor = Shade;
            p.BeginPath(); p.MoveTo(c);
            p.Arc(c, rad, -90, -90 + frac * 360);   // 12시부터 시계 방향
            p.ClosePath(); p.Fill();
        }
    }
}
