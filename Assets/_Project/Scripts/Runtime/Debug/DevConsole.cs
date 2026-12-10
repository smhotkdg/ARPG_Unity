// u0.13.0 치트 콘솔 (` 키, 에디터·개발 빌드만): 명령 표 · 실행 · 자동완성 · 기록. 화면은 DebugPanelView, 연결은 DebugPresenter.
// 순수 C# (UI 없음) — 명령은 GameRunner·Sim 공개 함수만 부른다. Sim 규칙 코드는 바꾸지 않는다.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core;
using Game.Sim;

namespace Game.Runtime
{
    public class DevConsole
    {
        public class Cmd
        {
            public string Name, Args, Help;
            public Func<string[], string> Run;
            /// <summary>인자 자동완성 후보 (인자 위치 → 후보)</summary>
            public Func<int, IEnumerable<string>> Complete;
        }

        public static bool Allowed => DataTools.Allowed;
        readonly Func<GameRunner> runner;
        readonly Dictionary<string, Cmd> cmds = new Dictionary<string, Cmd>();
        readonly List<string> history = new List<string>();
        int histPos = -1;
        public readonly List<string> Log = new List<string>();
        public const int MAX_LOG = 60, MAX_HISTORY = 50;
        /// <summary>무적 (매 프레임 체력·마나를 채운다 — Sim 피해 계산은 그대로)</summary>
        public bool God;
        /// <summary>`perf` 측정기</summary>
        public readonly PerfMeter Perf = new PerfMeter();

        public DevConsole(Func<GameRunner> runner)
        {
            this.runner = runner;
            Add("perf", "[초=5]", "프레임 시간·GC 할당 재기 (F1 패널을 접고 재면 패널 글자 할당이 빠진다)", a => { Perf.Start(Num(a, 0, 5), r => Write("perf: " + r)); return $"{Num(a, 0, 5)}초 재는 중…"; });
            Add("help", "[명령]", "명령 목록 / 설명", a => a.Length > 0 && cmds.TryGetValue(a[0], out var c) ? $"{c.Name} {c.Args} — {c.Help}" : string.Join("\n", cmds.Values.Select(c => $"{c.Name} {c.Args} — {c.Help}")), i => i == 0 ? cmds.Keys : null);
            Add("item", "<베이스id|rune:<룬id>|unique> [희귀도] [개수]", "아이템을 발밑에 떨어뜨린다 (희귀도 normal·magic·rare·unique, 석판 = rune:)", Item,
                i => i == 0 ? GameData.BASES.Select(b => b.Id).Concat(GameData.RUNES.Select(r => "rune:" + r.Id)).Append("unique") : i == 1 ? new[] { "normal", "magic", "rare", "unique" } : null);
            Add("spawn", "<몬스터id> [수]", "몬스터를 근처에 소환", a => Spawn(a, false), i => i == 0 ? GameData.MONSTERS.Where(m => m.Behavior != "boss").Select(m => m.Id) : null);
            Add("boss", "[보스id]", "보스를 근처에 소환", a => Spawn(a, true), i => i == 0 ? GameData.MONSTERS.Where(m => m.Behavior == "boss").Select(m => m.Id) : null);
            Add("next", "", "다음 맵(구역)", a => Sess(s => { s.GotoNextMap(); return "다음 맵"; }));
            Add("depth", "<층>", "그 층까지 내려간다 (지금보다 깊게만)", Depth);
            Add("gold", "<양>", "골드 (원정 중이면 이번 판, 아니면 은행)", Gold);
            Add("god", "[on|off]", "무적 (체력·마나 매 프레임 채움)", a => { God = a.Length == 0 ? !God : a[0] == "on"; return "무적 " + (God ? "켬" : "끔"); }, i => i == 0 ? new[] { "on", "off" } : null);
            Add("reveal", "", "지도 전체 밝히기", a => Sess(Reveal));
            Add("time", "<배율>", "시간 배율 (0.1~4)", a => { var g = runner(); if (g == null) return "게임 없음"; g.TimeScale = Math.Max(0.1, Math.Min(4, Num(a, 0, 1))); return $"시간 ×{g.TimeScale:0.##}"; }, i => i == 0 ? new[] { "0.25", "0.5", "1", "2" } : null);
            Add("killall", "", "살아 있는 몬스터 모두 처치", a => Sess(s => { int n = 0; foreach (var m in s.World.Monsters.ToList()) if (!m.Dead && m.Breakable == null) { s.World.DamageMonster(m, 1e9); n++; } return $"{n}마리 처치"; }));
            Add("levelup", "[번]", "레벨업 (여러 번 가능)", a => Sess(s => { var n = (int)Num(a, 0, 1); for (int k = 0; k < n; k++) s.GainXp(StatCalc.XpToNext(s.Run.Level) - s.Run.Xp + 0.01); return $"레벨 {s.Run.Level}"; }));
            Add("reload", "", "데이터 다시 읽기 (F5와 같음)", a => DataTools.Reload());
            Add("heal", "", "체력·마나 채우기", a => Sess(s => { var p = s.World.Player; p.Hp = p.MaxHp; p.Mana = p.Stats?.MaxMana ?? p.Mana; return "회복"; }));
            Add("cascade", "<깊이> [원소] [종류]", "u0.15.0 연쇄 연출 데모 (화면만): 가까운 몬스터를 차례로 잇는다. 종류 lightning·chain·bounce·spread·detonate", Cascade,
                i => i == 1 ? new[] { "lightning", "fire", "cold", "poison", "bleed", "curse", "light", "earth" } : i == 2 ? new[] { "lightning", "chain", "bounce", "spread", "detonate" } : null);
            Add("combo", "<이름> [first]", "u0.15.0 조합 배너 데모", a => Sess(s => { s.World.Fx.Combo(a.Length > 0 ? a[0].Replace('_', ' ') : "천둥 사슬", a.Length > 1 && a[1] == "first", "#ffd21a"); return "배너"; }));
            Add("combodemo", "<조합id>", "u0.16.0 조합을 실제 연쇄로 터뜨린다 (근처 몬스터 필요 — spawn 먼저)", ComboDemo, i => i == 0 ? CascadeData.COMBOS.Select(c => c.Id) : null);
            Add("weapon", "<무기 바탕id>", "u0.17.0 무기를 바로 든다 (주력 = 형태의 가장 흔한 것)", Weapon, i => i == 0 ? GameData.BASES.Where(b => b.Slot == "weapon").Select(b => b.Id) : null);
            Add("relic", "<유물id>", "u0.16.0 유물을 바로 장착 (무기는 무기 칸, 반지는 빈 반지 칸)", Relic, i => i == 0 ? GameData.UNIQUES.Where(u => u.Relic == true).Select(u => u.Id) : null);
            Add("monsterhp", "<배>", "살아 있는 몬스터 체력 배율 (캡처·연쇄 시험용)", a => Sess(s => { var k = Num(a, 0, 10); int n = 0; foreach (var m in s.World.Monsters) if (!m.Dead && m.Breakable == null) { m.MaxHp *= k; m.Hp *= k; n++; } return $"{n}마리 체력 ×{k}"; }));
            Add("despawn", "", "몬스터를 드랍 없이 모두 치운다 (캡처용)", a => Sess(s => { int n = 0; foreach (var m in s.World.Monsters) if (!m.Dead && m.Breakable == null && !m.IsBoss) { m.Dead = true; m.View.Destroyed = true; n++; } s.World.Monsters.RemoveAll(m => m.Dead); return $"{n}마리 치움"; }));
            Add("codex", "[탭]", "도감 열기 (runewords·resonance·runes·reactions·combos·weapons)", a => { var g = runner(); if (g?.Ui?.Codex == null) return "UI 없음"; g.Ui.Codex.ShowTab(a.Length > 0 ? a[0] : "combos"); return "도감"; }, i => i == 0 ? new[] { "combos", "reactions", "runewords", "resonance", "runes", "weapons" } : null);
            Add("cascadestats", "", "u0.16.0 이번 맵 연쇄 통계", a => Sess(s => { var t = s.World.Cascade.Stats; return $"연쇄 {t.Cascades} · 타격 {t.Events} · 최대 깊이 {t.MaxDepth} · 깊이 한도 {t.DepthCapped} · 자식 한도 {t.ChildCapped} · 간격 {t.CooldownSkips} · 피해 상한 {t.DamageCapped} · 넘침 {t.QueueOverflow} · 조합 {t.Combos}"; }));
            Add("lab", "<스킬A> [스킬B]", "u0.18.0 상호작용 실험실: 앞쪽 4칸에 두 스킬을 겹쳐 쓴다 (마나·쿨타임 무시, 근처 몬스터 있으면 대상)", Lab,
                i => i <= 1 ? GameData.SKILLS.Where(k => k.Kind == "active").Select(k => k.Id) : null);
            Add("interact", "<규칙id|all>", "u0.18.0 상호작용 규칙을 실제 오브젝트로 일으킨다 (앞쪽 3칸)", Interact,
                i => i == 0 ? InteractData.RULES.Select(r => r.Id).Concat(new[] { "all", "ten_plagues" }) : null);
            Add("objclear", "", "u0.18.0 스킬 오브젝트를 모두 치운다 (캡처용)", a => Sess(s => { var n = s.World.Interact.Objects.Count; foreach (var o in s.World.Interact.Objects) o.Dead = true; return $"{n}개 치움"; }));
            Add("relicfx", "", "u0.18.0 장착한 유물 훅을 한 번씩 (주력 타격·구르기·구급 상자·처치)", a => Sess(s =>
            {
                var w = s.World; Monster near = null; double best = 1e9;
                foreach (var m in w.Monsters) if (!m.Dead && m.Breakable == null) { var d = JsMath.Hypot(m.X - w.Player.X, m.Y - w.Player.Y); if (d < best) { best = d; near = m; } }
                if (near != null) { w.Interact.OnMainHit(near); w.Interact.OnKill(near); }
                w.Interact.OnDash(); w.Interact.OnPotion();
                return $"유물 훅 · 오브젝트 {w.Interact.Objects.Count}";
            }));
            Add("interactstats", "", "u0.18.0 이번 맵 상호작용 통계", a => Sess(s => { var t = s.World.Interact.Stats; return $"오브젝트 {s.World.Interact.Objects.Count}(최대 {t.MaxObjects}) · 상호작용 {t.Fired} · 같은 쌍 간격 {t.PairSkips} · 깊이 한도 {t.DepthCapped} · 프레임 한도 {t.FrameCapped} · 상한 밀어냄 {t.Evicted} · 낙뢰 {t.Strikes}\n" + string.Join(" ", t.Rules.Select(kv => kv.Key + "×" + kv.Value)); }));
            Add("clear", "", "기록 지우기", a => { Log.Clear(); return null; });
        }

        void Add(string name, string args, string help, Func<string[], string> run, Func<int, IEnumerable<string>> complete = null) =>
            cmds[name] = new Cmd { Name = name, Args = args, Help = help, Run = run, Complete = complete };
        public IEnumerable<Cmd> Commands => cmds.Values;

        // ---------------- 실행 ----------------
        public string Execute(string line)
        {
            line = (line ?? "").Trim();
            if (line.Length == 0) return null;
            if (history.Count == 0 || history[history.Count - 1] != line) { history.Add(line); if (history.Count > MAX_HISTORY) history.RemoveAt(0); }
            histPos = -1;
            Write("> " + line);
            var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (!cmds.TryGetValue(parts[0].ToLowerInvariant(), out var c)) { Write($"모르는 명령: {parts[0]} (help)"); return null; }
            string res;
            try { res = c.Run(parts.Skip(1).ToArray()); }
            catch (Exception e) { res = "오류: " + e.Message; }
            if (res != null) Write(res);
            return res;
        }
        void Write(string s) { foreach (var l in s.Split('\n')) Log.Add(l); while (Log.Count > MAX_LOG) Log.RemoveAt(0); }

        // ---------------- 기록 ----------------
        /// <summary>위(−1)·아래(+1)로 기록을 고른다. 끝을 지나면 빈 줄</summary>
        public string History(int dir)
        {
            if (history.Count == 0) return null;
            if (histPos < 0) histPos = history.Count;
            histPos = Math.Max(0, Math.Min(history.Count, histPos + dir));
            return histPos >= history.Count ? "" : history[histPos];
        }
        public IReadOnlyList<string> HistoryLines => history;

        // ---------------- 자동완성 ----------------
        /// <summary>지금 입력의 마지막 낱말 후보 (최대 n개)</summary>
        public List<string> Suggest(string line, int n = 8)
        {
            line ??= "";
            var parts = line.Split(' ');
            var last = parts[parts.Length - 1].ToLowerInvariant();
            IEnumerable<string> pool;
            if (parts.Length == 1) pool = cmds.Keys;
            else if (cmds.TryGetValue(parts[0].ToLowerInvariant(), out var c) && c.Complete != null) pool = c.Complete(parts.Length - 2) ?? Enumerable.Empty<string>();
            else pool = Enumerable.Empty<string>();
            return pool.Where(x => x.ToLowerInvariant().StartsWith(last)).OrderBy(x => x.Length).ThenBy(x => x, StringComparer.Ordinal).Take(n).ToList();
        }
        /// <summary>Tab: 후보가 하나면 채우고, 여럿이면 공통 앞부분까지</summary>
        public string Complete(string line)
        {
            line ??= "";
            var all = Suggest(line, 500);
            if (all.Count == 0) return line;
            var parts = line.Split(' ');
            string pick = all.Count == 1 ? all[0] + " " : CommonPrefix(all);
            if (pick.Length < parts[parts.Length - 1].Length) return line;
            parts[parts.Length - 1] = pick;
            return string.Join(" ", parts);
        }
        static string CommonPrefix(List<string> xs)
        {
            var p = xs[0];
            foreach (var x in xs) { int i = 0; while (i < p.Length && i < x.Length && char.ToLowerInvariant(p[i]) == char.ToLowerInvariant(x[i])) i++; p = p.Substring(0, i); }
            return p;
        }

        // ---------------- 명령 ----------------
        static double Num(string[] a, int i, double def) => a.Length > i && double.TryParse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;
        string Sess(Func<GameSession, string> f) { var s = runner()?.Session; return s == null ? "원정 중이 아님" : f(s); }
        string ComboDemo(string[] a) => Sess(s =>
        {
            var c = a.Length > 0 ? CascadeData.GetCombo(a[0]) : CascadeData.COMBOS.FirstOrDefault();
            if (c == null) return "모르는 조합";
            var p = s.World.Player; Monster near = null; double bd = 1e9;
            foreach (var m in s.World.Monsters) { if (m.Dead || m.Breakable != null) continue; var d = JsMath.Hypot(m.X - p.X, m.Y - p.Y); if (d < bd) { bd = d; near = m; } }
            if (near == null) return "근처에 몬스터가 없음 (spawn)";
            s.World.Cascade.Demo(c, near);
            return $"조합 데모: {c.Name}";
        });
        string Weapon(string[] a) => Sess(s =>
        {
            if (a.Length == 0) return "무기 바탕 id";
            var b = GameData.BASES.FirstOrDefault(x => x.Id == a[0] && x.Slot == "weapon"); if (b == null) return "모르는 무기";
            var mains = WeaponForms.MainsOf(b);
            Departure.EquipWeapon(s.Run, b.Id, mains != null && mains.Count > 0 ? mains.OrderByDescending(kv => kv.Value).First().Key : null);
            s.OnEquipmentChanged();
            return $"{b.Name} ({WeaponForms.Describe(b) ?? b.WeaponType})";
        });
        /// <summary>플레이어가 보는 쪽 n칸 앞</summary>
        static Vec Ahead(GameSession s, double n) { var p = s.World.Player; var d = s.Ctrl.AimDir(); return new Vec(p.X + d.X * n, p.Y + d.Y * n); }
        string Lab(string[] a) => Sess(s =>
        {
            if (a.Length == 0) return "lab <스킬A> [스킬B]";
            var at = Ahead(s, 4); var r = s.Ctrl.Runner; var w = s.World;
            Monster near = null; double best = 6;
            foreach (var m in w.Monsters) if (!m.Dead && m.Breakable == null) { var d = JsMath.Hypot(m.X - at.X, m.Y - at.Y); if (d < best) { best = d; near = m; } }
            var used = new List<string>();
            foreach (var id in a.Take(2))
            {
                if (GameData.SKILLS.All(k => k.Id != id)) return "모르는 스킬: " + id;
                r.CastActive(id, near, near != null ? near.Pos : at); used.Add(id);
            }
            return $"{string.Join(" + ", used)} → ({at.X:0.#},{at.Y:0.#}) · 오브젝트 {w.Interact.Objects.Count}";
        });
        string Interact(string[] a) => Sess(s =>
        {
            if (a.Length == 0) return "interact <규칙id|all>";
            var at = Ahead(s, 3); var ids = a[0] == "all" ? InteractData.RULES.Select(x => x.Id).ToList() : new List<string> { a[0] };
            int k = 0;
            foreach (var id in ids) { var o = at; if (ids.Count > 1) o = new Vec(at.X + (k % 5) * 3 - 6, at.Y + (k / 5) * 3 - 4); s.World.Interact.Demo(id, o.X, o.Y); k++; }
            return $"{ids.Count}개 · 일어난 것 {s.World.Interact.Stats.Fired}";
        });
        string Relic(string[] a) => Sess(s =>
        {
            if (a.Length == 0) return "유물 id";
            var u = GameData.UNIQUES.FirstOrDefault(x => x.Id == a[0] && x.Relic == true); if (u == null) return "모르는 유물";
            var it = Items.CreateRelic(new Rng(7), 99, u.Id);
            var slot = GameData.GetBase(u.Base).Slot;
            var eq = s.Run.Equipment;
            var key = slot == "weapon" ? "weapon" : slot == "ring" ? (eq.Get("ring1") == null || Items.IsRelic(eq.Get("ring2")) ? "ring1" : "ring2") : slot;
            eq[key] = it; if (key == "weapon" && Weapons.IsTwoHanded(it)) eq["shield"] = null;
            s.OnEquipmentChanged();
            return $"{u.Name} → {key}";
        });

        /// <summary>매 프레임 (무적)</summary>
        public void Tick()
        {
            Perf.Tick();
            if (!God) return;
            var p = runner()?.Session?.World?.Player; if (p == null) return;
            p.Hp = p.MaxHp; if (p.Stats != null) p.Mana = p.Stats.MaxMana;
        }

        string Item(string[] a) => Sess(s =>
        {
            if (a.Length == 0) return "사용법: item <베이스id|rune:<룬id>|unique> [희귀도] [개수]";
            var n = (int)Math.Max(1, Math.Min(20, Num(a, 2, 1)));
            var made = new List<string>();
            for (int k = 0; k < n; k++)
            {
                Item it;
                if (a[0].StartsWith("rune:"))
                {
                    var id = a[0].Substring(5);
                    if (GameData.RUNES.All(r => r.Id != id)) return "모르는 룬: " + id;
                    it = Items.CreateRune(id);
                }
                else
                {
                    var rarity = a.Length > 1 ? a[1] : a[0] == "unique" ? "unique" : "rare";
                    if (a[0] != "unique" && GameData.BASES.All(b => b.Id != a[0])) return "모르는 베이스: " + a[0];
                    it = Items.GenerateItem(World.MathRandom, new GenOptions { BaseId = a[0] == "unique" ? null : a[0], Rarity = rarity, Depth = s.Run.Depth });
                }
                s.DropItemToGround(it); made.Add(it is EquipItem e ? e.Name ?? e.BaseId : a[0]);
            }
            return "떨어뜨림: " + string.Join(", ", made);
        });

        string Spawn(string[] a, bool boss) => Sess(s =>
        {
            var w = s.World; var p = w.Player;
            var list = GameData.MONSTERS.Where(m => (m.Behavior == "boss") == boss).ToList();
            if (list.Count == 0) return "몬스터 없음";
            var id = a.Length > 0 ? a[0] : list[0].Id;
            if (list.All(m => m.Id != id)) return "모르는 " + (boss ? "보스" : "몬스터") + ": " + id;
            var n = boss ? 1 : (int)Math.Max(1, Math.Min(60, Num(a, 1, 1)));
            int made = 0;
            for (int k = 0; k < n * 6 && made < n; k++)
            {
                var ang = k * 2.39996; var r = 2 + 0.35 * k;
                double x = p.X + Math.Cos(ang) * r, y = p.Y + Math.Sin(ang) * r;
                if (!w.Map.IsFloor((int)Math.Round(x), (int)Math.Round(y))) continue;
                w.SpawnMonster(id, new Vec(x, y)); made++;
            }
            return $"{id} ×{made}";
        });

        string Depth(string[] a) => Sess(s =>
        {
            var to = Num(a, 0, s.Run.Depth + 1);
            if (to <= s.Run.Depth) return $"지금 지하 {s.Run.Depth}층 — 더 깊은 층만";
            var g = runner(); int guard = 0;
            while (g.Session != null && g.Session.Run.Depth < to && guard++ < 20) g.Session.GoDeeper();
            return $"지하 {g.Session?.Run.Depth}층";
        });

        string Gold(string[] a)
        {
            var g = runner(); if (g == null) return "게임 없음";
            var n = Num(a, 0, 1000);
            if (g.Session != null) { g.Session.Run.Gold += n; return $"이번 판 골드 {g.Session.Run.Gold:0}"; }
            g.Profile.Gold += n; g.Persist(); g.Ui?.Town?.Render(); return $"은행 골드 {g.Profile.Gold:0}";
        }

        static string Reveal(GameSession s)
        {
            var m = s.World.Map; var R = Math.Max(1, (int)MinimapModel.RevealRadius);
            for (int y = 0; y < m.Height; y += R) for (int x = 0; x < m.Width; x += R) s.Minimap.Reveal(new Vec(x, y));
            return "지도 밝힘";
        }
    
        /// <summary>연쇄 데모: 플레이어 → 가까운 몬스터 → 그다음 가까운 몬스터 … 깊이만큼 (몬스터가 모자라면 주변 점)</summary>
        string Cascade(string[] a) => Sess(s =>
        {
            var w = s.World; int depth = Math.Max(1, Math.Min(20, (int)Num(a, 0, 5)));
            var el = a.Length > 1 ? a[1] : "lightning"; var kind = a.Length > 2 ? a[2] : el == "lightning" ? "lightning" : "chain";
            double x = w.Player.X, y = w.Player.Y; var used = new HashSet<object>();
            for (int d = 1; d <= depth; d++)
            {
                Game.Sim.Actor best = null; double bd = 1e9;
                foreach (var m in w.Monsters) if (!m.Dead && m.Breakable == null && !used.Contains(m)) { var dd = (m.X - x) * (m.X - x) + (m.Y - y) * (m.Y - y); if (dd < bd) { bd = dd; best = m; } }
                double nx, ny;
                if (best != null) { used.Add(best); nx = best.X; ny = best.Y; }
                else { var ang = d * 2.4; nx = w.Player.X + Math.Cos(ang) * (1.5 + d * 0.4); ny = w.Player.Y + Math.Sin(ang) * (1.5 + d * 0.4); }
                w.Fx.CascadeHop(x, y, nx, ny, 30, d, el, kind, d - 1);
                x = nx; y = ny;
            }
            return $"연쇄 ×{depth} ({el}, {kind})";
        });
}
}
