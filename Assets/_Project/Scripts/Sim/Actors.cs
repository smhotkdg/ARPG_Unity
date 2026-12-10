// game/actors.ts — 런타임 엔티티 (로직 데이터). 화면 표현은 Runtime이 이 값을 읽어 그린다.
using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Sim
{
    public class Bleed { public double Dps, Until; public string Color; }

    /// <summary>patternData: Record&lt;string, number&gt; (없는 키 = undefined)</summary>
    public class PatternData : Dictionary<string, double>
    {
        public double Get(string k, double def) => TryGetValue(k, out var v) ? v : def;
        public double? Opt(string k) => TryGetValue(k, out var v) ? v : (double?)null;
        public bool Has(string k) => ContainsKey(k);
    }

    /// <summary>뷰가 읽는 연출 상태 (web ActorView 메서드 호출 대신)</summary>
    public class ActorViewState
    {
        /// <summary>몸체 높이(px, 화면) — 이펙트 위치 계산용 (web view.height)</summary>
        public double Height = 60;
        /// <summary>화면 x 방향(+1 오른쪽 / -1 왼쪽). setFacing(sx)</summary>
        public double FacingSx = 1;
        public double Alpha = 1;
        public bool Destroyed;
    }

    public class Actor
    {
        [ResetOnPlay(1)] static int nextId = 1;
        public static void ResetIds() { nextId = 1; }
        public readonly int Id = nextId++;
        public double X, Y;
        public double Hp = 1, MaxHp = 1;
        public bool Dead;
        public double Radius = 0.35;
        public double KnockVx, KnockVy, KnockT;
        public double SlowUntil, FrozenUntil;
        public double StunUntil;
        public double RootUntil;
        public List<Bleed> Bleeds = new List<Bleed>();
        public readonly ActorViewState View = new ActorViewState();
        public Vec Pos => new Vec(X, Y);
    }

    public class PlayerAction
    {
        /// <summary>basic | skill</summary>
        public string Kind;
        public Monster Target;
        public Vec Dir;
        public bool Finisher;
        public string SkillId;
        public Vec Point;
        public static PlayerAction Basic(Monster t, Vec dir, bool finisher = false) => new PlayerAction { Kind = "basic", Target = t, Dir = dir, Finisher = finisher };
        public static PlayerAction Skill(string id, Monster t, Vec point) => new PlayerAction { Kind = "skill", SkillId = id, Target = t, Point = point };
    }

    public class Swing { public double T, Total, ImpactAt; public bool Impacted; public PlayerAction Action; public Vec LockDir; }
    public class Motion
    {
        public double FromX, FromY, ToX, ToY, T, Dur, Arc;
        public Action<double, double> OnStep;
        public Action OnEnd;
    }
    public class Buff { public string Id; public double Until; public List<Effect> Effects = new List<Effect>(); }

    public class Player : Actor
    {
        public Stats Stats;
        public double Mana;
        public List<Vec> Path = new List<Vec>();
        public PlayerAction Pending;
        public Swing Swing;
        public double AttackCd;
        public Motion Motion;
        public List<Buff> Buffs = new List<Buff>();
        public double RageStacks, RageUntil;
        public JsDict<double> SkillCd = new JsDict<double>();
        public double RepathT;
        public double InvulnUntil;
        public double Combo, ComboUntil;
        public double DashCd;
        public JsDict<double> Charges = new JsDict<double>();
        public JsDict<double> EquipCards = new JsDict<double>();
        public double BlockUntil;
        public double TauntDrUntil, TauntDrPct;
        public double HasteUntil;
        public double ChannelUntil;
        public List<Effect> BannerEffects = new List<Effect>();
        public double EmpowerUntil, EmpowerPct;
        public double SwingSeq, GainSeq = -1, SwingGain; public int SwingHits;
        public double ReloadUntil;
        public double SureCritUntil;
    }

    public class BreakableInfo { public string Type, Tier, Hazard; }

    public class Monster : Actor
    {
        public readonly MonsterDef Def;
        public readonly ElitePrefixDef Elite;
        public bool Aggro;
        public double AttackCd;
        public double Windup;
        public string WindupKind = "shot";
        public double RetreatStart = -1;
        public double RetreatCdUntil;
        public double StaggerUntil;
        public double VulnUntil, VulnPct;
        public double MarkedUntil;
        public double TauntUntil;
        public double WeakenUntil, WeakenPct;
        public double FireMarkUntil, ColdMarkUntil, SteamCd;
        public List<Vec> Path = new List<Vec>();
        public double RepathT;
        public double SpawnTime;
        public double AggroTime = -1;
        public double WanderT;
        public Vec WanderDir = new Vec(0, 0);
        public double[] Damage;
        public double Speed, AttackCooldown;
        public double DamageTakenMul = 1;
        public double[] FireDamage;
        public double Xp;
        public string Pattern;
        public double PatternT;
        public PatternData PatternData = new PatternData();
        public Monster SummonedBy;
        public BreakableInfo Breakable;
        public StaggerState Stagger;
        public double KnockdownUntil;
        public double BurnUntil, PoisonUntil;
        public Dictionary<string, double> ReactCd = new Dictionary<string, double>();
        public double LitUntil;
        /// <summary>u0.16.0 연쇄 상태: 감전·젖음·냉기 (cascade.json statuses)</summary>
        public double ShockedUntil, WetUntil, ChillUntil;

        public Monster(MonsterDef def, ElitePrefixDef elite, double hpMul, double dmgMul)
        {
            Def = def; Elite = elite;
            Radius = def.Radius;
            MaxHp = Hp = JsMath.Round(def.Hp * hpMul);
            Damage = new[] { def.Damage[0] * dmgMul, def.Damage[1] * dmgMul };
            Speed = def.Speed;
            AttackCooldown = def.AttackCooldown;
            Xp = def.Xp;
        }
        public bool IsElite => Elite != null;
        public bool IsBoss => Def.Behavior == "boss";
    }

    public class Projectile
    {
        public double X, Y, Vx, Vy, Ttl, Damage;
        public Monster From;
        public readonly int Id = ++seq; [ResetOnPlay] static int seq;
    }

    public class PlayerProjectile
    {
        public double X, Y, Vx, Vy, Ttl, Width; public int Pierce;
        public HashSet<int> Hit = new HashSet<int>();
        public string Texture = "arrow"; public uint? Tint; public double? Spin; public double Scale = 1;
        public Vec MuzzleScreen;   // 총구 화면 좌표 (뷰 전용)
        public Action<Monster, PlayerProjectile> OnHit;
        public Action<PlayerProjectile> OnEnd;
        public bool Ended;
        /// <summary>u0.18.0 상호작용 태그: 원소 · 프리즘 반사 수 · 순풍 · 지나간 프리즘</summary>
        public string Element; public int Reflect; public bool Tailwind;
        public readonly HashSet<int> Split = new HashSet<int>();
        public readonly int Id = ++seq; [ResetOnPlay] static int seq;
    }

    /// <summary>바닥 장판</summary>
    public class GroundField { public List<Vec> Pts; public double R, DpsMul, Until, Tick; public uint Color; public string Status; public readonly int Id = ++seq; [ResetOnPlay] static int seq; }
    public class Trap { public double X, Y, R, Until; public Action<Monster> OnTrigger; public readonly int Id = ++seq; [ResetOnPlay] static int seq; }
    public class Banner { public double X, Y, R, Until; public List<Effect> Effects; public bool Slow; public readonly int Id = ++seq; [ResetOnPlay] static int seq; }
}
