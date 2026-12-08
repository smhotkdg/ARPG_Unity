// 봇 묶음 실행 (u0.12.0): 무기 5종 × 시드 3을 돌려 docs/reports/bot/<이름>.json 에 남기고, 기준 파일과 글자 단위로 비교한다.
// 구조만 바꾼 작업(파일 나누기·프리팹 전환)이 규칙 결과를 바꾸지 않았는지 본다. tools/simcheck DLL 대신 에디터에서 돈다.
//   메뉴: Tools/Bot/Run Bot Set (기준과 비교) · Tools/Bot/Save As Baseline
//   배치: -executeMethod Game.EditorTools.BotSetTools.RunAndCompare
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Sim;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class BotSetTools
    {
        public static readonly string[] WEAPONS = { "machete", "cleaver", "pickaxe", "harpoon", "firearm" };
        public static readonly double[] SEEDS = { 1, 2, 3 };
        const string DIR = "docs/reports/bot";
        const string BASELINE = DIR + "/baseline.json";

        /// <summary>15판 결과 (한 줄에 한 판, 순서 고정)</summary>
        public static string RunSet(double depth = 1, double limit = 600)
        {
            var sb = new StringBuilder();
            foreach (var w in WEAPONS)
                foreach (var s in SEEDS)
                {
                    ResetCounters();
                    sb.Append(BotRunner.Run(w, depth, s, limit).Replace("\r", "").Replace("\n", "")).Append('\n');
                }
            return sb.ToString();
        }

        /// <summary>프로세스 안에서 이어지는 id 카운터를 처음 값으로 (같은 에디터에서 다시 돌려도 같은 결과). 게임 코드는 건드리지 않는다</summary>
        static readonly (System.Type t, string f, int v)[] COUNTERS =
        {
            (typeof(Game.Core.Items), "uidCounter", 1), (typeof(Actor), "nextId", 1), (typeof(DigSystem), "siteId", 1),
            (typeof(LootModel), "gid", 1),
        };
        public static void ResetCounters()
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            foreach (var (t, f, v) in COUNTERS) t.GetField(f, F)?.SetValue(null, v);
            foreach (var t in typeof(World).Assembly.GetTypes()) { var k = t.GetField("keySeq", F); if (k != null && k.FieldType == typeof(int)) k.SetValue(null, 800000); }
        }

        [MenuItem("Tools/Bot/Save As Baseline")]
        public static void SaveBaseline()
        {
            Directory.CreateDirectory(DIR);
            File.WriteAllText(BASELINE, RunSet());
            Debug.Log($"[Bot] 기준 저장: {BASELINE}");
        }

        [MenuItem("Tools/Bot/Run Bot Set")]
        public static void RunAndCompareMenu() => Debug.Log(RunAndCompare());

        /// <summary>돌리고 기준과 비교한 요약 (다르면 다른 줄을 적는다)</summary>
        public static string RunAndCompare()
        {
            Directory.CreateDirectory(DIR);
            var now = RunSet();
            File.WriteAllText(DIR + "/latest.json", now);
            if (!File.Exists(BASELINE)) return "[Bot] 기준 파일이 없습니다 — Tools/Bot/Save As Baseline 먼저";
            var a = File.ReadAllText(BASELINE).Split('\n'); var b = now.Split('\n');
            var diff = new List<string>();
            for (int i = 0; i < Mathf.Max(a.Length, b.Length); i++)
            {
                var x = i < a.Length ? a[i] : ""; var y = i < b.Length ? b[i] : "";
                if (x != y) diff.Add($"#{i}\n  기준 {x}\n  지금 {y}");
            }
            return diff.Count == 0 ? $"[Bot] 기준과 같음 ({WEAPONS.Length}×{SEEDS.Length}판)" : $"[Bot] 기준과 다름 {diff.Count}판\n" + string.Join("\n", diff);
        }
    }
}
