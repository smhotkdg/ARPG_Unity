// u0.12.0 플레이어 프리팹의 손 리그 View: 무기·보조구·두 주먹·무기 끝 빛. 위치·각도·순서는 HandRigView가 매 프레임 정한다.
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class HandRigParts : ViewBase
    {
        [SerializeField] SpriteRenderer weapon;
        [SerializeField] SpriteRenderer offhand;
        [SerializeField] SpriteRenderer offHand;
        [SerializeField] SpriteRenderer mainHand;
        [SerializeField] SpriteRenderer glow;

        public SpriteRenderer Weapon => weapon;
        /// <summary>보조구 그림 (방패·랜턴)</summary>
        public SpriteRenderer Offhand => offhand;
        /// <summary>보조 손 주먹</summary>
        public SpriteRenderer OffHand => offHand;
        public SpriteRenderer MainHand => mainHand;
        public SpriteRenderer Glow => glow;
    }
}
