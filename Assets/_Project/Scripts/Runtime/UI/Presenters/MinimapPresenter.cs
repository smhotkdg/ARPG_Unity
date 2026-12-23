// web ui/Minimap.ts 그리기 부분: 밝혀진 칸을 텍스처에 한 번씩 찍고, 매 갱신마다 위치·확대 + 아이콘 값만 View에 넘긴다.
// 오른쪽 위 미니맵(휠 확대) + M 큰 지도.
using System.Collections.Generic;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class MinimapPresenter
    {
        static readonly Dictionary<string, (string color, float r, string shape)> ICON_STYLE = new Dictionary<string, (string, float, string)>
        {
            ["exit"] = ("#7fc0ff", 5, "tri"), ["bossDoor"] = ("#c080ff", 6, "tri"), ["sealed"] = ("#9fe6ff", 5, "ring"),
            ["rope"] = ("#ffc070", 6, "up"), ["rift"] = ("#b070ff", 5.5f, "diamond"), ["item"] = ("#ffe14a", 2.6f, "square"),
            ["unique"] = ("#ff9a2a", 3.6f, "diamond"), ["rune"] = ("#ff8c1a", 3, "diamond"), ["elite"] = ("#ff6a3a", 3.2f, "dot"), ["boss"] = ("#d060ff", 5.5f, "dot"),
            ["rare"] = ("#ffd860", 4, "diamond"), ["dig"] = ("#c89a5a", 4, "ring"),
        };
        static readonly float[] ZOOMS = { 0.6f, 0.8f, 1, 1.4f, 2 };
        public const string BIG = "bigmap";
        readonly GameSession s; readonly UiRoot root; readonly MinimapView v;
        readonly int S; readonly float offX;
        readonly Texture2D known; readonly Color32[] px; bool dirty;
        readonly Color32 floorC, wallC;
        BigMapView big;
        int zoomIdx;
        List<MinimapIcon> lastIcons = new List<MinimapIcon>();
        readonly List<MapIconData> buf = new List<MapIconData>();
        public bool BigOpen => root.IsShown(BIG);

        public MinimapPresenter(UiRoot root, MinimapView view, GameSession s, Settings settings)
        {
            this.root = root; v = view; this.s = s;
            var cfg = MinimapModel.CFG; S = (int)cfg["tilePx"];
            var m = s.World.Map; offX = m.Height * S;
            int W = (m.Width + m.Height) * S, H = (m.Width + m.Height) * S / 2 + S;
            known = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "minimap" };
            px = new Color32[W * H]; known.SetPixels32(px); known.Apply();
            var bio = GameData.GetDepth(s.Run.Depth).Biome;
            Color Light(string h, float k) { var c = Coords.Css(h); return new Color(c.r + (1 - c.r) * k, c.g + (1 - c.g) * k, c.b + (1 - c.b) * k); }
            floorC = Light((string)bio["floor"][0], 0.35f); wallC = Coords.Css((string)bio["wall"]);
            // u0.19.2 카툰: 지도도 종이 위 잉크 (바닥 = 옅은 회색, 벽 = 진한 회색). 갈색·주황 바이옴 색은 도트 모드만
            if (ArtLib.IsCartoon) { floorC = InkStyle.C(InkStyle.Gray2); wallC = InkStyle.C(InkStyle.Gray1); }
            zoomIdx = System.Array.IndexOf(ZOOMS, (float)(double)cfg["defaultZoom"]); if (zoomIdx < 0) zoomIdx = ZOOMS.Length - 1;
            if (!v) return;
            v.SetAccent(ArtLib.IsCartoon ? InkStyle.C(InkStyle.UiDark ? InkStyle.DarkTitle : InkStyle.Ink) : Coords.Css((string)bio["accent"]));
            v.SetPaperFrame(ArtLib.IsCartoon ? ArtLib.UiSprite("ui_frame_minimap") : null, InkStyle.UiDark);
            v.SetTexture(known);
            v.Zoomed += d => { zoomIdx = Mathf.Clamp(zoomIdx + (d > 0 ? 1 : -1), 0, ZOOMS.Length - 1); Render(); };
            Apply(settings);
        }

        public void Apply(Settings st)
        {
            if (!v) return;
            v.SetSize((int)MinimapModel.CFG["sizes"][st.MinimapSize ?? "m"]);
            v.SetVisible(st.Minimap);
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
            if (v)
            {
                var p = s.World.Player; var z = ZOOMS[zoomIdx]; var c = Proj(p.X, p.Y); var r = v.InnerSize;
                var off = new Vector2(r.x / 2 - c.x * z, r.y / 2 - c.y * z);
                v.SetTransform(off, z);
                Icons(v.Icons, z, off, z);
            }
            if (big && BigOpen)
            {
                var r = big.AreaSize; var z = Mathf.Min(r.x / known.width, r.y / known.height);
                var off = new Vector2((r.x - known.width * z) / 2, (r.y - known.height * z) / 2);
                big.SetMap(known, off, new Vector2(known.width, known.height) * z);
                Icons(big.Icons, z, off, z * 0.6f);
            }
        }

        void Icons(MapIconLayer layer, float z, Vector2 off, float iconScale)
        {
            buf.Clear();
            Vector2 T(Vector2 q) => q * z + off;
            foreach (var ic in lastIcons)
            {
                if (!ICON_STYLE.TryGetValue(ic.Kind, out var st)) continue;
                buf.Add(new MapIconData { Shape = st.shape, Pos = T(Proj(ic.X, ic.Y)), Size = st.r / Mathf.Sqrt(iconScale) * z, Color = Coords.Css(st.color) });
            }
            layer.Set(buf);
            // 플레이어: 흰 원 + 진행 방향 노란 촉
            var p = s.World.Player; var f = s.Minimap.Facing;
            float fx = (float)(f.X - f.Y), fy = (float)((f.X + f.Y) / 2);
            layer.SetPlayer(T(Proj(p.X, p.Y)), Mathf.Atan2(-fy, fx) * Mathf.Rad2Deg, 4.2f / Mathf.Sqrt(iconScale) * z);
        }

        /// <summary>큰 지도 (M): 이동·전투는 계속된다</summary>
        public void ToggleBig(bool? on = null)
        {
            var want = on ?? !BigOpen;
            if (want && !BigOpen)
            {
                big = root.Show<BigMapView>(BIG); if (!big) return;
                big.SetTitle("지도 <color=#9a917e><size=12>M · Esc 닫기</size></color>");
                UiStack.Instance.Push(new UiEntry { Id = BIG, Close = () => ToggleBig(false) });
                Render();
            }
            else if (!want && BigOpen) { root.Hide(BIG); UiStack.Instance.Remove(BIG); }
        }

        public void Destroy() { ToggleBig(false); Object.Destroy(known); }
    }
}
