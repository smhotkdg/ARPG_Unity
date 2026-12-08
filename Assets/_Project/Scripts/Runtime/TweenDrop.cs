// 떨어진 무기 연출 (HandRigView에서 옮김, u0.12.0): Fx_DroppedWeapon 프리팹에 꺼진 채로 붙어 있다.
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>사망 시 떨어진 무기: 옆으로 미끄러지며 바닥에 튕겨 구른다</summary>
    public class TweenDrop : MonoBehaviour
    {
        Vector3 from, to; float groundY, t; int fl;
        public void Init(Vector3 f, Vector3 x, float gy, int flip) { from = f; to = x; groundY = gy; fl = flip; t = 0; transform.rotation = ActorView.Rot(30 * flip); enabled = true; }
        static float Bounce(float x) { const float n = 7.5625f, d = 2.75f; if (x < 1 / d) return n * x * x; if (x < 2 / d) { x -= 1.5f / d; return n * x * x + 0.75f; } if (x < 2.5f / d) { x -= 2.25f / d; return n * x * x + 0.9375f; } x -= 2.625f / d; return n * x * x + 0.984375f; }
        void Update()
        {
            t += Time.deltaTime;
            float kx = Mathf.Min(1, t / 0.52f), ky = Mathf.Min(1, t / 0.36f);
            var qx = 1 - (1 - kx) * (1 - kx);
            var p = transform.position; p.x = Mathf.Lerp(from.x, to.x, qx); p.y = Mathf.Lerp(from.y, groundY, Bounce(ky)); transform.position = p;
            var c = 1 - Mathf.Pow(1 - kx, 3);
            transform.rotation = ActorView.Rot(Mathf.Lerp(30 * fl, 170 * fl, c));
        }
    }
}
