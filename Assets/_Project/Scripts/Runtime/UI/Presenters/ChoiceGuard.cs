// 0.9초 잠금 (연타 오작동 방지, web ui/Overlays.ts): 잠금 중 입력 무시, 잠금이 풀린 뒤 새로 누른 것만 인정.
using UnityEngine;

namespace Game.Runtime.UI
{
    public class ChoiceGuard
    {
        public const float ARM_MS = 900;
        float start;
        object downOn;
        public bool Armed { get; private set; }
        public ChoiceGuard() => Restart();
        public void Restart() { start = Time.unscaledTime; Armed = false; downOn = null; }
        /// <summary>진행 0~1</summary>
        public float Tick()
        {
            if (Armed) return 1;
            var k = (Time.unscaledTime - start) * 1000 / ARM_MS;
            if (k >= 1) Armed = true;
            return Mathf.Clamp01(k);
        }
        /// <summary>누른 순간: 잠금이 풀린 뒤에만 기억</summary>
        public void Down(object target) => downOn = Armed ? target : null;
        /// <summary>뗀 순간(클릭): 같은 대상을 잠금 뒤에 눌렀을 때만 true</summary>
        public bool Click(object target) => Armed && downOn != null && Equals(downOn, target);
    }
}
