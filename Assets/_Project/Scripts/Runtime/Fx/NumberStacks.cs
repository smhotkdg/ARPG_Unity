// u0.19.1 피해 숫자 쌓기: 대상마다 떠 있는 숫자를 최대 Max줄까지 위로 쌓는다.
// 새 숫자가 맨 아래, 이전 숫자는 한 줄씩 위로 밀리고, 넘친 가장 오래된 줄은 Killed로 표시해 빨리 사라지게 한다.
// 합치기(0.25초 안 같은 대상)는 Sim DamageMerger가 하고, 이것은 화면 배치만 맡는다.
using System.Collections.Generic;

namespace Game.Runtime
{
    public sealed class NumberStacks<T> where T : class
    {
        public sealed class Line { public T Item; public double Lift, LiftTo, KilledAt = -1; public int Target; }
        readonly Dictionary<int, List<Line>> byTarget = new Dictionary<int, List<Line>>();
        public int Max = 3;
        public double LineH = 15;

        /// <summary>새 숫자 줄. 넘친 줄은 killedAt = now (화면은 0.15초에 지운다)</summary>
        public Line Push(int target, T item, double now)
        {
            if (!byTarget.TryGetValue(target, out var list)) byTarget[target] = list = new List<Line>(4);
            foreach (var o in list) o.LiftTo += LineH;
            var line = new Line { Item = item, Target = target }; list.Add(line);
            while (list.Count > Max) { var old = list[0]; list.RemoveAt(0); old.KilledAt = now; }
            return line;
        }
        /// <summary>숫자가 다 사라졌을 때</summary>
        public void Remove(Line line)
        {
            if (line == null || !byTarget.TryGetValue(line.Target, out var list)) return;
            list.Remove(line); if (list.Count == 0) byTarget.Remove(line.Target);
        }
        /// <summary>대상 위에 지금 쌓여 있는 줄 수 (사라지는 중인 줄 제외)</summary>
        public int Count(int target) => byTarget.TryGetValue(target, out var l) ? l.Count : 0;
        public void Clear() => byTarget.Clear();
    }
}
