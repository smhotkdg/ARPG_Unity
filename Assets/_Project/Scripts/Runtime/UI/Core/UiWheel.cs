// 휠 이벤트 중계 (미니맵 확대 등)
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Ui Wheel")]
    public class UiWheel : MonoBehaviour, IScrollHandler
    {
        public event Action<float> Scrolled;
        public void OnScroll(PointerEventData e) { Scrolled?.Invoke(e.scrollDelta.y); e.Use(); }
    }
}
