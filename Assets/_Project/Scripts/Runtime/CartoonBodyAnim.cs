// u0.16.2 카툰 몸통 프레임 고르기 (프레임 수 N 자동): 걷기 = 움직인 거리(CartoonStridePx마다 한 칸), 멈추면 가장 가까운 양발 붙은 프레임을
//   CartoonSettleSec 동안 거쳐 대기로. 대기 칸이 2개 이상이면 CartoonIdleFps(0 = 클립 fps)로 순환. 공격 = attack 클립(hit 프레임이 타격 순간).
//   발소리: 걷기 순환이 stepFrames(프레임 번호, 없으면 순환 0·N/2)에 들어설 때 OnStep.
using System;
using Game.Art;

namespace Game.Runtime
{
    public class CartoonBodyAnim
    {
        public Action OnStep;
        double walkDist, idleT, settleT; int lastCyc = -1; bool wasWalking; int settleFrame = -1;
        public string State { get; private set; } = "idle";
        public int Frame { get; private set; }
        public string Key { get; private set; }

        /// <summary>moving·movePx(이번 프레임 화면 px) · 공격(이름이 있으면 진행 0~1, 타격 비율)</summary>
        public string Pick(CartoonBody.Set set, string dir, double dt, bool moving, double movePx, bool attacking, double attackProgress, double attackImpact, bool dead)
        {
            var F = Tune.Rig;
            bool hasWalk = set.Has("walk"); var walkState = hasWalk ? "walk" : "default";
            var cyc = BodyFrames.WalkCycle(hasWalk ? set.Count(dir, "walk") : set.Count(dir, "default"), hasWalk);
            if (attacking && F.CartoonAttackFrames && set.Has("attack") && set.Count(dir, "attack") > 0 && !dead)
            {
                var n = set.Count(dir, "attack"); var st = set.States["attack"];
                State = "attack"; Frame = BodyFrames.AttackFrame(attackProgress, attackImpact, n, st.Hit ?? n / 2);
                wasWalking = false; settleT = 0;
                return Key = set.Key(dir, "attack", Frame);
            }
            if (moving && !dead && cyc.Length > 0)
            {
                // 거리 기반: 프레임이 많아도 발이 미끄러지지 않게
                walkDist += movePx > 0 ? movePx : dt * 110;
                var ci = BodyFrames.WalkIndex(walkDist, F.CartoonStridePx, cyc.Length);
                if (ci != lastCyc)
                {
                    var steps = set.States.TryGetValue(walkState, out var ws) && ws.StepFrames != null ? ws.StepFrames : null;
                    var f = cyc[ci];
                    bool step = steps != null ? Array.IndexOf(steps, f) >= 0 : Array.IndexOf(BodyFrames.DefaultStepFrames(cyc.Length), ci) >= 0;
                    if (step && lastCyc >= 0) OnStep?.Invoke();
                    lastCyc = ci;
                }
                wasWalking = true; settleT = 0; settleFrame = -1;
                State = walkState; Frame = cyc[ci];
                return Key = set.Key(dir, walkState, Frame);
            }
            if (wasWalking && cyc.Length > 1 && lastCyc >= 0)
            {
                // 멈춤: 가장 가까운 양발 붙은 프레임을 잠깐 거친다
                var steps = set.States.TryGetValue(walkState, out var ws) && ws.StepFrames != null ? ToCycle(ws.StepFrames, cyc) : BodyFrames.DefaultStepFrames(cyc.Length);
                settleFrame = cyc[BodyFrames.NearestTogether(lastCyc, cyc.Length, BodyFrames.TogetherFrames(cyc.Length, steps))];
                wasWalking = false; settleT = F.CartoonSettleSec;
            }
            walkDist = 0; lastCyc = -1;
            if (settleT > 0 && settleFrame >= 0)
            {
                settleT -= dt; State = walkState; Frame = settleFrame;
                return Key = set.Key(dir, walkState, Frame);
            }
            // 대기
            idleT += dt;
            var idleState = set.Has("idle") ? "idle" : "default";
            var ni = set.Has("idle") ? set.Count(dir, "idle") : 1;
            var fps = F.CartoonIdleFps > 0 ? F.CartoonIdleFps : set.States.TryGetValue(idleState, out var ist) && ist.Fps > 0 ? ist.Fps : 8;
            State = "idle"; Frame = ni > 1 && !dead ? (int)Math.Floor(idleT * fps) % ni : 0;
            return Key = set.Key(dir, idleState, Frame);
        }
        static int[] ToCycle(int[] frames, int[] cyc)
        {
            var o = new System.Collections.Generic.List<int>();
            foreach (var f in frames) { var i = Array.IndexOf(cyc, f); if (i >= 0) o.Add(i); }
            o.Sort(); return o.Count > 0 ? o.ToArray() : BodyFrames.DefaultStepFrames(cyc.Length);
        }
    }
}
