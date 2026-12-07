// 골든 비교 공통: 파일 읽기 · JToken 깊은 비교(1e-9) · 내보내기(tools/golden/export.ts)와 같은 도우미.
// NUnit에 의존하지 않는다 (dotnet 하네스에서도 그대로 컴파일·실행).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core.Tests.Golden
{
    public static class G
    {
        public const double FIXED_NOW = 1.7e12;
        public const double TOL = 1e-9;

        // ---------- 파일 ----------
        static string dir;
        public static string Dir
        {
            get
            {
                if (dir != null) return dir;
                var env = Environment.GetEnvironmentVariable("GOLDEN_DIR");
                if (!string.IsNullOrEmpty(env)) return dir = env;
                var d = new DirectoryInfo(Directory.GetCurrentDirectory());
                while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "_Project", "Tests", "Golden"))) d = d.Parent;
                if (d == null) throw new DirectoryNotFoundException("Assets/_Project/Tests/Golden 을 찾을 수 없습니다 (GOLDEN_DIR 환경 변수로 지정 가능)");
                return dir = Path.Combine(d.FullName, "Assets", "_Project", "Tests", "Golden");
            }
        }
        static readonly Dictionary<string, JObject> files = new Dictionary<string, JObject>();
        public static JObject Load(string module)
        {
            lock (files)
            {
                if (!files.TryGetValue(module, out var j)) { j = JObject.Parse(File.ReadAllText(Path.Combine(Dir, module + ".json"))); files[module] = j; }
                return j;
            }
        }
        public static readonly string[] MODULES = { "rng", "iso", "items", "stats", "skills", "runewords", "inventory", "mapgen", "pathfinding", "labels", "progression", "gamble", "relic", "economy", "dig", "save", "handAnims", "misc" };
        public static IEnumerable<string> CaseIds(string module) => ((JArray)Load(module)["cases"]).Select(c => (string)c["id"]);
        /// <summary>u0.9.0: TS 이식 버그를 Unity 쪽에서 고친 케이스는 Tests/Golden/Unity/&lt;module&gt;.unity.json 의 "Unity 기준" 값과 비교한다.
        /// npm run golden 은 이 폴더를 건드리지 않는다 (웹 결과는 그대로 &lt;module&gt;.json 에 남는다).</summary>
        static readonly Dictionary<string, JObject> unity = new Dictionary<string, JObject>();
        public static JObject UnityBasis(string module)
        {
            lock (unity)
            {
                if (!unity.TryGetValue(module, out var j))
                {
                    var f = Path.Combine(Dir, "Unity", module + ".unity.json");
                    j = File.Exists(f) ? JObject.Parse(File.ReadAllText(f)) : null; unity[module] = j;
                }
                return j;
            }
        }
        public static bool IsUnityBasis(string module, string id) => UnityBasis(module)?["cases"] is JArray a && a.Any(c => (string)c["id"] == id);
        public static JToken Expected(string module, string id)
        {
            if (IsUnityBasis(module, id)) return ((JArray)UnityBasis(module)["cases"]).First(c => (string)c["id"] == id)["out"];
            return ((JArray)Load(module)["cases"]).First(c => (string)c["id"] == id)["out"];
        }

        // ---------- 장면마다 같은 출발점 ----------
        public static void Prepare()
        {
            JsClock.Now = () => FIXED_NOW;
            GlobalRng.Instance.Reseed(FIXED_NOW);
            Items.ResetUid();
            // 유물 연결은 u0.9.0부터 항상 켜짐 (Items.SetRelicHooks 삭제)
        }
        public static void Reseed(double s = 12345) => GlobalRng.Instance.Reseed(s);

        // ---------- JSON 변환 ----------
        public static JToken J(object o)
        {
            switch (o)
            {
                case null: return JValue.CreateNull();
                case JToken t: return t;
                case Item it: return Json.From(it);
                case string s: return new JValue(s);
                case bool b: return new JValue(b);
                case double d: return new JValue(d);
                case int i: return new JValue(i);
                case System.Collections.IEnumerable e when !(o is System.Collections.IDictionary) && !(o is JToken):
                    {
                        // JsDict 등 사전은 Json.From으로
                        var ty = o.GetType();
                        if (ty.GetInterfaces().Any(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IDictionary<,>))) return Json.From(o);
                        var a = new JArray(); foreach (var x in e) a.Add(J(x)); return a;
                    }
                default: return Json.From(o);
            }
        }
        public static JArray A(params object[] xs) { var a = new JArray(); foreach (var x in xs) a.Add(J(x)); return a; }
        public static JToken Ser(Item it) => it == null ? JValue.CreateNull() : (JToken)Items.SerializeItem(it);
        public static JArray SerAll(IEnumerable<Item> l) => new JArray(l.Select(Ser));
        public static JObject V(Vec v) => v == null ? null : new JObject { ["x"] = v.X, ["y"] = v.Y };
        public static JObject ProfileOut(Profile p) => Save.ToSaved(p);
        public static string N(double x) => JsFmt.Num(x);

        // ---------- 비교 ----------
        /// <summary>없는 키 = null. 한쪽에만 있는 키는 상대가 '빈 값'(null·false·0·""·[]·{})이면 같다고 본다 (TS의 undefined ↔ C# 기본값). uid는 무시</summary>
        public static string Diff(JToken e, JToken a, string path = "$")
        {
            e = Norm(e); a = Norm(a);
            if (e == null || a == null)
            {
                if (e == null && a == null) return null;
                return $"{path}: expected {Show(e)} but was {Show(a)}";
            }
            if (IsNum(e) && IsNum(a))
            {
                double x = (double)e, y = (double)a;
                if (double.IsNaN(x) && double.IsNaN(y)) return null;
                if (x == y || Math.Abs(x - y) <= TOL || Math.Abs(x - y) <= 1e-12 * Math.Max(Math.Abs(x), Math.Abs(y))) return null;
                return $"{path}: expected {x.ToString("R", CultureInfo.InvariantCulture)} but was {y.ToString("R", CultureInfo.InvariantCulture)}";
            }
            if (e.Type != a.Type) return $"{path}: expected {Show(e)} but was {Show(a)}";
            switch (e)
            {
                case JArray ea:
                    {
                        var aa = (JArray)a;
                        if (ea.Count != aa.Count) return $"{path}: length {ea.Count} != {aa.Count} — expected {Show(e)} but was {Show(a)}";
                        for (int i = 0; i < ea.Count; i++) { var d = Diff(ea[i], aa[i], $"{path}[{i}]"); if (d != null) return d; }
                        return null;
                    }
                case JObject eo:
                    {
                        var ao = (JObject)a;
                        var keys = eo.Properties().Select(p => p.Name).Concat(ao.Properties().Select(p => p.Name)).Distinct();
                        foreach (var k in keys)
                        {
                            if (k == "uid") continue;
                            var ev = eo[k]; var av = ao[k];
                            if (ev == null && Empty(av) || av == null && Empty(ev))
                            {
                                if (Norm(ev) != null || Norm(av) != null) lock (LenientKeys) { var tag = k + "=" + Show(Norm(ev) ?? Norm(av)); LenientKeys[tag] = LenientKeys.TryGetValue(tag, out var c) ? c + 1 : 1; }
                                continue;
                            }
                            var d = Diff(ev, av, $"{path}.{k}"); if (d != null) return d;
                        }
                        return null;
                    }
                default:
                    return JToken.DeepEquals(e, a) ? null : $"{path}: expected {Show(e)} but was {Show(a)}";
            }
        }
        /// <summary>'빈 값' 규칙으로 넘어간 키 (키=값 → 횟수). 진단용</summary>
        public static readonly Dictionary<string, int> LenientKeys = new Dictionary<string, int>();
        static JToken Norm(JToken t) => t == null || t.Type == JTokenType.Null || t.Type == JTokenType.Undefined || (t is JValue v && v.Value == null) ? null : t;
        static bool IsNum(JToken t) => t.Type == JTokenType.Integer || t.Type == JTokenType.Float;
        static bool Empty(JToken t)
        {
            t = Norm(t);
            if (t == null) return true;
            switch (t.Type)
            {
                case JTokenType.Boolean: return !(bool)t;
                case JTokenType.Integer: case JTokenType.Float: return (double)t == 0;
                case JTokenType.String: return (string)t == "";
                case JTokenType.Array: return ((JArray)t).Count == 0;
                case JTokenType.Object: return !((JObject)t).HasValues;
            }
            return false;
        }
        static string Show(JToken t)
        {
            if (t == null) return "null";
            var s = t.ToString(Newtonsoft.Json.Formatting.None);
            return s.Length > 300 ? s.Substring(0, 300) + "…" : s;
        }

        // ---------- 내보내기와 같은 장면 도우미 ----------
        static readonly string[] RAR = { "normal", "magic", "rare", "unique" };
        /// <summary>슬롯별로 장비를 하나씩 만든다 (등급은 rarities 순환)</summary>
        public static Equipment MakeEquipment(Rng r, double depth, int i)
        {
            var eq = Save.EmptyEquipment();
            for (int k = 0; k < Slots.SLOTS.Length; k++)
            {
                var s = Slots.SLOTS[k];
                if (r.Chance(0.15)) continue;
                var b = r.Pick(GameData.BASES.Where(x => x.Slot == Slots.BaseSlotOf(s)).ToList());
                var rarity = RAR[(i + k) % 4];
                eq[s] = Items.GenerateItem(r, new GenOptions { Rarity = rarity == "unique" ? "magic" : rarity, BaseId = b.Id, Depth = depth });
            }
            return eq;
        }
        /// <summary>고대 주문 완성 아이템: 그 부위 첫 베이스에 홈을 뚫고 순서대로 박는다</summary>
        public static EquipItem MakeRunewordItem(string rwId, Rng r, string quality = "normal")
        {
            var rw = GameData.GetRuneword(rwId);
            var b = GameData.BASES.First(x => x.Slot == rw.Slot);
            var it = Items.CreateItem(b.Id, "normal", rw.Sockets);
            it.Quality = quality;
            foreach (var rn in rw.Runes) Runewords.SocketRune(it, rn, r);
            return it;
        }
        public static Profile RichProfile(int seed)
        {
            Reseed(seed);
            var r = new Rng(seed);
            var p = Save.DefaultProfile();
            p.Gold = 200000; p.Crystals = 60; p.Stats.MaxDepth = 1 + (seed % 4);
            foreach (var rn in GameData.RUNES) p.RuneStorage[rn.Id] = 1 + r.Int(0, 3);
            for (int k = 0; k < 14; k++) p.Stash.Add(Items.GenerateItem(r, new GenOptions { Depth = 1 + (k % 4), Rarity = RAR[k % 4] }));
            p.Stash.Add(MakeRunewordItem(GameData.RUNEWORDS[seed % GameData.RUNEWORDS.Count].Id, r));
            p.Loadout["weapon"] = Items.GenerateItem(r, new GenOptions { Rarity = "magic", BaseId = GameData.BASES.First(b => b.Slot == "weapon").Id });
            return p;
        }
    }
}
