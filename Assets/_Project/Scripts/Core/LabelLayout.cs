// labelLayout.ts — 바닥 라벨 배치 (순수 함수). 같은 입력 → 항상 같은 출력. hover는 입력이 아니다.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public class LabelsCfg
    {
        public double PileTiles, CollapseAt, RevealRadius, HidePad, HideDelay, Gap, Lift, RelayoutCameraPx, ClickPadY, DropSpacing, ReachRadius, FeedLines, FeedSec;
    }
    public class LabelInput
    {
        public int Id;
        public double Tx, Ty;   // 타일 좌표 (더미 판정)
        public double Sx, Sy;   // 화면(월드 px) 좌표 (배치)
        public double W, H;     // 라벨 크기
        public double Rank;     // 등급
        public bool Notable;    // 항상 보임
    }
    public class Rect4 { public double X, Y, W, H; public Rect4(double x, double y, double w, double h) { X = x; Y = y; W = w; H = h; } }
    public class LabelOptions
    {
        public bool ShowAll;
        public int? Revealed;
        public Rect4 CollapsedSize;   // W, H만 씀
        public Rect4 Viewport;
    }
    public class Pile { public int Id; public List<int> Members; public double Cx, Cy, Sx, Sy; }
    public class PlacedLabel
    {
        public int Id; public double X, Y, W, H, AnchorX, AnchorY; public int Pile;
        public double? Count, Notable;   // 접힌 더미 라벨만
    }
    public class LayoutResult { public List<Pile> Piles; public List<PlacedLabel> Labels; public List<PlacedLabel> Collapsed; }

    public static class LabelLayout
    {
        public static readonly LabelsCfg LABELS = Db.Get<LabelsCfg>("labels");
        /// <summary>접힌 더미의 '희귀 N' = 레어 이상 (controls.ts PICK_RANK.rare)</summary>
        const double RARE_RANK = 6;

        /// <summary>더미: pileTiles 안에서 이어지는 아이템을 묶음 (연결 성분). 더미 id = 가장 작은 아이템 id</summary>
        public static List<Pile> BuildPiles(List<LabelInput> items, double? distOpt = null)
        {
            var dist = distOpt ?? LABELS.PileTiles;
            var sorted = JsSort.Sorted(items, (a, b) => a.Id - b.Id);
            var parent = new Dictionary<int, int>();
            foreach (var i in sorted) parent[i.Id] = i.Id;
            int Find(int x) { while (parent[x] != x) x = parent[x]; return x; }
            for (int i = 0; i < sorted.Count; i++) for (int j = i + 1; j < sorted.Count; j++)
                {
                    var a = sorted[i]; var b = sorted[j];
                    if (JsMath.Hypot(a.Tx - b.Tx, a.Ty - b.Ty) <= dist) { int ra = Find(a.Id), rb = Find(b.Id); if (ra != rb) parent[Math.Max(ra, rb)] = Math.Min(ra, rb); }
                }
            var groups = new List<KeyValuePair<int, List<LabelInput>>>();
            var gidx = new Dictionary<int, int>();
            foreach (var it in sorted)
            {
                var r = Find(it.Id);
                if (!gidx.ContainsKey(r)) { gidx[r] = groups.Count; groups.Add(new KeyValuePair<int, List<LabelInput>>(r, new List<LabelInput>())); }
                groups[gidx[r]].Value.Add(it);
            }
            var piles = groups.Select(g =>
            {
                var m = g.Value;
                return new Pile
                {
                    Id = g.Key, Members = m.Select(x => x.Id).ToList(),
                    Cx = m.Aggregate(0.0, (s, x) => s + x.Tx) / m.Count, Cy = m.Aggregate(0.0, (s, x) => s + x.Ty) / m.Count,
                    Sx = m.Aggregate(0.0, (s, x) => s + x.Sx) / m.Count, Sy = m.Aggregate(0.0, (s, x) => s + x.Sy) / m.Count,
                };
            }).ToList();
            return JsSort.Sort(piles, (a, b) => a.Id - b.Id);
        }

        static bool Overlap(Rect4 a, Rect4 b, double gap) =>
            a.X < b.X + b.W + gap && a.X + a.W + gap > b.X && a.Y < b.Y + b.H + gap && a.Y + a.H + gap > b.Y;

        class Row { public int Id; public double W, H, AnchorX, AnchorY; public double? Count, Notable; }

        /// <summary>배치: 더미마다 중심 위쪽에 세로 목록(등급 높은 순 → id 순)</summary>
        public static LayoutResult LayoutLabels(List<LabelInput> items, LabelOptions o)
        {
            var byId = new Dictionary<int, LabelInput>();
            foreach (var i in items) byId[i.Id] = i;
            var piles = BuildPiles(items);
            var gap = LABELS.Gap;
            var order = JsSort.Sorted(piles, (a, b) => { var d = b.Sy - a.Sy; return d != 0 && !double.IsNaN(d) ? d : a.Id - b.Id; });
            var placed = new List<Rect4>();
            var labels = new List<PlacedLabel>(); var collapsed = new List<PlacedLabel>();
            foreach (var pile in order)
            {
                var members = JsSort.Sort(pile.Members.Select(id => byId[id]).ToList(), (a, b) => { var d = b.Rank - a.Rank; return d != 0 && !double.IsNaN(d) ? d : a.Id - b.Id; });
                var open = o.ShowAll || o.Revealed == pile.Id;
                List<Row> rows;
                if (!open && members.Count >= LABELS.CollapseAt)
                {
                    var cs = o.CollapsedSize ?? new Rect4(0, 0, 140, 18);
                    rows = new List<Row> { new Row { Id = pile.Id, W = cs.W, H = cs.H, AnchorX = pile.Sx, AnchorY = pile.Sy, Count = members.Count, Notable = members.Count(m => m.Rank >= RARE_RANK) } };
                }
                else rows = members.Where(m => open || m.Notable).Select(m => new Row { Id = m.Id, W = m.W, H = m.H, AnchorX = m.Sx, AnchorY = m.Sy }).ToList();
                if (rows.Count == 0) continue;
                var colW = JsMath.Max(rows.Select(r => r.W));
                var totalH = rows.Aggregate(-gap, (s, r) => s + r.H + gap);
                var baseY = pile.Sy - LABELS.Lift - totalH;
                Rect4 RectNow() => new Rect4(pile.Sx - colW / 2, baseY, colW, totalH);
                for (int guard = 0; guard < 200 && placed.Any(p => Overlap(p, RectNow(), gap)); guard++)
                {
                    var hit = placed.Where(p => Overlap(p, RectNow(), gap)).Aggregate(double.PositiveInfinity, (m, p) => Math.Min(m, p.Y));
                    baseY = hit - gap - totalH;
                }
                var y = baseY + totalH;
                var outL = new List<PlacedLabel>();
                foreach (var r in rows)
                {
                    y -= r.H;
                    outL.Add(new PlacedLabel { Id = r.Id, X = pile.Sx - r.W / 2, Y = y, W = r.W, H = r.H, AnchorX = r.AnchorX, AnchorY = r.AnchorY, Pile = pile.Id, Count = r.Count, Notable = r.Notable });
                    y -= gap;
                }
                placed.Add(RectNow());
                if (o.Viewport != null)
                {
                    var v = o.Viewport;
                    var top = JsMath.Min(outL.Select(l => l.Y)); var left = JsMath.Min(outL.Select(l => l.X)); var right = JsMath.Max(outL.Select(l => l.X + l.W));
                    var dy = top < v.Y + 2 ? v.Y + 2 - top : 0;
                    var dx = left < v.X + 2 ? v.X + 2 - left : right > v.X + v.W - 2 ? v.X + v.W - 2 - right : 0;
                    foreach (var l in outL) { l.X += dx; l.Y += dy; }
                }
                foreach (var l in outL) (l.Count != null ? collapsed : labels).Add(l);
            }
            JsSort.Sort(labels, (a, b) => a.Id - b.Id); JsSort.Sort(collapsed, (a, b) => a.Id - b.Id);
            return new LayoutResult { Piles = piles, Labels = labels, Collapsed = collapsed };
        }

        /// <summary>드랍 위치 분산: 기존 아이템·서로 최소 spacing 간격, 나선형 후보, 이동 가능한 곳만</summary>
        public static List<Vec> SpreadDrops(double x, double y, int n, List<Vec> existing, Func<double, double, bool> walkable, double? spacingOpt = null)
        {
            var spacing = spacingOpt ?? LABELS.DropSpacing;
            var outL = new List<Vec>();
            var taken = new List<Vec>(existing);
            for (int i = 0; i < n; i++)
            {
                Vec spot = null;
                for (int k = 0; k < 160 && spot == null; k++)
                {
                    var r = k == 0 ? 0 : 0.28 * Math.Sqrt(k);
                    var a = k * 2.39996;
                    var c = new Vec(x + Math.Cos(a) * r, y + Math.Sin(a) * r);
                    if (!walkable(c.X, c.Y)) continue;
                    if (taken.Any(t => JsMath.Hypot(t.X - c.X, t.Y - c.Y) < spacing)) continue;
                    spot = c;
                }
                spot ??= new Vec(x, y);
                outL.Add(spot); taken.Add(spot);
            }
            return outL;
        }
    }
}
