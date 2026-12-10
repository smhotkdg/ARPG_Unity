// u0.18.0 상호작용 밸런스·성능 도구.
//   Tools/Bot/Interaction Balance — 계열 5 × 시드 2 × 깊이 1·3: 상호작용 끔(= u0.17.0 동작) / 켬 / 새 스킬·새 유물 묶음(끔·켬)
//                                    처치 속도 증가 +40% 이하, 연쇄 예산(깊이·프레임 피해 상한) 넘침 기록 → docs/reports/bot/u0.18-interact.md / .json
//   Tools/Perf/Interaction Stress  — 회오리 6 + 구름 3 + 떼 4 + 웅덩이 12 (상한 가득) + 몬스터 60, 20초 Sim·GC 재기 → docs/reports/perf/u0.18-interact.md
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
    public static class InteractBalanceTools
    {
        public const double MAX_GAIN = 0.40;
        static readonly double[] DEPTHS = { 1, 3 };
        static readonly double[] SEEDS = { 1, 2 };
        /// <summary>새 스킬 묶음: 상호작용이 잘 일어나는 넷 (칸 0~3) + 지속 둘</summary>
        static readonly string[] SET = { "tornado", "thundercloud", "oil_flask", "fire_pillar" };
        static readonly string[] SET_PASSIVES = { "eye_of_storm", "fuse_master" };
        static readonly string[] GEAR = { "storm_ring", "oil_belt", "thundercloud_boots", "eye_of_storm_helm", "lightning_rod_coat", "prism_gloves", "plague_scroll", "void_lantern" };

        public class Row { public string Weapon; public double Depth, Seed, KOff, TOff, KOn, TOn, KSetOff, TSetOff, KSetOn, TSetOn; public bool DOff, DOn, DSetOff, DSetOn; }
        public class Totals
        {
            public double Cascades, DepthCapped, DamageCapped, QueueOverflow, Combos, MaxDepth;
            public double Fired, PairSkips, IDepthCapped, FrameCapped, Evicted, MaxObjects, Strikes;
            public Dictionary<string, double> Rules = new Dictionary<string, double>();
        }

        static (double k, double t, bool dead) One(string w, double depth, double seed, Action<RunState> setup, Totals tot)
        {
            BotSetTools.ResetCounters();
            World last = null;
            InteractEngine.Spy = x => last = x;
            try
            {
                var j = JObject.Parse(BotRunner.Run(w, depth, seed, 600, setup, s =>
                {
                    if (tot == null) return;
                    tot.Cascades += s.Cascades; tot.DepthCapped += s.DepthCapped; tot.DamageCapped += s.DamageCapped; tot.QueueOverflow += s.QueueOverflow; tot.Combos += s.Combos; tot.MaxDepth = Math.Max(tot.MaxDepth, s.MaxDepth);
                    var i = last?.Interact?.Stats; if (i == null) return;
                    tot.Fired += i.Fired; tot.PairSkips += i.PairSkips; tot.IDepthCapped += i.DepthCapped; tot.FrameCapped += i.FrameCapped; tot.Evicted += i.Evicted; tot.Strikes += i.Strikes; tot.MaxObjects = Math.Max(tot.MaxObjects, i.MaxObjects);
                    foreach (var kv in i.Rules) tot.Rules[kv.Key] = tot.Rules.GetValueOrDefault(kv.Key) + kv.Value;
                }));
                return ((double)j["kills"], Math.Max(1, (double)j["gameTime"]), (bool)j["dead"]);
            }
            finally { InteractEngine.Spy = null; }
        }

        /// <summary>새 스킬 넷을 칸에 + 지속 둘 + 계열의 새 유물 무기(있으면) + 새 유물 장비</summary>
        static void NewSet(RunState run, string weapon)
        {
            for (int i = 0; i < SET.Length; i++) { if (!run.Skills.Contains(SET[i])) run.Skills.Add(SET[i]); while (run.Slots.Count <= i) run.Slots.Add(null); run.Slots[i] = SET[i]; }
            foreach (var p in SET_PASSIVES) if (!run.Skills.Contains(p)) run.Skills.Add(p);
            var rng = new Rng(77);
            var wr = GameData.UNIQUES.FirstOrDefault(u => u.Relic == true && u.MinDepth >= 2 && GameData.GetBase(u.Base).WeaponType == weapon && RelicMechanicsIds.Contains(u.Id));
            if (wr != null) { var it = Items.CreateRelic(rng, 99, wr.Id); run.Equipment["weapon"] = it; if (Weapons.IsTwoHanded(it)) run.Equipment["shield"] = null; }
            foreach (var id in GEAR)
            {
                var b = GameData.GetBase(GameData.GetUnique(id).Base);
                var slot = Slots.EquipSlotFor(b.Slot, run.Equipment);
                if (slot != null && slot != "weapon") run.Equipment[slot] = Items.CreateRelic(rng, 99, id);
            }
        }
        static readonly HashSet<string> RelicMechanicsIds = new HashSet<string> { "shu_whirl_harpoon", "set_storm_pick", "locust_khopesh", "ra_prism_gun", "hail_shotgun", "blood_river_trident" };

        [MenuItem("Tools/Bot/Interaction Balance")]
        public static void BalanceMenu() => Debug.Log(Balance());

        public static string Balance()
        {
            var rows = new List<Row>(); var onTot = new Totals(); var setTot = new Totals();
            var sw = Stopwatch.StartNew();
            try
            {
                foreach (var d in DEPTHS)
                    foreach (var w in BotSetTools.WEAPONS)
                        foreach (var s in SEEDS)
                        {
                            var r = new Row { Weapon = w, Depth = d, Seed = s };
                            InteractEngine.Disabled = true; (r.KOff, r.TOff, r.DOff) = One(w, d, s, null, null);
                            InteractEngine.Disabled = false; (r.KOn, r.TOn, r.DOn) = One(w, d, s, null, onTot);
                            InteractEngine.Disabled = true; (r.KSetOff, r.TSetOff, r.DSetOff) = One(w, d, s, run => NewSet(run, w), null);
                            InteractEngine.Disabled = false; (r.KSetOn, r.TSetOn, r.DSetOn) = One(w, d, s, run => NewSet(run, w), setTot);
                            rows.Add(r);
                        }
            }
            finally { InteractEngine.Disabled = false; }
            double Kpm(double k, double t) => k / t * 60;
            // 600초 시간 초과(사망·탈출 없이 끝까지) = 봇이 길을 못 찾은 판 → 그 짝(끔/켬)은 비교에서 뺀다 (아래에 적는다)
            bool TO(double t, bool dead) => !dead && t >= 599;
            bool BaseOk(Row r) => !TO(r.TOff, r.DOff) && !TO(r.TOn, r.DOn);
            bool SetOk(Row r) => !TO(r.TSetOff, r.DSetOff) && !TO(r.TSetOn, r.DSetOn);
            double Avg(IEnumerable<Row> rs, Func<Row, bool> ok, Func<Row, double> f) { var l = rs.Where(ok).ToList(); return l.Count == 0 ? double.NaN : l.Average(f); }
            var excluded = new List<string>();
            foreach (var r in rows)
            {
                if (!BaseOk(r)) excluded.Add($"깊이 {r.Depth} {r.Weapon} 시드 {r.Seed} 기본 (끔 {r.KOff}처치/{r.TOff}초 · 켬 {r.KOn}/{r.TOn}초)");
                if (!SetOk(r)) excluded.Add($"깊이 {r.Depth} {r.Weapon} 시드 {r.Seed} 묶음 (끔 {r.KSetOff}처치/{r.TSetOff}초 · 켬 {r.KSetOn}/{r.TSetOn}초)");
            }
            string Pct(double g) => (g >= 0 ? "+" : "") + (g * 100).ToString("0") + "%";
            var sb = new StringBuilder(); var verdicts = new List<string>();
            sb.AppendLine("# u0.18.0 상호작용 밸런스 봇").AppendLine();
            sb.AppendLine($"`Tools/Bot/Interaction Balance` · 계열 {BotSetTools.WEAPONS.Length} × 시드 {SEEDS.Length} × 깊이 1·3 · 한 판 최대 600초 · {rows.Count * 4}판 · {sw.Elapsed.TotalSeconds:0}초").AppendLine();
            sb.AppendLine("처치 속도 = 처치 ÷ 게임 시간(분). **끔** = 상호작용 엔진만 끔(u0.17.0과 같은 전투), **켬** = 기본. **묶음** = 새 스킬 4(" + string.Join("·", SET) + ") + 지속 2 + 계열 새 유물 무기 + 새 유물 장비 " + GEAR.Length + ".").AppendLine();
            foreach (var d in DEPTHS)
            {
                sb.AppendLine($"## 깊이 {d}").AppendLine();
                sb.AppendLine("| 계열 | 끔 | 켬 | 켬/끔 | 묶음 끔 | 묶음 켬 | 묶음 켬/끔 | 사망 끔·켬·묶음끔·묶음켬 |");
                sb.AppendLine("|---|---|---|---|---|---|---|---|");
                foreach (var w in BotSetTools.WEAPONS)
                {
                    var rs = rows.Where(r => r.Depth == d && r.Weapon == w).ToList();
                    double off = Avg(rs, BaseOk, r => Kpm(r.KOff, r.TOff)), on = Avg(rs, BaseOk, r => Kpm(r.KOn, r.TOn)), so = Avg(rs, SetOk, r => Kpm(r.KSetOff, r.TSetOff)), sn = Avg(rs, SetOk, r => Kpm(r.KSetOn, r.TSetOn));
                    double g = on / Math.Max(0.01, off) - 1, gs = sn / Math.Max(0.01, so) - 1;
                    if (g > MAX_GAIN) verdicts.Add($"깊이 {d} {w} 기본: {Pct(g)}");
                    if (gs > MAX_GAIN) verdicts.Add($"깊이 {d} {w} 묶음: {Pct(gs)}");
                    sb.AppendLine($"| {w} | {off:0.0} | {on:0.0} | {Pct(g)} | {so:0.0} | {sn:0.0} | {Pct(gs)} | {rs.Count(r => r.DOff)}·{rs.Count(r => r.DOn)}·{rs.Count(r => r.DSetOff)}·{rs.Count(r => r.DSetOn)} |");
                }
                var all = rows.Where(r => r.Depth == d).ToList();
                double aOff = Avg(all, BaseOk, r => Kpm(r.KOff, r.TOff)), aOn = Avg(all, BaseOk, r => Kpm(r.KOn, r.TOn)), aSo = Avg(all, SetOk, r => Kpm(r.KSetOff, r.TSetOff)), aSn = Avg(all, SetOk, r => Kpm(r.KSetOn, r.TSetOn));
                sb.AppendLine($"| **평균** | {aOff:0.0} | {aOn:0.0} | **{Pct(aOn / Math.Max(0.01, aOff) - 1)}** | {aSo:0.0} | {aSn:0.0} | **{Pct(aSn / Math.Max(0.01, aSo) - 1)}** | |").AppendLine();
            }
            void Tot(string name, Totals t)
            {
                sb.AppendLine($"### {name} — 예산 합계").AppendLine();
                sb.AppendLine("| 상호작용 | 같은 쌍 간격 | 깊이 한도(상호작용) | 프레임 한도 | 상한 밀어냄 | 오브젝트 최대 | 낙뢰 | 연쇄 | 연쇄 깊이 한도 | 프레임 피해 상한 | 대기열 넘침 | 최대 깊이 | 조합 |");
                sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
                sb.AppendLine($"| {t.Fired} | {t.PairSkips} | {t.IDepthCapped} | {t.FrameCapped} | {t.Evicted} | {t.MaxObjects} | {t.Strikes} | {t.Cascades} | {t.DepthCapped} | {t.DamageCapped} | {t.QueueOverflow} | {t.MaxDepth} | {t.Combos} |").AppendLine();
                if (t.Rules.Count > 0) sb.AppendLine("규칙: " + string.Join(", ", t.Rules.OrderByDescending(kv => kv.Value).Select(kv => $"{InteractData.Get(kv.Key)?.Name ?? kv.Key} {kv.Value}"))).AppendLine();
            }
            Tot("켬 (기본)", onTot); Tot("켬 (묶음)", setTot);
            sb.AppendLine("### 비교에서 뺀 판 (600초 시간 초과 — 사망·탈출 없이 끝까지, 봇이 길을 못 찾은 것)").AppendLine();
            sb.AppendLine(excluded.Count == 0 ? "- 없음" : "- " + string.Join("\n- ", excluded)).AppendLine();
            sb.AppendLine("## 판정").AppendLine();
            sb.AppendLine(verdicts.Count == 0 ? $"- 상호작용 켬의 처치 속도 증가가 모든 계열·깊이(기본·묶음)에서 +{MAX_GAIN * 100:0}% 이하 ✅" : "- ❌ " + string.Join("\n- ❌ ", verdicts));
            Directory.CreateDirectory("docs/reports/bot");
            File.WriteAllText("docs/reports/bot/u0.18-interact.md", sb.ToString());
            File.WriteAllText("docs/reports/bot/u0.18-interact.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { rows, on = onTot, set = setTot }, Newtonsoft.Json.Formatting.Indented));
            return (verdicts.Count == 0 ? "[Bot] 상호작용 밸런스 OK" : "[Bot] 상호작용 밸런스 초과 " + verdicts.Count + ": " + string.Join(" / ", verdicts)) + " — docs/reports/bot/u0.18-interact.md";
        }

        // ---------------------------------------------------------------- 성능
        [MenuItem("Tools/Perf/Interaction Stress")]
        public static void StressMenu() => Debug.Log(Stress());

        public static string Stress(int monsters = 60, double seconds = 20)
        {
            BotSetTools.ResetCounters();
            var profile = Save.DefaultProfile(); var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(4243); run.Depth = 3;
            var s = new GameSession(run, profile); var w = s.World; var ie = w.Interact;
            var def = w.Monsters.First(m => m.Breakable == null).Def;
            w.Monsters.RemoveAll(m => true);
            var rng = new Rng(6);
            for (int i = 0; i < monsters; i++)
            {
                var m = new Monster(def, null, 50, 0) { X = w.Player.X + rng.Range(-7, 7), Y = w.Player.Y + rng.Range(-7, 7) };
                m.Hp = m.MaxHp = 1e7; w.Monsters.Add(m);
            }
            w.Player.Hp = w.Player.MaxHp = 1e9; w.RefreshStats();
            var p = w.Player;
            void Fill()
            {
                while (ie.CountOf("tornado") < 6) ie.SpawnTornado("tornado", p.X + rng.Range(-5, 5), p.Y + rng.Range(-5, 5), new Vec(rng.Range(-1, 1), rng.Range(-1, 1)), 40, 1.1, 1.5, 6, 2, 1);
                while (ie.CountOf("cloud") < 3) ie.SpawnCloud("thundercloud", 60, 6, 0.6, 5);
                while (ie.CountOf("swarm") < 4) ie.SpawnSwarm("locust_swarm", p.X + rng.Range(-4, 4), p.Y + rng.Range(-4, 4), 20, 6, 3, 0.9, 3);
                int pud = ie.Objects.Count(o => !o.Dead && o.Kind.StartsWith("puddle"));
                for (int k = pud; k < 12; k++) ie.SpawnPuddle(k % 2 == 0 ? "puddle_water" : "puddle_oil", "toad_rain", p.X + rng.Range(-6, 6), p.Y + rng.Range(-6, 6), 1.4, 6);
            }
            int frames = (int)(seconds * 60); var times = new List<double>(frames); int maxObj = 0;
            var sw = new Stopwatch();
            // 데우기 1초 (첫 프레임 JIT 제외)
            Fill(); for (int f = 0; f < 60; f++) { s.Update(1.0 / 60); w.Fx.Events.Clear(); }
            int gcCount0 = GC.CollectionCount(0);
            long mem0 = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
            for (int f = 0; f < frames; f++)
            {
                if (f % 30 == 0) Fill();
                sw.Restart();
                s.Update(1.0 / 60);
                sw.Stop();
                times.Add(sw.Elapsed.TotalMilliseconds);
                maxObj = Math.Max(maxObj, ie.Objects.Count);
                w.Fx.Events.Clear();
            }
            int gcs = GC.CollectionCount(0) - gcCount0; long memD = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - mem0;
            times.Sort();
            double P(double q) => times[Math.Min(times.Count - 1, (int)(times.Count * q))];
            var st = ie.Stats; var cs = w.Cascade.Stats;
            var sb = new StringBuilder();
            sb.AppendLine("# u0.18.0 상호작용 성능 (Sim)").AppendLine();
            sb.AppendLine($"`Tools/Perf/Interaction Stress` · 몬스터 {monsters}(체력 무한) · 회오리 6 + 구름 3 + 떼 4 + 웅덩이 12 (0.5초마다 상한까지 다시 채움) · {seconds}초 = {frames}프레임 (데우기 1초 뒤) · 그리기 제외").AppendLine();
            sb.AppendLine("| 항목 | 값 |").AppendLine("|---|---|");
            sb.AppendLine($"| 프레임 평균 | {times.Average():0.000} ms |");
            sb.AppendLine($"| 중앙값 / 95% / 99% / 최대 | {P(0.5):0.000} / {P(0.95):0.000} / {P(0.99):0.000} / {times[times.Count - 1]:0.000} ms |");
            sb.AppendLine($"| GC (Sim 전체) | gen0 수집 {gcs}회 · Mono 힙 변화 {memD / 1024.0:+0;-0} KB (에디터 Mono는 할당 바이트를 직접 못 잰다 — 게임 중 할당은 `Tools/Perf/Game GC by Section`) |");
            sb.AppendLine($"| 오브젝트 최대 (동시) | {maxObj} (상한: 회오리 {InteractData.Cap("tornado")} · 구름 {InteractData.Cap("cloud")} · 웅덩이 {InteractData.Cap("puddle_oil")} · 떼 {InteractData.Cap("swarm")}) |");
            sb.AppendLine($"| 상호작용 / 같은 쌍 간격 / 깊이 한도 / 프레임 한도 / 밀어냄 | {st.Fired} / {st.PairSkips} / {st.DepthCapped} / {st.FrameCapped} / {st.Evicted} |");
            sb.AppendLine($"| 낙뢰 | {st.Strikes} |");
            sb.AppendLine($"| 연쇄 수 / 프레임 피해 상한 / 대기열 넘침 | {cs.Cascades} / {cs.DamageCapped} / {cs.QueueOverflow} |");
            sb.AppendLine().AppendLine("규칙: " + string.Join(", ", st.Rules.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}")));
            Directory.CreateDirectory("docs/reports/perf");
            File.WriteAllText("docs/reports/perf/u0.18-interact.md", sb.ToString());
            return $"[Perf] 상호작용 스트레스: 평균 {times.Average():0.000}ms, 99% {P(0.99):0.000}ms, 최대 {times[times.Count - 1]:0.000}ms, gen0 {gcs}회 — docs/reports/perf/u0.18-interact.md";
        }
    }
}
