// u0.19.1 큰 이펙트 예산: 화면에 큰 이펙트(고리·폭발·낙뢰·장판·시트 큰 칸)를 최대 Max개까지.
// 넘으면 가장 오래된 것부터 FadeSec초 동안 사라진다. 값은 fx.json ink.bigFx (InkRules.BigMax·BigFade).
// 엔진 객체를 직접 다루지 않는 일반 클래스라 EditMode에서 그대로 시험한다.
using System;
using System.Collections.Generic;

namespace Game.Runtime
{
    public sealed class BigFxBudget<T> where T : class
    {
        readonly List<T> live = new List<T>(32);
        readonly List<T> dyingKey = new List<T>(16);
        readonly List<double> dyingAt = new List<double>(16);
        public int Max = 12;
        public double FadeSec = 0.15;
        /// <summary>예산을 넘겨 일찍 사라지게 한 수 (누적, 디버그·테스트)</summary>
        public int Trimmed;
        public int Live => live.Count;
        public int Dying => dyingKey.Count;
        double now;

        public void Tick(double dt) => now += dt;

        /// <summary>큰 이펙트 하나 등록. 넘친 만큼 가장 오래된 것을 사라지는 중으로 옮긴다</summary>
        public void Add(T item)
        {
            if (item == null) return;
            live.Add(item);
            while (live.Count > Max) { var old = live[0]; live.RemoveAt(0); dyingKey.Add(old); dyingAt.Add(now); Trimmed++; }
        }

        /// <summary>이펙트가 끝나 풀로 돌아갈 때 (다시 쓰이는 오브젝트가 예산에 남지 않게)</summary>
        public void Gone(T item)
        {
            var i = live.IndexOf(item); if (i >= 0) live.RemoveAt(i);
            var j = dyingKey.IndexOf(item); if (j >= 0) { dyingKey.RemoveAt(j); dyingAt.RemoveAt(j); }
        }

        /// <summary>사라지는 중이면 남은 불투명도(0..1)를 k에 넣고 true. k = 0이면 지워야 한다</summary>
        public bool Fading(T item, out float k)
        {
            k = 1;
            if (dyingKey.Count == 0) return false;
            var j = dyingKey.IndexOf(item); if (j < 0) return false;
            k = (float)Math.Max(0, 1 - (now - dyingAt[j]) / Math.Max(0.001, FadeSec));
            return true;
        }

        public void Clear() { live.Clear(); dyingKey.Clear(); dyingAt.Clear(); }
    }
}
