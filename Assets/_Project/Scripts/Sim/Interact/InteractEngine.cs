// u0.18.0 스킬 오브젝트 상호작용 엔진 (World.Interact).
// 매 프레임: 오브젝트 갱신(Objects.cs) → 겹침 찾기(오브젝트끼리 · 투사체 · 상태 이상 적) → 규칙(Rules.cs).
// 순간 접촉(낙뢰·폭발·연쇄 타격)은 Touch로 들어온다. 안전장치: 종류별 상한(오래된 것부터 지움) · 같은 쌍 재발동 간격 ·
// 프레임당 상호작용 수 · 깊이(상호작용마다 +1, 연쇄 최대 깊이에서 멈춤). 무작위는 전역 rng만 (결정적).
using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Sim
{
    public partial class InteractEngine
    {
        static Rng rng => GlobalRng.Instance;
        readonly World w;
        /// <summary>피해 계산 (SkillRunner가 만들 때 연결)</summary>
        public SkillRunner Runner;
        public readonly List<SkillObject> Objects = new List<SkillObject>();
        public readonly InteractStats Stats = new InteractStats();
        /// <summary>상호작용이 일어남 (규칙 id)</summary>
        public event Action<string> Fired;
        /// <summary>밸런스 비교용: 끄면 상호작용이 일어나지 않는다 (오브젝트는 그대로)</summary>
        [ResetOnPlay] public static bool Disabled;

        readonly Dictionary<(int, int, int), double> pairCd = new Dictionary<(int, int, int), double>();
        readonly List<(InteractRuleDef rule, bool swapped)> match = new List<(InteractRuleDef, bool)>();
        readonly HashSet<string> projTags = new HashSet<string>();
        readonly List<(Monster m, HashSet<string> tags)> monTags = new List<(Monster, HashSet<string>)>();
        readonly List<HashSet<string>> tagPool = new List<HashSet<string>>();
        double frameT = -1; int framePairs, frameTouches; double nextPrune;

        /// <summary>도구용: 새 엔진이 생길 때마다 그 World를 알린다 (밸런스 봇이 맵마다 통계를 모은다)</summary>
        [ResetOnPlay] public static Action<World> Spy;
        public InteractEngine(World world) { w = world; Spy?.Invoke(world); }
        public int Count => Objects.Count;

        // ---------------------------------------------------------------- 추가 · 상한
        public SkillObject Add(SkillObject o)
        {
            o.Born = w.Time;
            if (o.NextTick <= 0) o.NextTick = w.Time + Math.Min(0.15, o.TickEvery);
            var cap = InteractData.Cap(o.Kind); var grp = InteractData.CapGroup(o.Kind);
            int n = 0; foreach (var x in Objects) if (!x.Dead && InteractData.CapGroup(x.Kind) == grp) n++;
            for (int i = 0; i < Objects.Count && n >= cap; i++)
            {
                var x = Objects[i];
                if (x.Dead || InteractData.CapGroup(x.Kind) != grp) continue;
                Expire(x, true); n--; Stats.Evicted++;
            }
            Objects.Add(o);
            Stats.Spawned[o.Kind] = (Stats.Spawned.TryGetValue(o.Kind, out var c) ? c : 0) + 1;
            var alive = 0; foreach (var x in Objects) if (!x.Dead) alive++;
            if (alive > Stats.MaxObjects) Stats.MaxObjects = alive;
            return o;
        }
        public int CountOf(string kindOrGroup) { int n = 0; foreach (var x in Objects) if (!x.Dead && (x.Kind == kindOrGroup || InteractData.CapGroup(x.Kind) == kindOrGroup)) n++; return n; }
        public void Clear() { Objects.Clear(); pairCd.Clear(); }

        // ---------------------------------------------------------------- 매 프레임
        public void Update(double dt)
        {
            RelicTick(dt);
            if (Objects.Count == 0) return;
            if (frameT != w.Time) { frameT = w.Time; framePairs = 0; frameTouches = 0; }
            for (int i = 0; i < Objects.Count; i++)
            {
                var o = Objects[i];
                if (o.Dead) continue;
                if (w.Time >= o.Until) { Expire(o, false); continue; }
                Tick(o, dt);
            }
            if (!Disabled) Pairs();
            var anyDead = false; foreach (var o in Objects) if (o.Dead) { anyDead = true; break; }
            if (anyDead) Objects.RemoveAll(o => o.Dead);
            if (w.Time >= nextPrune) { nextPrune = w.Time + 2; Prune(); }
        }
        readonly List<(int, int, int)> pruneBuf = new List<(int, int, int)>();
        void Prune() { pruneBuf.Clear(); foreach (var kv in pairCd) if (kv.Value < w.Time) pruneBuf.Add(kv.Key); foreach (var k in pruneBuf) pairCd.Remove(k); }

        void Pairs()
        {
            // 오브젝트끼리
            for (int i = 0; i < Objects.Count; i++)
            {
                var a = Objects[i]; if (a.Dead) continue;
                for (int j = i + 1; j < Objects.Count; j++)
                {
                    var b = Objects[j]; if (b.Dead || a.Dead) continue;
                    if (!Overlap(a, b)) continue;
                    var ms = Matches(a.Tags, b.Tags);
                    for (int k = 0; k < ms.Length && !a.Dead && !b.Dead; k++)
                    {
                        var (r, sw) = ms[k];
                        if (sw) TryFire(r, b, Src(a)); else TryFire(r, a, Src(b));
                    }
                }
            }
            // 내 투사체 (태그 projectile + 원소)
            var prs = w.PlayerProjectiles; var prN = prs.Count;   // 프리즘이 새 투사체를 더해도 이번 프레임은 원래 것만
            for (int q = 0; q < prN && q < prs.Count; q++)
            {
                var pr = prs[q];
                if (pr.Ended) continue;
                projTags.Clear(); projTags.Add("projectile"); if (pr.Element != null) projTags.Add(pr.Element);
                for (int i = 0; i < Objects.Count; i++)
                {
                    var a = Objects[i]; if (a.Dead) continue;
                    if (Dist(a, pr.X, pr.Y) > a.R + pr.Width) continue;
                    foreach (var (r, sw) in Matches(a.Tags, projTags)) if (!sw && !pr.Ended) TryFire(r, a, new InteractSource { Proj = pr, X = pr.X, Y = pr.Y, Tags = projTags, Depth = pr.Reflect, Key = "p" });
                }
            }
            // 상태 이상 적 (불타는 적 = fire, 젖은 적 = puddle_water …)
            monTags.Clear(); int pi = 0;
            foreach (var m in w.Monsters)
            {
                if (m.Dead || m.Breakable != null) continue;
                var st = w.Cascade.StatusSet(m); if (st.Count == 0) continue;
                if (pi >= tagPool.Count) tagPool.Add(new HashSet<string>());
                var set = tagPool[pi++]; InteractData.StatusTags(st, set);
                if (set.Count > 0) monTags.Add((m, set));
            }
            if (monTags.Count == 0) return;
            for (int i = 0; i < Objects.Count; i++)
            {
                var a = Objects[i]; if (a.Dead) continue;
                foreach (var (m, tags) in monTags)
                {
                    if (m.Dead || a.Dead) continue;
                    if (Dist(a, m.X, m.Y) > a.R + m.Radius) continue;
                    var ms = Matches(a.Tags, tags);
                    for (int k = 0; k < ms.Length && !a.Dead; k++)
                    {
                        var (r, sw) = ms[k];
                        var src = new InteractSource { Mon = m, X = m.X, Y = m.Y, Tags = tags, Depth = 0, Key = "m" };
                        if (!sw) TryFire(r, a, src);
                        else TryFireOnMonster(r, m, a);   // 젖은 적(= 물) + 번개 오브젝트 → 전도
                    }
                }
            }
        }

        static readonly (InteractRuleDef, bool)[] NONE = new (InteractRuleDef, bool)[0];
        /// <summary>맞는 규칙 (겹쳐 불려도 안전한 사본, 없으면 할당 없음)</summary>
        (InteractRuleDef rule, bool swapped)[] Matches(ICollection<string> x, ICollection<string> y)
        {
            InteractData.Match(x, y, match);
            return match.Count == 0 ? NONE : match.ToArray();
        }

        InteractSource Src(SkillObject o) => new InteractSource { Obj = o, X = o.X, Y = o.Y, Tags = o.Tags, Depth = o.Depth, Key = "o" };
        static int SrcId(InteractSource s) => s.Obj != null ? s.Obj.Id : s.Mon != null ? 1_000_000 + s.Mon.Id : s.Proj != null ? 2_000_000 + s.Proj.Id : -1;

        /// <summary>순간 접촉: 낙뢰·폭발·연쇄 타격이 (x,y) 반경 r에 닿았다. tags = fire·lightning·explosion·meteor …</summary>
        public void Touch(double x, double y, double r, int depth, params string[] tags)
        {
            if (Objects.Count == 0 || Disabled) return;
            if (frameT != w.Time) { frameT = w.Time; framePairs = 0; frameTouches = 0; }
            if (frameTouches >= InteractData.TouchPerFrame) { Stats.FrameCapped++; return; }
            frameTouches++; Stats.Touches++;
            var touchTags = new HashSet<string>(tags);   // 폭발 → 접촉 → 폭발처럼 겹쳐 불려도 섞이지 않게 호출마다 따로
            for (int i = 0; i < Objects.Count; i++)
            {
                var a = Objects[i]; if (a.Dead) continue;
                if (Dist(a, x, y) > a.R + r) continue;
                var ms = Matches(a.Tags, touchTags);
                for (int k = 0; k < ms.Length && !a.Dead; k++)
                {
                    var (rule, sw) = ms[k];
                    if (!sw) TryFire(rule, a, new InteractSource { X = x, Y = y, Tags = touchTags, Depth = depth, Key = "t" });
                }
            }
        }

        // ---------------------------------------------------------------- 발동
        int RuleIndex(InteractRuleDef r) => InteractData.RULES.IndexOf(r);
        public int MaxDepth() => w.Cascade.MaxDepthNow();

        bool Gate(InteractRuleDef r, int aId, int srcId, int depth, out int newDepth)
        {
            newDepth = depth;
            if (framePairs >= InteractData.PerFrame) { Stats.FrameCapped++; return false; }
            var key = (aId, srcId, RuleIndex(r));
            if (pairCd.TryGetValue(key, out var until) && until > w.Time) { Stats.PairSkips++; return false; }
            pairCd[key] = w.Time + InteractData.PairCooldown;
            if (depth > MaxDepth()) { Stats.DepthCapped++; return false; }
            framePairs++;
            return true;
        }

        void TryFire(InteractRuleDef r, SkillObject a, InteractSource b)
        {
            if (a.Dead || (b.Obj != null && b.Obj.Dead)) return;
            if (!Applicable(r, a, b)) return;
            var depth = Math.Max(a.Depth, b.Depth) + 1;
            if (!Gate(r, a.Id, SrcId(b), depth, out _)) return;
            a.Depth = depth;
            Apply(r, a, b);
            Note(r.Id, a.X, a.Y);
        }

        /// <summary>젖은 적이 규칙의 a(물) 쪽일 때: 번개 오브젝트가 닿으면 그 적 자리에서 전도</summary>
        void TryFireOnMonster(InteractRuleDef r, Monster m, SkillObject other)
        {
            if (r.Id != "conduction_field") return;
            var depth = other.Depth + 1;
            if (!Gate(r, 1_000_000 + m.Id, other.Id, depth, out _)) return;
            ConductAt(m.X, m.Y, r.P("wetRadius", 3), r, other.SkillId, depth, true);
            Note(r.Id, m.X, m.Y);
        }

        /// <summary>상호작용 기록: 연출 · 통계 · 조합(처음이면 배너와 도감)</summary>
        public void Note(string id, double x, double y)
        {
            Stats.Fired++;
            Stats.Rules[id] = (Stats.Rules.TryGetValue(id, out var c) ? c : 0) + 1;
            var key = "i:" + id;
            w.CombatStats.Reactions[key] = (w.CombatStats.Reactions.TryGetValue(key, out var c2) ? c2 : 0) + 1;
            var r = InteractData.Get(id);
            var name = r?.Name ?? CascadeData.GetCombo(id)?.Name ?? id;
            var col = r?.Color ?? CascadeData.GetCombo(id)?.Color ?? "#ffffff";
            w.Fx.Callout(x, y, 44, name, col, true);
            w.Fx.Ring(x, y, 1.2, World.Hex(col), 320, false);
            Fired?.Invoke(id);
            w.Cascade.InteractionCombo(id, x, y);
        }

        // ---------------------------------------------------------------- 기하
        /// <summary>오브젝트에서 점까지 (광선·물결은 선분까지)</summary>
        public static double Dist(SkillObject o, double x, double y)
        {
            if (o.Kind == "beam") return SegDist(o.X, o.Y, o.X + o.Dir.X * o.Len, o.Y + o.Dir.Y * o.Len, x, y) - o.Width;
            if (o.Kind == "wave") { double px = -o.Dir.Y, py = o.Dir.X; return SegDist(o.X - px * o.Width, o.Y - py * o.Width, o.X + px * o.Width, o.Y + py * o.Width, x, y) - 0.3; }
            return JsMath.Hypot(o.X - x, o.Y - y);
        }
        static bool Overlap(SkillObject a, SkillObject b)
        {
            if (a.Kind == "beam" || a.Kind == "wave") return Dist(a, b.X, b.Y) <= b.R;
            if (b.Kind == "beam" || b.Kind == "wave") return Dist(b, a.X, a.Y) <= a.R;
            return JsMath.Hypot(a.X - b.X, a.Y - b.Y) <= a.R + b.R;
        }
        public static double SegDist(double ax, double ay, double bx, double by, double x, double y)
        {
            double dx = bx - ax, dy = by - ay; var l2 = dx * dx + dy * dy;
            var t = l2 > 0 ? Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / l2)) : 0;
            return JsMath.Hypot(ax + dx * t - x, ay + dy * t - y);
        }
    }
}
