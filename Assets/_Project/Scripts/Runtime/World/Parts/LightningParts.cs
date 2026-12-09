// u0.15.0 번개·사슬 프리팹 (Fx_Lightning): 검은 펜 외곽선 줄 + 원소 색 심지 줄. 지그재그 점은 코드가 0.05초마다 다시 만든다.
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class LightningParts : ViewBase
    {
        [SerializeField] LineRenderer outline;
        [SerializeField] LineRenderer core;
        public LineRenderer Outline => outline;
        public LineRenderer Core => core;
    }
}
