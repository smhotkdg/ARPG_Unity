// u0.16.0 연쇄 엔진. 한 번의 적중(스킬·주력·장비 발동)이 체인 변형(mods)·원소 상태 반응·장비 효과로
// 자식 타격을 만들고, 자식이 또 자식을 만든다. 안전 한도(최대 깊이·자식 수·프레임당 처리 수·같은 대상 간격·
// 프레임 피해 상한)는 cascade.json limits. 무작위는 전역 rng(= World rng) 하나만 → 같은 시드 = 같은 결과.
using System;
using System.Collections.Generic;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    /// <summary>한 연쇄 (처음 적중 하나에서 시작한 모든 타격)</summary>
    public class CascadeCtx
    {
        public int Id;
        public string Origin;               // 시작한 스킬·장비 id
        public string Element;              // 처음 원소
        public int Hops;                    // 지금까지 타격 수
        public int MaxDepth;
        public double Falloff;              // 깊이마다 피해 배율
        public double BonusPct;             // 조합·반지가 더한 피해 %
        public bool Reborn;                 // 우로보로스: 한 번 다시 시작했다
        public List<string> Cycle;          // 데모: 깊이마다 바꿔 입힐 원소
        public readonly CascadeTrace Trace = new CascadeTrace();
        public readonly HashSet<string> Fired = new HashSet<string>();
        public readonly HashSet<Monster> Hit = new HashSet<Monster>();
    }

    public class CascadeEvent
    {
        public CascadeCtx Ctx;
        public Monster Target;
        public double FromX, FromY, At, Pct;
        public int Depth, Order;
        public string Element, Kind;
        public List<ChainMod> Mods;         // 이 타격이 끝나고 적용할 변형 (남은 수 포함)
        public bool NoCooldown;
    }

    public class CascadeStats
    {
        public double Cascades, Events, Dropped, DepthCapped, ChildCapped, CooldownSkips, DamageCapped, QueueOverflow, Combos, MaxDepth, MaxQueue, FrameDamageMax, ImplicitYield;
        public readonly Dictionary<string, double> Reactions = new Dictionary<string, double>();
        public readonly Dictionary<string, double> ComboCounts = new Dictionary<string, double>();
    }

    /// <summary>장착한 유물의 연쇄 동작 (uniques.json mechanics)</summary>
    public class ItemMechanic
    {
        public string Id, On, Element, Special; public double Chance, Pct, AddChain, EchoChance, EchoMul, CascadePct, DepthPenalty;
        public List<ChainMod> Mods; public List<string> Elements, Prism;
        /// <summary>u0.18.0 원본 mechanics (special 유물의 수치)</summary>
        public JObject Raw;
        /// <summary>u0.17.0 on = nth: N번째 주력 적중마다 (Count = 지금까지)</summary>
        public int N, Count;
    }

    public class CascadeEngine
    {
        static Rng rng => GlobalRng.Instance;
        readonly World w;
        readonly List<CascadeEvent> queue = new List<CascadeEvent>();
        readonly List<CascadeEvent> due = new List<CascadeEvent>();
        readonly Dictionary<Monster, double> lastHit = new Dictionary<Monster, double>();
        readonly List<Monster> buf = new List<Monster>();
        readonly HashSet<string> statusBuf = new HashSet<string>();
        readonly Dictionary<string, double> comboCd = new Dictionary<string, double>();
        public readonly List<ItemMechanic> Items = new List<ItemMechanic>();
        public readonly HashSet<string> ItemIds = new HashSet<string>();
        public readonly CascadeStats Stats = new CascadeStats();
        int seq; double frameDamage; double frameTime = -1;
        /// <summary>발견한 조합인가 (GameSession이 프로필로 연결). null = 모두 처음</summary>
        public Func<string, bool> ComboKnown;
        public event Action<string> ComboFound;
        public event Action<string> ReactionFired;

        public CascadeEngine(World world) { w = world; }
        /// <summary>밸런스 비교용: 끄면 연쇄를 시작하지 않는다 (봇 '끔' 기준)</summary>
        [KeepOnReload, ResetOnPlay] public static bool Disabled;
        public int Pending => queue.Count;
        static CascadeLimits L => CascadeData.LIMITS;

        // ---------------------------------------------------------------- 장비
        /// <summary>u0.17.0 밸런스 비교용: 무기 고정 특성 끄기</summary>
        [ResetOnPlay] public static bool NoImplicits;
        public void RefreshItems()
        {
            Items.Clear(); ItemIds.Clear();
            foreach (var kv in w.Run.Equipment)
            {
                var it = kv.Value; if (it?.UniqueId == null) continue;
                UniqueDef u; try { u = GameData.GetUnique(it.UniqueId); } catch (ArgumentException) { continue; }
                ItemIds.Add(u.Id);
                if (u.Mechanics == null) continue;
                Items.Add(Parse(u.Id, u.Mechanics));
            }
            // u0.17.0 무기 고정 특성 (바탕 implicit.mechanic)
            var wpn = w.Run.Equipment.Get("weapon");
            if (wpn != null && !NoImplicits)
            {
                BaseItemDef b = null; try { b = GameData.GetBase(wpn.BaseId); } catch (ArgumentException) { }
                if (b?.Implicit?.Mechanic != null) Items.Add(Parse("implicit:" + b.Id, b.Implicit.Mechanic));
            }
        }
        public static ItemMechanic Parse(string id, JObject j) => new ItemMechanic
        {
            Id = id, On = (string)j["on"], Element = (string)j["element"], Special = (string)j["special"],
            Chance = (double?)j["chance"] ?? 100, Pct = (double?)j["pct"] ?? 50, AddChain = (double?)j["addChain"] ?? 0,
            EchoChance = (double?)j["echoChance"] ?? 0, EchoMul = (double?)j["echoMul"] ?? 50, CascadePct = (double?)j["cascadePct"] ?? 0,
            DepthPenalty = (double?)j["depthPenalty"] ?? 0, N = (int?)j["n"] ?? 0,
            Mods = j["mods"]?.ToObject<List<ChainMod>>(Json.Serializer), Elements = j["elements"]?.ToObject<List<string>>(), Prism = j["prism"]?.ToObject<List<string>>(),
            Raw = j,
        };
        bool Has(string special) { foreach (var m in Items) if (m.Special == special) return true; return false; }
        public bool HasItem(string id) => ItemIds.Contains(id);

        /// <summary>장비 발동: on = main(주력 적중) · kill(처치) · struck(피격) · u0.17.0 crit(주력 치명타) · block(막기) · nth(주력 적중 N번째마다)</summary>
        public void OnItemTrigger(string on, Monster m)
        {
            if (Disabled) return;
            for (int i = 0; i < Items.Count; i++)
            {
                var it = Items[i];
                if (it.Mods == null) continue;
                if (it.On == "nth" && on == "main") { it.Count++; if (it.Count % Math.Max(1, it.N) != 0) continue; }
                else if (it.On != on) continue;
                if (!rng.Chance(it.Chance / 100)) continue;
                if (it.Id.StartsWith("implicit:") && Busy) { Stats.ImplicitYield++; continue; }   // u0.17.0 무기 고정 특성은 예산이 빠듯하면 양보
                var target = m;
                var kind = on == "block" ? "struck" : on;   // 막기는 피격과 같은 자리에서
                if (kind == "struck") target = Nearest(w.Player.X, w.Player.Y, 6, null);
                if (target == null) continue;
                if (kind == "kill" || kind == "struck")
                {
                    // 처치·피격: 그 자리(또는 가까운 적)에 첫 타격을 이 엔진이 직접 넣는다
                    var ctx = NewCtx(it.Id, it.Element);
                    Push(new CascadeEvent { Ctx = ctx, Target = kind == "kill" ? Nearest(m.X, m.Y, 4, m) ?? m : target, FromX = kind == "kill" ? m.X : w.Player.X, FromY = kind == "kill" ? m.Y : w.Player.Y, At = w.Time, Pct = it.Pct, Depth = 1, Element = it.Element, Kind = it.Mods[0].Mod, Mods = Resolve(it.Mods, it.Element) });
                }
                else Start(target, it.Id, it.Element, it.Mods, it.Pct, 0);
            }
        }

        /// <summary>스킬 적중에서 (element·mods가 있는 스킬). q = 카드가 반영된 수치 (modN = 연쇄 수 +)</summary>
        public void FromSkill(Monster m, SkillDef def, JsDict<double> q)
        {
            if (def.Element == null && def.Mods == null) return;
            Start(m, def.Id, def.Element ?? "physical", def.Mods, q.Get("damage", 60), q.Get("modN", 0));
        }

        CascadeCtx NewCtx(string origin, string element)
        {
            var ctx = new CascadeCtx { Id = ++seq, Origin = origin, Element = element };
            var md = L.MaxDepth; var fall = L.DepthDamage;
            if (w.Run.PassiveOn("cascade_mastery")) { var p = w.Run.PassiveParams("cascade_mastery"); md += p.Get("depthBonus", 0); fall = 1 - (1 - fall) * p.Get("falloff", 1); }
            if (w.Run.PassiveOn("fuse_master")) md += w.Run.PassiveParams("fuse_master").Get("depthBonus", 0);   // u0.18.0 도화선 장인
            foreach (var it in Items) { if (it.Special == "void") { md -= it.DepthPenalty; fall = 1; } ctx.BonusPct += it.CascadePct; }
            ctx.MaxDepth = (int)Math.Max(1, md); ctx.Falloff = fall;
            Stats.Cascades++;
            return ctx;
        }

        /// <summary>u0.18.0 지금 연쇄 최대 깊이 (상호작용도 같은 예산을 쓴다)</summary>
        public int MaxDepthNow()
        {
            var md = L.MaxDepth;
            if (w.Run.PassiveOn("cascade_mastery")) md += w.Run.PassiveParams("cascade_mastery").Get("depthBonus", 0);
            if (w.Run.PassiveOn("fuse_master")) md += w.Run.PassiveParams("fuse_master").Get("depthBonus", 0);
            foreach (var it in Items) if (it.Special == "void") md -= it.DepthPenalty;
            return (int)Math.Max(1, md);
        }

        List<ChainMod> Resolve(List<ChainMod> mods, string element, double extraN = 0)
        {
            if (mods == null) return null;
            var o = new List<ChainMod>(mods.Count);
            foreach (var m in mods)
            {
                var add = extraN;
                if (m.Mod == "chain" || m.Mod == "bounce" || m.Mod == "split" || m.Mod == "tether")
                    foreach (var it in Items) if (it.AddChain > 0 && (it.Elements == null || it.Elements.Contains(element))) add += it.AddChain;
                o.Add(CascadeData.Resolve(m, add));
            }
            return o;
        }

        /// <summary>처음 적중(이미 피해를 준 대상)에서 연쇄를 시작한다: 원소 상태 + 반응 + 변형 자식</summary>
        public CascadeCtx Start(Monster m, string origin, string element, List<ChainMod> mods, double pct, double extraN)
        {
            if (Disabled || m == null || m.Breakable != null) return null;
            var ctx = NewCtx(origin, element);
            ctx.Hit.Add(m);
            Note(ctx, element, mods, 0);
            if (!m.Dead) { Reactions(ctx, m, 0, element, pct); if (!m.Dead) ApplyElement(m, element); }
            var rm = Resolve(mods, element, extraN);
            Children(ctx, m, 0, element, pct, rm);
            // 쌍둥이 반지 둘 다: 시작할 때 한 갈래 더
            if (HasItem("twin_ring_a") && HasItem("twin_ring_b"))
            {
                var t = Nearest(m.X, m.Y, 4.5, m, ctx);
                if (t != null) Push(new CascadeEvent { Ctx = ctx, Target = t, FromX = m.X, FromY = m.Y, At = w.Time + 0.05, Pct = pct * 0.6, Depth = 1, Element = element, Kind = "split" });
            }
            CheckCombos(ctx, m);
            return ctx;
        }

        void Note(CascadeCtx ctx, string element, List<ChainMod> mods, int depth)
        {
            if (element != null) ctx.Trace.Elements.Add(element);
            if (mods != null) foreach (var x in mods) ctx.Trace.Tags.Add(x.Mod);
            if (depth > ctx.Trace.MaxDepth) ctx.Trace.MaxDepth = depth;
            if (ctx.Origin != null) ctx.Trace.Tags.Add("skill:" + ctx.Origin);
        }

        /// <summary>u0.17.0 예산이 빠듯함: 대기열 절반 이상 또는 이번 프레임 피해가 상한 절반 이상</summary>
        public bool Busy => queue.Count >= L.QueueMax / 2 || (frameTime == w.Time && frameDamage >= 0.5 * L.FrameDamageCapMul * Math.Max(1, w.Player.Stats.MaxDamage));
        void Push(CascadeEvent e)
        {
            if (queue.Count >= L.QueueMax) { queue.RemoveAt(0); Stats.QueueOverflow++; Stats.Dropped++; }
            queue.Add(e);
            if (queue.Count > Stats.MaxQueue) Stats.MaxQueue = queue.Count;
        }

        // ---------------------------------------------------------------- 매 프레임
        public void Update()
        {
            if (queue.Count == 0) return;
            if (frameTime != w.Time) { frameTime = w.Time; frameDamage = 0; }
            due.Clear();
            for (int i = 0; i < queue.Count && due.Count < L.EventsPerFrame; i++)
                if (queue[i].At <= w.Time) due.Add(queue[i]);
            foreach (var e in due) queue.Remove(e);
            foreach (var e in due) Strike(e);
            due.Clear();
        }

        /// <summary>테스트·도구: 대기열이 빌 때까지 연쇄만 1/60초씩 진행 (몬스터·플레이어는 멈춘 채)</summary>
        public int Drain(int maxFrames = 1000)
        {
            int n = 0;
            while (queue.Count > 0 && n < maxFrames) { w.Time += 1.0 / 60; Update(); n++; }
            return n;
        }

        void Strike(CascadeEvent e)
        {
            var ctx = e.Ctx; var m = e.Target;
            // 연쇄·튕김: 대상이 죽었거나 방금 맞았으면 가까운 다른 적으로 갈아탄다 (반응 폭발이 먼저 맞힌 경우)
            if ((e.Kind == "chain" || e.Kind == "bounce") && (m == null || m.Dead || (lastHit.TryGetValue(m, out var lt0) && w.Time - lt0 < L.SameTargetCooldown)))
                m = e.Target = Retarget(e.FromX, e.FromY, 6, ctx) ?? m;
            if (m == null || m.Dead) { Stats.Dropped++; return; }
            if (e.Depth > ctx.MaxDepth)
            {
                // 우로보로스: 끝에 닿으면 한 번 처음부터
                if (!ctx.Reborn && HasItem("ouroboros_ring")) { ctx.Reborn = true; ctx.Trace.Tags.Add("reborn"); e.Depth = 1; }
                else { Stats.DepthCapped++; return; }
            }
            if (ctx.Hops >= L.HopsPerCascade) { Stats.Dropped++; return; }
            if (!e.NoCooldown && lastHit.TryGetValue(m, out var lt) && w.Time - lt < L.SameTargetCooldown) { Stats.CooldownSkips++; return; }
            var cap = L.FrameDamageCapMul * Math.Max(1, w.Player.Stats.MaxDamage);
            if (frameDamage >= cap) { Stats.DamageCapped++; return; }
            lastHit[m] = w.Time;
            ctx.Hops++; ctx.Hit.Add(m); Stats.Events++;
            if (e.Depth > Stats.MaxDepth) Stats.MaxDepth = e.Depth;
            // 프리즘 반지: 깊이마다 불·얼음·번개를 번갈아
            var el = e.Element;
            foreach (var it in Items) if (it.Prism != null && it.Prism.Count > 0) el = it.Prism[e.Depth % it.Prism.Count];
            if (ctx.Cycle != null && ctx.Cycle.Count > 0) el = ctx.Cycle[e.Depth % ctx.Cycle.Count];
            Note(ctx, el, e.Mods, e.Depth);
            var mult = e.Pct / 100 * Math.Pow(ctx.Falloff, e.Depth) * (1 + ctx.BonusPct / 100);
            if (m.ShockedUntil > w.Time && w.Run.PassiveOn("static_field")) mult *= 1 + w.Run.PassiveParams("static_field").Get("shockedPct", 0) / 100;
            var hp0 = m.Hp;
            var killed = w.PlayerHit(m, mult, new HitOptions { FromProc = true, Procs = false, Elemental = false, Knockback = 0.12, Hitstop = 0, Color = ElementCss(el) });
            var dealt = Math.Max(0, hp0 - Math.Max(0, m.Hp));
            frameDamage += dealt;
            if (frameDamage > Stats.FrameDamageMax) Stats.FrameDamageMax = frameDamage;
            w.Fx.CascadeHop(e.FromX, e.FromY, m.X, m.Y, m.View.Height * 0.55, e.Depth, el, e.Kind ?? "chain", e.Order);
            if (w.Interact.Count > 0 && el != null && el != "physical") w.Interact.Touch(m.X, m.Y, 0.5, e.Depth, el == "water" ? "water" : el);   // u0.18.0 연쇄가 스킬 오브젝트에 닿음
            if (!killed) { Reactions(ctx, m, e.Depth, el, e.Pct); if (!m.Dead) ApplyElement(m, el); }
            Children(ctx, m, e.Depth, el, e.Pct, e.Mods);
            // 메아리 (반지·패시브): 같은 대상을 잠시 뒤 한 번 더 (메아리는 다시 메아리치지 않는다)
            if (e.Kind != "echo")
            {
                double ec = 0, emul = 50;
                foreach (var it in Items) if (it.EchoChance > 0) { ec += it.EchoChance; emul = Math.Max(emul, it.EchoMul); }
                if (w.Run.PassiveOn("echo_mind")) { var p = w.Run.PassiveParams("echo_mind"); ec += p.Get("echoChance", 0); emul = Math.Max(emul, p.Get("echoMul", 50)); }
                if (ec > 0 && rng.Chance(ec / 100)) { ctx.Trace.Tags.Add("echo"); Push(new CascadeEvent { Ctx = ctx, Target = m, FromX = m.X, FromY = m.Y, At = w.Time + 0.4, Pct = e.Pct * emul / 100, Depth = e.Depth + 1, Element = el, Kind = "echo" }); }
            }
            CheckCombos(ctx, m);
        }

        // ---------------------------------------------------------------- 변형 → 자식
        void Children(CascadeCtx ctx, Monster m, int depth, string el, double pct, List<ChainMod> mods)
        {
            if (mods == null || mods.Count == 0) return;
            int made = 0;
            bool Add(CascadeEvent c)
            {
                if (made >= L.ChildCap) { Stats.ChildCapped++; return false; }
                if (c.Depth > ctx.MaxDepth && (ctx.Reborn || !HasItem("ouroboros_ring"))) { Stats.DepthCapped++; return false; }
                made++; Push(c); return true;
            }
            var nd = depth + 1;
            for (int mi = 0; mi < mods.Count; mi++)
            {
                var mod = mods[mi];
                List<ChainMod> Rest(bool keepSelf, double n)
                {
                    var o = new List<ChainMod>();
                    for (int j = 0; j < mods.Count; j++)
                    {
                        if (j == mi) { if (keepSelf && n > 0) { var c = mods[j].Clone(); c.N = n; o.Add(c); } }
                        else if (mods[j].Mod != "split" && mods[j].Mod != "echo") o.Add(mods[j]);
                    }
                    return o;
                }
                var n0 = mod.N ?? 1;
                switch (mod.Mod)
                {
                    case "chain":
                    case "bounce":
                        {
                            if (n0 <= 0) break;
                            var t = mod.Mod == "chain" ? Nearest(m.X, m.Y, mod.Range ?? 4, m, ctx) : RandomNear(m.X, m.Y, mod.Range ?? 5, m);
                            if (t != null) Add(new CascadeEvent { Ctx = ctx, Target = t, FromX = m.X, FromY = m.Y, At = w.Time + 0.06, Pct = mod.Pct ?? 70, Depth = nd, Element = el, Kind = mod.Mod, Mods = Rest(true, n0 - 1) });
                            break;
                        }
                    case "split":
                        {
                            Near(m.X, m.Y, mod.Range ?? 4.5, m, ctx, (int)n0);
                            for (int i = 0; i < buf.Count; i++)
                                Add(new CascadeEvent { Ctx = ctx, Target = buf[i], FromX = m.X, FromY = m.Y, At = w.Time + 0.06, Pct = pct * (mod.Share ?? 55) / 100, Depth = nd, Element = el, Kind = "split", Order = i, Mods = Rest(false, 0) });
                            break;
                        }
                    case "spread":
                    case "detonate":
                        {
                            var r = mod.Radius ?? 2;
                            InRadius(m.X, m.Y, r, m);
                            if (mod.Mod == "detonate") { w.Fx.Ring(m.X, m.Y, r, 0xffb040, 260, true); w.Fx.Sfx("spread", 0.8, 0.8); }
                            else foreach (var t in buf) ApplyElement(t, el);
                            for (int i = 0; i < buf.Count; i++)
                                Add(new CascadeEvent { Ctx = ctx, Target = buf[i], FromX = m.X, FromY = m.Y, At = w.Time + 0.05, Pct = mod.Pct ?? 30, Depth = nd, Element = el, Kind = mod.Mod, Order = i, Mods = mod.Mod == "spread" ? Rest(false, 0) : null });
                            break;
                        }
                    case "tether":
                        {
                            var t = Nearest(m.X, m.Y, mod.Range ?? 4, m, null);
                            if (t == null) break;
                            var pulses = (int)Math.Max(1, n0);
                            for (int k = 0; k < pulses && k < L.ChildCap; k++)
                            {
                                var at = w.Time + (mod.Interval ?? 0.4) * (k + 1);
                                // 두 대상 모두: 사슬로 이어진 한 쌍을 번갈아 때린다
                                Add(new CascadeEvent { Ctx = ctx, Target = k % 2 == 0 ? t : m, FromX = k % 2 == 0 ? m.X : t.X, FromY = k % 2 == 0 ? m.Y : t.Y, At = at, Pct = mod.Pct ?? 30, Depth = nd, Element = el, Kind = "tether", Order = k, NoCooldown = true });
                            }
                            break;
                        }
                    case "echo":
                        Add(new CascadeEvent { Ctx = ctx, Target = m, FromX = m.X, FromY = m.Y, At = w.Time + (mod.Delay ?? 0.45), Pct = pct * (mod.Mul ?? 55) / 100, Depth = nd, Element = el, Kind = "echo", NoCooldown = true, Mods = Rest(false, 0) });
                        break;
                    case "pull":
                        {
                            InRadius(m.X, m.Y, mod.Radius ?? 3, m);
                            var f = mod.Force ?? 0.8;
                            for (int i = 0; i < buf.Count; i++)
                            {
                                var t = buf[i]; if (t.IsBoss) continue;
                                double dx = m.X - t.X, dy = m.Y - t.Y; var d = JsMath.Hypot(dx, dy);
                                if (d > 0.6) w.MoveActor(t, dx / d * Math.Min(f, d - 0.5), dy / d * Math.Min(f, d - 0.5));
                                Add(new CascadeEvent { Ctx = ctx, Target = t, FromX = m.X, FromY = m.Y, At = w.Time + 0.08, Pct = mod.Pct ?? 30, Depth = nd, Element = el, Kind = "pull", Order = i });
                            }
                            break;
                        }
                }
            }
        }

        // ---------------------------------------------------------------- 원소·반응
        public void ApplyElement(Monster m, string el)
        {
            if (m.Dead || m.Breakable != null || el == null) return;
            var st = CascadeData.StatusOfElement(el);
            switch (st)
            {
                case "shocked": m.ShockedUntil = Math.Max(m.ShockedUntil, w.Time + CascadeData.Status("shocked", "duration", 4)); break;
                case "wet": m.WetUntil = Math.Max(m.WetUntil, w.Time + CascadeData.Status("wet", "duration", 5)); m.BurnUntil = 0; break;
                case "chill": m.ChillUntil = Math.Max(m.ChillUntil, w.Time + CascadeData.Status("chill", "duration", 2.5)); m.SlowUntil = Math.Max(m.SlowUntil, w.Time + CascadeData.Status("chill", "slow", 1.2)); w.MarkElement(m, "cold"); break;
                case "burn": if (m.WetUntil > w.Time) { m.WetUntil = 0; m.PatternData["steam"] = w.Time; } else w.ApplyBurn(m, CascadeData.Status("burn", "duration", 3)); w.MarkElement(m, "fire"); break;
                case "poison": w.ApplyPoison(m, CascadeData.Status("poison", "duration", 4)); break;
                case "bleed": w.ApplyBleed(m, AvgDamage() * CascadeData.Status("bleed", "dpsPct", 15) / 100, CascadeData.Status("bleed", "duration", 3), "#d8202a"); break;
            }
            if (el == "curse") { m.VulnUntil = Math.Max(m.VulnUntil, w.Time + 3); m.VulnPct = Math.Max(m.VulnPct, 10); }
        }
        double AvgDamage() { var s = w.Player.Stats; return (s.MinDamage + s.MaxDamage) / 2; }

        public HashSet<string> StatusSet(Monster m)
        {
            statusBuf.Clear(); var t = w.Time;
            if (m.ShockedUntil > t) statusBuf.Add("shocked");
            if (m.WetUntil > t) statusBuf.Add("wet");
            if (m.ChillUntil > t || m.FrozenUntil > t) statusBuf.Add("chill");
            if (m.BurnUntil > t) statusBuf.Add("burn");
            if (m.PoisonUntil > t) statusBuf.Add("poison");
            if (w.BleedRemaining(m) > 0) statusBuf.Add("bleed");
            return statusBuf;
        }

        void Reactions(CascadeCtx ctx, Monster m, int depth, string el, double pct)
        {
            // 들어오는 원소의 상태를 먼저 더해 본다: 기존 반응(독+불 = 독성 폭발)이 상태를 먼저 지우기 전에 판정
            var st = StatusSet(m);
            var incoming = CascadeData.StatusOfElement(el); if (incoming != null) st.Add(incoming);
            // 젖은 적을 불로 때리면 젖음이 사라지므로 '증기'는 원소 조합으로 잡는다 (combos steam_blast)
            foreach (var r in CascadeData.ReactionsFor(st))
            {
                var key = "c:" + r.Id;
                if (m.ReactCd.TryGetValue(key, out var until) && until > w.Time) continue;
                m.ReactCd[key] = w.Time + (r.Cooldown ?? 1);
                FireReaction(ctx, m, depth, r);
                if (m.Dead) break;
            }
        }

        void FireReaction(CascadeCtx ctx, Monster m, int depth, CascadeReactionDef r)
        {
            ctx.Trace.Reactions.Add(r.Id);
            Stats.Reactions[r.Id] = (Stats.Reactions.TryGetValue(r.Id, out var c) ? c : 0) + 1;
            w.CombatStats.Reactions["c:" + r.Id] = (w.CombatStats.Reactions.TryGetValue("c:" + r.Id, out var c2) ? c2 : 0) + 1;
            ReactionFired?.Invoke(r.Id);
            var amp = 1.0;
            if (w.Run.PassiveOn("chain_reaction")) amp += w.Run.PassiveParams("chain_reaction").Get("reactionPct", 0) / 100;
            var col = r.Color ?? "#ffffff";
            w.Fx.Callout(m.X, m.Y, m.View.Height + 8, r.Name, col, true);
            w.Fx.Sfx(r.Id == "overload" ? "overload" : "zap_hop", 0.9, 1);
            var nd = depth + 1; var pct = (r.Pct ?? 50) * amp;
            switch (r.Id)
            {
                case "overload":
                case "plague_flame":
                    {
                        var rad = r.Radius ?? 2;
                        w.Fx.Ring(m.X, m.Y, rad, World.Hex(col), 320, true);
                        InRadius(m.X, m.Y, rad, null);
                        for (int i = 0; i < buf.Count && i < L.ChildCap + 2; i++)
                        {
                            var t = buf[i];
                            if (r.Id == "plague_flame") { w.ApplyPoison(t, 3); w.ApplyBurn(t, 3); }
                            Push(new CascadeEvent { Ctx = ctx, Target = t, FromX = m.X, FromY = m.Y, At = w.Time + 0.05, Pct = pct, Depth = nd, Element = r.Id == "overload" ? "fire" : "poison", Kind = "spread", Order = i, NoCooldown = t == m });
                        }
                        break;
                    }
                case "superconduct":
                    {
                        InRadius(m.X, m.Y, r.Radius ?? 1.6, null);
                        foreach (var t in buf) { t.VulnUntil = Math.Max(t.VulnUntil, w.Time + (r.VulnTime ?? 4)); t.VulnPct = Math.Max(t.VulnPct, r.Vuln ?? 25); }
                        w.Fx.Ring(m.X, m.Y, r.Radius ?? 1.6, World.Hex(col), 300, true);
                        Push(new CascadeEvent { Ctx = ctx, Target = m, FromX = m.X, FromY = m.Y, At = w.Time + 0.05, Pct = pct, Depth = nd, Element = "cold", Kind = "spread", NoCooldown = true });
                        break;
                    }
                case "conduct":
                    {
                        var range = r.Range ?? 5; int n = 0;
                        foreach (var t in w.Monsters)
                        {
                            if (t == m || t.Dead || t.Breakable != null || t.WetUntil <= w.Time) continue;
                            if (JsMath.Hypot(t.X - m.X, t.Y - m.Y) > range) continue;
                            Push(new CascadeEvent { Ctx = ctx, Target = t, FromX = m.X, FromY = m.Y, At = w.Time + 0.05, Pct = pct, Depth = nd, Element = "lightning", Kind = "chain", Order = n });
                            if (++n >= (r.Max ?? 5)) break;
                        }
                        break;
                    }
                case "flash_freeze":
                    m.WetUntil = 0; w.Freeze(m, r.Freeze ?? 1.4);
                    Push(new CascadeEvent { Ctx = ctx, Target = m, FromX = m.X, FromY = m.Y, At = w.Time + 0.05, Pct = pct, Depth = nd, Element = "cold", Kind = "spread", NoCooldown = true });
                    break;
                case "blood_lightning":
                    {
                        var left = w.BleedRemaining(m);
                        m.Bleeds.Clear();
                        var burst = Math.Max(1, left * (r.BurstMul ?? 1.2) * amp);
                        w.DamageMonster(m, burst, new DamageOpts { Color = col, Knockback = 0.2, From = w.Player.Pos, FromPlayer = true, Kind = "reaction" });
                        w.HealPlayer(w.Player.MaxHp * (r.HealPct ?? 2) / 100);
                        break;
                    }
            }
            // 연쇄 반응 패시브: 반응이 한 번 더 이어진다
            if (w.Run.PassiveOn("chain_reaction") && rng.Chance(w.Run.PassiveParams("chain_reaction").Get("chainChance", 0) / 100))
            {
                var t = Nearest(m.X, m.Y, 4, m, ctx);
                if (t != null) Push(new CascadeEvent { Ctx = ctx, Target = t, FromX = m.X, FromY = m.Y, At = w.Time + 0.06, Pct = 40 * amp, Depth = nd, Element = ctx.Element, Kind = "chain" });
            }
        }

        /// <summary>개발 콘솔·캡처: 조합 조건을 실제 연쇄로 맞춰 터뜨린다 (반응에 필요한 상태를 주변에 미리 묻히고,
        /// 원소를 깊이마다 바꿔 입히고, 필요한 유물을 이 세션 동안 장착한 것으로 친다)</summary>
        public CascadeCtx Demo(ComboDef c, Monster start)
        {
            var q = c.Requires;
            if (q.Interactions != null) { foreach (var i in q.Interactions) w.Interact.Demo(i, start.X, start.Y); return null; }   // u0.18.0 상호작용 조합
            if (q.Items != null) foreach (var i in q.Items) ItemIds.Add(i);
            var els = new List<string>(q.Elements ?? new List<string>());
            if (q.Reactions != null)
                foreach (var r in q.Reactions)
                {
                    var (pre, el) = r switch
                    {
                        "overload" => ("burn", "lightning"), "superconduct" => ("chill", "lightning"), "conduct" => ("wet", "lightning"),
                        "flash_freeze" => ("wet", "cold"), "plague_flame" => ("burn", "poison"), _ => ("bleed", "lightning"),
                    };
                    foreach (var m in w.Monsters)
                    {
                        if (m.Dead || JsMath.Hypot(m.X - start.X, m.Y - start.Y) > 8) continue;
                        if (pre == "burn") w.ApplyBurn(m, 6); else if (pre == "chill") m.ChillUntil = w.Time + 6; else if (pre == "wet") m.WetUntil = w.Time + 6; else w.ApplyBleed(m, AvgDamage() * 0.2, 6, "#d8202a");
                    }
                    if (!els.Contains(el)) els.Add(el);
                }
            if (els.Count == 0) els.Add("physical");   // 유물·변형만 필요한 조합: 다른 조합이 먼저 터지지 않게
            var mods = new List<ChainMod> { new ChainMod { Mod = "chain", N = Math.Max(4, (q.MinDepth ?? 0) + 1), Range = 6 } };
            if (q.Tags != null) foreach (var t in q.Tags) { var k = t.Split('|')[0]; if (k != "chain") mods.Add(new ChainMod { Mod = k, N = k == "split" || k == "bounce" ? 1 : (double?)null }); }
            var ctx = Start(start, "demo", els[0], mods, 80, 0);
            if (ctx != null && els.Count > 1) ctx.Cycle = els;
            return ctx;
        }

        // ---------------------------------------------------------------- 조합
        void CheckCombos(CascadeCtx ctx, Monster at)
        {
            foreach (var it in Items) ctx.Trace.Tags.Add("item:" + it.Id);
            foreach (var c in CascadeData.COMBOS)
            {
                if (ctx.Fired.Contains(c.Id)) continue;
                if (!CascadeData.Satisfied(c, ctx.Trace, ItemIds)) continue;
                ctx.Fired.Add(c.Id);
                // 같은 조합은 잠깐 쉬었다가 (연쇄를 쏟아부어도 배너·보너스가 매번 터지지 않게)
                if (comboCd.TryGetValue(c.Id, out var until) && until > w.Time) continue;
                comboCd[c.Id] = w.Time + L.ComboCooldown;
                FireCombo(ctx, c, at);
            }
        }

        /// <summary>u0.18.0 스킬 오브젝트 상호작용 조합 (requires.interactions). 처음이면 배너와 도감, 그 뒤엔 보너스만 (쉬는 시간 L.ComboCooldown × 4)</summary>
        public void InteractionCombo(string id, double x, double y)
        {
            if (Disabled) return;
            itrace.Clear(); itrace.Interactions.Add(id);
            foreach (var c in CascadeData.COMBOS)
            {
                if (c.Requires?.Interactions == null || !c.Requires.Interactions.Contains(id)) continue;
                if (!CascadeData.Satisfied(c, itrace, ItemIds)) continue;
                if (comboCd.TryGetValue(c.Id, out var until) && until > w.Time) continue;
                comboCd[c.Id] = w.Time + L.ComboCooldown * 4;
                var ctx = NewCtx("interact:" + id, null); ctx.Trace.Interactions.Add(id);
                var at = Nearest(x, y, 3, null);
                var known = ComboKnown != null && ComboKnown(c.Id);
                FireCombo(ctx, c, at, known);
            }
        }
        readonly CascadeTrace itrace = new CascadeTrace();

        void FireCombo(CascadeCtx ctx, ComboDef c, Monster at, bool quiet = false)
        {
            var first = ComboKnown == null || !ComboKnown(c.Id);
            Stats.Combos++;
            Stats.ComboCounts[c.Id] = (Stats.ComboCounts.TryGetValue(c.Id, out var n) ? n : 0) + 1;
            if (!quiet) { w.Fx.Combo(c.Name, first, c.Color ?? "#ffffff"); w.Fx.Sfx("combo_found", 1, 1); }
            ComboFound?.Invoke(c.Id);
            var b = c.Bonus; if (b == null) return;
            if (b.DamagePct is double dp) ctx.BonusPct += dp;
            if (b.HealPct is double hp) w.HealPlayer(w.Player.MaxHp * hp / 100);
            if (b.Mana is double mn) w.Player.Mana = Math.Min(w.Player.Stats.MaxMana, w.Player.Mana + mn);
            if (b.Explode != null && at != null)
            {
                w.Fx.Ring(at.X, at.Y, b.Explode.Radius, World.Hex(c.Color ?? "#ffffff"), 380, true);
                w.Fx.Shake(0.006, 140);
                InRadius(at.X, at.Y, b.Explode.Radius, null);
                for (int i = 0; i < buf.Count && i < L.ChildCap * 2; i++)
                    Push(new CascadeEvent { Ctx = ctx, Target = buf[i], FromX = at.X, FromY = at.Y, At = w.Time + 0.08, Pct = b.Explode.Pct, Depth = Math.Max(1, ctx.Trace.MaxDepth), Element = ctx.Element, Kind = "detonate", Order = i, NoCooldown = true });
            }
        }

        // ---------------------------------------------------------------- 대상 찾기 (할당 없이 buf 재사용)
        Monster Nearest(double x, double y, double r, Monster except, CascadeCtx ctx = null)
        {
            Monster best = null; double bd = double.MaxValue;
            foreach (var t in w.Monsters)
            {
                if (t == except || t.Dead || t.Breakable != null) continue;
                if (ctx != null && ctx.Hit.Contains(t)) continue;
                var d = JsMath.Hypot(t.X - x, t.Y - y);
                if (d <= r && d < bd) { bd = d; best = t; }
            }
            return best;
        }
        Monster Retarget(double x, double y, double r, CascadeCtx ctx)
        {
            Monster best = null; double bd = double.MaxValue;
            foreach (var t in w.Monsters)
            {
                if (t.Dead || t.Breakable != null || ctx.Hit.Contains(t)) continue;
                if (lastHit.TryGetValue(t, out var lt) && w.Time - lt < L.SameTargetCooldown) continue;
                var d = JsMath.Hypot(t.X - x, t.Y - y);
                if (d <= r && d < bd) { bd = d; best = t; }
            }
            return best;
        }
        Monster RandomNear(double x, double y, double r, Monster except)
        {
            InRadius(x, y, r, except);
            return buf.Count == 0 ? null : buf[(int)Math.Floor(rng.Next() * buf.Count)];
        }
        void InRadius(double x, double y, double r, Monster except)
        {
            buf.Clear();
            foreach (var t in w.Monsters) if (t != except && !t.Dead && t.Breakable == null && JsMath.Hypot(t.X - x, t.Y - y) <= r + t.Radius) buf.Add(t);
        }
        /// <summary>가까운 순 n명 (이미 맞은 적 제외)</summary>
        void Near(double x, double y, double r, Monster except, CascadeCtx ctx, int n)
        {
            buf.Clear();
            foreach (var t in w.Monsters)
                if (t != except && !t.Dead && t.Breakable == null && !ctx.Hit.Contains(t) && JsMath.Hypot(t.X - x, t.Y - y) <= r) buf.Add(t);
            // 안정 정렬 (삽입 정렬: 몇 명 안 된다)
            for (int i = 1; i < buf.Count; i++)
            {
                var k = buf[i]; var kd = JsMath.Hypot(k.X - x, k.Y - y); int j = i - 1;
                while (j >= 0 && JsMath.Hypot(buf[j].X - x, buf[j].Y - y) > kd) { buf[j + 1] = buf[j]; j--; }
                buf[j + 1] = k;
            }
            if (buf.Count > n) buf.RemoveRange(n, buf.Count - n);
        }

        public static string ElementCss(string el) => el switch
        {
            "lightning" => "#ffe14a", "fire" => "#ff8a3a", "cold" => "#9fd8ff", "water" => "#6ab0e8", "poison" => "#a8e040",
            "bleed" => "#ff4a4a", "curse" => "#c080ff", "earth" => "#c89050", _ => "#f0f0f0",
        };

        public void Clear() { queue.Clear(); lastHit.Clear(); }
    }
}
