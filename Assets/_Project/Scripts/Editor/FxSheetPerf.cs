// u0.18.1 이펙트 시트 그리기 성능 (플레이 중): Tools/Perf/Fx Sheet Stress
//   같은 부하(회오리 6 + 구름 3 + 떼 4 + 웅덩이 12 상한 유지 · 0.2초마다 체인 번개 4 + 사슬 3 + 낙뢰 2)를
//   A = 코드 그림(u0.18.0 그리기, FxSheets.Low) / B = 이펙트 시트 로 각각 300프레임씩 재서 비교한다.
//   재는 것: 프레임 시간(메인 스레드) · Game.Fx + Game.MapHazards 마커 시간 · 프레임당 GC 할당(GC Allocated In Frame).
//   결과 → docs/reports/perf/u0.18.1-fx.md. Sim은 Tools/Perf/Interaction Stress(그리기 제외)가 따로 잰다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using Game.Runtime;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class FxSheetPerf
    {
        const int FRAMES = 300, WARM = 30;
        class Phase { public string Name; public bool Low; public List<double> Frame = new List<double>(), Draw = new List<double>(), Gc = new List<double>(); }
        static List<Phase> phases; static int pi, f; static ProfilerRecorder rFx, rMap, rGc, rMain; static System.Random rnd;

        [MenuItem("Tools/Perf/Fx Sheet Stress")]
        public static void Start()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Perf] 플레이 중에만 (원정에서)"); return; }
            var g = GameRunner.Instance; if (g?.Session == null) { g?.Depart(); }
            phases = new List<Phase> { new Phase { Name = "A 코드 그림 (u0.18.0)", Low = true }, new Phase { Name = "B 이펙트 시트 (u0.18.1)", Low = false } };
            pi = 0; f = -WARM; rnd = new System.Random(7);
            rFx = ProfilerRecorder.StartNew(new ProfilerCategory("Scripts"), "Game.Fx");
            rMap = ProfilerRecorder.StartNew(new ProfilerCategory("Scripts"), "Game.MapHazards");
            rGc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            rMain = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Debug.Log("[Perf] 이펙트 시트 스트레스 시작 (" + FRAMES * 2 + "프레임)");
        }

        static void Load(GameRunner g)
        {
            var w = g.Session.World; var ie = w.Interact; var p = w.Player; if (ie == null) return;
            double R(double a, double b) => a + rnd.NextDouble() * (b - a);
            while (ie.CountOf("tornado") < 6) ie.SpawnTornado("tornado", p.X + R(-5, 5), p.Y + R(-5, 5), new Vec(R(-1, 1), R(-1, 1)), 40, 1.1, 1.5, 6, 2, 1);
            while (ie.CountOf("cloud") < 3) ie.SpawnCloud("thundercloud", 60, 6, 0.6, 5);
            while (ie.CountOf("swarm") < 4) ie.SpawnSwarm("locust_swarm", p.X + R(-4, 4), p.Y + R(-4, 4), 20, 6, 3, 0.9, 3);
            int pud = ie.Objects.Count(o => !o.Dead && o.Kind.StartsWith("puddle"));
            for (int k = pud; k < 12; k++) ie.SpawnPuddle(k % 2 == 0 ? "puddle_water" : "puddle_oil", "toad_rain", p.X + R(-6, 6), p.Y + R(-6, 6), 1.4, 6);
        }
        static void Hops(GameRunner g)
        {
            var w = g.Session.World; var p = w.Player;
            double R(double a, double b) => p.X + a + rnd.NextDouble() * (b - a);
            for (int i = 0; i < 4; i++) w.Fx.CascadeHop(R(-3, 3), R(-3, 3), R(-3, 3), R(-3, 3), 20, 3, "lightning", "lightning", i);
            for (int i = 0; i < 3; i++) w.Fx.CascadeHop(R(-3, 3), R(-3, 3), R(-3, 3), R(-3, 3), 20, 2, "curse", "chain", i);
            for (int i = 0; i < 2; i++) w.Fx.Strike(R(-4, 4), R(-4, 4), 1.2, 0xffe14a);
        }

        static void Tick()
        {
            var g = GameRunner.Instance;
            if (!EditorApplication.isPlaying || g?.Session == null) { Stop(); return; }
            var ph = phases[pi]; FxSheets.Low = ph.Low;
            Load(g); if ((f + WARM) % 12 == 0) Hops(g);
            if (f >= 0)
            {
                ph.Frame.Add(rMain.Valid && rMain.LastValue > 0 ? rMain.LastValue / 1e6 : Time.unscaledDeltaTime * 1000);
                ph.Draw.Add(((rFx.Valid ? rFx.LastValue : 0) + (rMap.Valid ? rMap.LastValue : 0)) / 1e6);
                ph.Gc.Add(rGc.Valid ? rGc.LastValue : 0);
            }
            if (++f < FRAMES) return;
            pi++; f = -WARM;
            if (pi < phases.Count) return;
            Report(); Stop();
        }
        static void Stop()
        {
            EditorApplication.update -= Tick; FxSheets.Low = false;
            rFx.Dispose(); rMap.Dispose(); rGc.Dispose(); rMain.Dispose();
        }
        static double Med(List<double> l) { if (l.Count == 0) return 0; var s = l.OrderBy(x => x).ToList(); return s[s.Count / 2]; }
        static double P95(List<double> l) { if (l.Count == 0) return 0; var s = l.OrderBy(x => x).ToList(); return s[Math.Min(s.Count - 1, (int)(s.Count * 0.95))]; }
        static void Report()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# u0.18.1 이펙트 시트 그리기 성능 (플레이 중)").AppendLine();
            sb.AppendLine($"`Tools/Perf/Fx Sheet Stress` · 같은 부하(회오리 6 + 구름 3 + 떼 4 + 웅덩이 12 상한 유지, 0.2초마다 체인 번개 4 + 사슬 3 + 낙뢰 2) · 단계마다 데우기 {WARM} + {FRAMES}프레임 · {DateTime.Now:yyyy-MM-dd HH:mm}").AppendLine();
            sb.AppendLine("| 단계 | 프레임 평균 / 중앙값 / 95% (ms) | 그리기(Game.Fx + Game.MapHazards) 평균 / 95% (ms) | GC 할당/프레임 평균 (KB) |");
            sb.AppendLine("|---|---|---|---|");
            foreach (var p in phases)
                sb.AppendLine($"| {p.Name} | {p.Frame.Average():0.00} / {Med(p.Frame):0.00} / {P95(p.Frame):0.00} | {p.Draw.Average():0.000} / {P95(p.Draw):0.000} | {p.Gc.Average() / 1024:0.00} |");
            var a = phases[0]; var b = phases[1];
            double Pct(double x, double y) => y <= 1e-9 ? 0 : (x / y - 1) * 100;
            sb.AppendLine().AppendLine($"B/A: 프레임 {Pct(b.Frame.Average(), a.Frame.Average()):+0.0;-0.0}% · 그리기 {Pct(b.Draw.Average(), a.Draw.Average()):+0.0;-0.0}% · GC {Pct(b.Gc.Average(), a.Gc.Average()):+0.0;-0.0}% (기준: 10% 안)");
            Directory.CreateDirectory("docs/reports/perf");
            File.WriteAllText("docs/reports/perf/u0.18.1-fx.md", sb.ToString());
            Debug.Log("[Perf] 이펙트 시트 스트레스 끝 → docs/reports/perf/u0.18.1-fx.md\n" + sb);
        }
    }
}
