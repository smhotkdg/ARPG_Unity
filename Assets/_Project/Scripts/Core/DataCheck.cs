// u0.12.0 데이터 검사: 필수 키 없음 · 타입 틀림 · 없는 ID 참조 · 같은 ID 두 번을 "파일 · 경로 · 값 — 이유" 한 줄씩 돌려준다.
// 게임은 멈추지 않는다 (불러올 때·다시 읽을 때 콘솔에 경고). 같은 검사를 EditMode 테스트가 돌린다.
// 규칙을 더하려면 TABLES(배열 표의 필수 키와 타입)와 REFS(다른 표의 id를 가리키는 곳)에 한 줄을 넣는다.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public static class DataCheck
    {
        /// <summary>파일, 배열 경로, "키:타입 …" (s 글자 · n 숫자 · a 배열 · o 객체 · b 참거짓 · * 아무거나). id가 있으면 겹침도 본다</summary>
        public static (string file, string path, string keys)[] TABLES =
        {
            ("monsters", "monsters", "id:s name:s hp:n damage:a speed:n attackRange:n attackCooldown:n behavior:s aggroRange:n xp:n drop:s radius:n"),
            ("monsters", "elitePrefixes", "id:s name:s effects:*"),
            ("items", "bases", "id:s name:s slot:s icon:s w:n h:n maxSockets:n stats:a"),
            ("items", "qualities", "id:s name:s chance:n statMul:n socketBonus:n rwFloor:*"),
            ("affixes", "affixes", "id:s type:s name:s stat:s min:n max:n slots:a"),
            ("skills", "skills", "id:s name:s kind:s tag:* icon:s params:o description:s color:* family:*"),
            ("skillCards", "cards", "id:s skill:s kind:s name:s text:s"),
            ("runes", "runes", "id:s name:s tier:s order:n"),
            ("runewords", "runewords", "id:s name:s sockets:n runes:a effects:*"),
            ("uniques", "uniques", "id:s name:s base:s effects:*"),
            ("reactions", "reactions", "id:s name:s"),
            ("resonance", "resonances", "id:s name:s runewords:a"),
            ("breakables", "types", "id:s name:s hits:n weight:n color:s"),
            ("depths", "depths", "depth:n rarity:o maxSockets:n biome:o"),
        };
        /// <summary>참조: 파일, 값을 고르는 JSONPath(배열은 [*]), 대상 파일, 대상 id 목록 경로 ("keys:" = 객체의 키)</summary>
        public static (string file, string path, string toFile, string toPath)[] REFS =
        {
            ("skillCards", "cards[*].skill", "skills", "skills"),
            ("uniques", "uniques[*].base", "items", "bases"),
            ("runewords", "runewords[*].runes[*]", "runes", "runes"),
            ("resonance", "resonances[*].runewords[*]", "runewords", "runewords"),
            ("items", "bases[*].weaponType", "items", "keys:weaponTypes"),
            ("monsters", "monsters[*].drop", "droptables", "keys:categories"),
            ("monsters", "keys:spawns.*.weights", "monsters", "monsters"),
            ("droptables", "keys:runeWeights", "runes", "runes"),
        };

        static string TypeOf(JToken t)
        {
            switch (t.Type)
            {
                case JTokenType.String: return "s";
                case JTokenType.Integer: case JTokenType.Float: return "n";
                case JTokenType.Array: return "a";
                case JTokenType.Object: return "o";
                case JTokenType.Boolean: return "b";
                case JTokenType.Null: return "null";
                default: return t.Type.ToString();
            }
        }
        static Dictionary<string, string> TN = new Dictionary<string, string> { ["s"] = "글자", ["n"] = "숫자", ["a"] = "배열", ["o"] = "객체", ["b"] = "참거짓", ["null"] = "null" };
        static string Name(string t) => TN.TryGetValue(t, out var n) ? n : t;
        static string Short(JToken v) { var s = v == null ? "(없음)" : v.ToString(Newtonsoft.Json.Formatting.None); return s.Length > 40 ? s.Substring(0, 40) + "…" : s; }

        /// <summary>file → JSON (없거나 못 읽으면 문제로 적는다)</summary>
        static JObject Load(string file, Func<string, string> reader, List<string> issues, Dictionary<string, JObject> cache)
        {
            if (cache.TryGetValue(file, out var j)) return j;
            try { j = JObject.Parse(reader(file)); }
            catch (Exception e) { issues.Add($"{file}.json · (파일) · — 읽을 수 없음: {e.Message.Split('\n')[0]}"); j = null; }
            cache[file] = j; return j;
        }

        static IEnumerable<string> Ids(JObject root, string path)
        {
            if (root == null) return Enumerable.Empty<string>();
            if (path.StartsWith("keys:")) return (root.SelectToken(path.Substring(5)) as JObject)?.Properties().Select(p => p.Name) ?? Enumerable.Empty<string>();
            return (root.SelectToken(path) as JArray)?.OfType<JObject>().Select(o => (string)o["id"]).Where(x => x != null) ?? Enumerable.Empty<string>();
        }

        /// <summary>문제 목록 (비었으면 통과). reader 기본 = Db.Reader</summary>
        public static List<string> Run(Func<string, string> reader = null)
        {
            reader = reader ?? Db.Reader;
            var issues = new List<string>(); var cache = new Dictionary<string, JObject>();
            foreach (var (file, path, keys) in TABLES)
            {
                var root = Load(file, reader, issues, cache); if (root == null) continue;
                if (!(root.SelectToken(path) is JArray arr)) { issues.Add($"{file}.json · {path} · {Short(root.SelectToken(path))} — 배열이어야 합니다"); continue; }
                var spec = keys.Split(' ').Select(k => k.Split(':')).ToArray();
                var seen = new HashSet<string>();
                for (int i = 0; i < arr.Count; i++)
                {
                    var where = $"{path}[{i}]";
                    if (!(arr[i] is JObject o)) { issues.Add($"{file}.json · {where} · {Short(arr[i])} — 객체여야 합니다"); continue; }
                    var id = o["id"]?.Type == JTokenType.String ? (string)o["id"] : null;
                    if (id != null) { where = $"{path}[{i}] ({id})"; if (!seen.Add(id)) issues.Add($"{file}.json · {where}.id · \"{id}\" — 같은 id가 두 번 있습니다"); }
                    foreach (var s in spec)
                    {
                        var v = o[s[0]];
                        if (v == null) { issues.Add($"{file}.json · {where}.{s[0]} · (없음) — 필수 키가 없습니다"); continue; }
                        var t = TypeOf(v);
                        if (s[1] != "*" && t != s[1]) issues.Add($"{file}.json · {where}.{s[0]} · {Short(v)} — {Name(s[1])}여야 합니다 (지금 {Name(t)})");
                    }
                }
            }
            foreach (var (file, path, toFile, toPath) in REFS)
            {
                var root = Load(file, reader, issues, cache); var to = Load(toFile, reader, issues, cache);
                if (root == null || to == null) continue;
                var ids = new HashSet<string>(Ids(to, toPath));
                IEnumerable<(string where, string v)> vals;
                if (path.StartsWith("keys:")) vals = root.SelectTokens(path.Substring(5)).OfType<JObject>().SelectMany(o => o.Properties().Select(p => (p.Path, p.Name)));
                else vals = root.SelectTokens(path).Where(t => t.Type == JTokenType.String).Select(t => (t.Path, (string)t));
                foreach (var (where, v) in vals)
                    if (!ids.Contains(v)) issues.Add($"{file}.json · {where} · \"{v}\" — {toFile}.json {toPath.Replace("keys:", "")}에 없는 id입니다");
            }
            return issues;
        }
    }
}
