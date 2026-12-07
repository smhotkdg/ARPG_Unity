// portals.ts — v0.17.0 보스 후 포탈 두 개 · 구역 출구 확인 규칙
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public class LeftoverCandidate { public double Rank; public string Kind; }
    public class AvoidCircle { public double X, Y, R; }

    public static class Portals
    {
        /// <summary>보스방 포탈 두 자리. 결정적(같은 입력 → 같은 결과)</summary>
        public static (Vec a, Vec b) PickPortalSpots(Room room, Vec death, Func<double, double, bool> walkable, double lootR = 3.2, double minApart = 3, double inset = 2)
        {
            var cands = new List<Vec>();
            double x0 = room.X + inset + 0.5, x1 = room.X + room.W - inset - 0.5, y0 = room.Y + inset + 0.5, y1 = room.Y + room.H - inset - 0.5;
            for (var x = x0; x <= x1 + 1e-6; x += 1) { cands.Add(new Vec(x, y0)); cands.Add(new Vec(x, y1)); }
            for (var y = y0 + 1; y <= y1 - 1 + 1e-6; y += 1) { cands.Add(new Vec(x0, y)); cands.Add(new Vec(x1, y)); }
            double D(Vec a, Vec b) => JsMath.Hypot(a.X - b.X, a.Y - b.Y);
            var ok = cands.Where(c => walkable(c.X, c.Y) && D(c, death) > lootR).ToList();
            if (ok.Count < 2) ok = cands.Where(c => walkable(c.X, c.Y)).ToList();
            JsSort.Sort(ok, (a, b) => D(b, death) - D(a, death));
            foreach (var a in ok)
            {
                var b = ok.FirstOrDefault(c => c != a && D(c, a) >= minApart && D(c, a) <= 12) ?? ok.FirstOrDefault(c => c != a && D(c, a) >= minApart);
                if (b != null) return (a, b);
            }
            var cc = new Vec(room.X + room.W / 2, room.Y + room.H / 2);
            return (JsList.At(ok, 0) ?? cc, JsList.At(ok, 1) ?? new Vec(cc.X + minApart, cc.Y));
        }

        /// <summary>바닥에 남은 것 요약: rank 6 이상 = 희귀 이상</summary>
        public static (int n, int rare) LeftoverSummary(IEnumerable<LeftoverCandidate> items)
        {
            var list = items.Where(c => c.Kind == "item" || c.Kind == "rune" || c.Kind == "consumable").ToList();
            return (list.Count, list.Count(c => c.Rank >= 6));
        }
        /// <summary>구역 출구 확인창을 띄울지 (mode: always | rare | never)</summary>
        public static bool ShouldAskExit(string mode, double rareLeft) => mode == "always" || (mode == "rare" && rareLeft > 0);
        /// <summary>탐험률(%): 밝혀진 바닥 칸 / 전체 바닥 칸</summary>
        public static double ExploredPct(IList<double> revealed, Func<int, bool> isFloor)
        {
            double floor = 0, seen = 0;
            for (int i = 0; i < revealed.Count; i++) if (isFloor(i)) { floor++; if (revealed[i] != 0 && !double.IsNaN(revealed[i])) seen++; }
            return floor != 0 ? JsMath.Round(seen / floor * 100) : 0;
        }
        /// <summary>드랍 분산 금지 영역 안인가</summary>
        public static bool InAvoid(double x, double y, IEnumerable<AvoidCircle> avoid) => avoid.Any(a => JsMath.Hypot(a.X - x, a.Y - y) < a.R);
    }
}
