// rng.ts — 시드 가능한 RNG (mulberry32). JS와 비트 단위로 같은 수열.
// u0.9.0 (U4b 수정 1): JS 원본은 상태 s를 >>>0 하지 않고 double로 계속 더한다(s += 0x6d2b79f5).
//       2^53을 넘으면(시드에서 약 490만 번 호출 뒤) 덧셈이 반올림돼 수열이 망가진다(같은 값 반복·주기 단축).
//       Unity는 상태를 매번 32비트로 자른다(원래 mulberry32). imul·>>> 는 어차피 하위 32비트만 쓰므로
//       2^53 전까지는 웹과 비트 단위로 같은 수열이고, 그 뒤로만 달라진다(웹 쪽이 틀린 값).
using System;
using System.Collections.Generic;

namespace Game.Core
{
    public class Rng
    {
        double s;
        public Rng() : this(JsClock.Now()) { }
        public Rng(double seed) { s = JsMath.ToUint32(seed); }
        /// <summary>같은 상태에서 다시 시작</summary>
        public void Reseed(double seed) { s = JsMath.ToUint32(seed); }
        /// <summary>현재 내부 상태 (디버그·테스트용)</summary>
        public double State => s;

        public double Next()
        {
            s = JsMath.ToUint32(s + 1831565813.0);   // 0x6d2b79f5, 32비트로 자름 (U4b)
            int t = JsMath.ToInt32(s);
            t = JsMath.Imul(t ^ (int)((uint)t >> 15), t | 1);
            double sum = (double)t + JsMath.Imul(t ^ (int)((uint)t >> 7), t | 61);
            t ^= JsMath.ToInt32(sum);
            return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
        }
        public double Range(double min, double max) => min + Next() * (max - min);
        /// <summary>Math.floor(range(min, max + 1)) — 정수 결과</summary>
        public double Int(double min, double max) => Math.Floor(Range(min, max + 1));
        public int IntI(double min, double max) => (int)Int(min, max);
        public bool Chance(double p) => Next() < p;
        /// <summary>arr[Math.floor(next() * arr.length)] — 빈 배열이면 default (JS undefined)</summary>
        public T Pick<T>(IList<T> arr)
        {
            var i = (int)Math.Floor(Next() * arr.Count);
            return i < arr.Count ? arr[i] : default;
        }
        /// <summary>가중치 선택. entries 순서(JS 객체면 JsDict 순서)대로 뺀다</summary>
        public string Weighted(IEnumerable<KeyValuePair<string, double>> weights)
        {
            var entries = new List<KeyValuePair<string, double>>(weights);
            double total = 0;
            foreach (var e in entries) total += e.Value;
            var r = Next() * total;
            foreach (var e in entries) { if ((r -= e.Value) < 0) return e.Key; }
            return entries.Count > 0 ? entries[entries.Count - 1].Key : null;
        }
        public string Weighted(IEnumerable<(string key, double w)> weights)
        {
            var l = new List<KeyValuePair<string, double>>();
            foreach (var (k, w) in weights) l.Add(new KeyValuePair<string, double>(k, w));
            return Weighted(l);
        }
        /// <summary>제자리 섞기 (Fisher–Yates, JS와 같은 순서로 next 소비)</summary>
        public List<T> Shuffle<T>(List<T> arr)
        {
            for (int i = arr.Count - 1; i > 0; i--)
            {
                int j = (int)Math.Floor(Next() * (i + 1));
                (arr[i], arr[j]) = (arr[j], arr[i]);
            }
            return arr;
        }
    }

    /// <summary>rng.ts의 전역 rng (Date.now 시드). 테스트는 Reseed로 고정</summary>
    public static class GlobalRng
    {
        public static Rng Instance = new Rng();
        /// <summary>u0.17.1 플레이 시작 = 새 전역 rng (Domain Reload와 같게)</summary>
        [ResetOnPlay] static void ResetOnPlay() => Instance = new Rng();
    }
}
