// 상태 오브젝트에 붙는 모양 값: 켜질 때 대상 글자·그림의 색과 CanvasGroup 투명도를 바꾼다.
// UiStateSwitch가 상태 오브젝트를 켜고 끄므로, 상태마다 이 컴포넌트를 하나씩 두면 "Danger = 빨간 글자" 같은 모양을 프리팹에서 정할 수 있다.
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Ui State Look")]
    public class UiStateLook : MonoBehaviour
    {
        [Tooltip("색을 바꿀 글자·그림 (비우면 색은 그대로)")] public Graphic[] Targets = System.Array.Empty<Graphic>();
        public Color Color = Color.white;
        [Tooltip("투명도를 바꿀 CanvasGroup (비우면 그대로)")] public CanvasGroup Group;
        [Range(0, 1)] public float Alpha = 1;

        void OnEnable()
        {
            foreach (var t in Targets) if (t && t.color != Color) t.color = Color;
            if (Group && !Mathf.Approximately(Group.alpha, Alpha)) Group.alpha = Alpha;
        }
    }
}
