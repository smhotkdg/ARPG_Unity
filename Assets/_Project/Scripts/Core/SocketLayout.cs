// socketLayout.ts — 각인 홈 위치 (디아블로 2 방식). 아이템 칸 크기(w×h)와 홈 수 → 홈 중심(칸 단위, 아이콘 왼쪽 위 기준)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public static class SocketLayout
    {
        public static List<Vec> SocketPositions(double w, double h, int n)
        {
            if (n <= 0) return new List<Vec>();
            var cx = w / 2;
            List<Vec> Col(int k, double x) => Enumerable.Range(0, k).Select(i => new Vec(x, (h * (i + 0.5)) / k)).ToList();
            if (w == 1 || n <= 3) return Col(n, cx);
            double L = w * 0.28, R = w * 0.72;
            double Cmp(Vec a, Vec b) { var d = a.Y - b.Y; return d != 0 ? d : a.X - b.X; }
            if (n == 4) return JsSort.Sort(Col(2, L).Concat(Col(2, R)).ToList(), Cmp);
            if (n == 5) { double top = h * 0.2, mid = h * 0.5, bot = h * 0.8; return new List<Vec> { new Vec(L, top), new Vec(R, top), new Vec(cx, mid), new Vec(L, bot), new Vec(R, bot) }; }
            return JsSort.Sort(Col(3, L).Concat(Col(3, R)).ToList(), Cmp);
        }
        /// <summary>홈 지름 (칸 단위)</summary>
        public static double SocketDiameter(double w, double h, int n)
        {
            var pos = SocketPositions(w, h, n);
            var minD = Math.Min(Math.Min(w, h), 0.62);
            for (int i = 0; i < pos.Count; i++) for (int j = i + 1; j < pos.Count; j++) minD = Math.Min(minD, JsMath.Hypot(pos[i].X - pos[j].X, pos[i].Y - pos[j].Y) * 0.86);
            foreach (var p in pos) minD = Math.Min(Math.Min(Math.Min(Math.Min(minD, 2 * p.X * 0.96), 2 * (w - p.X) * 0.96), 2 * p.Y * 0.96), 2 * (h - p.Y) * 0.96);
            return Math.Max(0.2, minD);
        }
    }
}
