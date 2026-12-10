// u0.18.0 스킬 오브젝트: 스킬이 만든 눈에 보이는 것(회오리·구름·구슬·웅덩이·떼·물결·광선·프리즘·공허·폭발물…).
// 태그(오브젝트 태그 + 원소 태그)로 서로 겹치면 interactions.json 규칙이 일어난다. 동작은 InteractEngine.Objects.cs.
using System.Collections.Generic;
using Game.Core;

namespace Game.Sim
{
    public class SkillObject
    {
        public readonly int Id = ++seq; [ResetOnPlay] static int seq;
        /// <summary>tornado · cloud · orb · pillar · puddle_oil · puddle_water · puddle_poison · ice · swarm · wave · beam · prism · void · explosive · meteor · gust</summary>
        public string Kind;
        public readonly HashSet<string> Tags = new HashSet<string>();
        /// <summary>일어난 상호작용 규칙 id (변신은 한 번만)</summary>
        public readonly List<string> Variants = new List<string>();
        /// <summary>회오리가 흡수한 원소 (fire·lightning·cold·poison·earth·bleed·curse)</summary>
        public readonly List<string> Absorbed = new List<string>();
        /// <summary>피해·카드 기준 스킬 id</summary>
        public string SkillId;
        /// <summary>만든 유물 id (없으면 null) — 보고·테스트용</summary>
        public string Source;
        public double X, Y, Vx, Vy, R, Born, Until, Pct, TickEvery = 0.5, NextTick, Scale = 1, Pull;
        /// <summary>상호작용으로 몇 번 합쳐졌나 (연쇄 깊이 +1씩, 연쇄 최대 깊이에서 멈춤)</summary>
        public int Depth;
        public bool Dead, Follow;
        /// <summary>돌기(구슬·구름이 따라가는 것). null = 플레이어</summary>
        public SkillObject Host;
        public double Angle, Spin, OrbitR;
        /// <summary>떼: 쫓는 적 · 마릿수(유물 메뚜기)</summary>
        public Monster Target; public int Size = 1;
        /// <summary>물결·광선: 방향·길이·폭, 광선 시작 각도·휩쓰는 각도</summary>
        public Vec Dir = new Vec(1, 0); public double Len, Width, Traveled, A0, Sweep;
        /// <summary>폭발물 도화선 · 공허 흡수 끝 시각</summary>
        public double Fuse;
        /// <summary>낙뢰 빈도·피해 배율 (슈퍼셀·재앙의 예언자)</summary>
        public double RateMul = 1, DmgMul = 1;
        public int Ticks;
        public string Element;
        public uint Color = 0xffffff;
        /// <summary>적마다 다음 타격 시각 (구슬·물결은 한 번)</summary>
        public readonly Dictionary<int, double> HitCd = new Dictionary<int, double>();
        public readonly JsDict<double> Data = new JsDict<double>();

        public bool Has(string tag) => Tags.Contains(tag);
        public double Age(double now) => now - Born;
        /// <summary>그리기용 0~1 (나타나기·사라지기)</summary>
        public double Life01(double now) => Until > Born ? System.Math.Max(0, System.Math.Min(1, (now - Born) / (Until - Born))) : 0;
        public override string ToString() => $"{Kind}#{Id}[{string.Join(",", Tags)}]";
    }

    /// <summary>오브젝트와 겹친 상대: 다른 오브젝트 · 투사체 · 상태 이상 적 · 순간 접촉(낙뢰·폭발)</summary>
    public struct InteractSource
    {
        public SkillObject Obj; public Monster Mon; public PlayerProjectile Proj;
        public double X, Y; public HashSet<string> Tags; public int Depth; public string Key;
    }

    public class InteractStats
    {
        public double Fired, PairSkips, DepthCapped, FrameCapped, Evicted, MaxObjects, Touches, Strikes, MaxFrameMs;
        public readonly Dictionary<string, double> Rules = new Dictionary<string, double>();
        public readonly Dictionary<string, double> Spawned = new Dictionary<string, double>();
    }
}
