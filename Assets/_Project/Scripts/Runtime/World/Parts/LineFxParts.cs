// u0.12.0 직선 경고 프리팹 (Fx_WarningLine): 네 점 채움 메시 + 테두리 선.
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class LineFxParts : ViewBase
    {
        [SerializeField] MeshFilter fill;
        [SerializeField] MeshRenderer fillRenderer;
        [SerializeField] LineRenderer edge;
        public MeshFilter Fill => fill;
        public MeshRenderer FillRenderer => fillRenderer;
        public LineRenderer Edge => edge;
    }
}
