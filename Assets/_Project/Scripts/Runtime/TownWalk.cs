// u0.20.0 걷는 베이스캠프 (docs/design/ux-polish-u0.20.md §3): 캐릭터가 광장을 걷고, 시설 사람·물건에 다가가 클릭(또는 E)하면 시설 창이 열린다.
// 화면 전용 — Sim·봇·세이브와 무관. 값은 Data/town.json, 그림은 npc_<id> / town_<id> (없으면 자리 그림).
// 장르 관례: 클릭 = 그 자리로 걷기(누르고 있으면 계속) · 시설 클릭 = 걸어가서 열기 · 이름표는 늘 작게, 마우스를 대면 밝게 + 한 줄 설명.
using System;
using System.Collections.Generic;
using Game.Core;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    public class TownWalk
    {
        static JObject T => Db.Raw("town");
        static double W(string k, double d) => (double?)T?["walk"]?[k] ?? d;
        static readonly HashSet<string> DRAWN = new HashSet<string> { "s", "se", "e", "ne", "n" };

        public class Station
        {
            public string Id, Tab, Kind, Name, Desc, Glyph; public Vec Tile; public double Px, Py;
            public SpriteRenderer Body, Shadow, Plate; public TextMeshPro Label, Badge; public float Glow, Scale = 1; public string LastBadge;
        }

        readonly GameRunner g; readonly TownBackdrop bd; readonly FxPool pool;
        readonly List<Station> stations = new List<Station>();
        Vec pos; Vec target; bool hasTarget; Station pending; string dir8 = "s"; double sinceTurn = 9, walkPx; bool moving;
        public Station Hovered { get; private set; }
        public bool Enabled = true;   // 제목 화면 동안 끈다
        static Color Dim => InkStyle.C(InkStyle.UiDark ? InkStyle.DarkText : InkStyle.Ink);
        static Color Hi => InkStyle.C(InkStyle.UiDark ? InkStyle.DarkTitle : InkStyle.Ink);

        public TownWalk(GameRunner g, TownBackdrop bd)
        {
            this.g = g; this.bd = bd; pool = new FxPool(bd.Root);
            bd.SetRadius(17);
            var sp = T?["spawn"]; pos = Tile((double?)sp?[0] ?? 0, (double?)sp?[1] ?? 70);
            var tint = T?["npcTint"]; var npcC = new Color((float?)tint?[0] ?? 0.6f, (float?)tint?[1] ?? 0.58f, (float?)tint?[2] ?? 0.55f);
            foreach (JObject j in (JArray)T?["stations"] ?? new JArray())
            {
                var s = new Station { Id = (string)j["id"], Tab = (string)j["tab"], Kind = (string)j["kind"] ?? "npc", Name = (string)j["name"], Desc = (string)j["desc"], Glyph = (string)j["glyph"] ?? "", Px = (double)j["at"][0], Py = (double)j["at"][1] };
                s.Tile = Tile(s.Px, s.Py);
                var world = TownBackdrop.TileWorld(s.Tile.X, s.Tile.Y); var order = Order(s.Tile);
                if (s.Kind == "gate") bd.SetPortal(world, order);
                if (s.Kind != "gate" || ArtLib.CartoonSprite("town_" + s.Id) != null)   // 갱 입구 그림이 있으면 포털 뒤에 세운다
                {
                    s.Shadow = pool.Spawn("Fx_Sprite", null, "shadow").GetComponent<SpriteRenderer>(); s.Shadow.sprite = ArtLib.Code("shadow");
                    s.Shadow.transform.position = world; s.Shadow.sortingOrder = order - 2; s.Shadow.color = new Color(1, 1, 1, 0.5f);
                    s.Body = pool.Spawn("Fx_Sprite", null, s.Id).GetComponent<SpriteRenderer>();
                    var art = ArtLib.CartoonSprite((s.Kind == "npc" ? "npc_" : "town_") + s.Id);
                    var scale = (float?)j["scale"] ?? 1f; s.Scale = scale;
                    if (art == null && s.Kind == "npc") { art = ArtLib.CartoonBody("s", 0); s.Body.color = npcC; }
                    if (art == null) art = ArtLib.CartoonSprite((string)j["art"] ?? "brk_supply_crate");
                    s.Body.sprite = art; s.Body.transform.position = world; s.Body.transform.localScale = Vector3.one * scale; s.Body.sortingOrder = s.Kind == "gate" ? order - 1 : order;
                    s.Body.flipX = s.Kind == "npc" && s.Px > 0;   // 모닥불 쪽을 본다
                }
                s.Plate = pool.Spawn("LabelBg", null, "plate").GetComponent<SpriteRenderer>(); s.Plate.sprite = ArtLib.DarkTag(); s.Plate.drawMode = SpriteDrawMode.Sliced; s.Plate.transform.localScale = Vector3.one;
                s.Label = WorldText.Make(bd.Root, LabelText(s, false), 13, Dim, InkStyle.WorldText + 6, shadow: false);
                s.Badge = WorldText.Make(bd.Root, "", 15, InkStyle.C(0xFF9A2A), InkStyle.WorldText + 7, shadow: false);
                stations.Add(s); PlaceLabel(s);
            }
            bd.DepthSort(p => { var w = Coords.ToScreen(p); var t = Iso.ScreenToTile(w.X - TownBackdrop.CX, w.Y - TownBackdrop.CY); return Order(t); });
            Draw(0);
            g.CameraRig.Snap();
        }

        /// <summary>광장 가운데 기준 화면 px → 칸</summary>
        static Vec Tile(double px, double py) => Iso.ScreenToTile(px, py);
        static Vec Px(Vec tile) => Iso.TileToScreen(tile.X, tile.Y);
        static int Order(Vec t) => Coords.Order(Iso.DepthOf(t.X, t.Y)) + 4;
        static string LabelText(Station s, bool hover) => hover && !string.IsNullOrEmpty(s.Desc)
            ? $"<b>{s.Glyph} {s.Name}</b>\n<size=75%><color=#{ColorUtility.ToHtmlStringRGB(InkStyle.C(InkStyle.DarkDim))}>{s.Desc}</color></size>"
            : $"{s.Glyph} {s.Name}";

        /// <summary>이름표: 몸 그림 위 (갱 입구는 포탈 위)</summary>
        void PlaceLabel(Station s)
        {
            var head = s.Body ? s.Body.bounds.max.y : TownBackdrop.TileWorld(s.Tile.X, s.Tile.Y).y + 1.1f;
            var x = TownBackdrop.TileWorld(s.Tile.X, s.Tile.Y).x;
            var sz = WorldText.SizePx(s.Label); float w = Coords.U(sz.x + 18), h = Coords.U(sz.y + 6);
            var c = new Vector3(x, head + Coords.U(8) + h / 2, 0);
            s.Label.transform.position = c;
            s.Plate.transform.position = new Vector3(c.x - w / 2, c.y, 0); s.Plate.size = new Vector2(w, h); s.Plate.sortingOrder = InkStyle.WorldText + 5;
            s.Badge.transform.position = new Vector3(c.x + w / 2 + Coords.U(10), c.y + Coords.U(2), 0);
        }

        public void Update(float dt)
        {
            Hover();
            var open = g.Ui?.Town != null && g.Ui.Town.IsOpen;
            if (Enabled && !open && !Blocked()) Move(dt);
            else { moving = false; hasTarget = false; }
            if (Enabled && open && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !g.PointerOverUi) { g.Ui.Town.Close(); Click(); }   // 창 밖 월드 클릭 = 닫고 그쪽으로
            Draw(dt);
            Badges();
            g.CameraRig.Follow(TownBackdrop.TileWorld(pos.X, pos.Y) + new Vector3(0, 0.55f, 0), dt, true);
        }
        bool Blocked() => g.Ui == null || UiStackOpen() || g.Ui.Pause != null || DebugHud.Typing;
        static bool UiStackOpen() { var top = Game.Sim.UiStack.Instance?.Top(); return top != null && top.Id != "town-tab"; }   // 도감·일괄 정리 같은 다른 창

        void Hover()
        {
            Station best = null;
            if (Enabled && Mouse.current != null && !g.PointerOverUi)
            {
                var m = g.CameraRig.ScreenToWorldPx(Mouse.current.position.ReadValue());
                var mx = m.X - TownBackdrop.CX; var my = m.Y - TownBackdrop.CY; var r = W("hoverPx", 46); var bd2 = double.MaxValue;
                foreach (var s in stations)
                {
                    var p = Px(s.Tile); var top = s.Body ? (TownBackdrop.TileWorld(s.Tile.X, s.Tile.Y).y - s.Body.bounds.max.y) * Coords.PPU : -70;
                    // 발밑 원 + 몸(발 → 머리) 세로 띠 + 이름표
                    double dx = mx - p.X, dy = my - p.Y;
                    var inBody = Math.Abs(dx) < r * 0.8 && dy < r * 0.4 && dy > top - 34;
                    var d = dx * dx + dy * dy;
                    if ((inBody || d < r * r) && d < bd2) { bd2 = d; best = s; }
                }
            }
            if (best != Hovered)
            {
                if (Hovered != null) { WorldText.Set(Hovered.Label, LabelText(Hovered, false), Dim); PlaceLabel(Hovered); }
                Hovered = best;
                if (best != null) { WorldText.Set(best.Label, LabelText(best, true), Hi); PlaceLabel(best); }
            }
            foreach (var s in stations)
            {
                s.Glow = Mathf.MoveTowards(s.Glow, s == Hovered ? 1 : 0, Time.unscaledDeltaTime * 8);
                s.Plate.color = Color.Lerp(InkStyle.C(InkStyle.DarkEdge), InkStyle.C(InkStyle.DarkEdgeHi), s.Glow);
                if (s.Body) s.Body.transform.localScale = Vector3.one * s.Scale * (1 + 0.06f * s.Glow);
            }
            if (Enabled && Hovered != null) CursorArt.Set("item"); else CursorArt.Set("default");
        }

        void Move(float dt)
        {
            var kb = Keyboard.current; var inp = g.Input;
            double kx = 0, ky = 0;
            if (inp.MoveD != null && inp.MoveD.IsPressed()) kx += 1; if (inp.MoveA != null && inp.MoveA.IsPressed()) kx -= 1;
            if (inp.MoveS != null && inp.MoveS.IsPressed()) ky += 1; if (inp.MoveW != null && inp.MoveW.IsPressed()) ky -= 1;
            var mouse = Mouse.current;
            if (mouse != null && !g.PointerOverUi)
            {
                if (mouse.leftButton.wasPressedThisFrame) Click();
                else if (mouse.leftButton.isPressed && pending == null) { var m = MouseTile(); target = m; hasTarget = true; }   // 누르고 있으면 계속 따라 걷기
            }
            Vec dir = null;
            if (kx != 0 || ky != 0) { hasTarget = false; pending = null; dir = Norm(Iso.ScreenToTile(kx, ky)); }
            else if (hasTarget)
            {
                var dx = target.X - pos.X; var dy = target.Y - pos.Y; var d = Math.Sqrt(dx * dx + dy * dy);
                var stop = pending != null ? W("talk", 1.7) * 0.8 : 0.08;
                if (d <= stop) { hasTarget = false; if (pending != null) { var p = pending; pending = null; Use(p); } }
                else dir = new Vec(dx / d, dy / d);
            }
            moving = dir != null;
            if (!moving) return;
            var step = W("speed", 4.6) * dt;
            var before = Px(pos);
            var np = new Vec(pos.X + dir.X * step, pos.Y + dir.Y * step);
            np = Keep(np); np = Clamp(np);
            var after = Px(np); walkPx += Math.Sqrt((after.X - before.X) * (after.X - before.X) + (after.Y - before.Y) * (after.Y - before.Y));
            if (Math.Abs(np.X - pos.X) + Math.Abs(np.Y - pos.Y) < 1e-5 && pending == null) hasTarget = false;   // 막혔다
            pos = np;
            sinceTurn += dt;
            var nd = Facing.PickDir(Facing.TileAngle(dir.X, dir.Y), dir8, sinceTurn); if (nd != dir8) { dir8 = nd; sinceTurn = 0; }
        }
        static Vec Norm(Vec v) { var l = Math.Sqrt(v.X * v.X + v.Y * v.Y); return l < 1e-9 ? null : new Vec(v.X / l, v.Y / l); }
        Vec MouseTile() { var m = g.CameraRig.ScreenToWorldPx(Mouse.current.position.ReadValue()); return Clamp(Iso.ScreenToTile(m.X - TownBackdrop.CX, m.Y - TownBackdrop.CY)); }

        /// <summary>클릭: 시설이면 걸어가서 열기, 아니면 그 자리로 걷기</summary>
        void Click()
        {
            if (!Enabled) return;
            if (Hovered != null)
            {
                if (Dist(Hovered) <= W("talk", 1.7)) { Use(Hovered); return; }
                pending = Hovered; target = Hovered.Tile; hasTarget = true; return;
            }
            pending = null; target = MouseTile(); hasTarget = true;
        }
        double Dist(Station s) { var dx = s.Tile.X - pos.X; var dy = s.Tile.Y - pos.Y; return Math.Sqrt(dx * dx + dy * dy); }

        /// <summary>E: 가장 가까운 시설 (대화 거리 안)</summary>
        public void Interact()
        {
            if (!Enabled) return;
            Station best = null; var bd2 = W("talk", 1.7);
            foreach (var s in stations) { var d = Dist(s); if (d <= bd2) { bd2 = d; best = s; } }
            if (best != null) Use(best);
        }
        void Use(Station s)
        {
            moving = false; hasTarget = false;
            if (s.Kind == "gate") { g.Depart(); return; }
            if (s.Tab != null) g.Ui?.Town?.Open(s.Tab);
            var dx = s.Tile.X - pos.X; var dy = s.Tile.Y - pos.Y; if (Math.Abs(dx) + Math.Abs(dy) > 1e-3) dir8 = Facing.NearestDir(Facing.TileAngle(dx, dy));
        }

        /// <summary>걸을 수 있는 타원 (화면 px) 안으로</summary>
        static Vec Clamp(Vec t)
        {
            var p = Px(t); double rx = W("rx", 390), ry = W("ry", 250), cy = W("cy", -10);
            double ex = p.X / rx, ey = (p.Y - cy) / ry; var k = Math.Sqrt(ex * ex + ey * ey);
            if (k <= 1) return t;
            return Iso.ScreenToTile(p.X / k, cy + (p.Y - cy) / k);
        }
        /// <summary>시설 사람·물건을 밀어낸다 (keep 칸)</summary>
        Vec Keep(Vec t)
        {
            var keep = W("keep", 0.7);
            foreach (var s in stations)
            {
                if (s.Kind == "gate") continue;
                var dx = t.X - s.Tile.X; var dy = t.Y - s.Tile.Y; var d = Math.Sqrt(dx * dx + dy * dy);
                if (d < keep && d > 1e-6) t = new Vec(s.Tile.X + dx / d * keep, s.Tile.Y + dy / d * keep);
            }
            return t;
        }

        void Draw(float dt)
        {
            var r = Facing.ResolveDir(dir8, DRAWN);
            var frame = moving ? 1 + (int)(walkPx / W("stepPx", 22)) : 0;
            var sp = ArtLib.CartoonBody(r.Draw, frame) ?? ArtLib.Chibi($"idle_{r.Draw}_0");
            bd.SetHero(TownBackdrop.TileWorld(pos.X, pos.Y), sp, r.Flip, Order(pos), ArtLib.CartoonBody(r.Draw, 0) != null ? 1f : 1.5f);
        }

        /// <summary>할 일 배지 (의뢰 완료·수집가·감정할 유물·봉인 상자) — 시설 탭 배지와 같은 값</summary>
        void Badges()
        {
            var town = g.Ui?.Town; if (town == null) return;
            foreach (var s in stations)
            {
                var b = s.Tab != null ? town.Badge(s.Tab) : "";
                if (b == s.LastBadge) continue;
                s.LastBadge = b; WorldText.Set(s.Badge, string.IsNullOrEmpty(b) ? "" : $"<b>! {b}</b>");
            }
        }

        public void Destroy() { CursorArt.Set("default"); foreach (var s in stations) { if (s.Label) UnityEngine.Object.Destroy(s.Label.gameObject); if (s.Badge) UnityEngine.Object.Destroy(s.Badge.gameObject); } stations.Clear(); }
    }
}
