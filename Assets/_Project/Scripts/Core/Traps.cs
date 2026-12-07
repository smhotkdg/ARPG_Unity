// traps.ts — 함정 배치. 실제 동작은 게임 쪽(U2)
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    /// <summary>kind: boulder (From, To) | arrowHole (At, Dir) | floor (At)</summary>
    public class TrapDef { public string Kind; public Vec From, To, At, Dir; }
    public class TrapCounts { public double Boulders, ArrowHoles, Floors; }

    public static class Traps
    {
        public static readonly JObject TRAPS = Db.Raw("traps");
        public static TrapCounts TrapCountsFor(double depth)
        {
            var a = (JArray)TRAPS["byDepth"];
            return Json.To<TrapCounts>(a[(int)Math.Min(depth, a.Count) - 1]);
        }
        public static double TrapDamageMul(double depth)
        {
            var a = (JArray)TRAPS["damageMul"];
            return (double)a[(int)Math.Min(depth, a.Count) - 1];
        }

        /// <summary>시작 방에서 떨어진 곳에만. 통로 직선 구간에 바위, 방 벽에 화살 구멍, 방 바닥에 꺼지는 바닥</summary>
        public static List<TrapDef> PlaceTraps(GameMap m, Rng rng, double depth)
        {
            var n = TrapCountsFor(depth);
            var o = new List<TrapDef>();
            bool Far(Vec p) => JsMath.Hypot(p.X - m.Start.X, p.Y - m.Start.Y) > 8;
            var minLen = (double)TRAPS["boulder"]["minLength"];
            var segs = rng.Shuffle(m.Corridors.Where(s => JsMath.Hypot(s.B.X - s.A.X, s.B.Y - s.A.Y) >= minLen && Far(s.A) && Far(s.B)).ToList());
            foreach (var s in JsList.Slice(segs, 0, (int)n.Boulders))
                o.Add(rng.Chance(0.5) ? new TrapDef { Kind = "boulder", From = s.A, To = s.B } : new TrapDef { Kind = "boulder", From = s.B, To = s.A });
            var rooms = JsList.Slice(m.Rooms, 1, -1);
            for (int i = 0; i < n.ArrowHoles && rooms.Count > 0; i++)
            {
                var r = rng.Pick(rooms);
                var side = rng.Int(0, 3);
                var t = rng.Range(0.3, 0.7);
                Vec at, dir;
                if (side == 0) { at = new Vec(r.X - 1, JsMath.Round(r.Y + r.H * t)); dir = new Vec(1, 0); }
                else if (side == 1) { at = new Vec(r.X + r.W, JsMath.Round(r.Y + r.H * t)); dir = new Vec(-1, 0); }
                else if (side == 2) { at = new Vec(JsMath.Round(r.X + r.W * t), r.Y - 1); dir = new Vec(0, 1); }
                else { at = new Vec(JsMath.Round(r.X + r.W * t), r.Y + r.H); dir = new Vec(0, -1); }
                if (m.IsFloor(at.X, at.Y) || !m.IsFloor(at.X + dir.X, at.Y + dir.Y)) continue;
                o.Add(new TrapDef { Kind = "arrowHole", At = at, Dir = dir });
            }
            for (int i = 0; i < n.Floors && rooms.Count > 0; i++)
            {
                var r = rng.Pick(rooms);
                var x = rng.Int(r.X + 1, r.X + r.W - 2);
                var at = new Vec(x, rng.Int(r.Y + 1, r.Y + r.H - 2));
                if (m.IsFloor(at.X, at.Y) && Far(at) && (m.Extract == null || JsMath.Hypot(at.X - m.Extract.X, at.Y - m.Extract.Y) > 2)) o.Add(new TrapDef { Kind = "floor", At = at });
            }
            return o;
        }
    }
}
