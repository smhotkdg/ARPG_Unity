// facing.ts — v0.17.0 플레이어 바라보는 방향: 타일 각도 → 8방향, 히스테리시스·최소 유지 시간, 그림이 있는 방향만(반전 포함)
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class ResolvedDir { public string Draw; public bool Flip; }

    public static class Facing
    {
        public static readonly JObject RIG = Db.Raw("playerRig");
        public static readonly JsDict<double> DIRS = Items.JWeights((JObject)RIG["dirs"]);
        public static readonly JsDict<string> MIRROR = Json.To<JsDict<string>>(RIG["mirror"]) ?? new JsDict<string>();
        public static readonly List<string> DIR8 = DIRS.KeysInOrder();

        /// <summary>각도 차이 (−180~180]</summary>
        public static double AngDiff(double a, double b)
        {
            var d = (a - b) % 360;
            if (d > 180) d -= 360;
            if (d <= -180) d += 360;
            return d;
        }
        static (double lo, double hi) HalfWidths(string d, JsDict<double> dirs)
        {
            var c = dirs[d]; double lo = 180, hi = 180;
            foreach (var k in dirs.KeysInOrder())
            {
                if (k == d) continue;
                var df = AngDiff(dirs[k], c);
                if (df > 0 && df / 2 < hi) hi = df / 2;
                if (df < 0 && -df / 2 < lo) lo = -df / 2;
            }
            return (lo, hi);
        }
        /// <summary>히스테리시스 없이 가장 가까운 방향 (후보 목록 안에서)</summary>
        public static string NearestDir(double angle, IList<string> cands = null, JsDict<double> dirs = null)
        {
            cands ??= DIR8; dirs ??= DIRS;
            string best = JsList.At(cands, 0); double bd = double.PositiveInfinity;
            foreach (var d in cands) { var df = Math.Abs(AngDiff(angle, dirs[d])); if (df < bd) { bd = df; best = d; } }
            return best;
        }
        /// <summary>다음 방향. prev 구역을 hysteresis만큼 넓혀 그 안이면 유지, 바꾼 지 minHold가 안 지났으면 유지</summary>
        public static string PickDir(double angle, string prev, double sinceChange, double? hysteresis = null, double? minHold = null, JsDict<double> dirs = null)
        {
            dirs ??= DIRS;
            var hy = hysteresis ?? (double)RIG["hysteresisDeg"];
            var hold = minHold ?? (double)RIG["minHoldSec"];
            var raw = NearestDir(angle, DIR8, dirs);
            if (string.IsNullOrEmpty(prev) || raw == prev) return raw;
            if (sinceChange < hold) return prev;
            var (lo, hi) = HalfWidths(prev, dirs);
            var df = AngDiff(angle, dirs[prev]);
            if (df <= hi + hy && df >= -(lo + hy)) return prev;
            return raw;
        }
        /// <summary>8방향 → 그릴 방향 + 좌우 반전. drawn: 그 동작에 그림이 있는 방향</summary>
        public static ResolvedDir ResolveDir(string d, ICollection<string> drawn)
        {
            var src = MIRROR.Get(d);
            if (src != null ? drawn.Contains(src) : drawn.Contains(d)) return new ResolvedDir { Draw = src ?? d, Flip = src != null };
            var usable = DIR8.Where(x => { var m0 = MIRROR.Get(x); return m0 != null ? drawn.Contains(m0) : drawn.Contains(x); }).ToList();
            if (usable.Count == 0) return new ResolvedDir { Draw = "se", Flip = false };
            var n = NearestDir(DIRS[d], usable);
            var m = MIRROR.Get(n);
            return new ResolvedDir { Draw = m ?? n, Flip = m != null };
        }
        /// <summary>화면 벡터 → 각도(도)</summary>
        public static double ScreenAngle(double x, double y) => Math.Atan2(y, x) * 180 / Math.PI;
        /// <summary>화면 벡터 → 타일(논리) 각도(도)</summary>
        public static double TileAngle(double sx, double sy) { double a = sx / 32, b = sy / 16; return Math.Atan2((b - a) / 2, (a + b) / 2) * 180 / Math.PI; }
    }
}
