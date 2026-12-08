// 끌어다 놓기 영역 표시 (예: 가방의 '주변' 칸 = 여기에 놓으면 버리기). Id로 구분
using UnityEngine;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Ui Drop Zone")]
    public class UiDropZone : MonoBehaviour { public string Id; }
}
