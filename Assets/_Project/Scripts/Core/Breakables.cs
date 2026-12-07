// breakables.ts — v0.10.0 파괴 가능한 오브젝트: 배치 · 등급 · 위험 오브젝트 · 드랍 굴림
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class BreakableType { public string Id, Name, Tier, Color; public double Biome, Hits, Weight; public bool? CanHazard; }
    public class BreakableSpawn { public double X, Y; public string Type, Tier, Hazard; }
    public class EdgeSpot { public double X, Y; public bool Corner; }
    public class BreakableRoll { public BreakableType Type; public string Hazard; }
    public class BreakableDropResult { public string Outcome; public List<Drop> Drops; }

    public static class Breakables
    {
        public static readonly JObject BREAKABLES = Db.Raw("breakables");
        public static readonly List<BreakableType> BREAKABLE_TYPES = Json.To<List<BreakableType>>(BREAKABLES["types"]);
        public static BreakableType GetBreakableType(string id) => BREAKABLE_TYPES.FirstOrDefault(x => x.Id == id) ?? throw new ArgumentException($"unknown breakable {id}");
        static int Di(double depth) => (int)(Math.Min(Math.Max(depth, 1), 4) - 1);
        public static int BiomeOf(double depth) => Di(depth);
        public static JsDict<double> TierWeights(double depth) => Items.JWeights((JObject)BREAKABLES["tierByDepth"][Di(depth)]);
        public static double HazardChance(double depth) => (double)BREAKABLES["hazardChanceByDepth"][Di(depth)];
        public static (double lo, double hi) PerRoom(double depth) { var a = BREAKABLES["perRoomByDepth"][Di(depth)]; return ((double)a[0], (double)a[1]); }

        /// <summary>바이옴·등급에 맞는 종류 하나 (없으면 같은 바이옴의 흔한 등급)</summary>
        public static BreakableType PickType(Rng rng, double biome, string tier)
        {
            var pool = BREAKABLE_TYPES.Where(t => t.Biome == biome && t.Tier == tier).ToList();
            if (pool.Count == 0) pool = BREAKABLE_TYPES.Where(t => t.Biome == biome && t.Tier == "common").ToList();
            return pool[int.Parse(rng.Weighted(pool.Select((t, i) => (i.ToString(), t.Weight))))];
        }
        /// <summary>등급·위험 여부 굴림 (위험 오브젝트는 흔한 겉모습으로 위장)</summary>
        public static BreakableRoll RollBreakable(Rng rng, double depth)
        {
            var biome = BiomeOf(depth);
            if (rng.Chance(HazardChance(depth)))
            {
                var pool = BREAKABLE_TYPES.Where(t => t.Biome == biome && t.CanHazard == true).ToList();
                var look = JsList.At(pool, (int)rng.Int(0, pool.Count - 1));
                var hz = rng.Weighted(new JsDict<double> { ["cursed"] = (double)BREAKABLES["hazards"]["cursed"]["weight"], ["gas"] = (double)BREAKABLES["hazards"]["gas"]["weight"] });
                return new BreakableRoll { Type = look, Hazard = hz };
            }
            var tier = rng.Weighted(TierWeights(depth));
            return new BreakableRoll { Type = PickType(rng, biome, tier), Hazard = null };
        }

        /// <summary>방 가장자리 칸 중 놓을 수 있는 곳 (통로 입구와 그 주변 2칸 제외)</summary>
        public static List<EdgeSpot> EdgeSpots(GameMap m, Room r)
        {
            var ring = new List<(double x, double y, int ox, int oy)>();
            for (var x = r.X; x < r.X + r.W; x++) { ring.Add((x, r.Y, 0, -1)); ring.Add((x, r.Y + r.H - 1, 0, 1)); }
            for (var y = r.Y + 1; y < r.Y + r.H - 1; y++) { ring.Add((r.X, y, -1, 0)); ring.Add((r.X + r.W - 1, y, 1, 0)); }
            var doors = ring.Where(c => m.IsFloor(c.x + c.ox, c.y + c.oy) || (c.ox == 0 && (m.IsFloor(c.x - 1, c.y + c.oy) || m.IsFloor(c.x + 1, c.y + c.oy))) || (c.oy == 0 && (m.IsFloor(c.x + c.ox, c.y - 1) || m.IsFloor(c.x + c.ox, c.y + 1)))).ToList();
            bool NearDoor(double x, double y) => doors.Any(d => Math.Max(Math.Abs(d.x - x), Math.Abs(d.y - y)) <= 2);
            var corners = new[] { (r.X, r.Y), (r.X + r.W - 1, r.Y), (r.X, r.Y + r.H - 1), (r.X + r.W - 1, r.Y + r.H - 1) };
            return ring.Where(c => m.IsFloor(c.x, c.y) && !NearDoor(c.x, c.y))
                .Select(c => new EdgeSpot { X = c.x, Y = c.y, Corner = corners.Any(k => Math.Abs(k.Item1 - c.x) + Math.Abs(k.Item2 - c.y) <= 2) }).ToList();
        }

        /// <summary>배치: 방마다 개수, 방 가장자리(모서리 가중치 4배), 서로 minSpacing 이상, 시작·출구·갱에서 떨어진 곳</summary>
        public static List<BreakableSpawn> PlaceBreakables(GameMap m, Rng rng, double depth, List<Vec> avoid = null)
        {
            var o = new List<BreakableSpawn>();
            var keep = new List<Vec> { m.Start, m.Exit };
            if (m.Extract != null) keep.Add(m.Extract);
            if (avoid != null) keep.AddRange(avoid);
            var (lo, hi) = PerRoom(depth);
            var clear = (double)BREAKABLES["startClearance"]; var minSp = (double)BREAKABLES["minSpacing"];
            foreach (var r in m.Rooms)
            {
                var spots = EdgeSpots(m, r).Where(c => keep.All(k => JsMath.Hypot(k.X - c.X, k.Y - c.Y) >= clear)).ToList();
                var n = rng.Int(lo, hi);
                for (int k = 0; k < n && spots.Count > 0; k++)
                {
                    var i = int.Parse(rng.Weighted(spots.Select((s, j) => (j.ToString(), s.Corner ? 4.0 : 1.0))));
                    var s0 = spots[i];
                    var b = RollBreakable(rng, depth);
                    o.Add(new BreakableSpawn { X = s0.X, Y = s0.Y, Type = b.Type.Id, Tier = b.Type.Tier, Hazard = b.Hazard });
                    spots = spots.Where(c => JsMath.Hypot(c.X - s0.X, c.Y - s0.Y) >= minSp).ToList();
                }
            }
            return o;
        }

        /// <summary>등급별 드랍: 결과 하나를 가중치로 고르고(드묾은 골드 추가), 실제 아이템을 만든다</summary>
        public static BreakableDropResult RollBreakableDrops(Rng rng, string tier, double depth, double? magicFind = null, double? goldFind = null)
        {
            var t = BREAKABLES["drops"][tier];
            var outcome = rng.Weighted(Items.JWeights((JObject)t["outcomes"]));
            var goldMul = GameData.GetDepth(depth).GoldMul * (1 + (goldFind ?? 0) / 100);
            Drop Gold(JToken r) => Drop.Of("gold", amount: Math.Max(1, JsMath.Round(rng.Int((double)r[0], (double)r[1]) * goldMul)));
            EquipItem Gen(string minRarity = null) => Items.GenerateItem(rng, new GenOptions { Depth = depth, MagicFind = magicFind, MinRarity = minRarity, Unidentified = true });
            var drops = new List<Drop>();
            switch (outcome)
            {
                case "gold": drops.Add(Gold(t["gold"])); break;
                case "globe": drops.Add(Drop.Of("globe")); break;
                case "item": drops.Add(Drop.Of("item", Gen())); break;
                case "scroll": drops.Add(Drop.Of("consumable", Items.CreateConsumable("identify_scroll"))); break;
                case "rune": drops.Add(Drop.Of("rune", Items.CreateRune(Items.RollRune(rng, depth)))); break;
                case "magicItem": drops.Add(Drop.Of("item", Gen("magic"))); break;
                case "fragment": drops.Add(Drop.Of("fragment")); break;
                case "relic": drops.Add(Drop.Of("consumable", Relic.CreateRelic(rng, depth))); break;
                case "rareItem": drops.Add(Drop.Of("item", Gen("rare"))); break;
                case "unique": drops.Add(Drop.Of("item", Gen("unique"))); break;
                case "chest": drops.Add(Drop.Of("consumable", Items.CreateConsumable("sealed_chest", Items.RollChestTier(rng, depth + 1)))); break;
                case "greaterRune": drops.Add(Drop.Of("rune", Items.CreateRune(Items.RollRune(rng, depth + 2)))); break;
            }
            if (t["rareBonusGold"] != null) drops.Add(Gold(t["rareBonusGold"]));
            return new BreakableDropResult { Outcome = outcome, Drops = drops };
        }
    }
}
