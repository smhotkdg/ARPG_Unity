// u0.13.0 성능 재기 — 콘솔 `perf <초>`. N초 동안 프레임 시간·메인 스레드 시간·프레임당 GC 할당을 모아 요약한다.
// 에디터에서는 에디터 자체(인스펙터·MCP 등)의 할당도 섞이므로, 정확한 값은 개발 빌드에서 잰다.
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace Game.Runtime
{
    public class PerfMeter
    {
        ProfilerRecorder gc, main;
        readonly List<double> frameMs = new List<double>(), mainMs = new List<double>(), alloc = new List<double>();
        double left; Action<string> done;
        public bool Running => left > 0;
        public string Last { get; private set; }

        public void Start(double sec, Action<string> onDone)
        {
            Stop();
            frameMs.Clear(); mainMs.Clear(); alloc.Clear();
            gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            left = Math.Max(0.5, sec); done = onDone;
        }

        /// <summary>매 프레임</summary>
        public void Tick()
        {
            if (!Running) return;
            frameMs.Add(Time.unscaledDeltaTime * 1000);
            if (main.Valid) mainMs.Add(main.LastValue / 1e6);
            if (gc.Valid) alloc.Add(gc.LastValue);
            left -= Time.unscaledDeltaTime;
            if (left <= 0) Finish();
        }

        void Finish()
        {
            frameMs.RemoveAt(0); if (mainMs.Count > 0) mainMs.RemoveAt(0); if (alloc.Count > 0) alloc.RemoveAt(0);   // 시작 프레임은 뺀다
            string P(List<double> xs, double q) { if (xs.Count == 0) return "-"; var s = xs.OrderBy(x => x).ToList(); return s[Math.Min(s.Count - 1, (int)(s.Count * q))].ToString("0.0"); }
            var zero = alloc.Count == 0 ? 0 : alloc.Count(x => x == 0) * 100.0 / alloc.Count;
            Last = $"{frameMs.Count}프레임 · 프레임 평균 {frameMs.Average():0.0}ms (95% {P(frameMs, 0.95)}, 최대 {frameMs.Max():0.0})"
                 + (mainMs.Count > 0 ? $" · 메인 스레드 평균 {mainMs.Average():0.0}ms" : "")
                 + (alloc.Count > 0 ? $" · GC 할당/프레임 평균 {alloc.Average():0}B (중앙 {P(alloc, 0.5)}, 최대 {alloc.Max():0}B, 0B 프레임 {zero:0}%)" : "");
            Debug.Log("[Perf] " + Last);
            Stop();
            done?.Invoke(Last);
        }

        public void Stop()
        {
            left = 0;
            if (gc.Valid) gc.Dispose();
            if (main.Valid) main.Dispose();
        }
    }
}
