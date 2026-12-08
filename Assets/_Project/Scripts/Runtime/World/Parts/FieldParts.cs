// u0.12.0 장판 프리팹 (Field): 점마다 원판 하나 — 원판 템플릿(Disc, 꺼 둠)을 복제한다.
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class FieldParts : ViewBase
    {
        [SerializeField] SpriteRenderer disc;
        public SpriteRenderer AddDisc()
        {
            var d = Instantiate(disc, transform, false);
            d.gameObject.SetActive(true);
            return d;
        }
    }
}
