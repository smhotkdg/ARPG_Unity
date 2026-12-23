// controls.ts — v0.9.0 조작·편의 규칙: 빠른 줍기 대상 고르기, 자동 줍기 대상
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    /// <summary>바닥 드랍 요약. kind: item | rune | consumable | gold | fragment | globe | crystal</summary>
    public class PickCandidate { public int Id; public double X, Y; public string Kind; public double Rank; }
    public class QuickPick { public int Id; public bool Walk; }
    public class Reachable { public double X, Y, Radius; }

    public static class Controls
    {
        public static JObject CONTROLS = Db.Raw("controls");
        static double C(string k) => (double)CONTROLS[k];
        /// <summary>줍기 우선순위: 숫자가 클수록 먼저</summary>
        public static JsDict<double> PICK_RANK = new JsDict<double> { ["runeword"] = 9, ["relic"] = 9, ["set"] = 8, ["unique"] = 8, ["rune"] = 7, ["rare"] = 6, ["consumable"] = 5, ["magic"] = 4, ["fragment"] = 3, ["socket"] = 2, ["normal"] = 1, ["gold"] = 0 };

        static double Or(double a, double b) => a != 0 && !double.IsNaN(a) ? a : b;

        /// <summary>G 빠른 줍기 대상: 반경 안에서는 등급 → 가까운 순. 없으면 walkRange 안에서 가장 가까운 것 (걸어가서)</summary>
        public static QuickPick QuickPickTarget(List<PickCandidate> items, Vec p, double? radius = null, double? walkRange = null)
        {
            var rad = radius ?? C("quickPickupRadius"); var wr = walkRange ?? C("quickPickupWalkRange");
            var pickable = items.Where(c => c.Kind != "globe" && c.Kind != "crystal").ToList();
            double D(PickCandidate c) => JsMath.Hypot(c.X - p.X, c.Y - p.Y);
            var near = JsSort.Sort(pickable.Where(c => D(c) <= rad).ToList(), (a, b) => Or(b.Rank - a.Rank, D(a) - D(b)));
            if (near.Count > 0) return new QuickPick { Id = near[0].Id, Walk = false };
            var far = JsSort.Sort(pickable.Where(c => D(c) <= wr).ToList(), (a, b) => D(a) - D(b));
            return far.Count > 0 ? new QuickPick { Id = far[0].Id, Walk = true } : null;
        }
        /// <summary>v0.17.0 액션 모드 좌클릭 판정 → chase | swing | walk | inplace</summary>
        public static string ActionClick(bool shift, bool target, bool ahead, bool whiffGuard)
        {
            if (shift) return "inplace";
            if (target) return "chase";
            if (ahead || !whiffGuard) return "swing";
            return "walk";
        }
        /// <summary>커서 주변 반경 안에서 가장 가까운 대상</summary>
        public static T AssistTarget<T>(IEnumerable<T> list, Vec at, Func<T, Vec> pos, double? r = null) where T : class
        {
            T best = null; var bd = r ?? C("assistRadius");
            foreach (var m in list) { var v = pos(m); var d = JsMath.Hypot(v.X - at.X, v.Y - at.Y); if (d <= bd) { bd = d; best = m; } }
            return best;
        }
        /// <summary>대상이 사거리 안인가 (사거리 + 대상 반지름 + 플레이어 반지름 절반)</summary>
        public static bool InReach(Reachable p, Reachable t, double reach) => JsMath.Hypot(t.X - p.X, t.Y - p.Y) <= reach + t.Radius + p.Radius * 0.5;
        /// <summary>자동 줍기 대상 (설정이 켜져 있을 때): 석판·해독 노트</summary>
        public static List<string> AutoPickKinds(bool enabled) => enabled ? new List<string> { "rune", "fragment" } : new List<string>();
        /// <summary>주변 패널 정렬: 등급 순 → 가까운 순</summary>
        public static List<T> SortNearby<T>(IEnumerable<T> items, Vec p, double? radius = null) where T : PickCandidate
        {
            var rad = radius ?? C("nearbyRadius");
            double D(T c) => JsMath.Hypot(c.X - p.X, c.Y - p.Y);
            return JsSort.Sort(items.Where(c => c.Kind != "globe" && c.Kind != "crystal" && D(c) <= rad).ToList(), (a, b) => Or(b.Rank - a.Rank, D(a) - D(b)));
        }
    }
}
