// u0.12.0 즉시 모드 메시 프리팹 (Gfx): MeshFilter + MeshRenderer. 그리기는 Gfx 클래스가 한다.
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class GfxParts : ViewBase
    {
        [SerializeField] MeshFilter filter;
        [SerializeField] MeshRenderer meshRenderer;
        public MeshFilter Filter => filter;
        public MeshRenderer Renderer => meshRenderer;
    }
}
