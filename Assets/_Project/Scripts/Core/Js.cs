// JS 동작을 그대로 재현하는 헬퍼. TS core를 C#으로 옮길 때 JS와 규칙이 다른 곳은 반드시 여기를 쓴다.
//  - Math.round(.5는 +∞쪽), Math.hypot(V8 알고리즘), Math.imul, Math.sign
//  - 객체 키 순서(JsDict), 안정 정렬(JsSort), 숫자 → 문자열(JsFmt), Date.now(JsClock)
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace Game.Core
{
    public static class JsMath
    {
        /// <summary>JS Math.round: x.5는 +∞ 쪽 (C# Math.Round와 다름)</summary>
        public static double Round(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) return x;
            var f = Math.Floor(x);
            var r = x - f >= 0.5 ? f + 1 : f;
            if (r == 0 && (x < 0 || (x == 0 && double.IsNegative(x)))) return -0.0;
            return r;
        }
        public static int RoundI(double x) => (int)Round(x);

        /// <summary>V8 Math.hypot (최댓값으로 나누고 Kahan 합산) — sqrt(a²+b²)와 마지막 자리가 다를 수 있다</summary>
        public static double Hypot(double a, double b)
        {
            a = Math.Abs(a); b = Math.Abs(b);
            if (double.IsInfinity(a) || double.IsInfinity(b)) return double.PositiveInfinity;
            if (double.IsNaN(a) || double.IsNaN(b)) return double.NaN;
            var max = Math.Max(a, b);
            if (max == 0) return 0;
            double sum = 0, comp = 0;
            var n = a / max; var summand = n * n - comp; var pre = sum + summand; comp = (pre - sum) - summand; sum = pre;
            n = b / max; summand = n * n - comp; pre = sum + summand; sum = pre;
            return Math.Sqrt(sum) * max;
        }

        /// <summary>JS Math.sign (0·NaN은 그대로)</summary>
        public static double Sign(double x) => double.IsNaN(x) ? double.NaN : x > 0 ? 1 : x < 0 ? -1 : x;

        public static int Imul(int a, int b) => unchecked(a * b);

        /// <summary>JS ToInt32</summary>
        public static int ToInt32(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) return 0;
            var t = Math.Truncate(x);
            var m = t % 4294967296.0;
            if (m < 0) m += 4294967296.0;
            return unchecked((int)(uint)m);
        }
        /// <summary>JS ToUint32 (x &gt;&gt;&gt; 0)</summary>
        public static uint ToUint32(double x) => unchecked((uint)ToInt32(x));

        /// <summary>JS (x / y) | 0</summary>
        public static int IntDiv(int x, int y) => ToInt32((double)x / y);

        public static double Max(IEnumerable<double> xs) { var m = double.NegativeInfinity; foreach (var x in xs) { if (double.IsNaN(x)) return double.NaN; if (x > m) m = x; } return m; }
        public static double Min(IEnumerable<double> xs) { var m = double.PositiveInfinity; foreach (var x in xs) { if (double.IsNaN(x)) return double.NaN; if (x < m) m = x; } return m; }

        /// <summary>JS Number.isInteger</summary>
        public static bool IsInteger(double x) => !double.IsNaN(x) && !double.IsInfinity(x) && Math.Floor(x) == x;
    }

    /// <summary>
    /// JS 객체의 키 순서를 따르는 사전: 배열 인덱스처럼 생긴 키("0","12"…)는 숫자 오름차순으로 먼저,
    /// 나머지는 넣은 순서. 지우면 순서에서 빠지고 다시 넣으면 맨 뒤.
    /// (C# Dictionary는 지운 자리를 재사용해 순서가 달라진다 → Object.entries 순서로 RNG를 소비하는 곳에 쓰면 안 됨)
    /// </summary>
    public class JsDict<V> : IDictionary<string, V>, IReadOnlyDictionary<string, V>
    {
        readonly Dictionary<string, V> map = new Dictionary<string, V>();
        readonly List<string> order = new List<string>();

        public JsDict() { }
        public JsDict(IEnumerable<KeyValuePair<string, V>> src) { foreach (var kv in src) this[kv.Key] = kv.Value; }

        public static bool IsArrayIndex(string k)
        {
            if (string.IsNullOrEmpty(k) || k.Length > 10) return false;
            if (k.Length > 1 && k[0] == '0') return false;
            foreach (var c in k) if (c < '0' || c > '9') return false;
            return ulong.Parse(k, CultureInfo.InvariantCulture) < 4294967295UL;
        }

        /// <summary>JS 순서의 키 목록</summary>
        public List<string> KeysInOrder()
        {
            var ints = new List<string>(); var rest = new List<string>();
            foreach (var k in order) (IsArrayIndex(k) ? ints : rest).Add(k);
            if (ints.Count > 1) ints.Sort((a, b) => ulong.Parse(a, CultureInfo.InvariantCulture).CompareTo(ulong.Parse(b, CultureInfo.InvariantCulture)));
            ints.AddRange(rest);
            return ints;
        }

        public V this[string key]
        {
            get => map[key];
            set { if (!map.ContainsKey(key)) order.Add(key); map[key] = value; }
        }
        /// <summary>JS obj[k] ?? def</summary>
        public V Get(string key, V def = default) => key != null && map.TryGetValue(key, out var v) ? v : def;
        public ICollection<string> Keys => KeysInOrder();
        public ICollection<V> Values { get { var l = new List<V>(); foreach (var k in KeysInOrder()) l.Add(map[k]); return l; } }
        IEnumerable<string> IReadOnlyDictionary<string, V>.Keys => Keys;
        IEnumerable<V> IReadOnlyDictionary<string, V>.Values => Values;
        public int Count => map.Count;
        public bool IsReadOnly => false;
        public void Add(string key, V value) { if (map.ContainsKey(key)) throw new ArgumentException(key); this[key] = value; }
        public void Add(KeyValuePair<string, V> item) => Add(item.Key, item.Value);
        public void Clear() { map.Clear(); order.Clear(); }
        public bool Contains(KeyValuePair<string, V> item) => map.TryGetValue(item.Key, out var v) && EqualityComparer<V>.Default.Equals(v, item.Value);
        public bool ContainsKey(string key) => key != null && map.ContainsKey(key);
        public void CopyTo(KeyValuePair<string, V>[] array, int i) { foreach (var kv in this) array[i++] = kv; }
        public bool Remove(string key) { if (!map.Remove(key)) return false; order.Remove(key); return true; }
        public bool Remove(KeyValuePair<string, V> item) => Contains(item) && Remove(item.Key);
        public bool TryGetValue(string key, out V value) { if (key == null) { value = default; return false; } return map.TryGetValue(key, out value); }
        public IEnumerator<KeyValuePair<string, V>> GetEnumerator() { foreach (var k in KeysInOrder()) yield return new KeyValuePair<string, V>(k, map[k]); }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public JsDict<V> Clone() => new JsDict<V>(this);
    }

    public static class JsSort
    {
        /// <summary>JS Array.prototype.sort와 같은 결과의 안정 정렬 (비교 함수 결과의 부호만 본다, NaN = 0)</summary>
        public static List<T> Sort<T>(List<T> list, Func<T, T, double> cmp)
        {
            if (list.Count < 2) return list;
            var a = list.ToArray();
            var tmp = new T[a.Length];
            MergeSort(a, tmp, 0, a.Length, cmp);
            for (int i = 0; i < a.Length; i++) list[i] = a[i];
            return list;
        }
        static void MergeSort<T>(T[] a, T[] tmp, int lo, int hi, Func<T, T, double> cmp)
        {
            if (hi - lo < 2) return;
            int mid = (lo + hi) >> 1;
            MergeSort(a, tmp, lo, mid, cmp); MergeSort(a, tmp, mid, hi, cmp);
            int i = lo, j = mid, k = lo;
            while (i < mid && j < hi) { var c = cmp(a[j], a[i]); tmp[k++] = c < 0 ? a[j++] : a[i++]; }
            while (i < mid) tmp[k++] = a[i++];
            while (j < hi) tmp[k++] = a[j++];
            Array.Copy(tmp, lo, a, lo, hi - lo);
        }
        /// <summary>새 리스트로 정렬 ([...arr].sort)</summary>
        public static List<T> Sorted<T>(IEnumerable<T> src, Func<T, T, double> cmp) => Sort(new List<T>(src), cmp);
    }

    public static class JsFmt
    {
        /// <summary>JS String(number)</summary>
        public static string Num(double v)
        {
            if (double.IsNaN(v)) return "NaN";
            if (double.IsPositiveInfinity(v)) return "Infinity";
            if (double.IsNegativeInfinity(v)) return "-Infinity";
            if (v == 0) return "0";
            if (JsMath.IsInteger(v) && Math.Abs(v) < 1e21) return ((decimal)v).ToString(CultureInfo.InvariantCulture);
            var r = v.ToString("R", CultureInfo.InvariantCulture);
            if (r.Contains("E"))
            {
                // C# "1E-07" → JS "1e-7"
                var parts = r.Split('E');
                var exp = int.Parse(parts[1], CultureInfo.InvariantCulture);
                var mant = parts[0];
                if (exp >= -6 && exp < 21) return ((decimal)v).ToString(CultureInfo.InvariantCulture);
                return mant + "e" + (exp >= 0 ? "+" : "-") + Math.Abs(exp).ToString(CultureInfo.InvariantCulture);
            }
            return r;
        }
        /// <summary>JS n.toFixed(d) (일반적인 크기의 수)</summary>
        public static string Fixed(double v, int d)
        {
            // JS toFixed는 정확한 십진 값 기준 반올림(.5는 위로) — decimal로 근사
            var m = (decimal)v;
            var r = Math.Round(m, d, MidpointRounding.AwayFromZero);
            return r.ToString("F" + d, CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Date.now() 대체 (테스트에서 고정)</summary>
    public static class JsClock
    {
        [KeepOnPlay("시계 함수 — 테스트만 바꾼다")] public static Func<double> Now = () => (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
    }

    /// <summary>JS 배열 편의 함수</summary>
    public static class JsList
    {
        /// <summary>arr.splice(i, n) — 지운 원소 반환</summary>
        public static List<T> Splice<T>(List<T> l, int i, int n, params T[] insert)
        {
            if (i < 0) i = Math.Max(0, l.Count + i);
            if (i > l.Count) i = l.Count;
            n = Math.Max(0, Math.Min(n, l.Count - i));
            var removed = l.GetRange(i, n);
            l.RemoveRange(i, n);
            l.InsertRange(i, insert);
            return removed;
        }
        /// <summary>arr.slice(a, b)</summary>
        public static List<T> Slice<T>(IList<T> l, int a, int? b = null)
        {
            int len = l.Count;
            int s = a < 0 ? Math.Max(0, len + a) : Math.Min(a, len);
            int e = b == null ? len : b < 0 ? Math.Max(0, len + b.Value) : Math.Min(b.Value, len);
            var o = new List<T>();
            for (int i = s; i < e; i++) o.Add(l[i]);
            return o;
        }
        /// <summary>arr[i] (범위 밖이면 기본값 = undefined)</summary>
        public static T At<T>(IList<T> l, int i, T def = default) => i >= 0 && i < l.Count ? l[i] : def;
        public static T At<T>(IList<T> l, double i, T def = default) => JsMath.IsInteger(i) ? At(l, (int)i, def) : def;
    }
}
