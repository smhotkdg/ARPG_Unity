// u0.8.0 빌드 자동 확인. 실행 파일 인자:
//   ARPG.exe -smoke [-smokeOut smoke.json]   → 무기 5종 봇 1판씩(지하 1층, 60초) + 실제 원정 5초 + 베이스캠프 복귀 → 결과 JSON, 종료 코드 0/1
//   ARPG.exe -botcompare [-seeds 3] [-smokeOut bot.json] → 무기 6종(kit 포함) × 지하 1~3층 × 시드 봇 결과 (웹 봇과 ±10% 비교용)
// 화면 없이 돌리려면 -batchmode -nographics 를 함께 준다.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime
{
    public class SmokeTest : MonoBehaviour
    {
        static readonly string[] WEAPONS = { "machete", "cleaver", "pickaxe", "harpoon", "firearm" };

        public static bool Requested => Has("-smoke") || Has("-botcompare");
        static bool Has(string a) => Environment.GetCommandLineArgs().Contains(a);
        static string Arg(string a, string def)
        {
            var args = Environment.GetCommandLineArgs(); var i = Array.IndexOf(args, a);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : def;
        }

        IEnumerator Start()
        {
            var outPath = Arg("-smokeOut", Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", Has("-botcompare") ? "bot.json" : "smoke.json"));
            var sb = new StringBuilder(); var ok = true;
            sb.Append("{\"version\":\"").Append(Application.version).Append("\",\"bots\":[");
            var first = true;
            if (Has("-botcompare"))
            {
                var seeds = int.Parse(Arg("-seeds", "3"));
                foreach (var w in new[] { "kit" }.Concat(WEAPONS)) for (int d = 1; d <= 3; d++) for (int s = 1; s <= seeds; s++)
                {
                    string r; try { r = BotRunner.Run(w, d, s); } catch (Exception e) { ok = false; r = "{\"error\":\"" + e.Message.Replace("\"", "'") + "\"}"; }
                    sb.Append(first ? "" : ",").Append(r); first = false;
                    yield return null;
                }
                sb.Append("]}");
                File.WriteAllText(outPath, sb.ToString());
                Application.Quit(ok ? 0 : 1); yield break;
            }
            foreach (var w in WEAPONS)
            {
                string r; try { r = BotRunner.Run(w, 1, 1, 60); } catch (Exception e) { ok = false; r = "{\"error\":\"" + e.Message.Replace("\"", "'") + "\"}"; }
                if (r.Contains("\"errors\":") && !r.Contains("\"errors\":0")) ok = false;
                sb.Append(first ? "" : ",").Append(r); first = false;
                yield return null;
            }
            sb.Append("],\"play\":");
            var g = GameRunner.Instance; string play;
            int errs = 0; Application.logMessageReceived += (c, st, t) => { if (t == LogType.Exception || t == LogType.Error) errs++; };
            if (g == null) { ok = false; play = "\"GameRunner 없음\""; }
            else
            {
                g.NewRun();
                for (float t = 0; t < 5; t += Time.unscaledDeltaTime) yield return null;
                var alive = g.Session != null && !g.Session.World.Player.Dead;
                g.GoTown(false);
                yield return null; yield return null;
                ok &= alive && errs == 0;
                play = $"{{\"alive\":{(alive ? "true" : "false")},\"errors\":{errs},\"fps\":{(1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)):0}}}";
            }
            sb.Append(play).Append(",\"ok\":").Append(ok ? "true" : "false").Append('}');
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log("[Smoke] " + (ok ? "OK" : "FAIL") + " → " + outPath);
            Application.Quit(ok ? 0 : 1);
        }
    }
}
