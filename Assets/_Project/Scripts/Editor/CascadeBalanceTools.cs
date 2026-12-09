// u0.16.0 연쇄 밸런스·성능 도구.
//   Tools/Bot/Cascade Balance  — 무기 5 × 시드 3 × 깊이 1·3을 연쇄 끔/켬으로 돌려 처치 속도 비교 (+40% 이하) + 유물·반지 봇 묶음
//                                → docs/reports/bot/u0.16-balance.md / .json
//   Tools/Perf/Cascade Stress  — 몬스터 80 + 반지 3(메아리·전도체·프리즘) + 연쇄 스킬 연타, Sim만 시간 재기 → docs/reports/perf/u0.16-cascade.md
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using Game.Sim;
using Newtonsoft.Json.Linq;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace Game.EditorTools
{
    public static class CascadeBalanceTools
    {
        public const double MAX_GAIN = 0.40;
        static readonly double[] DEPTHS = { 1, 3 };
        /// <summary>무기 종류 → 유물 무기 (유물 봇 묶음)</summary>
        static readonly Dictionary<string, string> RELIC_OF = new Dictionary<string, string>
        {
            ["machete"] = "blood_kukri", ["cleaver"] = "powder_cleaver", ["pickaxe"] = "echo_pickaxe", ["harpoon"] = "tesla_harpoon", ["firearm"] = "twin_revolver",
        };

        public class Row { public string Weapon; public double Depth, Seed, KillsOff, TimeOff, KillsOn, TimeOn, KillsRelic, TimeRelic; public bool DeadOff, DeadOn, DeadRelic; }
        public class Totals { public double Cascades, Events, DepthCapped, ChildCapped, CooldownSkips, DamageCapped, QueueOverflow, Dropped, Combos, MaxDepth, MaxQueue; public Dictionary<string, double> Reactions = new Dictionary<string, double>(); public Dictionary<string, double> ComboCounts = new Dictionary<string, double>(); }

        static void Add(Totals t, CascadeStats s)
        {
            t.Cascades += s.Cascades; t.Events += s.Events; t.DepthCapped += s.DepthCapped; t.ChildCapped += s.ChildCapped; t.CooldownSkips += s.CooldownSkips;
            t.DamageCapped += s.DamageCapped; t.QueueOverflow += s.QueueOverflow; t.Dropped += s.Dropped; t.Combos += s.Combos;
            t.MaxDepth = Math.Max(t.MaxDepth, s.MaxDepth); t.MaxQueue = Math.Max(t.MaxQueue, s.MaxQueue);
            foreach (var kv in s.Reactions) t.Reactions[kv.Key] = t.Reactions.GetValueOrDefault(kv.Key) + kv.Value;
            foreach (var kv in s.ComboCounts) t.ComboCounts[kv.Key] = t.ComboCounts.GetValueOrDefault(kv.Key) + kv.Value;
        }

        static (double kills, double time, bool dead) One(string w, double depth, double seed, Action<RunState> setup, Totals tot)
        {
            BotSetTools.ResetCounters();
            var j = JObject.Parse(BotRunner.Run(w, depth, seed, 600, setup, s => { if (tot != null) Add(tot, s); }));
            return ((double)j["kills"], Math.Max(1, (double)j["gameTime"]), (bool)j["dead"]);
        }

        static void Relics(RunState run, string weapon)
        {
            var rng = new Rng(99);
            var wpn = Items.CreateRelic(rng, 99, RELIC_OF[weapon]);
            run.Equipment["weapon"] = wpn; if (Weapons.IsTwoHanded(wpn)) run.Equipment["shield"] = null;
            run.Equipment["ring1"] = Items.CreateRelic(rng, 99, "conductor_ring");
            run.Equipment["ring2"] = Items.CreateRelic(rng, 99, "echo_ring");
        }

        [MenuItem("Tools/Bot/Cascade Balance")]
        public static void BalanceMenu() => Debug.Log(Balance());

        public static string Balance()
        {
            var rows = new List<Row>(); var onTot = new Totals(); var relicTot = new Totals();
            var sw = Stopwatch.StartNew();
            try
            {
                foreach (var d in DEPTHS)
                    foreach (var w in BotSetTools.WEAPONS)
                        foreach (var s in BotSetTools.SEEDS)
                        {
                            var r = new Row { Weapon = w, Depth = d, Seed = s };
                            CascadeEngine.Disabled = true; (r.KillsOff, r.TimeOff, r.DeadOff) = One(w, d, s, null, null);
                            CascadeEngine.Disabled = false; (r.KillsOn, r.TimeOn, r.DeadOn) = One(w, d, s, null, onTot);
                            (r.KillsRelic, r.TimeRelic, r.DeadRelic) = One(w, d, s, run => Relics(run, w), relicTot);
                            rows.Add(r);
                        }
            }
            finally { CascadeEngine.Disabled = false; }
            double Kpm(double k, double t) => k / t * 60;
            var sb = new StringBuilder();
            sb.AppendLine("# u0.16.0 연쇄 밸런스 봇").AppendLine();
            sb.AppendLine($"`Tools/Bot/Cascade Balance` · 무기 {BotSetTools.WEAPONS.Length} × 시드 {BotSetTools.SEEDS.Length} × 깊이 1·3 · 한 판 최대 600초 · 걸린 시간 {sw.Elapsed.TotalSeconds:0}초").AppendLine();
            sb.AppendLine("처치 속도 = 처치 수 ÷ 게임 시간(분). **끔** = 같은 코드에서 연쇄 엔진만 끔, **켬** = 기본, **유물** = 무기 종류별 유물 무기 + 전도체·메아리 반지.").AppendLine();
            var verdicts = new List<string>();
            foreach (var d in DEPTHS)
            {
                sb.AppendLine($"## 깊이 {d}").AppendLine();
                sb.AppendLine("| 무기 | 끔 (처치/분) | 켬 (처치/분) | 켬/끔 | 유물 (처치/분) | 유물/끔 | 사망 끔·켬·유물 |");
                sb.AppendLine("|---|---|---|---|---|---|---|");
                foreach (var w in BotSetTools.WEAPONS)
                {
                    var rs = rows.Where(r => r.Depth == d && r.Weapon == w).ToList();
                    double off = rs.Average(r => Kpm(r.KillsOff, r.TimeOff)), on = rs.Average(r => Kpm(r.KillsOn, r.TimeOn)), rel = rs.Average(r => Kpm(r.KillsRelic, r.TimeRelic));
                    var g = on / Math.Max(0.01, off) - 1;
                    if (g > MAX_GAIN) verdicts.Add($"깊이 {d} {w}: 켬 +{g * 100:0}% (> +{MAX_GAIN * 100:0}%)");
                    sb.AppendLine($"| {w} | {off:0.0} | {on:0.0} | {(g >= 0 ? "+" : "")}{g * 100:0}% | {rel:0.0} | {(rel / Math.Max(0.01, off) - 1) * 100:+0;-0}% | {rs.Count(r => r.DeadOff)}·{rs.Count(r => r.DeadOn)}·{rs.Count(r => r.DeadRelic)} |");
                }
                var all = rows.Where(r => r.Depth == d).ToList();
                double aOff = all.Average(r => Kpm(r.KillsOff, r.TimeOff)), aOn = all.Average(r => Kpm(r.KillsOn, r.TimeOn)), aRel = all.Average(r => Kpm(r.KillsRelic, r.TimeRelic));
                var ga = aOn / Math.Max(0.01, aOff) - 1;
                if (ga > MAX_GAIN) verdicts.Add($"깊이 {d} 평균: +{ga * 100:0}%");
                sb.AppendLine($"| **평균** | {aOff:0.0} | {aOn:0.0} | **{(ga >= 0 ? "+" : "")}{ga * 100:0}%** | {aRel:0.0} | {(aRel / Math.Max(0.01, aOff) - 1) * 100:+0;-0}% | |").AppendLine();
            }
            void Tot(string name, Totals t)
            {
                sb.AppendLine($"### {name} — 연쇄 통계 합계").AppendLine();
                sb.AppendLine("| 연쇄 | 타격 | 최대 깊이 | 깊이 한도 | 자식 한도 | 같은 대상 간격 | 프레임 피해 상한 | 대기열 넘침 | 대기열 최대 | 조합 |");
                sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
                sb.AppendLine($"| {t.Cascades} | {t.Events} | {t.MaxDepth} | {t.DepthCapped} | {t.ChildCapped} | {t.CooldownSkips} | {t.DamageCapped} | {t.QueueOverflow} | {t.MaxQueue} | {t.Combos} |").AppendLine();
                if (t.Reactions.Count > 0) sb.AppendLine("반응: " + string.Join(", ", t.Reactions.Select(kv => $"{CascadeData.GetReaction(kv.Key)?.Name ?? kv.Key} {kv.Value}"))).AppendLine();
                if (t.ComboCounts.Count > 0) sb.AppendLine("조합: " + string.Join(", ", t.ComboCounts.Select(kv => $"{CascadeData.GetCombo(kv.Key)?.Name ?? kv.Key} {kv.Value}"))).AppendLine();
            }
            Tot("켬 (기본 장비)", onTot); Tot("유물·반지", relicTot);
            sb.AppendLine("## 판정").AppendLine();
            sb.AppendLine(verdicts.Count == 0 ? $"- 연쇄 켬의 처치 속도 증가가 모든 무기·깊이에서 +{MAX_GAIN * 100:0}% 이하 ✅" : "- ❌ " + string.Join("\n- ❌ ", verdicts));
            Directory.CreateDirectory("docs/reports/bot");
            File.WriteAllText("docs/reports/bot/u0.16-balance.md", sb.ToString());
            File.WriteAllText("docs/reports/bot/u0.16-balance.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { rows, on = onTot, relic = relicTot }, Newtonsoft.Json.Formatting.Indented));
            return (verdicts.Count == 0 ? "[Bot] 연쇄 밸런스 OK" : "[Bot] 연쇄 밸런스 초과 " + verdicts.Count) + " — docs/reports/bot/u0.16-balance.md";
        }

        // ---------------------------------------------------------------- 성능
        [MenuItem("Tools/Perf/Cascade Stress")]
        public static void StressMenu() => Debug.Log(Stress());

        /// <summary>몬스터 80 + 반지 3 + 0.25초마다 연쇄 시작 5개, 20초 (1200프레임). Sim 시간만 (그리기 제외)</summary>
        public static string Stress(int monsters = 80, double seconds = 20)
        {
            BotSetTools.ResetCounters();
            var profile = Save.DefaultProfile(); var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(4242); run.Depth = 3;
            var s = new GameSession(run, profile); var w = s.World;
            var def = w.Monsters.First(m => m.Breakable == null).Def;
            w.Monsters.RemoveAll(m => true);
            var rng = new Rng(5);
            for (int i = 0; i < monsters; i++)
            {
                var m = new Monster(def, null, 50, 0) { X = w.Player.X + rng.Range(-6, 6), Y = w.Player.Y + rng.Range(-6, 6) };
                m.Hp = m.MaxHp = 1e7; w.Monsters.Add(m);
            }
            w.Player.Hp = w.Player.MaxHp = 1e9;
            w.RefreshStats();
            // 반지 3개: 슬롯은 둘이라 엔진에 직접 넣는다 (최악 조건)
            w.Cascade.Items.Add(new ItemMechanic { Id = "echo_ring", On = "cascade", EchoChance = 15, EchoMul = 50 });
            w.Cascade.Items.Add(new ItemMechanic { Id = "conductor_ring", On = "cascade", AddChain = 1, Elements = new List<string> { "lightning" } });
            w.Cascade.Items.Add(new ItemMechanic { Id = "prism_ring", On = "cascade", Prism = new List<string> { "fire", "cold", "lightning" } });
            foreach (var id in new[] { "echo_ring", "conductor_ring", "prism_ring" }) w.Cascade.ItemIds.Add(id);
            var mods = new List<ChainMod> { new ChainMod { Mod = "chain", N = 4 }, new ChainMod { Mod = "split", N = 2 }, new ChainMod { Mod = "detonate" } };
            int frames = (int)(seconds * 60); var times = new List<double>(frames); double next = 0; int maxEv = 0;
            var sw = new Stopwatch();
            for (int f = 0; f < frames; f++)
            {
                var ev0 = w.Cascade.Stats.Events;
                sw.Restart();
                if (w.Time >= next) { next = w.Time + 0.25; for (int k = 0; k < 5; k++) w.Cascade.Start(w.Monsters[(f * 7 + k * 13) % w.Monsters.Count], "stress", "lightning", mods, 80, 0); }
                s.Update(1.0 / 60);
                sw.Stop();
                times.Add(sw.Elapsed.TotalMilliseconds);
                maxEv = Math.Max(maxEv, (int)(w.Cascade.Stats.Events - ev0));
                w.Fx.Events.Clear();
            }
            times.Sort();
            var st = w.Cascade.Stats;
            double P(double q) => times[Math.Min(times.Count - 1, (int)(times.Count * q))];
            var sb = new StringBuilder();
            sb.AppendLine("# u0.16.0 연쇄 성능 (Sim)").AppendLine();
            sb.AppendLine($"`Tools/Perf/Cascade Stress` · 몬스터 {monsters} · 반지 3 (메아리·전도체·프리즘) · 0.25초마다 연쇄 5개 (연쇄 4 + 분열 2 + 폭발) · {seconds}초 = {frames}프레임 · 그리기 제외 (Sim·연쇄 엔진만)").AppendLine();
            sb.AppendLine("| 항목 | 값 |").AppendLine("|---|---|");
            sb.AppendLine($"| 프레임 평균 | {times.Average():0.000} ms |");
            sb.AppendLine($"| 중앙값 / 95% / 99% / 최대 | {P(0.5):0.000} / {P(0.95):0.000} / {P(0.99):0.000} / {times[times.Count - 1]:0.000} ms |");
            sb.AppendLine($"| 연쇄 수 / 타격 수 | {st.Cascades} / {st.Events} |");
            sb.AppendLine($"| 한 프레임 최대 타격 | {maxEv} (한도 {CascadeData.LIMITS.EventsPerFrame}) |");
            sb.AppendLine($"| 최대 깊이 | {st.MaxDepth} (한도 {CascadeData.LIMITS.MaxDepth}) |");
            sb.AppendLine($"| 깊이 한도 / 자식 한도 / 같은 대상 간격으로 막음 | {st.DepthCapped} / {st.ChildCapped} / {st.CooldownSkips} |");
            sb.AppendLine($"| 프레임 피해 상한으로 막음 | {st.DamageCapped} |");
            sb.AppendLine($"| 대기열 최대 / 넘침 | {st.MaxQueue} / {st.QueueOverflow} (한도 {CascadeData.LIMITS.QueueMax}) |");
            sb.AppendLine($"| 조합 발동 | {st.Combos} |");
            Directory.CreateDirectory("docs/reports/perf");
            File.WriteAllText("docs/reports/perf/u0.16-cascade.md", sb.ToString());
            return $"[Perf] 연쇄 스트레스: 평균 {times.Average():0.000}ms, 99% {P(0.99):0.000}ms, 최대 {times[times.Count - 1]:0.000}ms — docs/reports/perf/u0.16-cascade.md";
        }
    }
}
