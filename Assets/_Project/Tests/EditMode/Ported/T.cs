// 이식 테스트 도우미: vitest의 toEqual · toMatchObject · toBeCloseTo 와 같은 판정
using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    public static class T
    {
        /// <summary>테스트마다 같은 출발점: uid 1부터, 유물 훅 켬, 시계는 실제 시각</summary>
        public static void Reset()
        {
            Items.ResetUid();
            // 유물 연결은 u0.9.0부터 항상 켜짐 (Items.SetRelicHooks 삭제)
            JsClock.Now = () => (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        }

        static string root;
        public static string ProjectDir
        {
            get
            {
                if (root != null) return root;
                var d = new DirectoryInfo(Directory.GetCurrentDirectory());
                while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "_Project"))) d = d.Parent;
                return root = d?.FullName ?? throw new DirectoryNotFoundException("Assets/_Project");
            }
        }

        /// <summary>vitest toBeCloseTo(x, digits=2): |차| &lt; 10^-digits / 2</summary>
        public static void Close(double expected, double actual, int digits = 2, string msg = null)
        {
            var tol = Math.Pow(10, -digits) / 2;
            Assert.IsTrue(Math.Abs(expected - actual) < tol, $"{msg} expected ≈{expected} but was {actual}");
        }

        static JToken Tok(object o) => o is JToken t ? t : o == null ? JValue.CreateNull() : o.GetType().Name.Contains("AnonymousType") || o is Array ? JToken.FromObject(o) : Json.From(o);

        /// <summary>vitest toEqual: 키 집합·값이 같다 (undefined 키는 없는 것으로 — C# null 필드는 직렬화에서 빠진다)</summary>
        public static void Eq(object expected, object actual, string msg = null)
        {
            var d = Cmp(Tok(expected), Tok(actual), "$", false);
            Assert.IsNull(d, (msg != null ? msg + ": " : "") + d);
        }
        /// <summary>vitest toMatchObject: 기대값의 키만 본다</summary>
        public static void Match(object expected, object actual, string msg = null)
        {
            var d = Cmp(Tok(expected), Tok(actual), "$", true);
            Assert.IsNull(d, (msg != null ? msg + ": " : "") + d);
        }
        static bool IsNull(JToken t) => t == null || t.Type == JTokenType.Null || (t is JValue v && v.Value == null);
        static string Cmp(JToken e, JToken a, string path, bool subset)
        {
            if (IsNull(e) || IsNull(a)) return IsNull(e) && IsNull(a) ? null : $"{path}: expected {e} but was {a}";
            bool en = e.Type == JTokenType.Integer || e.Type == JTokenType.Float, an = a.Type == JTokenType.Integer || a.Type == JTokenType.Float;
            if (en && an) return (double)e == (double)a ? null : $"{path}: expected {e} but was {a}";
            if (e.Type != a.Type) return $"{path}: expected {e} but was {a}";
            if (e is JArray ea)
            {
                var aa = (JArray)a;
                if (ea.Count != aa.Count) return $"{path}: length {ea.Count} != {aa.Count} ({a.ToString(Newtonsoft.Json.Formatting.None)})";
                for (int i = 0; i < ea.Count; i++) { var d = Cmp(ea[i], aa[i], $"{path}[{i}]", subset); if (d != null) return d; }
                return null;
            }
            if (e is JObject eo)
            {
                var ao = (JObject)a;
                var keys = subset ? eo.Properties().Select(p => p.Name) : eo.Properties().Select(p => p.Name).Concat(ao.Properties().Select(p => p.Name)).Distinct();
                foreach (var k in keys) { var d = Cmp(eo[k], ao[k], $"{path}.{k}", subset); if (d != null) return d; }
                return null;
            }
            return JToken.DeepEquals(e, a) ? null : $"{path}: expected {e} but was {a}";
        }
    }
}
