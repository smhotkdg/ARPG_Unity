// pathfinding.ts — A* (8방향, 모서리 가로지르기 금지) + 시야 기반 경로 다듬기
using System;
using System.Collections.Generic;

namespace Game.Core
{
    public static class Pathfinding
    {
        class MinHeap
        {
            readonly List<(int k, double f)> a = new List<(int k, double f)>();
            public int Size => a.Count;
            public void Push(int k, double f)
            {
                a.Add((k, f)); int i = a.Count - 1;
                while (i > 0) { int p = (i - 1) >> 1; if (a[p].f <= a[i].f) break; (a[p], a[i]) = (a[i], a[p]); i = p; }
            }
            public int Pop()
            {
                var top = a[0]; var last = a[a.Count - 1]; a.RemoveAt(a.Count - 1);
                if (a.Count > 0)
                {
                    a[0] = last; int i = 0;
                    for (; ; )
                    {
                        int l = i * 2 + 1, r = l + 1, s = i;
                        if (l < a.Count && a[l].f < a[s].f) s = l;
                        if (r < a.Count && a[r].f < a[s].f) s = r;
                        if (s == i) break; (a[s], a[i]) = (a[i], a[s]); i = s;
                    }
                }
                return top.k;
            }
        }

        static double SQRT2 = Math.Sqrt(2);
        static (int dx, int dy, double cost)[] DIRS = { (1, 0, 1), (-1, 0, 1), (0, 1, 1), (0, -1, 1), (1, 1, SQRT2), (1, -1, SQRT2), (-1, 1, SQRT2), (-1, -1, SQRT2) };

        public static List<Vec> FindPath(GameMap map, Vec from, Vec to, int maxNodes = 4000)
        {
            double sx = JsMath.Round(from.X), sy = JsMath.Round(from.Y);
            double tx = JsMath.Round(to.X), ty = JsMath.Round(to.Y);
            if (!map.IsFloor(tx, ty))
            {
                var near = NearestFloor(map, tx, ty, 3);
                if (near == null) return null;
                tx = near.X; ty = near.Y;
            }
            if (!map.IsFloor(sx, sy)) return null;
            int W = map.Width;
            int start = (int)(sy * W + sx), goal = (int)(ty * W + tx);
            if (start == goal) return new List<Vec> { new Vec(tx, ty) };
            var g = new Dictionary<int, double> { [start] = 0 };
            var came = new Dictionary<int, int>();
            var open = new MinHeap();
            double H(double x, double y) { double dx = Math.Abs(x - tx), dy = Math.Abs(y - ty); return Math.Max(dx, dy) + (SQRT2 - 1) * Math.Min(dx, dy); }
            open.Push(start, H(sx, sy));
            var closed = new HashSet<int>();
            int expanded = 0;
            while (open.Size > 0)
            {
                var cur = open.Pop();
                if (cur == goal) break;
                if (closed.Contains(cur)) continue;
                closed.Add(cur);
                if (++expanded > maxNodes) return null;
                int cx = cur % W, cy = cur / W;
                foreach (var (dx, dy, cost) in DIRS)
                {
                    int nx = cx + dx, ny = cy + dy;
                    if (!map.IsFloor(nx, ny)) continue;
                    if (dx != 0 && dy != 0 && (!map.IsFloor(cx + dx, cy) || !map.IsFloor(cx, cy + dy))) continue;
                    int ni = ny * W + nx;
                    var ng = g[cur] + cost;
                    if (ng < (g.TryGetValue(ni, out var gv) ? gv : double.PositiveInfinity)) { g[ni] = ng; came[ni] = cur; open.Push(ni, ng + H(nx, ny)); }
                }
            }
            if (!came.ContainsKey(goal)) return null;
            var path = new List<Vec>();
            for (int k = goal; k != start; k = came[k]) path.Add(new Vec(k % W, k / W));
            path.Reverse();
            return SmoothPath(map, from, path);
        }

        public static Vec NearestFloor(GameMap map, double x, double y, int maxR)
        {
            for (int r = 1; r <= maxR; r++)
                for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                        if (map.IsFloor(x + dx, y + dy)) return new Vec(x + dx, y + dy);
            return null;
        }

        /// <summary>두 점 사이 직선 이동 가능 여부 (반경 r 고려, 샘플링)</summary>
        public static bool LineWalkable(GameMap map, Vec a, Vec b, double r = 0.3)
        {
            var d = JsMath.Hypot(b.X - a.X, b.Y - a.Y);
            var steps = Math.Max(1, Math.Ceiling(d / 0.25));
            for (int i = 0; i <= steps; i++)
            {
                var t = i / steps;
                if (!map.WalkableR(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, r)) return false;
            }
            return true;
        }

        static List<Vec> SmoothPath(GameMap map, Vec from, List<Vec> path)
        {
            var o = new List<Vec>();
            var anchor = from; int i = 0;
            while (i < path.Count)
            {
                int j = path.Count - 1;
                while (j > i && !LineWalkable(map, anchor, path[j])) j--;
                o.Add(path[j]); anchor = path[j]; i = j + 1;
            }
            return o;
        }
    }

    public static class Collision
    {
        /// <summary>겹친 만큼 바깥으로 밀어낸다. 모서리는 둥글게 돌아 나가므로 걸리지 않는다</summary>
        public static Vec ResolveWalls(GameMap map, double x, double y, double r) { ResolveWalls(map, ref x, ref y, r); return new Vec(x, y); }
        /// <summary>u0.13.0 같은 계산, 결과를 x·y에 바로 쓴다 (프레임마다 Vec을 만들지 않으려고)</summary>
        public static void ResolveWalls(GameMap map, ref double x, ref double y, double r)
        {
            var span = Math.Ceiling(r) + 1;
            for (int it = 0; it < 3; it++)
            {
                var pushed = false;
                double bx = JsMath.Round(x), by = JsMath.Round(y);
                for (var ty = by - span; ty <= by + span; ty++) for (var tx = bx - span; tx <= bx + span; tx++)
                    {
                        if (map.IsFloor(tx, ty)) continue;
                        var cx = Math.Max(tx - 0.5, Math.Min(x, tx + 0.5));
                        var cy = Math.Max(ty - 0.5, Math.Min(y, ty + 0.5));
                        double dx = x - cx, dy = y - cy; var d2 = dx * dx + dy * dy;
                        if (d2 >= r * r) continue;
                        if (d2 > 1e-9) { var d = Math.Sqrt(d2); x += (dx / d) * (r - d); y += (dy / d) * (r - d); }
                        else
                        {
                            double px = x - tx, py = y - ty;
                            if (Math.Abs(px) > Math.Abs(py)) x = tx + JsMath.Sign(px != 0 && !double.IsNaN(px) ? px : 1) * (0.5 + r);
                            else y = ty + JsMath.Sign(py != 0 && !double.IsNaN(py) ? py : 1) * (0.5 + r);
                        }
                        pushed = true;
                    }
                if (!pushed) break;
            }
        }
        /// <summary>작은 단계로 나눠 이동하며 충돌 해소 (벽 통과 방지)</summary>
        public static Vec SweepCircle(GameMap map, double x, double y, double dx, double dy, double r) { SweepCircle(map, ref x, ref y, dx, dy, r); return new Vec(x, y); }
        public static void SweepCircle(GameMap map, ref double x, ref double y, double dx, double dy, double r)
        {
            var len = JsMath.Hypot(dx, dy);
            var steps = Math.Max(1, Math.Ceiling(len / 0.2));
            for (int i = 0; i < steps; i++) { x += dx / steps; y += dy / steps; ResolveWalls(map, ref x, ref y, r); }
        }
    }
}
