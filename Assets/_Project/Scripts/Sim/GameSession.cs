// scenes/GameScene.ts 의 엔진 비의존 흐름: 맵 생성 · 처치 → 경험치·드랍 · 레벨업 대기 · 줍기 · 출구 · 무너진 갱 탈출 · 정산.
// 화면(배너·토스트·창)은 이벤트로 알리고 Runtime이 그린다. 함정·파괴 오브젝트·발굴·우클릭은 U2b에서 연결한다.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    public class ExitPortal { public double X, Y; public bool Open; public bool Boss; }
    public class BossPortal { public string Kind; public double X, Y; }
    public class SealedExit { public double X, Y; }

    public class RunResultData
    {
        public string Outcome, Via;
        public double Kills, Level, TimeMs, Depth;
        public List<Item> Brought = new List<Item>(), Lost = new List<Item>();
        public List<AutoSold> AutoSold = new List<AutoSold>();
        public double GoldKept, GoldLost, CrystalsKept, CrystalsLost, TotalValue, CodexNew, Overflow;
        public List<string> Runewords = new List<string>(), Records = new List<string>();
        public List<Quest> Quests = new List<Quest>();
        public double Fragments;
        public List<int> UnidUids = new List<int>();
        public bool JunkCart;
    }

    public partial class GameSession
    {
        public static string[] MAP_NAMES = { "유적 1구역", "유적 2구역", "유적 3구역", "대제사장의 방" };
        public const int BOSS_MAP = 3;
        public const double INTERACT_R = 1.6;
        public const double CHANNEL_TIME = 3;
        /// <summary>다음 맵 시드 (테스트·봇)</summary>
        [ResetOnPlay] public static double? NextSeed;

        static Rng rng => GlobalRng.Instance;
        public readonly RunState Run;
        public readonly Profile Profile;
        public readonly World World;
        public readonly PlayerController Ctrl;
        public readonly LootModel Loot;
        public readonly ProcSystem Procs;
        public Monster Boss;
        public ExitPortal Exit;
        public SealedExit Sealed;
        public readonly List<BossPortal> Portals = new List<BossPortal>();
        /// <summary>v0.10.0 함정·파괴 오브젝트 (보스방 없음), v0.18.0 발굴·우클릭</summary>
        public TrapSystem Traps;
        public BreakableSystem Breakables;
        public readonly DigSystem Dig;
        public readonly RightClickSystem Rc;
        public readonly MinimapModel Minimap;
        [ResetOnPlay] public static bool TrapsDisabled; [ResetOnPlay] public static bool BreakablesDisabled;
        (Vec a, Vec b)? portalSpots;
        public double? ChannelStart;
        public int PendingLevelUps;
        public bool Leaving;
        /// <summary>모달(레벨업 창)·확인창·일시정지 — Runtime이 켠다</summary>
        public bool Modal, Gate, Paused;
        readonly int codexAtStart;
        string lastMain = "";

        // ---- 화면에 알릴 것 ----
        public event Action<string, string, double, string> Banner;   // 제목, 부제, ms, 색
        public event Action<string, double> Toast;
        public event Action<string> Tutorial;
        /// <summary>다음 맵(같은 원정)으로: Runtime이 페이드 후 새 GameSession을 만든다</summary>
        public event Action NextMap;
        public event Action<RunResultData> Finished;
        public event Action<GroundItem> Picked;
        public event Action BagFull;
        public event Action EquipmentChanged;
        /// <summary>저장 (Runtime이 ISaveStore로)</summary>
        public Action Persist = () => { };

        public bool IsBossMap => Run.MapIndex == BOSS_MAP;
        public string MapName => $"지하 {JsFmt.Num(Run.Depth)}층 · {MAP_NAMES[Run.MapIndex]}";

        public GameSession(RunState run, Profile profile)
        {
            Run = run; Profile = profile;
            codexAtStart = Resonance.CodexCount(profile);
            if (NextSeed != null) { rng.Reseed(NextSeed.Value); NextSeed = null; }
            var map = IsBossMap ? MapGen.GenerateBossArena() : MapGen.GenerateField(rng);
            World = new World(map, run, profile.Settings);
            World.SpawnPlayer(map.Start);
            Ctrl = new PlayerController(World);
            Ctrl.InputBlocked = () => Modal || Paused || Gate;
            Loot = new LootModel(World);
            Procs = new ProcSystem(World, Ctrl.Runner);
            if (IsBossMap)
            {
                Boss = World.SpawnMonster("cursed_high_priest", map.Exit);
                Boss.Aggro = false;
            }
            else
            {
                Spawner.PopulateField(World);
                Exit = new ExitPortal { X = map.Exit.X, Y = map.Exit.Y, Open = true, Boss = Run.MapIndex + 1 == BOSS_MAP };
                if (map.Extract != null) Sealed = new SealedExit { X = map.Extract.X, Y = map.Extract.Y };
                if (!TrapsDisabled) Traps = new TrapSystem(World, run.Depth);
                if (!BreakablesDisabled) Breakables = new BreakableSystem(World, run.Depth);
            }
            // v0.18.0 발굴 흔적: 층마다 정한 개수를 필드 구역 3곳에 나눈다 (보스방 없음)
            if (run.DigPlan == null || run.DigPlan.Depth != run.Depth) run.DigPlan = new DigPlan { Depth = run.Depth, Zones = Game.Core.Dig.DigPlanForFloor(rng, run.Depth) };
            Dig = new DigSystem(World, IsBossMap ? 0 : (int)(run.MapIndex < run.DigPlan.Zones.Count ? run.DigPlan.Zones[run.MapIndex] : 0));
            Dig.Opts = () =>
            {
                var st = World.Player.Stats;
                return new DigSystem.DigOpts { Assist = profile.Settings.DigAssist, Pickaxe = Weapons.WeaponTypeOf(run.Equipment.Weapon) == "pickaxe", LuckPct = st.DigLuckPct, MagicFind = st.MagicFind, GoldFind = st.GoldFind, Depth = run.Depth };
            };
            Dig.OnReward = (at, drops) => { if (drops.Count > 0) Loot.SpawnDrops(at.X, at.Y, drops); };
            Dig.OnFinished = (succ, _) => { run.DigsTried++; if (succ > 0) run.DigsDone++; };
            Dig.OnFirstSeen = () => Tutorial?.Invoke("first_dig");
            Rc = new RightClickSystem(World, Ctrl, Dig, run);
            Rc.RevealTraps = (from, dir, range, half) => Traps?.RevealInCone(from, dir, range, half) ?? 0;
            World.BreakableBroken += OnBreakableBroken;
            run.Revealed = new byte[map.Width * map.Height];
            Loot.OnAutoPickup = gi => TryPickup(gi, "bag", true);
            Loot.OnGlobe = StoreGlobe;
            Loot.GoldPicked += n => Run.Gold += n;
            Loot.CrystalPicked += n => Run.Crystals += n;
            Ctrl.KeyInterceptor = k => k == "interact" && TryInteract();
            Ctrl.PlayerDashed += () => Procs.Trigger("dash");
            World.MonsterKilled += OnMonsterKilled;
            World.Reaction += id =>
            {
                if (Profile.Reactions.Contains(id)) return;
                Profile.Reactions.Add(id); Persist();
                Toast?.Invoke($"📖 새 상태 반응 기록: {Combat.GetReaction(id).Name} — 도감(K) › 상태 반응", 3500);
            };
            World.PlayerDied += OnPlayerDied;
            World.PlayerHitMonster += (m, _) => Procs.Trigger("hit", m);
            // u0.16.0 연쇄: 유물 반지 발동(처치·피격)과 조합 발견 기록
            World.MonsterKilled += m => { if (World.Cascade.Items.Count > 0) World.Cascade.OnItemTrigger("kill", m); };
            World.PlayerDamaged += _ => { if (World.Cascade.Items.Count > 0) World.Cascade.OnItemTrigger("struck", null); };
            World.Blocked += _ => { if (World.Cascade.Items.Count > 0) World.Cascade.OnItemTrigger("block", null); };   // u0.17.0 막기 고정 특성
            // u0.17.0 무기 도감: 손에 넣은 무기(주운 것·들고 들어온 것)
            Picked += gi => { if (gi.Drop.Type == "item") NoteWeapon(gi.Drop.Item); };
            NoteWeapon(Run.Equipment.Get("weapon"));
            World.Cascade.ComboKnown = id => Profile.Combos.Contains(id);
            World.Cascade.ComboFound += id =>
            {
                if (Profile.Combos.Contains(id)) return;
                Profile.Combos.Add(id); Persist();
                var c = CascadeData.GetCombo(id);
                Toast?.Invoke($"📖 새 조합 발견: {c?.Name ?? id} — 도감(K) › 조합", 3500);
            };
            World.PlayerDamaged += _ => Procs.Trigger("struck");
            World.PlayerDamaged += _ => { if (ChannelStart != null) CancelChannel("피격 — 탈출 취소"); };
            SyncEquipCards();
            lastMain = Weapons.MainSkillOf(Run.Equipment);
            Minimap = new MinimapModel(this);
        }

        /// <summary>시작 배너 (Runtime이 첫 프레임에 부른다)</summary>
        public void Announce()
        {
            var sub = IsBossMap ? "저주받은 대제사장이 잠들어 있다…"
                : Run.Depth > 1 ? $"몬스터 ×{GameData.GetDepth(Run.Depth).MonsterMul.ToString("0.0")} — 무너진 갱으로 언제든 나갈 수 있다"
                : "아래로 이어진 계단을 찾아라 · 무너진 갱으로 중간 탈출 가능";
            Banner?.Invoke($"{MAP_NAMES[Run.MapIndex]} · 지하 {JsFmt.Num(Run.Depth)}층", sub, 1800, IsBossMap ? "#c080ff" : "#e8d8b0");
        }

        // ---------------- 장비 ----------------
        public void SyncEquipCards()
        {
            var ec = new JsDict<double>();
            foreach (var it in Run.Equipment.Values)
                if (it != null) foreach (var sm in new[] { it.SkillMod, it.SkillMod2 }) if (sm != null) ec[sm.Card] = ec.Get(sm.Card, 0) + sm.Stacks;
            var sp = ItemSkills.GetEquipSpecials(Run.Equipment);
            foreach (var g in sp.Grants) ec[g.Card] = Math.Max(ec.Get(g.Card, 0), 1);
            World.Player.EquipCards = ec;
            World.Specials = sp;
            Run.Potions = Math.Min(Run.Potions, sp.PotionSlots);
        }
        public void OnEquipmentChanged()
        {
            SyncEquipCards();
            World.RefreshStats();
            var main = Weapons.MainSkillOf(Run.Equipment);
            if (lastMain != "" && main != lastMain)
            {
                var p = World.Player; var def = GameData.GetSkill(main);
                World.Fx.Callout(p.X, p.Y, p.View.Height + 10, $"주력: {def.Name}", def.Color ?? "#ffffff");
                Tutorial?.Invoke("weapon_swap");
                p.Combo = 0;
            }
            lastMain = main;
            CheckResonances();
            EquipmentChanged?.Invoke();
        }
        bool StoreGlobe()
        {
            var cap = World.Specials?.PotionSlots ?? 0;
            if (cap <= 0 || Run.Potions >= cap) return false;
            Run.Potions++;
            var p = World.Player;
            World.Fx.FloatingText(p.X, p.Y, p.View.Height + 6, $"구급 상자 {JsFmt.Num(Run.Potions)}/{JsFmt.Num(cap)}", "#ff8080", 14);
            return true;
        }
        public void UsePotion()
        {
            var p = World.Player; var s = p.Stats;
            if (p.Dead || Modal || Paused) return;
            if (Run.Potions <= 0) { World.Fx.FloatingText(p.X, p.Y, p.View.Height, (World.Specials?.PotionSlots ?? 0) > 0 ? "구급 상자 없음" : "벨트가 없다", "#aaaaaa", 13); World.Fx.Sfx("fail"); return; }
            Run.Potions--;
            var heal = JsMath.Round(p.MaxHp * (double)GameData.DROPTABLES.HealthGlobe["healPct"] / 100 * (1 + s.PotionHealPct / 100));
            World.HealPlayer(heal);
            World.Fx.FloatingText(p.X, p.Y, p.View.Height, $"+{JsFmt.Num(heal)}", "#60ff60", 16);
            World.Fx.Ring(p.X, p.Y, 1, 0xff4040, 300, true);
            if (s.PotionHastePct > 0) { p.Buffs.Add(new Buff { Id = "potion_haste", Until = World.Time + 3, Effects = new List<Effect> { new Effect("attackSpeedPct", s.PotionHastePct) } }); World.MarkStatsDirty(); }
            if (s.PotionManaPct > 0) p.Mana = Math.Min(s.MaxMana, p.Mana + s.MaxMana * s.PotionManaPct / 100);
            if (p.EquipCards.Get("__potion_poison", 0) > 0) Procs.Cast("proc_venom", null);
            World.Interact.OnPotion();   // u0.18.0 기름 탄띠
            Procs.Trigger("potion");
            World.Fx.Sfx("pickup");
        }

        // ---------------- 상호작용 ----------------
        public bool TryInteract()
        {
            if (Modal || Gate || Leaving || World.Player.Dead) return false;
            var p = World.Player;
            if (Sealed != null && ChannelStart == null && Iso.Dist(p.Pos, new Vec(Sealed.X, Sealed.Y)) <= 1.2) { StartChannel(); return true; }
            if (Exit != null && Exit.Open && Iso.Dist(p.Pos, new Vec(Exit.X, Exit.Y)) <= INTERACT_R) { OpenZoneGate(); return true; }
            var po = JsSort.Sort(Portals.Where(x => Iso.Dist(p.Pos, new Vec(x.X, x.Y)) <= INTERACT_R).ToList(), (a, b) => Iso.Dist(p.Pos, new Vec(a.X, a.Y)) - Iso.Dist(p.Pos, new Vec(b.X, b.Y))).FirstOrDefault();
            if (po != null) { OpenPortal(po.Kind); return true; }
            return false;
        }
        /// <summary>가까우면 바로, 멀면 걸어가서 실행</summary>
        public void WalkThen(Vec t, Action f)
        {
            if (Iso.Dist(World.Player.Pos, t) <= INTERACT_R) f();
            else Ctrl.MoveTo(t, f, INTERACT_R - 0.2);
        }
        public void StartChannel()
        {
            if (ChannelStart != null || Leaving || Modal || World.Player.Dead || Sealed == null) return;
            if (Iso.Dist(World.Player.Pos, new Vec(Sealed.X, Sealed.Y)) > 1.2) return;
            ChannelStart = World.Time;
            World.Player.Path.Clear();
            Toast?.Invoke($"봉인 해제 중… {JsFmt.Num(CHANNEL_TIME)}초 (피격되거나 벗어나면 취소)", 1600);
            World.Fx.Sfx("portal");
        }
        void CancelChannel(string msg)
        {
            if (ChannelStart == null) return;
            ChannelStart = null;
            var p = World.Player;
            World.Fx.FloatingText(p.X, p.Y, p.View.Height + 10, msg, "#ff8080", 14);
        }
        /// <summary>채널링 진행도 0~1 (없으면 null)</summary>
        public double? ChannelProgress => ChannelStart == null ? (double?)null : Math.Min(1, (World.Time - ChannelStart.Value) / CHANNEL_TIME);
        void UpdateChannel()
        {
            if (ChannelStart == null || Sealed == null) return;
            var p = World.Player;
            if (Iso.Dist(p.Pos, new Vec(Sealed.X, Sealed.Y)) > 1.4) { CancelChannel("탈출구를 벗어남 — 취소"); return; }
            if (ChannelProgress >= 1)
            {
                ChannelStart = null;
                World.Fx.Ring(Sealed.X, Sealed.Y, 2.5, 0x8fd8ff, 500, true);
                Banner?.Invoke("무너진 갱", "살아서 빠져나왔다", 1500, "#9fd0ff");
                FinishRun("extract", "sealed");
            }
        }

        public (int n, int rare) Leftover() => Core.Portals.LeftoverSummary(Loot.Items.Select(g => { var c = Loot.Candidate(g); return new LeftoverCandidate { Rank = c.Rank, Kind = c.Kind }; }));

        /// <summary>확인창 정보 (web openZoneGate · openPortal이 만드는 GateInfo)</summary>
        public GateInfo BuildGateInfo(string mode)
        {
            var left = Leftover();
            var g = new GateInfo { Mode = mode, Depth = Run.Depth, LeftN = left.n, LeftRare = left.rare };
            if (mode == "zone")
            {
                var m = World.Map; var next = Run.MapIndex + 1;
                g.OnlyRare = Profile.Settings.ExitConfirm == "rare";
                g.HasZone = true;
                g.ZoneRareObjects = Breakables?.RareLeft().Count ?? 0;
                g.ZoneElites = World.Monsters.Count(o => !o.Dead && o.IsElite && o.Breakable == null);
                g.ZoneExplored = Run.Revealed != null ? Core.Portals.ExploredPct(Run.Revealed.Select(b => (double)b).ToList(), i => m.IsFloor(i % m.Width, i / m.Width)) : 0;
                g.ZoneNextName = next < MAP_NAMES.Length ? MAP_NAMES[next] : "다음 구역"; g.ZoneBoss = next == BOSS_MAP;
            }
            else if (mode == "extract") g.Summary = Extraction.SummarizeHaul(Run.RunHaul());
            else { var nd = GameData.GetDepth(Run.Depth + 1); g.NextDepth = Run.Depth + 1; g.NextMonsterMul = nd.MonsterMul; g.NextUnlockText = nd.UnlockText; }
            return g;
        }
        /// <summary>확인창이 필요하면 GateRequested, 아니면 바로 다음 구역</summary>
        public event Action<string> GateRequested;   // 'zone' | 'extract' | 'deeper'
        public void OpenZoneGate()
        {
            if (Gate || Modal || Leaving || World.Player.Dead) return;
            var left = Leftover();
            if (!Core.Portals.ShouldAskExit(Profile.Settings.ExitConfirm, left.rare) || GateRequested == null) { GotoNextMap(); return; }
            GateRequested("zone");
        }
        public void OpenPortal(string kind)
        {
            if (Gate || Modal || Leaving || World.Player.Dead) return;
            if (GateRequested == null) { if (kind == "rope") FinishRun("extract", "boss"); else GoDeeper(); return; }
            GateRequested(kind == "rope" ? "extract" : "deeper");
        }
        public void GoDeeper()
        {
            var p = World.Player;
            Run.Depth++; Run.MapIndex = 0; Run.Hp = p.Hp; Run.Mana = p.Mana;
            Profile.Stats.MaxDepth = Math.Max(Profile.Stats.MaxDepth, Run.Depth);
            Persist();
            Leaving = true;
            World.Fx.Sfx("portal");
            NextMap?.Invoke();
        }
        public void GotoNextMap()
        {
            if (Leaving) return;
            Leaving = true;
            var p = World.Player;
            Run.Hp = p.Hp; Run.Mana = p.Mana;
            Run.MapIndex++;
            World.Fx.Sfx("portal");
            NextMap?.Invoke();
        }

        // ---------------- 전투 결과 ----------------
        int tutT = 0;
        /// <summary>근처에 처음 나타난 것에 대한 튜토리얼 (무너진 갱·함정·파괴 오브젝트)</summary>
        void CheckTutorials()
        {
            tutT -= 1; if (tutT > 0) return; tutT = 20;
            var p = World.Player; bool Near(double x, double y, double r) => JsMath.Hypot(x - p.X, y - p.Y) <= r;
            if (Sealed != null && Near(Sealed.X, Sealed.Y, 6)) Tutorial?.Invoke("sealed");
            if (Traps != null && Traps.Defs.Any(d => d.Kind == "boulder" ? Near((d.From.X + d.To.X) / 2, (d.From.Y + d.To.Y) / 2, 5) : Near(d.At.X, d.At.Y, 5))) Tutorial?.Invoke("trap");
            if (Breakables != null && Breakables.Objects.Any(m => !m.Dead && Near(m.X, m.Y, 4))) Tutorial?.Invoke("breakable");
        }

        // ---------------- v0.10.0 파괴 오브젝트 ----------------
        void OnBreakableBroken(Monster m)
        {
            if (Breakables == null) return;
            var s = World.Player.Stats;
            var drops = Breakables.OnBroken(m, s.MagicFind, s.GoldFind);
            Run.BreakablesBroken += 1;
            if (m.Breakable?.Tier == "rare" && m.Breakable.Hazard == null) Run.RareOpened += 1;
            if (drops.Count > 0) Loot.SpawnDrops(m.X, m.Y, drops);
            if (m.Breakable?.Hazard == null && RightClick.OffhandKind(Run.Equipment.Shield) == "lantern") { var oil = Rc.RollBarrel(m.Breakable?.Tier ?? "common"); if (oil > 0) Rc.AddOil(oil); }
        }

        void OnMonsterKilled(Monster m)
        {
            Procs.Trigger("kill", m);
            GainXp(m.Xp);
            var cat = m.IsBoss ? "boss" : m.IsElite ? "elite" : m.Def.Drop;
            var s = World.Player.Stats;
            Ctrl.Runner.OnKill(m);
            var smart = new List<string> { Weapons.MainSkillOf(Run.Equipment) }; smart.AddRange(Run.Skills);
            var drops = Game.Core.Items.RollDrops(rng, cat, new DropContext { MagicFind = s.MagicFind, GoldFind = s.GoldFind, Depth = Run.Depth, UniqueFind = s.UniqueFind, ItemQuantity = s.ItemQuantity, SmartSkills = smart, Unidentified = true });
            if (World.HasRes("moonlit_treasury") && m.FrozenUntil > World.Time)
            {
                var prm = Resonance.GetResonance("moonlit_treasury").Params;
                drops.Add(Drop.Of("gold", null, JsMath.Round(rng.Int(prm["goldMin"], prm["goldMax"]) * (1 + s.GoldFind / 100))));
            }
            RollRelic(m, cat, drops);
            var avoid = new List<AvoidCircle>();
            if (m.IsBoss)
            {
                var arena = World.Map.Rooms.Count > 1 ? World.Map.Rooms[1] : World.Map.Rooms[0];
                portalSpots = Core.Portals.PickPortalSpots(arena, m.Pos, (x, y) => World.Map.WalkableR(x, y, 0.45));
                avoid.Add(new AvoidCircle { X = portalSpots.Value.a.X, Y = portalSpots.Value.a.Y, R = 1.4 });
                avoid.Add(new AvoidCircle { X = portalSpots.Value.b.X, Y = portalSpots.Value.b.Y, R = 1.4 });
            }
            if (drops.Count > 0) Loot.SpawnDrops(m.X, m.Y, drops, avoid, LootModel.StaggerFor(cat));
            if (m.IsElite) Run.ElitesKilled++;
            if (m.IsBoss && Weapons.WeaponTag(Run.Equipment) == "ranged") Run.BossKilledWithBow = true;
            if (m.IsBoss) OnBossKilled(m);
        }
        /// <summary>u0.16.0 유물(연쇄 무기·반지): 깊이 2부터, 정예는 드물게, 보스는 반드시 (cascade.json drops)</summary>
        void RollRelic(Monster m, string cat, List<Drop> drops)
        {
            if (Run.Depth < CascadeData.Drop("minDepth", 2) || m.Breakable != null) return;
            var chance = m.IsBoss ? CascadeData.Drop("boss", 1) : m.IsElite ? CascadeData.Drop("elite", 0) : CascadeData.Drop("normal", 0);
            var count = m.IsBoss ? (int)CascadeData.Drop("bossCount", 1) : 1;
            if (chance <= 0) return;
            for (int i = 0; i < count; i++)
            {
                if (chance < 1 && !rng.Chance(chance)) continue;
                var it = Game.Core.Items.CreateRelic(rng, Run.Depth);
                if (it != null) drops.Add(Drop.Of("item", it));
            }
        }
        void OnBossKilled(Monster m)
        {
            Profile.Stats.BossKills++;
            Persist();
            foreach (var o in World.Monsters.ToList()) if (o.SummonedBy == m && !o.Dead) World.KillMonster(o);
            World.Fx.Shake(0.012, 600);
            World.Hitstop(220);
            Banner?.Invoke("저주받은 대제사장 처치", "전리품을 다 챙긴 뒤 포탈을 고른다 — 탈출 밧줄(지상) · 심연의 균열(더 깊이)", 3200, "#c080ff");
            var spots = portalSpots ?? Core.Portals.PickPortalSpots(World.Map.Rooms.Count > 1 ? World.Map.Rooms[1] : World.Map.Rooms[0], m.Pos, (x, y) => World.Map.WalkableR(x, y, 0.45));
            World.Schedule(1.2, () =>
            {
                CreatePortal("rope", spots.a);
                CreatePortal("rift", spots.b);
                World.Schedule(0.9, () => Tutorial?.Invoke("boss_portals"));
            });
        }
        void CreatePortal(string kind, Vec at)
        {
            World.Fx.Ring(at.X, at.Y, 2, kind == "rope" ? 0xffc070u : 0xa060ffu, 500, true);
            World.Fx.Sfx("portal", 0.6);
            Portals.Add(new BossPortal { Kind = kind, X = at.X, Y = at.Y });
        }
        /// <summary>web GameScene.abandonRun: 원정 포기 = 사망 처리</summary>
        public void AbandonRun()
        {
            var p = World.Player;
            if (p.Dead || Leaving) return;
            p.Hp = 0; p.Dead = true;
            World.RaisePlayerDied();
        }
        void OnPlayerDied()
        {
            World.Fx.DeathBurst(World.Player.X, World.Player.Y, 60, 0x3d6fa8, 30);
            ChannelStart = null;
            Banner?.Invoke("사망", "안전 주머니만 남는다", 1600, "#ff5a5a");
            Tutorial?.Invoke("death");
            World.Schedule(1.4, () => FinishRun("death"));
        }

        public void FinishRun(string outcome, string via = "boss")
        {
            if (Leaving && outcome != "death") return;
            if (Finished == null && Leaving) return;
            Leaving = true;
            var runewordWorn = Run.Equipment.Values.Any(it => it?.Runeword != null);
            var haulValue = Extraction.SummarizeHaul(Run.RunHaul()).Value;
            var settle = outcome == "extract" ? Extraction.SettleExtract(Profile, Run.RunHaul()) : Extraction.SettleDeath(Profile, Run.RunHaul());
            var report = new RunReport { Outcome = outcome, Via = via, Depth = Run.Depth, Elites = Run.ElitesKilled, BowBoss = Run.BossKilledWithBow, RunewordWorn = runewordWorn, Value = haulValue, Breakables = Run.BreakablesBroken, RareOpened = Run.RareOpened, Digs = Run.DigsDone };
            var questsDone = Hideout.EvaluateQuests(Profile, report);
            var records = Hideout.UpdateRecords(Profile, report);
            var junk = false;
            if (outcome == "extract") { Hideout.RefreshStock(Profile, rng); Hideout.FillRequests(Profile, rng); junk = Salvage.MaybeJunkCart(Profile, rng); }
            Hideout.FillQuests(Profile, rng);
            Persist();
            var res = new RunResultData
            {
                Outcome = outcome, Via = via, Kills = Run.Kills, Level = Run.Level, TimeMs = JsClock.Now() - Run.StartTime, Depth = Run.Depth,
                Brought = settle.Kept, Lost = settle.Lost, AutoSold = settle.AutoSold,
                GoldKept = settle.GoldKept, GoldLost = settle.GoldLost, CrystalsKept = settle.CrystalsKept, CrystalsLost = settle.CrystalsLost,
                Runewords = Run.RunewordsCompleted, Fragments = Run.FragmentsFound,
                TotalValue = outcome == "extract" ? haulValue : 0, Records = records, Quests = questsDone,
                CodexNew = Resonance.CodexCount(Profile) - codexAtStart,
                UnidUids = settle.Kept.Where(it => it is EquipItem e && e.Unid == true && !settle.Overflow.Contains(it)).Select(it => it.Uid).ToList(),
                Overflow = settle.Overflow.Count, JunkCart = junk,
            };
            Finished?.Invoke(res);
        }

        // ---------------- 줍기 ----------------
        public bool TryPickup(GroundItem gi, string to = "bag", bool force = false, bool quiet = false)
        {
            var p = World.Player;
            if (!Loot.Items.Contains(gi) || (!force && Iso.Dist(p.Pos, new Vec(gi.X, gi.Y)) > 1.3)) return false;
            var d = gi.Drop;
            if (d.Type == "item" || d.Type == "rune" || d.Type == "consumable")
            {
                var inv = to == "safe" ? Run.SafePouch : Run.Inventory;
                if (!inv.Add(d.Item)) { if (!quiet) { if (to == "safe") Toast?.Invoke("안전 주머니에 공간이 없다", 2000); else BagFullNotice(); } return false; }
                AfterTake(gi);
                return true;
            }
            else if (d.Type == "fragment")
            {
                Run.FragmentsFound++;
                World.Fx.Sfx("pickup");
                var r = Save.AddFragment(Profile);
                Persist();
                if (r?.ResonanceId != null) Toast?.Invoke($"📜 해독 노트 — 미지의 주문 공명 힌트 ({JsFmt.Num(r.Level)}/2)  [K: 도감]", 3500);
                else if (r?.RunewordId != null) Toast?.Invoke($"📜 해독 노트 — 미지의 고대 주문 힌트 ({JsFmt.Num(r.Level)}/3)  [K: 도감]", 3500);
                else Toast?.Invoke("📜 해독 노트 — 모든 고대 주문과 공명을 이미 알고 있다", 2500);
            }
            else if (d.Type == "gold") { Run.Gold += d.Amount ?? 0; World.Fx.FloatingText(gi.X, gi.Y, 10, $"+{JsFmt.Num(d.Amount ?? 0)}", "#e8d070", 13); World.Fx.Sfx("gold"); }
            Loot.Remove(gi);
            Picked?.Invoke(gi);
            return true;
        }
        void NoteWeapon(Item it)
        {
            var got = WeaponCodex.Discover(Profile, it);
            if (got == null) return;
            Persist();
            var b = GameData.GetBase(((EquipItem)it).BaseId);
            Toast?.Invoke($"🗡 무기 도감 등록: {b.Name} ({WeaponCodex.Count(Profile)}/{WeaponCodex.Total})" + (got.Count > 0 ? $" — 보상: {string.Join(" · ", got.Select(m => m.Text))}" : ""), 3000);
        }
        double bagFullAt = -9;
        void BagFullNotice()
        {
            var now = JsClock.Now() / 1000;
            if (now - bagFullAt < 1) return;
            bagFullAt = now;
            var p = World.Player;
            World.Fx.FloatingText(p.X, p.Y, p.View.Height + 8, "가방이 가득 찼다", "#ff6060", 15);
            World.Fx.Sfx("fail");
            BagFull?.Invoke();
        }
        void AfterTake(GroundItem gi)
        {
            var d = gi.Drop;
            if (d.Type == "item" && d.Item is EquipItem ei && ei.Rarity == "normal" && ei.Sockets > 0) Tutorial?.Invoke("socket");
            if (d.Type == "item" && d.Item is EquipItem ej && ej.Unid == true) Tutorial?.Invoke("unid");
            if (d.Type == "item" || d.Type == "rune" || d.Type == "consumable") FeedLine?.Invoke(Items.ItemDisplayName(d.Item), LootModel.RarityCss(Items.ItemColorKey(d.Item)));
            if (d.Type == "item")
            {
                var bl = ItemSkills.BuildLinks(d.Item, Weapons.MainSkillOf(Run.Equipment), Run.Skills);
                if (bl.Count > 0) Toast?.Invoke($"★ {string.Join(" · ", bl.Select(l => GameData.GetSkill(l.Skill).Name).Distinct())} 강화 장비", 2400);
            }
            if (d.Type == "rune" && d.Item is RuneItem ri) { Run.RunesFound.Add(ri.RuneId); Toast?.Invoke($"{GameData.GetRune(ri.RuneId).Glyph} {GameData.GetRune(ri.RuneId).Name} 석판 획득", 2000); }
            World.Fx.Sfx("pickup");
            Loot.Remove(gi);
            Picked?.Invoke(gi);
        }
        /// <summary>걸어가서 줍기</summary>
        public void WalkPickup(GroundItem gi)
        {
            var reach = LabelLayout.LABELS.ReachRadius;
            if (Iso.Dist(World.Player.Pos, new Vec(gi.X, gi.Y)) <= reach) { TryPickup(gi, "bag", true); return; }
            // u0.21.0 손이 닿는 거리(reachRadius)에 들어오면 멈추지 않고 바로 줍는다 (전에는 1.1까지 걸어간 뒤 1.3 안인지 다시 봤다)
            Ctrl.MoveTo(new Vec(gi.X, gi.Y), () => TryPickup(gi, "bag", Iso.Dist(World.Player.Pos, new Vec(gi.X, gi.Y)) <= reach + 0.05), reach * 0.9);
        }
        /// <summary>G 빠른 줍기</summary>
        public void QuickPickup()
        {
            if (Modal || Paused || World.Player.Dead) return;
            var p = World.Player;
            if (Sealed != null && ChannelStart == null && Iso.Dist(p.Pos, new Vec(Sealed.X, Sealed.Y)) <= 1.2) { StartChannel(); return; }
            var t = Controls.QuickPickTarget(Loot.Items.Where(g => g.Landed).Select(g => Loot.Candidate(g)).ToList(), p.Pos);
            if (t == null) return;
            var gi = Loot.ById(t.Id);
            if (t.Walk) { var reach = LabelLayout.LABELS.ReachRadius; Ctrl.MoveTo(new Vec(gi.X, gi.Y), () => TryPickup(gi, "bag", Iso.Dist(World.Player.Pos, new Vec(gi.X, gi.Y)) <= reach + 0.05), reach * 0.9); }
            else TryPickup(gi, "bag", true);
        }
        public void DropItemToGround(Item item)
        {
            var p = World.Player;
            var drop = item is RuneItem ? Drop.Of("rune", item) : item is ConsumableItem ? Drop.Of("consumable", item) : Drop.Of("item", item);
            Loot.Spawn(drop, new Vec(p.X + 0.4, p.Y + 0.4), new Vec(p.X, p.Y));
        }

        // ---------------- 성장 ----------------
        public void GainXp(double n)
        {
            if (Run.Level >= GameData.SKILL_CONFIG.MaxLevel) return;
            Run.Xp += JsMath.Round(n * (1 + World.Player.Stats.XpPct / 100));
            while (Run.Xp >= StatCalc.XpToNext(Run.Level) && Run.Level < GameData.SKILL_CONFIG.MaxLevel)
            {
                Run.Xp -= StatCalc.XpToNext(Run.Level);
                Run.Level++;
                PendingLevelUps++;
                var p = World.Player;
                World.Fx.FloatingText(p.X, p.Y, p.View.Height + 20, "LEVEL UP!", "#ffe14a", 22);
                World.Fx.Ring(p.X, p.Y, 1.6, 0xffe14a, 500, true);
                World.MarkStatsDirty();
                World.RefreshStats();
                p.Hp = Math.Min(p.MaxHp, p.Hp + p.MaxHp * (GameData.SKILL_CONFIG.LevelUpHealPct ?? 100) / 100);
                World.Fx.Sfx("levelUp");
            }
        }
        /// <summary>레벨업 3지선다 열기 요청 (레벨, 선택지). Runtime(또는 봇)이 PickChoice로 답한다</summary>
        public event Action<double, List<Choice>> LevelUpRequested;
        void MaybeShowLevelUp()
        {
            // u0.19.2 출구 확인창(Gate)이 떠 있으면 레벨업 창은 그 뒤로 미룬다 — 두 창이 겹쳐 떴다 (플레이 점검 A4)
            if (Modal || Gate || PendingLevelUps <= 0 || World.Player.Dead || Leaving) return;
            PendingLevelUps--;
            var level = Run.Level - PendingLevelUps;
            var choices = Progression.RollChoices(rng, Run.BuildState());
            Ctrl.PointerDown = false;
            if (choices.Count == 0) return;
            Modal = true;
            if (LevelUpRequested != null) LevelUpRequested(level, choices);
            else PickChoice(choices[0], null);
            Tutorial?.Invoke("levelup");
        }
        public List<Choice> RerollChoices()
        {
            if (Run.RefreshesLeft <= 0) return null;
            Run.RefreshesLeft--;
            return Progression.RollChoices(rng, Run.BuildState());
        }
        public void PickChoice(Choice c, int? slot)
        {
            var st = Run.BuildState();
            Progression.ApplyChoice(st, c, slot);
            Run.Skills = st.Skills;
            Modal = false;
            World.MarkStatsDirty();
        }

        /// <summary>한 프레임. dtReal = 실제 경과(초). 일시정지·튜토리얼 중엔 부르지 않는다</summary>
        public void Update(double dtReal)
        {
            if (Paused) return;
            MaybeShowLevelUp();
            if (!Modal && !Gate)
            {
                World.Update(dtReal, dt => Ctrl.Update(dt));
                var ldt = Math.Min(dtReal, 0.05);
                if (!World.Frozen) { Traps?.Update(ldt); Breakables?.Update(ldt); Rc.Update(ldt); }
                Dig.Update(ldt);   // v0.19.1 발굴 바늘은 실시간 — 히트스톱 중에도 멈추지 않는다
                CheckTutorials();
            }
            Minimap.Update(dtReal);
            Loot.Update(Math.Min(0.1, dtReal));
            if (!Modal && !Gate) UpdateChannel();
        }
    }
}
