// view/animRules.ts — 애니메이션 규칙 (그림 방식과 무관, 엔진 비의존)
using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Sim
{
    /// <summary>공격 방향 고정: 스윙 시작 순간의 방향을 스윙(후딜 포함)이 끝나거나 구르기로 취소될 때까지 돌려준다</summary>
    public class AttackFacingLock
    {
        object token;
        Vec dir;
        public int Ignored;
        public Vec Update(object swing, Vec startDir, Vec wanted)
        {
            if (swing == null) { token = null; dir = null; return wanted; }
            if (!ReferenceEquals(swing, token)) { token = swing; dir = startDir ?? wanted; }
            if (wanted != null && dir != null && (Math.Abs(wanted.X - dir.X) > 1e-3 || Math.Abs(wanted.Y - dir.Y) > 1e-3)) Ignored++;
            return dir;
        }
        public void Release() { token = null; dir = null; }
        public bool Locked => dir != null;
    }

    public class RcPose { public string Anim; public int Frame; public double? Shake, LoopFps, Once; }

    public static class AnimRules
    {
        public static readonly Dictionary<string, RcPose> RC_POSES = new Dictionary<string, RcPose>
        {
            ["block"] = new RcPose { Anim = "cast", Frame = 1 },
            ["light"] = new RcPose { Anim = "cast", Frame = 1 },
            ["charge"] = new RcPose { Anim = "heavy", Frame = 0, Shake = 1 },
            ["aim"] = new RcPose { Anim = "shoot", Frame = 1 },
            ["dig"] = new RcPose { Anim = "heavy", Frame = 0, LoopFps = 9 },
            ["pull"] = new RcPose { Anim = "thrust", Frame = 0, Once = 0.3 },
            ["kick"] = new RcPose { Anim = "slash", Frame = 0, Once = 0.28 },
        };
        static readonly double[] SHAKE = { 0.5, 1, 1.5, 2.2 };
        public static double ChargeShakePx(double stage) => SHAKE[(int)Math.Max(0, Math.Min(3, stage))];
    }
}
