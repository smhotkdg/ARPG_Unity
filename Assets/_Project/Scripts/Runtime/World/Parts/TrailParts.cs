// u0.12.0 무기 궤적 프리팹 (Fx_WeaponTrail): 바깥 색 띠 + 안쪽 흰 띠. 점은 HandRigView가 넣는다.
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class TrailParts : ViewBase
    {
        [SerializeField] LineRenderer outer;
        [SerializeField] LineRenderer core;
        public LineRenderer Outer => outer;
        public LineRenderer Core => core;
    }
}
