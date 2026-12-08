// u0.13.0 성능 재기 — Profiler에 모인 마지막 프레임들에서 게임 쪽(PlayerLoop)만 GC 할당·시간을 구간(Game.*)별로 요약한다.
// 에디터 자체 할당(EditorLoop)은 빼므로 콘솔 `perf`(프레임 전체)보다 게임 코드 값에 가깝다.
// 쓰는 법: 플레이 → Profiler 창을 열거나 Tools/Perf/Start Recording → 몇 초 → Tools/Perf/Game GC by Section (Console에 표)
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace Game.EditorTools
{
    public static class PerfTools
    {
        [MenuItem("Tools/Perf/Start Recording")]
        public static void Start()
        {
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.profileEditor = false;
            UnityEngine.Profiling.Profiler.enabled = true;
            ProfilerDriver.enabled = true;
            Debug.Log("[Perf] 기록 시작 — 몇 초 뒤 Tools/Perf/Game GC by Section");
        }

        [MenuItem("Tools/Perf/Game GC by Section")]
        public static void Report() => Debug.Log(Summary(120));

        /// <summary>마지막 frames 프레임 평균: PlayerLoop 전체 + Game.* 구간별 GC 바이트·ms</summary>
        public static string Summary(int frames)
        {
            int last = ProfilerDriver.lastFrameIndex, first = Mathf.Max(ProfilerDriver.firstFrameIndex, last - frames + 1);
            if (last < 0) return "[Perf] 기록된 프레임이 없다 (Tools/Perf/Start Recording)";
            var gc = new Dictionary<string, double>(); var ms = new Dictionary<string, double>();
            double loopGc = 0, loopMs = 0; int n = 0;
            const int GC = HierarchyFrameDataView.columnGcMemory, TT = HierarchyFrameDataView.columnTotalTime;
            var kids = new List<int>(); var stack = new Stack<int>();
            for (int f = first; f <= last; f++)
                using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, GC, false))
                {
                    if (!v.valid) continue; n++;
                    stack.Clear(); stack.Push(v.GetRootItemID());
                    while (stack.Count > 0)
                    {
                        var id = stack.Pop(); kids.Clear(); v.GetItemChildren(id, kids);
                        foreach (var k in kids) stack.Push(k);
                        if (id == v.GetRootItemID()) continue;
                        var nm = v.GetItemName(id);
                        if (nm == "PlayerLoop") { loopGc += v.GetItemColumnDataAsDouble(id, GC); loopMs += v.GetItemColumnDataAsDouble(id, TT); }
                        else if (nm.StartsWith("Game.") && !nm.Contains(".dll"))
                        {
                            gc.TryGetValue(nm, out var a); gc[nm] = a + v.GetItemColumnDataAsDouble(id, GC);
                            ms.TryGetValue(nm, out var b); ms[nm] = b + v.GetItemColumnDataAsDouble(id, TT);
                        }
                    }
                }
            if (n == 0) return "[Perf] 읽을 수 있는 프레임이 없다";
            var sb = new StringBuilder($"[Perf] {n}프레임 평균 · PlayerLoop GC {loopGc / n:0} B/프레임 · {loopMs / n:0.00} ms\n");
            foreach (var kv in gc.OrderByDescending(x => x.Value)) sb.Append($"  {kv.Key,-16} {kv.Value / n,8:0} B  {ms[kv.Key] / n:0.00} ms\n");
            return sb.ToString();
        }
    }
}
