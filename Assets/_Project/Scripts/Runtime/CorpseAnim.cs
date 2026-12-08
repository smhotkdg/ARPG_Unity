// 시체 연출 (EntityViews에서 옮김, u0.12.0): Monster 프리팹에 꺼진 채로 붙어 있다가 죽으면 켠다.
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>시체: 몸이 넘어지며 흐려진다 (멀리 날려가면 그 자리까지 포물선)</summary>
    public class CorpseAnim : MonoBehaviour
    {
        ActorView v; Vector3 from, to; float dur, t;
        public void Init(ActorView view, Vector3 f, Vector3 x, float d) { v = view; from = f; to = x; dur = d; t = 0; v.SetHp(0); enabled = true; }
        void Update()
        {
            t += Time.deltaTime; var k = Mathf.Clamp01(t / dur);
            var p = Vector3.Lerp(from, to, 1 - (1 - k) * (1 - k)); p.y += Mathf.Sin(k * Mathf.PI) * (to != from ? 0.5f : 0);
            transform.position = p;
            var side = v.Body.flipX ? -1 : 1;
            v.Body.transform.localRotation = ActorView.Rot(78 * side * Mathf.Min(1, t / 0.15f));
            v.SetAlpha(Mathf.Clamp01(1 - (t - dur) / 0.6f));
        }
    }
}
