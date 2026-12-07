// dig.ts — v0.18.0 발굴: 흔적 배치·숨김, 타이밍 미니게임 판정, 성공 수별 보상 굴림, 무너짐, 소음 반경
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class DigSite { public double X, Y; public bool Hidden; }
    public class NeedleZone { public double Start, Width; }

    public static class Dig
    {
        public static readonly JObject DIG = (JObject)RightClick.RC["dig"];
        static double D(string k) => (double)DIG[k];
        static List<double> DL(string k) => ((JArray)DIG[k]).Select(x => (double)x).ToList();

        /// <summary>층 하나의 발굴 흔적 개수(범위 안)를 필드 구역 zones곳에 나눈다</summary>
        public static List<double> DigPlanForFloor(Rng rng, double depth, int zones = 3)
        {
            var rows = (JArray)DIG["perFloorByDepth"];
            var row = rows[(int)Math.Min(depth, rows.Count) - 1];
            var total = rng.Int((double)row[0], (double)row[1]);
            var plan = Enumerable.Repeat(0.0, zones).ToList();
            for (int i = 0; i < total; i++) plan[(int)rng.Int(0, zones - 1)]++;
            return plan;
        }

        /// <summary>흔적 자리: 방 안 바닥(주변도 바닥), 시작·출구·무너진 갱에서 startClearance 이상, 서로 minSpacing 이상</summary>
        public static List<DigSite> PlaceDigSites(GameMap m, Rng rng, int count, List<Vec> avoid = null)
        {
            var keep = new List<Vec> { m.Start, m.Exit };
            if (m.Extract != null) keep.Add(m.Extract);
            if (avoid != null) keep.AddRange(avoid);
            var cands = new List<Vec>();
            foreach (var r in m.Rooms) for (var y = r.Y + 1; y < r.Y + r.H - 1; y++) for (var x = r.X + 1; x < r.X + r.W - 1; x++)
                    {
                        if (!m.WalkableR(x, y, 0.9)) continue;
                        if (keep.Any(k => JsMath.Hypot(k.X - x, k.Y - y) < D("startClearance"))) continue;
                        cands.Add(new Vec(x, y));
                    }
            var o = new List<DigSite>();
            for (int k = 0; k < count && cands.Count > 0; k++)
            {
                var pool = cands.Where(c => o.All(s => JsMath.Hypot(s.X - c.X, s.Y - c.Y) >= D("minSpacing"))).ToList();
                if (pool.Count == 0) break;
                var c = pool[(int)rng.Int(0, pool.Count - 1)];
                o.Add(new DigSite { X = c.X, Y = c.Y, Hidden = rng.Chance(D("hiddenChance")) });
            }
            return o;
        }

        // ---------- 타이밍 미니게임 ----------
        /// <summary>회차(0부터)의 좋은 구간</summary>
        public static NeedleZone NeedleZoneFor(Rng rng, int round, bool assist = false, bool pickaxe = false, double luckPct = 0)
        {
            var zd = DL("zoneDeg");
            var w = zd[Math.Min(round, zd.Count - 1)];
            if (assist) w *= D("assistMul");
            if (pickaxe) w *= D("pickaxeZoneMul");
            if (luckPct != 0 && !double.IsNaN(luckPct)) w *= 1 + luckPct / 100;
            w = Math.Min(300, w);
            var start = rng.Range(D("zoneStartMin"), Math.Max(D("zoneStartMin"), D("zoneStartMax") - w));
            return new NeedleZone { Start = start, Width = w };
        }
        /// <summary>바늘 각도(도, 0 = 12시에서 시계 방향). 한 바퀴를 넘기면 null = 실패</summary>
        public static double? NeedleAngle(double t)
        {
            if (t < 0 || t > D("needleSec")) return null;
            return (t / D("needleSec")) * 360;
        }
        public static bool NeedleHit(double? angle, NeedleZone z) => angle != null && angle >= z.Start - 1e-9 && angle <= z.Start + z.Width + 1e-9;

        // ---------- 보상 ----------
        /// <summary>성공 수 → 결과 이름 (0이면 무너짐: scarabs | cave_in)</summary>
        public static string RollDigOutcome(Rng rng, double successes, double depth)
        {
            if (successes <= 0)
            {
                var sc = DL("scarabChance");
                var ch = sc[(int)Math.Min(depth, sc.Count) - 1];
                return rng.Chance(ch) ? "scarabs" : "cave_in";
            }
            var t = DIG["rewards"][JsFmt.Num(Math.Min(3, successes))];
            return rng.Weighted(Items.JWeights((JObject)t["outcomes"]));
        }
        /// <summary>결과 → 실제 드랍 (바닥에 떨어진다)</summary>
        public static List<Drop> DigDrops(Rng rng, double successes, string outcome, double depth, double? magicFind = null, double? goldFind = null)
        {
            if (successes <= 0) return new List<Drop>();
            var t = DIG["rewards"][JsFmt.Num(Math.Min(3, successes))];
            var goldMul = GameData.GetDepth(depth).GoldMul * (1 + (goldFind ?? 0) / 100);
            Drop Gold(JToken r) => Drop.Of("gold", amount: Math.Max(1, JsMath.Round(rng.Int((double)r[0], (double)r[1]) * goldMul)));
            EquipItem Gen(string minRarity) => Items.GenerateItem(rng, new GenOptions { Depth = depth, MagicFind = magicFind, MinRarity = minRarity, Unidentified = true });
            var o = new List<Drop>();
            switch (outcome)
            {
                case "gold": o.Add(Gold(t["gold"])); break;
                case "fragment": o.Add(Drop.Of("fragment")); break;
                case "rune": o.Add(Drop.Of("rune", Items.CreateRune(Items.RollRune(rng, depth)))); break;
                case "relic": o.Add(Drop.Of("consumable", Relic.CreateRelic(rng, depth))); break;
                case "magicItem": o.Add(Drop.Of("item", Gen("magic"))); break;
                case "rareItem": o.Add(Drop.Of("item", Gen("rare"))); break;
                case "greaterRune": o.Add(Drop.Of("rune", Items.CreateRune(Items.RollRune(rng, depth + 2)))); break;
                case "relicPair": { var a = Relic.CreateRelic(rng, depth + 1); var b = Relic.CreateRelic(rng, depth + 1); o.Add(Drop.Of("consumable", a)); o.Add(Drop.Of("consumable", b)); break; }
                case "jackpot":
                    {
                        var j = DIG["jackpot"];
                        o.Add(Gold(j["gold"]));
                        if (Save.JsTruthy(j["unique"])) o.Add(Drop.Of("item", Gen("unique")));
                        o.Add(Drop.Of("consumable", Items.CreateConsumable("sealed_chest", Math.Max((double)j["chestTier"], Items.RollChestTier(rng, depth + 1)))));
                        break;
                    }
            }
            o.Add(Gold(t["bonusGold"]));
            return o;
        }
        public static readonly JsDict<string> DIG_OUTCOME_TEXT = new JsDict<string>
        {
            ["gold"] = "골드 주머니", ["fragment"] = "해독 노트", ["rune"] = "고대 석판", ["relic"] = "미확인 유물", ["magicItem"] = "묻힌 장비",
            ["rareItem"] = "희귀한 장비", ["greaterRune"] = "상급 석판", ["relicPair"] = "유물 두 점", ["jackpot"] = "잭팟 — 원정대의 은닉처!", ["scarabs"] = "무너짐 — 스카라베 떼!", ["cave_in"] = "무너짐!",
        };

        /// <summary>소음: 파는 곳에서 noiseRadius 안의 (살아 있는, 오브젝트가 아닌) 몬스터</summary>
        public static List<T> DigNoiseTargets<T>(List<T> monsters, Vec at, Func<T, (double x, double y, bool dead, bool breakable)> f, double? r = null)
        {
            var rr = r ?? D("noiseRadius");
            return monsters.Where(m => { var v = f(m); return !v.dead && !v.breakable && JsMath.Hypot(v.x - at.X, v.y - at.Y) <= rr; }).ToList();
        }
    }
}
