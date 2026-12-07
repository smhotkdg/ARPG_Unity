// web ui/Minimap.ts 그리기 부분: 밝혀진 칸을 텍스처(오프스크린 캔버스와 같은 좌표)에 한 번씩 찍고,
// 매 갱신마다 그 텍스처 + 아이콘·플레이어만 다시 그린다. 오른쪽 위 미니맵(휠 확대) + M 큰 지도.
using System.Collections.Generic;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class MinimapView
    {
        static readonly Dictionary<string, (string color, float r, string shape)> ICON_STYLE = new Dictionary<string, (string, float, string)>
        {
            ["exit"] = ("#7fc0ff", 5, "tri"), ["bossDoor"] = ("#c080ff", 6, "tri"), ["sealed"] = ("#9fe6ff", 5, "ring"),
            ["rope"] = ("#ffc070", 6, "up"), ["rift"] = ("#b070ff", 5.5f, "diamond"), ["item"] = ("#ffe14a", 2.6f, "square"),
            ["unique"] = ("#ff9a2a", 3, "square"), ["elite"] = ("#ff6a3a", 3.2f, "dot"), ["boss"] = ("#d060ff", 5.5f, "dot"),
            ["rare"] = ("#ffd860", 4, "diamond"), ["dig"] = ("#c89a5a", 4, "ring"),
        };
        static readonly float[] ZOOMS = { 0.6f, 0.8f, 1, 1.4f, 2 };
        readonly GameSession s; readonly UiRoot ui;
        readonly int S; readonly float offX;
        readonly Texture2D known; readonly Color32[] px; bool dirty;
        readonly Color32 floorC, wallC;
        readonly VisualElement root, img, icons;
        VisualElement big, bigImg, bigIcons;
        int zoomIdx;
        List<MinimapIcon> lastIcons = new List<MinimapIcon>();
        public bool BigOpen => big != null;

        public MinimapView(UiRoot ui, GameSession s, Settings settings)
        {
            this.ui = ui; this.s = s;
            var cfg = MinimapModel.CFG; S = (int)cfg["tilePx"];
            var m = s.World.Map; offX = m.Height * S;
            int W = (m.Width + m.Height) * S, H = (m.Width + m.Height) * S / 2 + S;
            known = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            px = new Color32[W * H]; known.SetPixels32(px); known.Apply();
            var bio = GameData.GetDepth(s.Run.Depth).Biome;
            Color Light(string h, float k) { var c = El.Css(h); return new Color(c.r + (1 - c.r) * k, c.g + (1 - c.g) * k, c.b + (1 - c.b) * k); }
            floorC = Light((string)bio["floor"][0], 0.35f); wallC = El.Css((string)bio["wall"]);
            zoomIdx = System.Array.IndexOf(ZOOMS, (float)(double)cfg["defaultZoom"]); if (zoomIdx < 0) zoomIdx = ZOOMS.Length - 1;
            root = El.Div("minimap", ui.HudLayer, PickingMode.Position);
            root.style.borderTopColor = root.style.borderBottomColor = root.style.borderLeftColor = root.style.borderRightColor = El.Css((string)bio["accent"]);
            img = new Image { image = known, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            img.style.position = Position.Absolute; img.style.width = W; img.style.height = H; img.style.opacity = 0.9f;
            img.style.transformOrigin = new TransformOrigin(0, 0);
            root.Add(img);
            icons = new VisualElement { pickingMode = PickingMode.Ignore }; icons.style.position = Position.Absolute; icons.style.left = 0; icons.style.top = 0; icons.style.right = 0; icons.style.bottom = 0;
            icons.generateVisualContent += ctx => DrawIcons(ctx, icons.contentRect, false);
            root.Add(icons);
            root.RegisterCallback<WheelEvent>(e => { zoomIdx = Mathf.Clamp(zoomIdx + (e.delta.y < 0 ? 1 : -1), 0, ZOOMS.Length - 1); e.StopPropagation(); Render(); });
            Apply(settings);
        }

        public void Apply(Settings st)
        {
            var size = (int)MinimapModel.CFG["sizes"][st.MinimapSize ?? "m"];
            root.style.width = size; root.style.height = size;
            root.style.display = st.Minimap ? DisplayStyle.Flex : DisplayStyle.None;
        }

        Vector2 Proj(double tx, double ty) => new Vector2((float)((tx - ty) * S + offX), (float)((tx + ty) * S / 2 + S / 2.0));

        void DrawTile(int x, int y)
        {
            var m = s.World.Map; var c = Proj(x, y); var col = m.IsFloor(x, y) ? floorC : wallC;
            int W = known.width, H = known.height; float hw = S, hh = S / 2f;
            for (int py = Mathf.FloorToInt(c.y - hh); py <= Mathf.CeilToInt(c.y + hh); py++)
                for (int pxx = Mathf.FloorToInt(c.x - hw); pxx <= Mathf.CeilToInt(c.x + hw); pxx++)
                {
                    if (pxx < 0 || py < 0 || pxx >= W || py >= H) continue;
                    if (Mathf.Abs(pxx + 0.5f - c.x) / hw + Mathf.Abs(py + 0.5f - c.y) / hh > 1) continue;
                    px[(H - 1 - py) * W + pxx] = col;   // 텍스처는 아래가 0
                }
            dirty = true;
        }

        public void Update()
        {
            var mm = s.Minimap; var w = s.World.Map.Width;
            if (mm.NewTiles.Count > 0) { foreach (var i in mm.NewTiles) DrawTile(i % w, i / w); mm.NewTiles.Clear(); }
            if (mm.Tick || dirty) Render();
        }

        void Render()
        {
            if (dirty) { known.SetPixels32(px); known.Apply(); dirty = false; }
            lastIcons = s.Minimap.Icons();
            var p = s.World.Player; var z = ZOOMS[zoomIdx]; var c = Proj(p.X, p.Y);
            var r = root.contentRect; float W = float.IsNaN(r.width) || r.width <= 0 ? 200 : r.width, H = float.IsNaN(r.height) || r.height <= 0 ? 200 : r.height;
            img.style.translate = new Translate(W / 2 - c.x * z, H / 2 - c.y * z);
            img.style.scale = new Scale(new Vector3(z, z, 1));
            icons.MarkDirtyRepaint();
            if (big != null) { bigIcons.MarkDirtyRepaint(); }
        }

        void DrawIcons(MeshGenerationContext ctx, Rect r, bool isBig)
        {
            var p = s.World.Player; var pp = ctx.painter2D;
            float z; Vector2 off;
            if (isBig) { z = Mathf.Min(r.width / known.width, r.height / known.height); off = new Vector2((r.width - known.width * z) / 2, (r.height - known.height * z) / 2); }
            else { z = ZOOMS[zoomIdx]; var c = Proj(p.X, p.Y); off = new Vector2(r.width / 2 - c.x * z, r.height / 2 - c.y * z); }
            var iconScale = isBig ? z * 0.6f : z;
            Vector2 T(Vector2 v) => v * z + off;
            foreach (var ic in lastIcons)
            {
                if (!ICON_STYLE.TryGetValue(ic.Kind, out var st)) continue;
                var c = T(Proj(ic.X, ic.Y)); var rr = st.r / Mathf.Sqrt(iconScale) * z;
                var col = El.Css(st.color);
                pp.fillColor = col; pp.strokeColor = Color.black; pp.lineWidth = 1;
                pp.BeginPath();
                switch (st.shape)
                {
                    case "dot": pp.Arc(c, rr, 0, 360); break;
                    case "square": pp.MoveTo(c + new Vector2(-rr, -rr)); pp.LineTo(c + new Vector2(rr, -rr)); pp.LineTo(c + new Vector2(rr, rr)); pp.LineTo(c + new Vector2(-rr, rr)); pp.ClosePath(); break;
                    case "diamond": pp.MoveTo(c + new Vector2(0, -rr * 1.3f)); pp.LineTo(c + new Vector2(rr, 0)); pp.LineTo(c + new Vector2(0, rr * 1.3f)); pp.LineTo(c + new Vector2(-rr, 0)); pp.ClosePath(); break;
                    case "up": pp.MoveTo(c + new Vector2(-rr, rr * 0.7f)); pp.LineTo(c + new Vector2(rr, rr * 0.7f)); pp.LineTo(c + new Vector2(0, -rr)); pp.ClosePath(); break;
                    case "tri": pp.MoveTo(c + new Vector2(-rr, -rr * 0.7f)); pp.LineTo(c + new Vector2(rr, -rr * 0.7f)); pp.LineTo(c + new Vector2(0, rr)); pp.ClosePath(); break;
                    default: pp.Arc(c, rr, 0, 360); pp.strokeColor = col; pp.lineWidth = 2; pp.Stroke(); continue;
                }
                pp.Fill(); pp.Stroke();
            }
            // 플레이어: 흰 원 + 진행 방향 노란 촉
            {
                var f = s.Minimap.Facing; var c = T(Proj(p.X, p.Y));
                float fx = (float)(f.X - f.Y), fy = (float)((f.X + f.Y) / 2); var l = Mathf.Sqrt(fx * fx + fy * fy); if (l == 0) l = 1;
                float ux = fx / l, uy = fy / l, rr = 4.2f / Mathf.Sqrt(iconScale) * z;
                pp.fillColor = El.Css("#ffd84a"); pp.strokeColor = Color.black; pp.lineWidth = 1;
                pp.BeginPath();
                pp.MoveTo(c + new Vector2(ux * rr * 2.4f, uy * rr * 2.4f));
                pp.LineTo(c + new Vector2(-uy * rr * 0.9f, ux * rr * 0.9f));
                pp.LineTo(c + new Vector2(uy * rr * 0.9f, -ux * rr * 0.9f));
                pp.ClosePath(); pp.Fill(); pp.Stroke();
                pp.fillColor = Color.white; pp.lineWidth = 1.4f;
                pp.BeginPath(); pp.Arc(c, rr, 0, 360); pp.Fill(); pp.Stroke();
            }
        }

        /// <summary>큰 지도 (M): 이동·전투는 계속된다</summary>
        public void ToggleBig(bool? v = null)
        {
            var on = v ?? big == null;
            if (on && big == null)
            {
                var cfg = MinimapModel.CFG["bigMap"];
                big = El.Div("bigmap", ui.HudLayer);
                El.Text("bigmap-title", big, "지도 <color=#9a917e><size=12>M · Esc 닫기</size></color>");
                var area = El.Div("", big); area.style.width = (float)(double)cfg["w"]; area.style.height = (float)(double)cfg["h"];
                bigImg = new Image { image = known, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                bigImg.style.position = Position.Absolute; bigImg.style.left = 0; bigImg.style.top = 0; bigImg.style.right = 0; bigImg.style.bottom = 0;
                area.Add(bigImg);
                bigIcons = new VisualElement { pickingMode = PickingMode.Ignore }; bigIcons.style.position = Position.Absolute; bigIcons.style.left = 0; bigIcons.style.top = 0; bigIcons.style.right = 0; bigIcons.style.bottom = 0;
                bigIcons.generateVisualContent += ctx => DrawIcons(ctx, bigIcons.contentRect, true);
                area.Add(bigIcons);
                UiStack.Instance.Push(new UiEntry { Id = "bigmap", Close = () => ToggleBig(false) });
            }
            else if (!on && big != null)
            {
                big.RemoveFromHierarchy(); big = null; bigImg = null; bigIcons = null; UiStack.Instance.Remove("bigmap");
            }
        }

        public void Destroy() { ToggleBig(false); root.RemoveFromHierarchy(); Object.Destroy(known); }
    }
}
