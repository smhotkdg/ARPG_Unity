// u0.12.0 경고 장판 프리팹 (Fx_Warning): 바닥 원 · 차오르는 원 · 테두리.
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class TelegraphParts : ViewBase
    {
        [SerializeField] SpriteRenderer fill;
        [SerializeField] SpriteRenderer grow;
        [SerializeField] SpriteRenderer edge;
        public SpriteRenderer Fill => fill;
        public SpriteRenderer Grow => grow;
        public SpriteRenderer Edge => edge;
    }
}
