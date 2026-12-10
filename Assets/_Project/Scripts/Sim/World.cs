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

    public partial class World
    {
        public static string BURN_COLOR = "#ff9040";
        public static string POISON_COLOR = "#b8e060";
        static Rng rng => GlobalRng.Instance;
        /// <summary>web Math.random 대신 (연출·재경로 타이머). 전역 rng 순서에 영향을 주지 않는다</summary>
        [KeepOnReload] public static Rng MathRandom = new Rng(12345);
        /// <summary>u0.17.1 플레이 시작 = 처음 값 (Domain Reload와 같게)</summary>
        [ResetOnPlay] static void ResetOnPlay() { MathRandom = new Rng(12345); HitstopScale = 1; }

        public readonly SimFx Fx = new SimFx();
        /// <summary>u0.16.0 연쇄 엔진 (Sim/Cascade)</summary>
        public readonly CascadeEngine Cascade;
        /// <summary>u0.18.0 스킬 오브젝트 상호작용 (Sim/Interact)</summary>
        public readonly InteractEngine Interact;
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
        public class Prop { public string Kind; public double X, Y; public uint Color; public bool Alive = true; public readonly int Id = ++seq; [ResetOnPlay] static int seq; }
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
            Cascade = new CascadeEngine(this);
            Interact = new InteractEngine(this);
            MonsterKilled += m => Interact.OnKill(m);
            SkillCast += id => { if (id == "__dash") Interact.OnDash(); };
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
    }
}
