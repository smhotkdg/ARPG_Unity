// u0.12.0 지도 프리팹 (Map): 등각 Grid + 바닥 Tilemap + 벽·장식 부모. 칸 채우기는 MapView가 한다.
using Game.Runtime.UI;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Runtime
{
    public class MapParts : ViewBase
    {
        [SerializeField] Grid grid;
        [SerializeField] Tilemap floor;
        [SerializeField] Transform walls;
        [SerializeField] Transform decor;
        public Grid Grid => grid;
        public Tilemap Floor => floor;
        public Transform Walls => walls;
        public Transform Decor => decor;
    }
}
