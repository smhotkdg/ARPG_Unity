// u0.17.0 Tools/Bot/Weapon Form Balance — 계열 5 × 형태 5 × 시드 2 × 깊이 1·3 (깊이 1 = T1, 깊이 3 = T3) + 단계 사다리(깊이 3, T1~T4)
//   + 같은 형태 묶음을 고정 특성 끄고 한 번 더 (연쇄 예산 초과 비교). 한 판씩 에디터 틱마다 → docs/reports/bot/u0.17-weapons.md / .json
//   판정: 같은 계열 안 형태별 처치 시간(초/처치) 평균 ±15% · 단계가 오를수록 처치 시간 감소 · 고정 특성으로 예산 초과(대기열 넘침·버림) 증가 없음
using System;
using System.Collections.Generic;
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
    public static class WeaponBalanceTools
    {
        public const double MAX_SPREAD = 0.15, LIMIT = 240;
        static readonly double[] SEEDS = { 1, 2, 3, 4 }, BUDGET_SEEDS = { 1, 2 };
        public const int WAVES = 2, WAVE_SIZE = 10; public const double HP_MUL = 4;   // 체력 ×4: 한두 대에 죽는 계단 효과·처치 연쇄 쏠림을 줄여 지속 피해를 잰다   // WAVE_SIZE = 고정 구성 수
        public const double WAVE_LIMIT = 150;
        public class Job { public string Set, Family, Form, Base; public double Depth, Seed; public bool NoImp; public double Kills, Time, Overflow, Dropped, Events; public bool Dead; }
        static List<Job> jobs; static int at; static DateTime started; static bool calibrate;
        public static bool Running => jobs != null;

        static List<Job> Plan(bool formsOnly = false)
        {
            var l = new List<Job>();
            foreach (var d in new double[] { 1, 3 })
                foreach (var f in WeaponForms.Forms)
                    foreach (var s in SEEDS)
                        l.Add(new Job { Set = "form", Family = (string)f["family"], Form = (string)f["id"], Base = WeaponForms.BaseIdOf(f, d == 1 ? 1 : 3), Depth = d, Seed = s });
            if (formsOnly) return l;
            // 단계 사다리: 계열마다 첫 형태, 깊이 3
            foreach (var fam in WeaponForms.Forms.GroupBy(f => (string)f["family"]))
            {
                var f = fam.First();
                for (int t = 1; t <= 4; t++) foreach (var s in SEEDS) l.Add(new Job { Set = "tier" + t, Family = fam.Key, Form = (string)f["id"], Base = WeaponForms.BaseIdOf(f, t), Depth = 3, Seed = s });
            }
            // 연쇄 예산: 실제 봇 판(깊이 3, T3), 고정 특성 켬/끔
            foreach (var f in WeaponForms.Forms)
                foreach (var s in BUDGET_SEEDS)
                    foreach (var off in new[] { false, true })
                        l.Add(new Job { Set = off ? "off" : "on", Family = (string)f["family"], Form = (string)f["id"], Base = WeaponForms.BaseIdOf(f, 3), Depth = 3, Seed = s, NoImp = off });
            return l;
        }

        /// <summary>처치 시간 재기: 그 층의 일반 몬스터를 WAVE_SIZE마리씩 플레이어 둘레에 세우고(파도 WAVES번) 봇이 다 잡는 시간. 플레이어는 죽지 않는다(사망·길 찾기 잡음 제거)</summary>
        public static (double time, double kills) Arena(string baseId, double depth, double seed)
        {
            BotSetTools.ResetCounters();
            var profile = Save.DefaultProfile(); var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(seed * 7919 + depth); World.HitstopScale = 1; World.MathRandom = new Rng(12345);
            run.Depth = depth; Departure.EquipWeapon(run, baseId);
            // 주력은 형태의 가장 흔한 것으로 고정 (무작위 주력이 형태·단계 비교를 흔들지 않게)
            if (run.Equipment.Get("weapon") is EquipItem wi) { var mains = WeaponForms.MainsOf(GameData.GetBase(baseId)); if (mains != null && mains.Count > 0) wi.MainSkill = mains.OrderByDescending(kv => kv.Value).First().Key; }
            var s = new GameSession(run, profile); s.OnEquipmentChanged(); var w = s.World; var p = w.Player;
            // 고정 구성 (근접만 — 도망·자폭·거리 두기 형 빼고): 미라 일꾼 5 · 모래 자칼 3 · 방패 미라 2
            var mix = new[] { "mummy_laborer", "mummy_laborer", "mummy_laborer", "mummy_laborer", "sand_jackal", "sand_jackal", "sand_jackal", "shield_mummy", "shield_mummy", "mummy_laborer" };
            var pool = mix.Select(id => GameData.MONSTERS.First(d => d.Id == id)).ToList();
            var proto = w.Monsters.First(m => m.Breakable == null && !m.Dead && !m.IsBoss && !m.IsElite);
            var rng = new Rng(seed * 31 + depth); var bot = new CombatBot(); double time = 0, kills = 0, botAt = 0;
            for (int wave = 0; wave < WAVES; wave++)
            {
                w.Monsters.RemoveAll(m => true);
                for (int i = 0; i < WAVE_SIZE; i++)
                {
                    var a = Math.PI * 2 * i / WAVE_SIZE + rng.Range(-0.2, 0.2); var r = rng.Range(2.5, 4.5);
                    var m = new Monster(pool[i % pool.Count], null, depth, 0);
                    m.X = p.X + Math.Cos(a) * r; m.Y = p.Y + Math.Sin(a) * r;
                    if (!w.Map.Walkable(m.X, m.Y)) { m.X = p.X + Math.Cos(a) * 1.2; m.Y = p.Y + Math.Sin(a) * 1.2; }
                    m.Hp = m.MaxHp = HP_MUL * proto.MaxHp * m.Def.Hp / Math.Max(1, proto.Def.Hp); m.Aggro = true;
                    w.Monsters.Add(m);
                }
                var t0 = w.Time;
                while (w.Monsters.Any(m => !m.Dead) && w.Time - t0 < WAVE_LIMIT) { p.Hp = p.MaxHp; p.Dead = false; s.Leaving = false; run.Depth = depth;
                    foreach (var m in w.Monsters) if (!m.Dead && JsMath.Hypot(m.X - p.X, m.Y - p.Y) > 5) { var ang = Math.Atan2(m.Y - p.Y, m.X - p.X); m.X = p.X + Math.Cos(ang) * 2; m.Y = p.Y + Math.Sin(ang) * 2; if (!w.Map.Walkable(m.X, m.Y)) { m.X = p.X + 0.8; m.Y = p.Y; } }   // 시험장 울타리
                    if (w.Time - botAt > 2) { bot = new CombatBot(); botAt = w.Time; }   // 제자리 판정으로 대상을 버리지 않게 (시험장은 안 움직여도 정상)
                    bot.Step(s); s.Update(BotRunner.STEP); w.Fx.Events.Clear(); }
                time += w.Time - t0; kills += WAVE_SIZE - w.Monsters.Count(m => !m.Dead);
            }
            return (time, kills);
        }

        [MenuItem("Tools/Bot/Weapon Form Calibrate")]
        public static void StartCalibrate() => Start(true);
        [MenuItem("Tools/Bot/Weapon Form Balance")]
        public static void StartMenu() => Start(false);
        public static void Start(bool cal = false)
        {
            if (Running) { Debug.Log($"[Bot] 무기 밸런스 진행 중 {at}/{jobs.Count}"); return; }
            calibrate = cal; jobs = Plan(cal); at = 0; started = DateTime.Now;
            File.Delete("docs/reports/bot/u0.17-weapons.done");
            EditorApplication.update += Tick;
            Debug.Log($"[Bot] 무기 밸런스 시작: {jobs.Count}판 (한 판 {LIMIT}초)");
        }

        static void Tick()
        {
            if (jobs == null) { EditorApplication.update -= Tick; return; }
            try
            {
                var j = jobs[at];
                CascadeEngine.NoImplicits = j.NoImp;
                if (j.Set == "on" || j.Set == "off")
                {
                    BotSetTools.ResetCounters();
                    var r = JObject.Parse(BotRunner.Run(j.Family, j.Depth, j.Seed, LIMIT, run => Departure.EquipWeapon(run, j.Base), st => { j.Overflow += st.QueueOverflow; j.Dropped += st.DamageCapped; j.Events += st.Events; }));
                    j.Kills = (double)r["kills"]; j.Time = Math.Max(1, (double)r["gameTime"]); j.Dead = (bool)r["dead"];
                }
                else { var a = Arena(j.Base, j.Depth, j.Seed); j.Time = a.time; j.Kills = a.kills; }
            }
            catch (Exception e) { Debug.LogException(e); }
            finally { CascadeEngine.NoImplicits = false; }
            at++;
            if (at % 20 == 0) Debug.Log($"[Bot] 무기 밸런스 {at}/{jobs.Count}");
            if (at < jobs.Count) return;
            EditorApplication.update -= Tick;
            var done = jobs; jobs = null;
            Debug.Log(calibrate ? Calibrate(done) : Report(done));
        }

        /// <summary>형태 보정 한 걸음: 형태 처치 시간 ÷ 계열 평균(깊이 1·3 평균)만큼 피해 보정을 곱으로 고친다 (−60%~+100%, 5% 단위 — 더 필요하면 고정 특성을 고친다) → weaponForms.json balance → Build Weapon Bases</summary>
        static string Calibrate(List<Job> all)
        {
            var path = "Assets/_Project/Data/weaponForms.json";
            var root = JObject.Parse(File.ReadAllText(path));
            var bal = root["balance"] as JObject ?? new JObject();
            var sb = new StringBuilder("[Bot] 형태 보정:");
            double worst = 0;
            foreach (var fam in all.GroupBy(j => j.Family))
            {
                var ratio = new Dictionary<string, double>();
                foreach (var d in new double[] { 1, 3 })
                {
                    var fd = fam.Where(j => j.Depth == d).ToList(); var avg = fd.GroupBy(j => j.Form).Average(g => Spk(g));
                    foreach (var g in fd.GroupBy(j => j.Form)) ratio[g.Key] = ratio.GetValueOrDefault(g.Key, 0) + Spk(g) / avg / 2;
                }
                foreach (var kv in ratio)
                {
                    worst = Math.Max(worst, Math.Abs(kv.Value - 1));
                    var old = (double?)bal[kv.Key] ?? 0;
                    var mul = (1 + old / 100) * kv.Value;   // 처치 시간 ∝ 1/피해
                    var nv = Math.Round(Math.Max(-60, Math.Min(100, (mul - 1) * 100)) / 5) * 5;
                    bal[kv.Key] = nv; sb.Append($" {kv.Key} {old}→{nv}");
                }
            }
            root["balance"] = bal;
            File.WriteAllText(path, root.ToString(Newtonsoft.Json.Formatting.Indented) + "\n");
            sb.Append($"\n  가장 큰 편차(전) {worst * 100:0}% · ").Append(WeaponBaseTools.Build());
            File.WriteAllText("docs/reports/bot/u0.17-weapons.done", "cal");
            return sb.ToString();
        }

        static double Spk(IEnumerable<Job> js) { var l = js.ToList(); return l.Sum(j => j.Time) / Math.Max(1, l.Sum(j => j.Kills)); }

        static string Report(List<Job> all)
        {
            var sb = new StringBuilder(); var bad = new List<string>();
            sb.AppendLine("# u0.17.0 무기 형태 밸런스 봇").AppendLine();
            sb.AppendLine($"`Tools/Bot/Weapon Form Balance` · 계열 5 × 형태 5 × 시드 {SEEDS.Length} × 깊이 1·3 (깊이 1 = T1, 깊이 3 = T3) · 처치 시간은 시험장(주력 = 형태의 가장 흔한 것, 근접 몬스터 {WAVE_SIZE}마리 × 파도 {WAVES}, 체력 ×{HP_MUL}, 플레이어 불사) · 예산은 실제 봇 판(깊이 3, {LIMIT}초, 시드 {BUDGET_SEEDS.Length}) · {all.Count}판 · {(DateTime.Now - started).TotalSeconds:0}초").AppendLine();
            sb.AppendLine("처치 시간 = 게임 시간 ÷ 처치 수 (초/처치, 낮을수록 빠름). 편차 = 같은 계열·깊이 형태 평균 대비.").AppendLine();
            foreach (var d in new double[] { 1, 3 })
            {
                sb.AppendLine($"## 깊이 {d} (T{(d == 1 ? 1 : 3)})").AppendLine();
                sb.AppendLine("| 계열 | 형태 | 바탕 | 처치 시간 | 편차 |").AppendLine("|---|---|---|---|---|");
                foreach (var fam in all.Where(j => j.Set == "form" && j.Depth == d).GroupBy(j => j.Family))
                {
                    var famAvg = fam.GroupBy(j => j.Form).Average(g => Spk(g));
                    foreach (var g in fam.GroupBy(j => j.Form))
                    {
                        var v = Spk(g); var dev = v / famAvg - 1;
                        if (Math.Abs(dev) > MAX_SPREAD) bad.Add($"깊이 {d} {g.Key}: {dev * 100:+0;-0}%");
                        sb.AppendLine($"| {fam.Key} | {WeaponForms.FormName(g.Key)} | {g.First().Base} | {v:0.00} | {dev * 100:+0;-0}%{(Math.Abs(dev) > MAX_SPREAD ? " ❌" : "")} |");
                    }
                }
                sb.AppendLine();
            }
            sb.AppendLine("## 단계 사다리 (깊이 3, 계열 첫 형태)").AppendLine();
            sb.AppendLine("| 계열 | T1 | T2 | T3 | T4 |").AppendLine("|---|---|---|---|---|");
            foreach (var fam in all.Where(j => j.Set.StartsWith("tier")).GroupBy(j => j.Family))
            {
                var v = Enumerable.Range(1, 4).Select(t => Spk(fam.Where(j => j.Set == "tier" + t))).ToList();
                for (int t = 1; t < 4; t++) if (v[t] >= v[t - 1]) bad.Add($"{fam.Key}: T{t + 1} 처치 시간이 T{t}보다 길다 ({v[t]:0.00} ≥ {v[t - 1]:0.00})");
                sb.AppendLine($"| {fam.Key} | " + string.Join(" | ", v.Select(x => x.ToString("0.00"))) + " |");
            }
            sb.AppendLine();
            double ovOn = all.Where(j => j.Set == "on").Sum(j => j.Overflow + j.Dropped), ovOff = all.Where(j => j.Set == "off").Sum(j => j.Overflow + j.Dropped);
            double evOn = all.Where(j => j.Set == "on").Sum(j => j.Events), evOff = all.Where(j => j.Set == "off").Sum(j => j.Events);
            sb.AppendLine("## 고정 특성과 연쇄 예산").AppendLine();
            sb.AppendLine("| | 연쇄 타격 | 예산 초과 (대기열 넘침 + 프레임 피해 상한) |").AppendLine("|---|---|---|");
            sb.AppendLine($"| 고정 특성 끔 | {evOff} | {ovOff} |").AppendLine($"| 고정 특성 켬 | {evOn} | {ovOn} |").AppendLine();
            if (ovOn > ovOff) bad.Add($"예산 초과 증가 {ovOff} → {ovOn}");
            sb.AppendLine("## 판정").AppendLine();
            sb.AppendLine(bad.Count == 0 ? "- 형태 편차 ±15% 안 · 단계가 오를수록 빨라짐 · 예산 초과 증가 없음 ✅" : "- ❌ " + string.Join("\n- ❌ ", bad));
            Directory.CreateDirectory("docs/reports/bot");
            File.WriteAllText("docs/reports/bot/u0.17-weapons.md", sb.ToString());
            File.WriteAllText("docs/reports/bot/u0.17-weapons.json", Newtonsoft.Json.JsonConvert.SerializeObject(all, Newtonsoft.Json.Formatting.Indented));
            File.WriteAllText("docs/reports/bot/u0.17-weapons.done", bad.Count.ToString());
            return (bad.Count == 0 ? "[Bot] 무기 밸런스 OK" : $"[Bot] 무기 밸런스 문제 {bad.Count}건") + " — docs/reports/bot/u0.17-weapons.md";
        }
    }
}
