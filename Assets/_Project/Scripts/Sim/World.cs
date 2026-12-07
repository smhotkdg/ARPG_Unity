// game/World.ts — 맵 + 엔티티 + 전투 처리. 한 맵(필드/보스방)마다 새로 만든다.
// 그리기(Phaser)는 빼고 이펙트·소리는 Fx 이벤트로 낸다. 전역 rng 소비 순서는 웹과 같다.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    public class HitOptions
    {
        public double? Knockback, Hitstop, Fixed, CritBonus, CritDamageBonus, StaggerMul, BonusPct;
        public bool? Elemental, Procs;
        public string Color, SkillId;
        public bool Strong, Skill, Main, Ranged, FromProc;
    }
    public class DamageOpts
    {
        public bool Crit; public string Color; public double? Knockback; public Vec From; public bool FromPlayer; public bool Strong;
        public string Kind; public double? Stagger; public bool Trap;
    }
    public class Decoration { public int X, Y; public string Id; }

    public class World
    {
        public static readonly string BURN_COLOR = "#ff9040";
        public static readonly string POISON_COLOR = "#b8e060";
        static Rng rng => GlobalRng.Instance;
        /// <summary>web Math.random 대신 (연출·재경로 타이머). 전역 rng 순서에 영향을 주지 않는다</summary>
        public static Rng MathRandom = new Rng(12345);

        public readonly SimFx Fx = new SimFx();
        public readonly GameMap Map;
        public readonly RunState Run;
        public readonly Settings Settings;
        public Player Player;
        public List<Monster> Monsters = new List<Monster>();
        readonly List<Monster> monsterSnap = new List<Monster>();
        public List<Projectile> Projectiles = new List<Projectile>();
        public List<PlayerProjectile> PlayerProjectiles = new List<PlayerProjectile>();
        public List<GroundField> Fields = new List<GroundField>();
        public List<Trap> Traps = new List<Trap>();
        public List<Banner> Banners = new List<Banner>();
        public readonly List<Decoration> Decorations = new List<Decoration>();
        readonly HashSet<int> decorCells = new HashSet<int>();
        /// <summary>그리기용 바닥: 웹은 장식을 놓기(map.set 0) 전에 바닥·벽을 그린다 → 장식 칸도 바닥</summary>
        public bool ViewFloor(int x, int y) => Map.IsFloor(x, y) || decorCells.Contains(y * Map.Width + x);
        /// <summary>그리기용 벽: 바닥이 아니고 주변 8칸에 (그리기용) 바닥이 있음</summary>
        public bool ViewWall(int x, int y)
        {
            if (ViewFloor(x, y)) return false;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (ViewFloor(x + dx, y + dy)) return true;
            return false;
        }
        public readonly int BiomeIndex;
        public double Time = 0;
        double hitstopLeft = 0;
        double slowmoLeft = 0, slowmoScale = 1;
        readonly DamageMerger merger = new DamageMerger();
        public readonly MassacreChain Massacre = new MassacreChain();
        double massacreXp = 0;
        public class CombatCounters { public double Staggers, Knockdowns, Overkills, ManaGained, MainHits, Blocked; public Dictionary<string, double> Reactions = new Dictionary<string, double>(); }
        public readonly CombatCounters CombatStats = new CombatCounters();
        readonly List<(double at, Action fn)> scheduled = new List<(double, Action)>();
        bool statsDirty = true;
        public EquipSpecials Specials;
        /// <summary>v0.18.0 우클릭 막기·패링 (RightClickSystem이 연결): null = 패링으로 무효</summary>
        public Func<double, string, Monster, Vec, Projectile, double?> Guard;
        /// <summary>주력 휘두름의 몸체 동작 (HandRig.attackAnim과 같은 규칙) — 히트스톱 배율</summary>
        public string AttackAnim = "slash";
        /// <summary>총구 화면 좌표 (Runtime 리그가 채움, 없으면 null)</summary>
        public Func<Vec> GunTip;
        /// <summary>손잡이(탄피 나오는 곳) 화면 좌표 (Runtime 리그)</summary>
        public Func<Vec> GripWorld;
        /// <summary>v0.18.0 정조준 보너스 (RightClickSystem이 연결)</summary>
        public class RcAimBonus { public double RangeMul = 1, CritBonus, SpreadMul = 1, CritDamagePct; }
        public Func<RcAimBonus> RcAim;
        /// <summary>v0.18.0 우클릭 자세 (RightClickSystem이 연결) — 리그 hold·바라볼 방향</summary>
        public Func<RcPoseOut> RcPoseFn;
        /// <summary>손 분리형 리그(기본) — 초승달 베기 대신 무기 궤적</summary>
        public bool HandArt => (Settings.PlayerArt ?? "hand") == "hand";
        /// <summary>보이는 소품: 포탑·소환수 (Runtime이 그림)</summary>
        public class Prop { public string Kind; public double X, Y; public uint Color; public bool Alive = true; public readonly int Id = ++seq; static int seq; }
        public readonly List<Prop> Props = new List<Prop>();

        // ---- 이벤트 (web emit) ----
        public event Action<double> PlayerDamaged;
        public event Action<string> SkillCast;
        public event Action<double, double> MassacreEnd;
        public event Action<Projectile> ArrowBlocked;
        public event Action<Monster> Blocked;
        public event Action<Monster> BreakableBroken;
        public event Action<Monster> MonsterKilled;
        public event Action<Monster, bool> PlayerHitMonster;
        public event Action<double> ManaGain;
        public event Action<Monster> MonsterStaggered;
        public event Action<string> Reaction;
        public event Action PlayerDied;
        /// <summary>원정 포기 (web abandonRun) — 사망과 같은 흐름</summary>
        public void RaisePlayerDied() => PlayerDied?.Invoke();
        public void EmitSkillCast(string id) { SkillCast?.Invoke(id); OnSkillCastRig(id); }

        public World(GameMap map, RunState run, Settings settings)
        {
            Map = map; Run = run; Settings = settings ?? new Settings();
            var dc = GameData.GetDepth(run.Depth);
            BiomeIndex = (int)Math.Min(run.Depth, 4) - 1;
            // renderMap의 장식: 방 모서리에만 (rng 소비 + 막힘)
            var decor = ((JArray)dc.Biome["decor"]).Select(t => (string)t).ToList();
            foreach (var r in map.Rooms)
                foreach (var c in MapGen.DecorationSpots(map, r))
                {
                    if (!rng.Chance(0.6)) continue;
                    Decorations.Add(new Decoration { X = (int)c.X, Y = (int)c.Y, Id = rng.Pick(decor) }); decorCells.Add((int)c.Y * map.Width + (int)c.X);
                    map.Set((int)c.X, (int)c.Y, 0);
                }
        }

        // ---------------- 생성 ----------------
        /// <summary>플레이어 몸체 높이(px): 손 분리형 칩 발 y=44 × 배율</summary>
        public double PlayerHeight => 44 * (Settings.PixelCrisp ? 4.0 / 3 : 1.5);

        public Player SpawnPlayer(Vec at)
        {
            var p = new Player();
            Player = p;
            p.View.Height = PlayerHeight;
            PlayerDamaged += _ => { if (p.Swing == null) Fx.RigPlay("hit"); };
            p.X = at.X; p.Y = at.Y; p.Radius = 0.28;
            RefreshStats();
            p.Hp = Run.Hp < 0 ? p.MaxHp : Math.Min(Run.Hp, p.MaxHp);
            p.Mana = Run.Mana < 0 ? p.Stats.MaxMana : Math.Min(Run.Mana, p.Stats.MaxMana);
            return p;
        }
        void OnSkillCastRig(string id)
        {
            if (id == "__dash") return;
            var anim = GameData.GetSkill(id).Anim ?? "cast";
            Fx.RigPlay(anim, anim == "cast" ? (double?)null : 0.32);
        }

        public static double J(JObject o, string k) => (double)o[k];

        public Monster SpawnMonster(string id, Vec at, ElitePrefixDef elite = null, int? mapIndex = null)
        {
            var def = GameData.GetMonster(id);
            var mi = mapIndex ?? Run.MapIndex;
            var tierMul = GameData.GetDepth(Run.Depth).MonsterMul;
            var hpMul = (1 + J(GameData.SCALING, "perMapHpMul") * mi) * tierMul;
            var dmgMul = (1 + J(GameData.SCALING, "perMapDamageMul") * mi) * tierMul;
            if (elite != null) { hpMul *= J(GameData.ELITE, "hpMul"); dmgMul *= J(GameData.ELITE, "damageMul"); }
            var isBoss = def.Behavior == "boss";
            var m = new Monster(def, elite, hpMul, dmgMul);
            m.View.Height = isBoss ? 162 : 90 * (elite != null ? J(GameData.ELITE, "scale") : 1);
            m.X = at.X; m.Y = at.Y; m.SpawnTime = Time;
            if (elite != null)
            {
                m.Xp *= J(GameData.ELITE, "xpMul");
                m.Radius *= 1.15;
                var e = elite.Effects;
                if (e.SpeedMul is double sm && sm != 0) m.Speed *= sm;
                if (e.AttackCooldownMul is double am && am != 0) m.AttackCooldown *= am;
                if (e.DamageTakenMul is double dm && dm != 0) m.DamageTakenMul = dm;
                if (e.FireDamage != null) m.FireDamage = e.FireDamage;
            }
            m.Xp = JsMath.Round(m.Xp * (1 + 0.15 * mi) * tierMul * (GameData.GetDepth(Run.Depth).XpMul ?? 1));
            if (elite != null || isBoss) m.Stagger = Combat.NewStagger(m.MaxHp, isBoss ? "boss" : "elite");
            Monsters.Add(m);
            return m;
        }

        public ElitePrefixDef RandomElitePrefix() => rng.Pick(GameData.ELITE_PREFIXES);

        public Monster SpawnBreakable(BreakableSpawn sp)
        {
            var t = Breakables.GetBreakableType(sp.Type);
            var radius = (double)Breakables.BREAKABLES["radius"];
            var def = new MonsterDef { Id = "brk_" + t.Id, Name = t.Name, Hp = t.Hits, Damage = new double[] { 0, 0 }, Speed = 0, AttackRange = 0, AttackCooldown = 99, Behavior = "breakable", AggroRange = 0, Xp = 0, Drop = "normal", Radius = radius, Color = t.Color };
            var m = new Monster(def, null, 1, 0);
            m.MaxHp = m.Hp = t.Hits;
            m.X = sp.X; m.Y = sp.Y; m.Radius = radius;
            m.View.Height = 54;
            m.Breakable = new BreakableInfo { Type = t.Id, Tier = sp.Tier, Hazard = sp.Hazard };
            Monsters.Add(m);
            return m;
        }

        // ---------------- 스탯 ----------------
        public void MarkStatsDirty() { statsDirty = true; }
        public void RefreshStats()
        {
            var p = Player;
            var buffs = p.Buffs.SelectMany(b => b.Effects).Concat(Run.PassiveEffects()).Concat(p.BannerEffects).ToList();
            var oldMax = p.MaxHp;
            p.Stats = StatCalc.ComputeStats(new StatInput { Level = Run.Level, Equipment = Run.Equipment, Buffs = buffs });
            p.MaxHp = p.Stats.MaxHp;
            if (oldMax > 1 && p.MaxHp > oldMax) p.Hp += p.MaxHp - oldMax;
            p.Hp = Math.Min(p.Hp, p.MaxHp);
            p.Mana = Math.Min(p.Mana, p.Stats.MaxMana);
            statsDirty = false;
        }

        // ---------------- 루프 ----------------
        public void Schedule(double delay, Action fn) { scheduled.Add((Time + delay, fn)); }
        public void Hitstop(double ms) { hitstopLeft = Math.Max(hitstopLeft, ms / 1000); }
        public bool Frozen => hitstopLeft > 0;
        public double HitstopLeft => hitstopLeft;

        public void Update(double dtReal, Action<double> playerUpdate)
        {
            if (hitstopLeft > 0) { hitstopLeft -= dtReal; ViewTick(); return; }
            var dt = Math.Min(dtReal, 0.05);
            if (slowmoLeft > 0) { slowmoLeft -= dtReal; dt *= slowmoScale; }
            Time += dt;
            if (statsDirty) RefreshStats();
            for (int i = scheduled.Count - 1; i >= 0; i--)
                if (i < scheduled.Count && scheduled[i].at <= Time) { var s = scheduled[i]; scheduled.RemoveAt(i); s.fn(); }
            playerUpdate?.Invoke(dt);
            // u0.8.0: 매 프레임 ToList 대신 재사용 버퍼에 복사 (순서·내용 같음)
            monsterSnap.Clear(); monsterSnap.AddRange(Monsters);
            foreach (var m in monsterSnap) if (!m.Dead) MonsterAI.UpdateMonster(this, m, dt);
            monsterSnap.Clear();
            UpdateProjectiles(dt);
            UpdatePlayerProjectiles(dt);
            UpdateFields(dt);
            UpdateDots(dt);
            Separate();
            // u0.8.0: 죽은 몬스터가 있을 때만 새 목록 (LINQ 없이, 순서 그대로)
            var anyDead = false; foreach (var m in Monsters) if (m.Dead) { anyDead = true; break; }
            if (anyDead) { var alive = new List<Monster>(Monsters.Count); foreach (var m in Monsters) if (!m.Dead) alive.Add(m); Monsters = alive; }
            foreach (var m in Monsters) if (m.Stagger != null) Combat.DecayStagger(m.Stagger, Time, dt);
            var chain = Massacre.Expire(Time);
            if (chain != null)
            {
                var p = Player;
                Fx.FloatingText(p.X, p.Y, p.View.Height + 34, $"학살 ×{JsFmt.Num(chain.Value)} 끝" + (massacreXp != 0 ? $" · 경험치 +{JsFmt.Num(JsMath.Round(massacreXp))}" : ""), "#ffb060", 15);
                MassacreEnd?.Invoke(chain.Value, massacreXp);
                massacreXp = 0;
            }
            merger.Prune(Time);
            ViewTick();
        }
        public void Slowmo(double sec, double scale) { slowmoLeft = Math.Max(slowmoLeft, sec); slowmoScale = scale; }

        /// <summary>web syncViews 안의 로직: 랜턴 불빛 안의 적 둔화 (히트스톱 중에도 매 프레임)</summary>
        void ViewTick()
        {
            var p = Player; if (p == null) return;
            var lr = p.Stats?.LanternSlow ?? 0;
            if (lr > 0) foreach (var m in MonstersInRadius(p.X, p.Y, lr)) m.SlowUntil = Math.Max(m.SlowUntil, Time + 0.25);
        }

        // ---------------- 이동 ----------------
        public bool MoveActor(Actor a, double dx, double dy, bool keepSpeed = false)
        {
            var len = JsMath.Hypot(dx, dy);
            if (len < 1e-6) return true;
            var r = a.Radius * 0.85;
            var res = Collision.SweepCircle(Map, a.X, a.Y, dx, dy, r);
            double x = res.X, y = res.Y;
            double mx = x - a.X, my = y - a.Y; var moved = JsMath.Hypot(mx, my);
            if (keepSpeed && moved > len * 0.15 && moved < len * 0.97)
            {
                var r2 = Collision.SweepCircle(Map, a.X, a.Y, (mx / moved) * len, (my / moved) * len, r);
                x = r2.X; y = r2.Y; mx = x - a.X; my = y - a.Y;
            }
            a.X = x; a.Y = y;
            return JsMath.Hypot(mx, my) > len * 0.1;
        }

        public void SteerTowards(Monster a, Vec target, double speed, double dt)
        {
            if (Time < a.RootUntil) return;
            var step = speed * dt;
            var goal = target;
            if (!Pathfinding.LineWalkable(Map, a.Pos, target, a.Radius * 0.8))
            {
                a.RepathT -= dt;
                if (a.RepathT <= 0 || a.Path.Count == 0)
                {
                    a.Path = Pathfinding.FindPath(Map, a.Pos, target, 1500) ?? new List<Vec>();
                    a.RepathT = 0.5 + MathRandom.Next() * 0.3;
                }
                while (a.Path.Count > 0 && Iso.Dist(a.Pos, a.Path[0]) < 0.25) a.Path.RemoveAt(0);
                if (a.Path.Count > 0) goal = a.Path[0];
            }
            else a.Path.Clear();
            var d = Iso.Dist(a.Pos, goal);
            if (d < 0.01) return;
            var ddx = ((goal.X - a.X) / d) * Math.Min(step, d); var ddy = ((goal.Y - a.Y) / d) * Math.Min(step, d);
            MoveActor(a, ddx, ddy);
            a.View.FacingSx = Iso.TileToScreen(ddx, ddy).X;
        }

        void Separate()
        {
            var ms = Monsters; var p = Player;
            for (int i = 0; i < ms.Count; i++)
            {
                var a = ms[i];
                if (a.Dead) continue;
                for (int j = i + 1; j < ms.Count; j++)
                {
                    var b = ms[j];
                    if (b.Dead) continue;
                    double dx = b.X - a.X, dy = b.Y - a.Y; var d = JsMath.Hypot(dx, dy); var min = a.Radius + b.Radius;
                    if (d > 0 && d < min)
                    {
                        double nx = dx / d, ny = dy / d;
                        if (a.Breakable != null && b.Breakable != null) continue;
                        if (a.Breakable != null) { MoveActor(b, nx * (min - d), ny * (min - d)); continue; }
                        if (b.Breakable != null) { MoveActor(a, -nx * (min - d), -ny * (min - d)); continue; }
                        var push = (min - d) / 2 * 0.5;
                        MoveActor(a, -nx * push, -ny * push); MoveActor(b, nx * push, ny * push);
                    }
                }
                {
                    double dx = a.X - p.X, dy = a.Y - p.Y; var d = JsMath.Hypot(dx, dy); var min = a.Radius + p.Radius;
                    if (d > 0 && d < min)
                    {
                        if (a.Breakable != null) MoveActor(p, (-dx / d) * (min - d), (-dy / d) * (min - d));
                        else MoveActor(a, (dx / d) * (min - d), (dy / d) * (min - d));
                    }
                }
            }
        }

        void UpdateDots(double dt)
        {
            foreach (var m in Monsters.ToList())
            {
                if (m.Dead) continue;
                if (m.KnockT > 0)
                {
                    var k = Math.Min(dt, m.KnockT);
                    MoveActor(m, m.KnockVx * k, m.KnockVy * k);
                    m.KnockT -= dt; m.KnockVx *= 0.85; m.KnockVy *= 0.85;
                }
                if (m.Breakable != null) { m.Bleeds.Clear(); m.KnockT = 0; continue; }
                if (m.Bleeds.Count > 0)
                {
                    m.Bleeds = m.Bleeds.Where(b => b.Until > Time).ToList();
                    var dps = m.Bleeds.Aggregate(0.0, (s, b) => s + b.Dps);
                    if (dps > 0)
                    {
                        m.Hp -= dps * dt * m.DamageTakenMul;
                        m.PatternData["bleedAcc"] = m.PatternData.Get("bleedAcc", 0) + dps * dt;
                        if (m.PatternData["bleedAcc"] >= 4 || m.Hp <= 0)
                        {
                            ShowDamage(m, m.PatternData["bleedAcc"], color: m.Bleeds.Count > 0 && m.Bleeds[0].Color != null ? m.Bleeds[0].Color : "#ff5a5a", kind: "dot");
                            m.PatternData["bleedAcc"] = 0;
                        }
                        if (m.Hp <= 0) KillMonster(m);
                    }
                }
            }
        }

        // ---------------- 투사체 ----------------
        public void FireArrow(Monster from, double damage, double speed)
        {
            var p = Player;
            double dx = p.X - from.X, dy = p.Y - from.Y; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
            Projectiles.Add(new Projectile { X = from.X, Y = from.Y, Vx = (dx / d) * speed, Vy = (dy / d) * speed, Ttl = 2, Damage = damage, From = from });
        }
        void UpdateProjectiles(double dt)
        {
            var p = Player;
            foreach (var pr in Projectiles.ToList())
            {
                pr.X += pr.Vx * dt; pr.Y += pr.Vy * dt; pr.Ttl -= dt;
                if (!Map.Walkable(pr.X, pr.Y)) pr.Ttl = 0;
                else if (JsMath.Hypot(pr.X - p.X, pr.Y - p.Y) < 0.45 && !p.Dead)
                {
                    if (Time < p.BlockUntil) { ArrowBlocked?.Invoke(pr); Fx.Sparks(p.X, p.Y, 40, 0xa0d0ff, 10, 1); }
                    else DamagePlayer(pr.Damage, "phys", null, new Vec(pr.X - pr.Vx * 0.2, pr.Y - pr.Vy * 0.2), pr);
                    pr.Ttl = 0;
                }
            }
            Projectiles = Projectiles.Where(pr => pr.Ttl > 0).ToList();
        }

        // ---------------- 전투 ----------------
        public double RollPlayerDamage(double mult) { var s = Player.Stats; return rng.Range(s.MinDamage, s.MaxDamage + 1) * mult; }
        public double MonsterHeight(Monster m) => m.View.Height;
        static double FamilyBonusOf(string fam, RunState run, Stats s) => Game.Core.Skills.FamilyBonus(fam, run.Cards, s.ToDict());

        public bool PlayerHit(Monster m, double mult, HitOptions opts = null)
        {
            opts = opts ?? new HitOptions();
            if (m.Dead) return false;
            if (m.Breakable != null) { DamageMonster(m, 1, new DamageOpts { From = Player.Pos, FromPlayer = true }); return false; }
            var s = Player.Stats;
            var dmg = opts.Fixed ?? RollPlayerDamage(mult);
            var elemental = opts.Elemental ?? true;
            if (elemental) dmg += s.FireDamage + s.ColdDamage;
            var bonus = opts.BonusPct ?? 0;
            if (opts.Skill) bonus += s.SkillDamagePct + (opts.Ranged ? s.RangedSkillDamagePct : s.MeleeSkillDamagePct);
            if (opts.Main && Player.EmpowerUntil > Time) { bonus += Player.EmpowerPct; Player.EmpowerUntil = 0; Fx.Callout(m.X, m.Y, m.View.Height, "기습!", "#ffd860"); }
            if (opts.Main) bonus += s.MainSkillDamagePct;
            var famSkill = opts.SkillId != null ? GameData.GetSkill(opts.SkillId) : null;
            if (famSkill?.Family != null) bonus += FamilyBonusOf(famSkill.Family, Run, s);
            var pl = Player;
            if (Run.PassiveOn("berserker"))
            {
                var at = Run.PassiveMod("berserker", "berserkThreshold")?.Get("at", 0) ?? 0;
                var missing = 1 - pl.Hp / pl.MaxHp;
                bonus += Run.PassiveParams("berserker")["maxBonus"] * Math.Min(1, missing / Math.Max(0.01, 1 - at / 100));
            }
            if (opts.Ranged && Run.PassiveOn("marksman"))
            {
                var mp = Run.PassiveParams("marksman"); var d = JsMath.Hypot(m.X - pl.X, m.Y - pl.Y);
                bonus += mp["maxBonus"] * Math.Max(0, Math.Min(1, (d - mp["near"]) / Math.Max(0.5, mp["far"] - mp["near"])));
            }
            var rd = Run.PassiveMod("rage", "rageDamage");
            if (rd != null) bonus += rd["perStack"] * pl.RageStacks;
            if (m.Def.Cursed == true) bonus += s.CursedDamagePct;
            if (m.LitUntil > Time) bonus += s.LightDamagePct;
            if (s.LowHpDamagePct != 0 && Player.Hp / Player.MaxHp <= 0.35) bonus += s.LowHpDamagePct;
            if (bonus != 0) dmg *= 1 + bonus / 100;
            var critChance = s.CritChance + (opts.CritBonus ?? 0);
            if (m.MarkedUntil > Time) critChance += m.PatternData.Get("markCrit", 0);
            if (opts.Ranged && JsMath.Hypot(m.X - pl.X, m.Y - pl.Y) >= 5) critChance += Run.PassiveMod("marksman", "farCrit")?.Get("crit", 0) ?? 0;
            var sureCrit = opts.SkillId != null && Combat.EXECUTE_SKILLS.Contains(opts.SkillId) && (Time < m.StunUntil || Combat.IsStaggered(m.Stagger, Time));
            var parryCrit = !opts.FromProc && pl.SureCritUntil > Time;
            if (parryCrit) { pl.SureCritUntil = 0; Fx.Callout(m.X, m.Y, m.View.Height + 4, "반격!", "#ffe080"); }
            var crit = sureCrit || parryCrit || rng.Chance(Math.Min(95, critChance) / 100);
            if (crit) dmg *= 1 + (s.CritDamage + (sureCrit ? s.ExecCritDamagePct : 0) + (opts.CritDamageBonus ?? 0)) / 100;
            var skillDef = opts.SkillId != null ? GameData.GetSkill(opts.SkillId) : null;
            var staggerVal = (skillDef?.Stagger ?? (double)Combat.COMBAT_CFG["stagger"]["defaultSkill"]) * (opts.StaggerMul ?? 1);
            var strong = opts.Strong || crit || staggerVal >= 150;
            var ws = SfxRules.WeaponSounds(Weapons.WeaponTypeOf(Run.Equipment.Weapon), Run.Equipment.Weapon?.BaseId);
            Fx.PlayHit(opts.Main ? ws.hit : opts.Ranged ? "hit_bullet" : strong ? "hit_heavy" : "hit", MaterialOf(m), crit, strong && !crit);
            if (sureCrit) ReactionFx(m, "sure_crit");
            var hpBefore = m.Hp;
            var conv = Specials != null ? ItemSkills.ConvertFor(Specials, opts.SkillId, opts.Ranged ? "ranged" : "melee") : (0.0, 0.0);
            double cf = conv.Item1, cc = conv.Item2;
            if (Run.PassiveOn("alchemist") && cf + cc > 0)
            {
                var ap = Run.PassiveParams("alchemist");
                if (cf > 0) cf = Math.Min(100, cf + ap["convertBonus"]); if (cc > 0) cc = Math.Min(100, cc + ap["convertBonus"]);
                dmg *= 1 + (ap["convertDamage"] / 100) * Math.Min(1, (cf + cc) / 100);
            }
            var convColor = cf >= cc && cf > 0 ? "#ff9a50" : cc > 0 ? "#9fd8ff" : null;
            var hadFrozen = Time < m.FrozenUntil;
            var bleedLeft = BleedRemaining(m);
            var killed = DamageMonster(m, dmg, new DamageOpts { Crit = crit, Color = opts.Color ?? convColor, Knockback = opts.Knockback ?? 0.35, From = Player.Pos, FromPlayer = true, Strong = strong, Stagger = staggerVal * (1 + s.StaggerPct / 100) });
            if (opts.Main && !opts.FromProc) GainMainMana(opts.Ranged);
            if (!killed)
            {
                var flags = new HitFlags { Strong = strong, Crit = crit };
                var st = StatusOf(m); st.Frozen = hadFrozen; st.Bleed = bleedLeft > 0;
                foreach (var r in Combat.ReactionsFor(st, flags)) if (r.Id == "shatter" || r.Id == "arterial") TriggerReaction(m, r, bleedLeft);
            }
            if (!killed && (s.FireDamage > 0 || cf > 0) && elemental) ApplyBurn(m, 2.5);
            if (Run.PassiveOn("lifesteal"))
            {
                var dealt = Math.Max(0, hpBefore - Math.Max(0, m.Hp));
                var mul = crit && Run.PassiveMod("lifesteal", "lifestealCrit") != null ? 2 : 1;
                HealPlayer(dealt * Run.PassiveParams("lifesteal")["lifestealPct"] / 100 * mul);
            }
            var cb = crit ? Run.PassiveMod("sharp_blades", "critBleed") : null;
            if (cb != null && !killed) ApplyBleed(m, RollPlayerDamage(cb["bleed"] / 100), cb["duration"]);
            var hsMul = opts.Main ? WeaponTimingHitstopMul(AttackAnim) : 1;
            Hitstop((opts.Hitstop ?? (crit ? 95 : 65)) * hsMul);
            Fx.Sparks(m.X, m.Y, m.View.Height * 0.55, crit ? 0xffe14au : 0xfff0d0u, crit ? 14 : 7, crit ? 1.3 : 1);
            if (crit) Fx.Shake(0.007, 110);
            if (crit) { Fx.ZoomPunch(0.025, 70); Fx.ScreenFlash(0xffffff, 0.08, 90); }
            if (!killed && elemental) { if (s.FireDamage > 0 || cf > 0) MarkElement(m, "fire"); if (s.ColdDamage > 0 || cc > 0) MarkElement(m, "cold"); }
            if (!killed && cc > 0) m.SlowUntil = Math.Max(m.SlowUntil, Time + 1.2);
            if (cf > 0 && !opts.FromProc && s.FireExplodeChance <= 0 && rng.Chance(cf / 100 * 0.08)) FireExplosion(m.X, m.Y);
            if (!opts.FromProc) PlayerHitMonster?.Invoke(m, killed);
            if (opts.Procs != false && !killed)
            {
                if (s.BleedChance > 0 && rng.Chance(s.BleedChance / 100)) ApplyBleed(m, dmg * 0.25, 3);
                if (s.SlowOnHit != 0) m.SlowUntil = Time + 2;
                if (s.ColdDamage > 0 && elemental) m.SlowUntil = Math.Max(m.SlowUntil, Time + 1);
            }
            if (opts.Procs != false && !opts.Ranged && s.FireExplodeChance > 0 && rng.Chance(s.FireExplodeChance / 100)) FireExplosion(m.X, m.Y);
            if (opts.Procs != false && opts.Main && s.LightLanceChance > 0 && rng.Chance(s.LightLanceChance / 100)) LightLance(m);
            return killed;
        }

        public static readonly JObject FXCFG = Db.Raw("fx");
        public static double WeaponTimingHitstopMul(string anim) => (double?)FXCFG["weaponTiming"]?[anim]?["hitstopMul"] ?? 1;

        public void LightLance(Monster target)
        {
            var p = Player;
            double dx = target.X - p.X, dy = target.Y - p.Y; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
            double ux = dx / d, uy = dy / d; const double len = 6;
            Fx.Beam(p.X, p.Y, p.X + ux * len, p.Y + uy * len, 0xfff0a0);
            foreach (var m in Monsters.ToList())
            {
                if (m.Dead) continue;
                double rx = m.X - p.X, ry = m.Y - p.Y; var along = rx * ux + ry * uy;
                if (along < 0 || along > len) continue;
                if (Math.Abs(rx * uy - ry * ux) > 0.55 + m.Radius) continue;
                DamageMonster(m, RollPlayerDamage(0.8), new DamageOpts { Color = "#fff0a0", Knockback = 0.25, From = p.Pos, FromPlayer = true });
                if (HasRes("first_light")) HealPlayer(p.MaxHp * ResParam("first_light", "healPctPerHit") / 100);
            }
        }

        public void FrostBurst(double x, double y, bool big)
        {
            var r = big ? 2.6 : 1.6;
            Fx.Ring(x, y, r, 0x8fd8ff, big ? 520 : 320, true);
            if (big) for (int i = 0; i < 7; i++)
                {
                    double a = rng.Range(0, Math.PI * 2), rr = rng.Range(0.3, r);
                    Schedule(i * 0.06, () => Fx.Sparks(x + Math.Cos(a) * rr, y + Math.Sin(a) * rr, 40, 0xbfe8ff, 6, 1));
                }
            foreach (var o in MonstersInRadius(x, y, r))
            {
                var dmg = RollPlayerDamage(big ? 0.9 : 0.5) + Player.Stats.ColdDamage * 2;
                DamageMonster(o, dmg, new DamageOpts { Color = "#9fd8ff", Knockback = 0.15, From = new Vec(x, y) });
                if (!o.Dead) Freeze(o, big ? 1.2 : 0.6);
            }
        }

        // ---------------- 주문 공명 ----------------
        public bool HasRes(string id) => Player.Stats?.Resonances?.Contains(id) ?? false;
        public double ResParam(string id, string key) => Resonance.GetResonance(id).Params?.Get(key, 0) ?? 0;
        public double FreezeTime(double t) => HasRes("endless_night") ? t * ResParam("endless_night", "freezeMul") : t;
        public void Freeze(Monster m, double t)
        {
            if (m.IsBoss) return;
            m.FrozenUntil = Math.Max(m.FrozenUntil, Time + FreezeTime(t)); m.Windup = 0;
            MarkElement(m, "cold");
        }
        public void MarkElement(Monster m, string el)
        {
            if (!HasRes("sun_moon_clash") || m.Dead) return;
            var win = ResParam("sun_moon_clash", "window");
            if (el == "fire") m.FireMarkUntil = Time + win; else m.ColdMarkUntil = Time + win;
            if (m.FireMarkUntil > Time && m.ColdMarkUntil > Time && m.SteamCd <= Time)
            {
                m.FireMarkUntil = m.ColdMarkUntil = 0;
                m.SteamCd = Time + ResParam("sun_moon_clash", "cooldown");
                double x = m.X, y = m.Y; var r = ResParam("sun_moon_clash", "radius");
                Schedule(0.05, () =>
                {
                    Fx.Ring(x, y, r, 0xf0f0ff, 380, true);
                    Fx.Ring(x, y, r * 0.7, 0xff9a60, 300);
                    Fx.Callout(x, y, 50, "증기 폭발!", "#e8f0ff");
                    foreach (var o in MonstersInRadius(x, y, r)) DamageMonster(o, RollPlayerDamage(ResParam("sun_moon_clash", "damagePct") / 100), new DamageOpts { Color = "#e8f0ff", Knockback = 0.5, From = new Vec(x, y), Strong = true });
                });
            }
        }

        public void ApplyBleed(Monster m, double dps, double duration, string color = null) { m.Bleeds.Add(new Bleed { Dps = dps, Until = Time + duration, Color = color }); }

        public void FireExplosion(double x, double y)
        {
            Fx.Ring(x, y, 1.8, 0xff7a20, 320, true);
            Fx.Ring(x, y, 1.8, 0xffc060, 300);
            foreach (var o in MonstersInRadius(x, y, 1.8))
            {
                var dmg = RollPlayerDamage(0.6) + Player.Stats.FireDamage * 2;
                if (!DamageMonster(o, dmg, new DamageOpts { Color = "#ff9a40", Knockback = 0.2, From = new Vec(x, y) })) { MarkElement(o, "fire"); ApplyBurn(o, 3); }
            }
        }

        static double CC(params string[] path) { JToken t = Combat.COMBAT_CFG; foreach (var p in path) t = t[p]; return (double)t; }

        public bool DamageMonster(Monster m, double amount, DamageOpts o = null)
        {
            o = o ?? new DamageOpts();
            if (m.Dead) return false;
            if (m.Breakable != null)
            {
                if (Time - m.PatternData.Get("lastHit", -1) < 0.08) return false;
                m.PatternData["lastHit"] = Time;
                m.Hp -= 1;
                Fx.Flash(m); Fx.HitReact(m, o.From != null ? m.X - o.From.X : 0, true);
                Fx.Dust(m.X, m.Y, 3, 0.5);
                Fx.Sfx("break");
                if (m.Hp <= 0) { KillMonster(m); return true; }
                return false;
            }
            var vuln = m.VulnUntil > Time ? 1 + m.VulnPct / 100 : 1;
            if (m.Def.Cursed == true && m.LitUntil > Time) vuln *= 1 + (double)RightClick.RC["light"]["cursedVulnPct"] / 100;
            if (m.Def.FrontBlock is double fb && fb != 0 && o.From != null && o.Kind != "dot" && m.PatternData.Has("face") && m.Windup <= 0 && Time >= m.StunUntil)
            {
                var a = Math.Atan2(o.From.Y - m.Y, o.From.X - m.X);
                var diff = a - m.PatternData["face"]; while (diff > Math.PI) diff -= Math.PI * 2; while (diff < -Math.PI) diff += Math.PI * 2;
                if (Math.Abs(diff) <= (m.Def.FrontArc ?? 120) * Math.PI / 360)
                {
                    vuln *= 1 - fb;
                    if (Time - m.PatternData.Get("blockFx", -9) > 0.35)
                    {
                        m.PatternData["blockFx"] = Time;
                        Fx.Sparks(m.X, m.Y, m.View.Height * 0.55, 0x9fc8ff, 8, 1); Fx.FloatingText(m.X, m.Y, m.View.Height + 4, "막음", "#9fc8ff", 12);
                        Fx.Sfx("socket", 1, 1.4);
                        CombatStats.Blocked++;
                    }
                }
                else if (Time - m.PatternData.Get("backFx", -9) > 0.5) { m.PatternData["backFx"] = Time; Fx.FloatingText(m.X, m.Y, m.View.Height + 4, "빈틈!", "#ffe080", 12); }
            }
            var stg = Combat.IsStaggered(m.Stagger, Time) ? 1 + CC("stagger", "damageTakenPct") / 100 : 1;
            var dmg = Math.Max(1, JsMath.Round(amount * m.DamageTakenMul * vuln * stg));
            var hpBefore = m.Hp;
            m.Hp -= dmg;
            m.Aggro = true;
            if (m.AggroTime < 0) m.AggroTime = Time;
            Fx.Flash(m);
            var tier = o.Kind == "dot" ? "none" : Combat.HitTier(dmg, m.MaxHp, o.Strong, !m.IsElite && !m.IsBoss);
            Fx.HitReact(m, o.From != null ? m.X - o.From.X : 0, o.Strong || tier == "push" || tier == "knockdown");
            Fx.HitSpark(m.X, m.Y, m.View.Height, o.Crit ? 0xffe14au : 0xffffffu);
            ShowDamage(m, dmg, o.Crit, o.Color, o.Kind);
            var kbBase = o.Knockback ?? 0;
            if (tier == "push") kbBase = Math.Max(kbBase, CC("reactions", "pushKnockback"));
            if (kbBase != 0 && o.From != null && !m.IsBoss)
            {
                double dx = m.X - o.From.X, dy = m.Y - o.From.Y; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
                var kb = kbBase * (m.IsElite ? 0.5 : 1);
                m.KnockVx = (dx / d) * kb * 10; m.KnockVy = (dy / d) * kb * 10; m.KnockT = 0.14;
                if (m.Windup > 0 && kb > 0.5) m.Windup = 0;
            }
            m.PatternData["lastDmg"] = dmg; m.PatternData["lastHpBefore"] = hpBefore;
            m.PatternData["lastFromX"] = o.From?.X ?? m.X - 0.01; m.PatternData["lastFromY"] = o.From?.Y ?? m.Y;
            if (m.Hp <= 0) { KillMonster(m); return true; }
            if (tier == "knockdown") Knockdown(m, CC("reactions", "knockdownTime"));
            if (o.Trap && Time < m.KnockdownUntil)
            {
                var st = StatusOf(m); st.Knockdown = true;
                var r = Combat.ReactionsFor(st, new HitFlags { Trap = true }).FirstOrDefault(x => x.Id == "trap_fall");
                if (r != null) TriggerReaction(m, r, null);
            }
            if (m.Stagger != null && o.Stagger != null && o.FromPlayer)
                if (Combat.AddStagger(m.Stagger, dmg * o.Stagger.Value / 100, Time, m.IsBoss ? "boss" : "elite")) OnStaggered(m);
            if (m.Def.HitStagger is double hs && hs != 0)
            {
                m.StaggerUntil = Time + hs;
                if (m.Windup > 0) { m.Windup = 0; m.AttackCd = Math.Max(m.AttackCd, 0.2); }
            }
            return false;
        }

        public static uint Hex(string h) => Convert.ToUInt32(h.TrimStart('#'), 16);

        public void KillMonster(Monster m)
        {
            if (m.Dead) return;
            m.Dead = true; m.Hp = 0;
            if (m.Breakable != null)
            {
                Fx.DeathBurst(m.X, m.Y, 20, Hex(m.Def.Color), 10);
                Fx.Dust(m.X, m.Y, 8, 1.1);
                Fx.Sfx("break");
                m.View.Destroyed = true;
                Fx.Rubble(m);
                BreakableBroken?.Invoke(m);
                return;
            }
            var color = Hex(m.Def.Color);
            var over = !m.IsBoss && Combat.IsOverkill(m.PatternData.Get("lastDmg", 0), m.PatternData.Get("lastHpBefore", 1));
            Fx.Sfx(over ? "overkill" : "kill", m.IsElite || m.IsBoss ? 1.3 : 1);
            Corpse(m, over);
            Fx.DeathBurst(m.X, m.Y, m.View.Height, color, m.IsBoss ? 40 : m.IsElite ? 22 : over ? 18 : 12);
            m.View.Destroyed = true;
            Run.Kills++;
            var bonus = Massacre.Kill(Time);
            if (Massacre.Count >= CC("massacre", "minShow"))
            {
                var p0 = Player;
                Fx.Callout(p0.X, p0.Y, p0.View.Height + 12, $"학살 ×{JsFmt.Num(Massacre.Count)}", Massacre.Count >= 5 ? "#ff8040" : "#ffc060");
                Fx.Sfx("massacre", 1, 1 + Math.Min(0.6, Massacre.Count * 0.06));
            }
            if (bonus > 0) { var extra = m.Xp * bonus / 100; m.Xp += extra; massacreXp += extra; }
            var p = Player; var ps = p.Stats;
            if (ps.LifeOnKill > 0) HealPlayer(ps.LifeOnKill);
            if (p.Buffs.Any(b => b.Id == "blood_frenzy")) { var fh = Game.Core.Skills.GetMod("blood_frenzy", Run.Cards, "frenzyHeal"); if (fh != null) HealPlayer(p.MaxHp * fh["healPct"] / 100); }
            if (ps.ManaOnKill > 0) p.Mana = Math.Min(ps.MaxMana, p.Mana + ps.ManaOnKill);
            if (ps.HailstormOnKill > 0 && rng.Chance(ps.HailstormOnKill / 100)) { double x = m.X, y = m.Y; Schedule(0.05, () => FrostBurst(x, y, true)); }
            else if (ps.FrostShardOnKill > 0 && rng.Chance(ps.FrostShardOnKill / 100)) { double x = m.X, y = m.Y; Schedule(0.05, () => FrostBurst(x, y, false)); }
            if (m.Elite?.Effects.DeathExplosion is double de && de != 0)
            {
                double x = m.X, y = m.Y;
                Fx.TelegraphCircle(x, y, 1.6, 600, 0xff6020);
                Schedule(0.6, () =>
                {
                    Fx.Ring(x, y, 1.6, 0xff7a20, 300, true);
                    if (JsMath.Hypot(p.X - x, p.Y - y) < 1.6) DamagePlayer(m.Damage[1] * 1.2, "fire", null);
                });
            }
            MonsterKilled?.Invoke(m);
        }

        // ================= v0.15.0 전투 재미 =================
        public string MaterialOf(Monster m) { var M = (JObject)Combat.COMBAT_CFG["materials"]; return (string)(M[m.Def.Id] ?? M["_default"]); }
        public StatusSet StatusOf(Monster m)
        {
            var t = Time;
            return new StatusSet
            {
                Frozen = t < m.FrozenUntil, Bleed = BleedRemaining(m) > 0,
                Burn = t < m.BurnUntil || m.Bleeds.Any(b => b.Color == BURN_COLOR && b.Until > t), Poison = t < m.PoisonUntil,
                Stun = t < m.StunUntil && t >= m.KnockdownUntil, Staggered = Combat.IsStaggered(m.Stagger, t), Knockdown = t < m.KnockdownUntil,
            };
        }
        public double BleedRemaining(Monster m)
        {
            double sum = 0;
            foreach (var b in m.Bleeds) if (b.Until > Time && b.Color != BURN_COLOR && b.Color != POISON_COLOR) sum += b.Dps * (b.Until - Time);
            return sum;
        }
        public void ApplyBurn(Monster m, double sec) { if (m.Dead || m.Breakable != null) return; m.BurnUntil = Math.Max(m.BurnUntil, Time + sec); CheckToxic(m); }
        public void ApplyPoison(Monster m, double sec) { if (m.Dead || m.Breakable != null) return; m.PoisonUntil = Math.Max(m.PoisonUntil, Time + sec); CheckToxic(m); }
        void CheckToxic(Monster m)
        {
            var r = Combat.ReactionsFor(StatusOf(m), new HitFlags()).FirstOrDefault(x => x.Id == "toxic_blast");
            if (r != null) TriggerReaction(m, r, null);
        }
        void GainMainMana(bool ranged)
        {
            var p = Player;
            if (p.GainSeq != p.SwingSeq) { p.GainSeq = p.SwingSeq; p.SwingGain = 0; p.SwingHits = 0; }
            var reload = Time < p.ReloadUntil ? Run.PassiveParams("roll_reload")["manaGenMul"] : 1;
            var g = Combat.ManaFromHit(p.SwingHits, p.SwingGain, ranged, p.Stats.ManaGenPct) * reload;
            p.SwingHits++; CombatStats.MainHits++;
            if (g <= 0) return;
            p.SwingGain += g;
            var before = p.Mana;
            p.Mana = Math.Min(p.Stats.MaxMana, p.Mana + g);
            CombatStats.ManaGained += p.Mana - before;
            if (p.Mana > before) ManaGain?.Invoke(p.Mana - before);
        }
        public void Knockdown(Monster m, double sec)
        {
            if (m.IsBoss || m.IsElite || m.Dead) return;
            var fresh = Time >= m.KnockdownUntil;
            m.KnockdownUntil = Math.Max(m.KnockdownUntil, Time + sec);
            m.StunUntil = Math.Max(m.StunUntil, m.KnockdownUntil); m.Windup = 0;
            if (fresh)
            {
                CombatStats.Knockdowns++;
                Fx.FallDown(m, sec * 1000);
                Fx.Sfx("knockdown");
                Fx.Dust(m.X, m.Y, 4, 0.8);
            }
        }
        void OnStaggered(Monster m)
        {
            var s = m.Stagger;
            CombatStats.Staggers++;
            m.StunUntil = Math.Max(m.StunUntil, s.Until); m.Windup = 0;
            Slowmo(CC("stagger", "slowmo", "duration"), CC("stagger", "slowmo", "scale"));
            Fx.Sfx("stagger_break");
            Fx.Callout(m.X, m.Y, m.View.Height + 10, "무력화!", "#ffe040");
            Fx.Ring(m.X, m.Y, 1.6, 0xffe040, 420, true);
            Fx.Shake(0.008, 160); Fx.ZoomPunch(0.035, 120);
            MonsterStaggered?.Invoke(m);
        }
        public void ParryStagger(Monster m, double pct)
        {
            if (m.Stagger == null || m.Dead) return;
            if (Combat.AddStagger(m.Stagger, m.Stagger.Max * pct / 100, Time, m.IsBoss ? "boss" : "elite")) OnStaggered(m);
        }
        public void StaggerFromStun(Monster m, double sec)
        {
            if (m.Stagger == null) return;
            if (Combat.AddStagger(m.Stagger, m.Stagger.Max * CC("stagger", "stunPerSec") / 100 * sec, Time, m.IsBoss ? "boss" : "elite")) OnStaggered(m);
        }
        public void TriggerReaction(Monster m, ReactionDef r, double? bleedLeftCtx)
        {
            if (m.Dead) return;
            if ((m.ReactCd.TryGetValue(r.Id, out var cd) ? cd : 0) > Time) return;
            m.ReactCd[r.Id] = Time + r.Cooldown;
            var boost = 1 + (r.BoostStat != null ? Player.Stats.Get(r.BoostStat) ?? 0 : 0) / 100;
            var col = Hex(r.Color);
            double x = m.X, y = m.Y;
            ReactionFx(m, r.Id);
            if (r.Id == "shatter")
            {
                m.FrozenUntil = 0;
                Fx.Ring(x, y, r.Radius.Value, col, 360, true);
                for (int i = 0; i < 8; i++) { var a = (i / 8.0) * Math.PI * 2; Fx.Sparks(x + Math.Cos(a) * 0.6, y + Math.Sin(a) * 0.6, 30, 0xd8f4ff, 4, 1.2); }
                DamageMonster(m, RollPlayerDamage(r.DamagePct.Value / 100) * boost, new DamageOpts { Color = r.Color, Kind = "reaction", From = Player.Pos, FromPlayer = true, Knockback = 0.4 });
                foreach (var o in MonstersInRadius(x, y, r.Radius.Value)) if (o != m && o.Breakable == null) DamageMonster(o, RollPlayerDamage(r.ShardPct.Value / 100) * boost, new DamageOpts { Color = r.Color, Kind = "reaction", From = new Vec(x, y), Knockback = 0.3 });
            }
            else if (r.Id == "arterial")
            {
                var left = bleedLeftCtx ?? BleedRemaining(m);
                m.Bleeds = m.Bleeds.Where(b => b.Color == BURN_COLOR || b.Color == POISON_COLOR).ToList();
                Fx.Sparks(x, y, 34, 0xff2020, 16, 1.4);
                DamageMonster(m, Math.Max(1, left * r.BurstMul.Value * boost), new DamageOpts { Color = r.Color, Kind = "reaction", From = Player.Pos, FromPlayer = true });
            }
            else if (r.Id == "toxic_blast")
            {
                m.BurnUntil = 0; m.PoisonUntil = 0;
                Fx.Ring(x, y, r.Radius.Value, col, 380, true); Fx.Ring(x, y, r.Radius.Value * 0.7, 0xff9040, 300);
                Fx.Shake(0.005, 110);
                AddField(new GroundField { Pts = new List<Vec> { new Vec(x, y) }, R = r.Radius.Value * 0.8, DpsMul = (r.FieldPct.Value / 100) * 2, Until = Time + r.FieldTime.Value, Tick = 0.5, Color = col });
                foreach (var o in MonstersInRadius(x, y, r.Radius.Value)) if (o.Breakable == null) DamageMonster(o, RollPlayerDamage(r.DamagePct.Value / 100) * boost, new DamageOpts { Color = r.Color, Kind = "reaction", From = new Vec(x, y), Knockback = 0.5 });
            }
            else if (r.Id == "trap_fall")
            {
                m.KnockdownUntil = Time + CC("reactions", "knockdownTime") * r.KnockdownMul.Value;
                m.StunUntil = Math.Max(m.StunUntil, m.KnockdownUntil);
            }
        }
        void ReactionFx(Monster m, string id)
        {
            var r = Combat.GetReaction(id);
            CombatStats.Reactions[id] = (CombatStats.Reactions.TryGetValue(id, out var n) ? n : 0) + 1;
            Fx.Callout(m.X, m.Y, m.View.Height + 16, r.Name + "!", r.Color);
            Fx.Sfx(r.Sfx);
            Reaction?.Invoke(id);
        }
        public void ShowDamage(Monster m, double dmg, bool crit = false, string color = null, string kind = null)
        {
            var mode = Settings.DamageNumbers ?? "merged";
            var k = kind == "dot" || kind == null ? "normal" : kind;
            if (!Combat.ShowDamageNumber(mode, crit, k)) return;
            var reaction = k == "reaction";
            var key = m.Id * 2 + (reaction ? 1 : 0);
            if (mode != "all")
            {
                var res = merger.Add(m.Id, dmg, Time, crit, k);
                if (res.Action == "update") { Fx.BumpNumber(key, res.Entry.Total, res.Entry.Crit); return; }
                Fx.DamageNumber(m.X, m.Y, m.View.Height, dmg, crit, color, false, reaction, key);
                return;
            }
            Fx.DamageNumber(m.X, m.Y, m.View.Height, dmg, crit, color, false, reaction, 0);
        }
        void Corpse(Monster m, bool over)
        {
            var debris = Hex((string)Combat.COMBAT_CFG["debris"][MaterialOf(m)] ?? "#a08060");
            if (!over) { Fx.Corpse(m, false, m.X, m.Y, 260, false, debris); return; }
            CombatStats.Overkills++;
            var c = Combat.COMBAT_CFG["overkill"];
            double flySpeed = (double)c["flySpeed"], flyTime = (double)c["flyTime"];
            double fx0 = m.PatternData.Get("lastFromX", m.X - 1), fy0 = m.PatternData.Get("lastFromY", m.Y);
            double dx = m.X - fx0, dy = m.Y - fy0; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1; dx /= d; dy /= d;
            var full = flySpeed * flyTime; double tx = m.X, ty = m.Y; var wall = false;
            for (double t = 0.2; t <= full; t += 0.2) { double nx = m.X + dx * t, ny = m.Y + dy * t; if (!Map.Walkable(nx, ny)) { wall = true; break; } tx = nx; ty = ny; }
            var frac = JsMath.Hypot(tx - m.X, ty - m.Y) / full;
            var ms = Math.Max(120, flyTime * 1000 * Math.Max(0.3, frac));
            Fx.Sparks(m.X, m.Y, m.View.Height * 0.5, debris, 12, 1.5);
            Fx.Corpse(m, true, tx, ty, ms, wall, debris);
            // 벽 충돌 연출(먼지·흔들림·소리)은 Runtime이 시체가 도착할 때 낸다 (web tween onComplete)
        }

        public void HealPlayer(double n) { var p = Player; p.Hp = Math.Min(p.MaxHp, p.Hp + n); }

        public void DamagePlayer(double amount, string type, Monster source, Vec from = null, Projectile proj = null)
        {
            var p = Player;
            if (p.Dead || Time < p.InvulnUntil) return;
            if (Time < p.BlockUntil) { Blocked?.Invoke(source); Fx.Sparks(p.X, p.Y, 40, 0xa0d0ff, 12, 1.2); return; }
            if (Guard != null)
            {
                var at = from ?? (source != null ? new Vec(source.X, source.Y) : null);
                var g = at != null ? Guard(amount, type, source, at, proj) : amount;
                if (g == null) return;
                amount = g.Value;
            }
            var s = p.Stats;
            var dmg = amount;
            if (source != null && source.WeakenUntil > Time) dmg *= 1 - source.WeakenPct / 100;
            if (Time < p.TauntDrUntil) dmg *= 1 - p.TauntDrPct / 100;
            if (Time < p.HasteUntil) dmg *= 1 - (Run.PassiveMod("kill_haste", "hasteDr")?.Get("dr", 0) ?? 0) / 100;
            if (type == "phys") dmg *= 1 - s.DamageReduction;
            dmg *= 1 - s.DamageReductionPct / 100;
            if (type == "fire") dmg *= 1 - s.FireRes / 100;
            if (type == "cold") dmg *= 1 - s.ColdRes / 100;
            dmg = Math.Max(1, JsMath.Round(dmg));
            p.Hp -= dmg;
            Fx.Flash(p, 70);
            Fx.Sfx("playerHurt");
            Fx.DamageNumber(p.X, p.Y, p.View.Height, dmg, false, null, true);
            if (dmg >= p.MaxHp * (double)FXCFG["playerHurtShakePct"] / 100) Fx.Shake(0.006, 90);
            if (source != null && !source.Dead && p.Buffs.Any(b => b.Id == "iron_will")) { var th = Game.Core.Skills.GetMod("iron_will", Run.Cards, "willThorns"); if (th != null) DamageMonster(source, amount * th["reflect"] / 100, new DamageOpts { Color = "#c0c8d0" }); }
            if (source != null && !source.Dead && s.ReflectPct > 0)
            {
                var refl = amount * (s.ReflectPct / 100);
                DamageMonster(source, refl, new DamageOpts { Color = "#c080ff" });
                if (HasRes("stinging_dawn")) HealPlayer(refl * ResParam("stinging_dawn", "healPct") / 100);
            }
            if (s.FreezeOnHitChance > 0 && rng.Chance(s.FreezeOnHitChance / 100))
            {
                Fx.Ring(p.X, p.Y, 2.5, 0x8fd8ff, 400, true);
                foreach (var m in MonstersInRadius(p.X, p.Y, 2.5)) Freeze(m, 1.5);
            }
            if (Run.PassiveOn("rage"))
            {
                var prm = Run.PassiveParams("rage");
                p.RageStacks = Math.Min(prm["maxStacks"], p.RageStacks + 1);
                p.RageUntil = Time + prm["duration"];
            }
            PlayerDamaged?.Invoke(dmg);
            if (p.Hp <= 0) { p.Hp = 0; p.Dead = true; PlayerDied?.Invoke(); }
        }

        public List<Monster> MonstersInRadius(double x, double y, double r) => Monsters.Where(m => !m.Dead && JsMath.Hypot(m.X - x, m.Y - y) <= r + m.Radius).ToList();

        /// <summary>화면 좌표(월드 픽셀) 아래의 몬스터 (web monsterAtScreen)</summary>
        public Monster MonsterAtScreen(double sx, double sy)
        {
            Monster best = null; var bestD = double.PositiveInfinity;
            foreach (var m in Monsters)
            {
                if (m.Dead) continue;
                var p = Iso.TileToScreen(m.X, m.Y);
                var cy = p.Y - m.View.Height * 0.5;
                double rx = Math.Max(16, m.Radius * 50), ry = Math.Max(22, m.View.Height * 0.55);
                double nx = (sx - p.X) / rx, ny = (sy - cy) / ry;
                var d = nx * nx + ny * ny;
                if (d <= 1 && d < bestD) { bestD = d; best = m; }
            }
            return best;
        }

        // ---------------- 플레이어 투사체 · 장판 · 덫 · 깃발 ----------------
        public Vec GunFired() { var tip = GunTip?.Invoke(); Fx.RigFire(); return tip; }
        public PlayerProjectile FirePlayerProjectile(Vec from, Vec dir, double speed, double range, Action<Monster, PlayerProjectile> onHit,
            double width = 0.35, int pierce = 0, string texture = null, uint? tint = null, double? spin = null, double scale = 1, Action<PlayerProjectile> onEnd = null, Vec muzzle = null)
        {
            var pr = new PlayerProjectile
            {
                X = from.X + dir.X * 0.4, Y = from.Y + dir.Y * 0.4, Vx = dir.X * speed, Vy = dir.Y * speed, Ttl = range / speed,
                Width = width, Pierce = pierce, Texture = texture ?? "arrow", Tint = tint, Spin = spin, Scale = scale, OnHit = onHit, OnEnd = onEnd, MuzzleScreen = muzzle,
            };
            PlayerProjectiles.Add(pr);
            return pr;
        }
        void UpdatePlayerProjectiles(double dt)
        {
            foreach (var pr in PlayerProjectiles.ToList())
            {
                if (pr.Ended) continue;
                pr.X += pr.Vx * dt; pr.Y += pr.Vy * dt; pr.Ttl -= dt;
                var end = pr.Ttl <= 0 || !Map.Walkable(pr.X, pr.Y);
                if (!end) foreach (var m in Monsters.ToList())
                    {
                        if (m.Dead || pr.Hit.Contains(m.Id)) continue;
                        if (JsMath.Hypot(m.X - pr.X, m.Y - pr.Y) > m.Radius + pr.Width) continue;
                        pr.Hit.Add(m.Id);
                        pr.OnHit(m, pr);
                        if (pr.Pierce-- <= 0) { end = true; break; }
                    }
                if (end) { pr.Ended = true; pr.OnEnd?.Invoke(pr); }
            }
            PlayerProjectiles = PlayerProjectiles.Where(pr => !pr.Ended).ToList();
        }
        public void AddField(GroundField f) { Fields.Add(f); }
        void UpdateFields(double dt)
        {
            var p = Player;
            foreach (var f in Fields.ToList())
            {
                f.Tick -= dt;
                if (f.Tick <= 0)
                {
                    f.Tick = 0.5;
                    foreach (var pt in f.Pts) if (rng.Chance(0.5)) Fx.Dust(pt.X, pt.Y, 1, 0.5);
                    foreach (var m in Monsters.ToList())
                    {
                        if (m.Dead || !f.Pts.Any(pt => JsMath.Hypot(m.X - pt.X, m.Y - pt.Y) <= f.R + m.Radius)) continue;
                        var c = f.Status == "poison" ? POISON_COLOR : f.Status == "burn" ? "#ff9a40" : "#ffb070";
                        if (!DamageMonster(m, RollPlayerDamage(f.DpsMul * 0.5), new DamageOpts { Color = c, Kind = "dot" }))
                        {
                            if (f.Status == "poison") ApplyPoison(m, 1.2); else if (f.Status == "burn") ApplyBurn(m, 1.2);
                        }
                    }
                }
            }
            Fields = Fields.Where(f => f.Until > Time).ToList();
            foreach (var t in Traps.ToList())
            {
                var m = Monsters.FirstOrDefault(o => !o.Dead && JsMath.Hypot(o.X - t.X, o.Y - t.Y) <= t.R * 0.6 + o.Radius);
                if (m != null) { t.Until = 0; t.OnTrigger(m); }
            }
            Traps = Traps.Where(t => t.Until > Time).ToList();
            List<Effect> inside = new List<Effect>();
            foreach (var b in Banners)
            {
                if (JsMath.Hypot(p.X - b.X, p.Y - b.Y) <= b.R) inside = b.Effects;
                if (b.Slow) foreach (var m in MonstersInRadius(b.X, b.Y, b.R)) m.SlowUntil = Math.Max(m.SlowUntil, Time + 0.3);
            }
            if ((inside.Count > 0) != (p.BannerEffects.Count > 0)) { p.BannerEffects = inside; MarkStatsDirty(); }
            Banners = Banners.Where(b => b.Until > Time).ToList();
        }
    }
}
