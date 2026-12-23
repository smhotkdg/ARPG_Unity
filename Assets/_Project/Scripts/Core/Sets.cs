// u0.21.0 세트 장비: 같은 세트 조각을 여러 개 입으면 보너스가 열린다 (데이터 Data/sets.json).
// 조각 효과 = [최소, 최대] 범위를 만들 때 굴려 EquipItem.URolls에. 비어 있으면 최소값.
// sets.json이 없으면(골든 고정 데이터) 세트가 없는 것으로 본다 — 기존 결과·RNG는 그대로.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class SetPieceDef { public string Id, Name, Base; public List<RunewordEffect> Effects = new List<RunewordEffect>(); public string SetId; }
    public class SetDef
    {
        public string Id, Name, Flavor; public double MinDepth = 1;
        public List<SetPieceDef> Pieces = new List<SetPieceDef>();
        /// <summary>"2"·"3"·"4" → 효과 (누적)</summary>
        public Dictionary<string, List<Effect>> Bonuses = new Dictionary<string, List<Effect>>();
    }

    public static class Sets
    {
        static List<SetDef> all = null;
        static Dictionary<string, SetPieceDef> pieces = null;
        static JObject loadedFrom = null; static bool loaded = false;
        public static List<SetDef> ALL { get { Load(); return all; } }
        static void Load()
        {
            // 데이터 폴더가 바뀌거나 다시 읽으면(Db 캐시가 새 개체) 다시 만든다 — 골든 고정 데이터(세트 없음)와 실제 데이터를 오가는 테스트
            var raw = Db.TryRaw("sets");
            if (loaded && ReferenceEquals(raw, loadedFrom)) return;
            loaded = true; loadedFrom = raw;
            all = raw?["sets"] != null ? Json.Parse<List<SetDef>>(raw["sets"].ToString()) : new List<SetDef>();
            pieces = new Dictionary<string, SetPieceDef>();
            foreach (var s in all) foreach (var p in s.Pieces) { p.SetId = s.Id; pieces[p.Id] = p; }
        }
        /// <summary>데이터 다시 읽기 (DataReload)</summary>
        public static void Reset() { all = null; pieces = null; loaded = false; loadedFrom = null; }

        public static SetPieceDef Piece(string id) { Load(); return id != null && pieces.TryGetValue(id, out var p) ? p : null; }
        public static SetDef SetOf(string pieceId) { var p = Piece(pieceId); return p == null ? null : ALL.FirstOrDefault(s => s.Id == p.SetId); }
        public static bool Any => ALL.Count > 0;
        /// <summary>이 깊이에서 나올 수 있는 조각</summary>
        public static List<SetPieceDef> Pool(double depth) => ALL.Where(s => s.MinDepth <= depth).SelectMany(s => s.Pieces).ToList();

        /// <summary>조각 하나 만들기 (등급 set, 효과 굴림)</summary>
        public static EquipItem CreatePiece(Rng rng, SetPieceDef p, string quality)
        {
            var it = Items.CreateItem(p.Base, "set");
            it.SetId = p.Id; it.Name = p.Name; it.Quality = quality;
            it.URolls = p.Effects.Select(e => (double)rng.Int(e.Value[0], e.Value[e.Value.Length - 1])).ToList();
            return it;
        }
        /// <summary>조각 효과 (굴림값, 없으면 최소) × 고대의 배율</summary>
        public static List<Effect> PieceEffects(EquipItem it)
        {
            var p = Piece(it.SetId); if (p == null) return new List<Effect>();
            var mul = it.Ancient == true ? Ancient.Mul : 1;
            return p.Effects.Select((e, i) => new Effect(e.Stat, JsMath.Round((it.URolls != null && i < it.URolls.Count ? it.URolls[i] : e.Value[0]) * mul))).ToList();
        }

        /// <summary>입은 세트별 조각 수</summary>
        public static Dictionary<string, int> Counts(Equipment eq)
        {
            var o = new Dictionary<string, int>();
            if (eq == null) return o;
            var twoHanded = eq.Weapon != null && Weapons.IsTwoHanded(eq.Weapon);
            foreach (var slot in Slots.SLOTS)
            {
                var it = eq.Get(slot); if (it == null || string.IsNullOrEmpty(it.SetId)) continue;
                if (slot == "shield" && twoHanded) continue;
                var s = SetOf(it.SetId); if (s == null) continue;
                o[s.Id] = (o.TryGetValue(s.Id, out var n) ? n : 0) + 1;
            }
            return o;
        }
        /// <summary>열린 세트 보너스 효과 전부</summary>
        public static List<Effect> ActiveBonuses(Equipment eq)
        {
            var outL = new List<Effect>();
            if (!Any) return outL;
            foreach (var kv in Counts(eq))
            {
                var s = ALL.First(x => x.Id == kv.Key);
                foreach (var b in s.Bonuses) if (int.TryParse(b.Key, out var need) && kv.Value >= need) outL.AddRange(b.Value);
            }
            return outL;
        }
    }

    /// <summary>u0.21.0 고대의: 유니크·세트의 상위 변종 (items.json 밖, sets.json ancient)</summary>
    public static class Ancient
    {
        static JToken Cfg => Db.TryRaw("sets")?["ancient"];
        /// <summary>효과 배율 (기본 1.3)</summary>
        public static double Mul => (double?)Cfg?["mul"] ?? 1.3;
        /// <summary>유니크·세트가 고대의로 나올 확률 (깊이별, 없으면 0)</summary>
        public static double Chance(double depth)
        {
            var a = Cfg?["chance"] as JArray; if (a == null || a.Count == 0) return 0;
            var i = Math.Max(0, Math.Min(a.Count - 1, (int)depth - 1));
            return (double)a[i];
        }
    }
}
