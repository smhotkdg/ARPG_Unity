// u0.12.0 광선 프리팹 (Fx_Beam): 넓은 빛 · 몸통 · 흰 심지 세 줄.
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class BeamParts : ViewBase
    {
        [SerializeField] LineRenderer wide;
        [SerializeField] LineRenderer body;
        [SerializeField] LineRenderer core;
        public LineRenderer Wide => wide;
        public LineRenderer Body => body;
        public LineRenderer Core => core;
    }
}
