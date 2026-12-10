// 포인터 이벤트 중계: 누름(버튼 번호·화면 좌표·Shift/Ctrl)·클릭·올림·벗어남·움직임을 C# 이벤트로. 클릭을 받는 요소에만 붙인다.
// (휠은 UiWheel 따로 — 여기서 받으면 부모 ScrollRect가 스크롤을 못 받는다)
using System;
using Game.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Runtime.UI
{
    public struct UiPress { public int Button; public Vector2 Screen; public bool Shift, Ctrl; }

    [AddComponentMenu("UI/Game/Ui Pointer")]
    public class UiPointer : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
    {
        public event Action<UiPress> Down;
        public event Action<UiPress> Click;
        public event Action<Vector2> Enter, Move;
        public event Action Exit;
        [Tooltip("올리면 보여 줄 글자 (코드가 정하면 덮어씀)")] public string Tip;
        /// <summary>올린 요소의 Tip을 보여 줄 곳 (GameUi가 연결)</summary>
        [ResetOnPlay] public static Action<string, Vector2> ShowTip; [ResetOnPlay] public static Action HideTip; [ResetOnPlay] public static Action<Vector2> MoveTip;   // TooltipPresenter가 다시 넣는다
        bool tipShown;

        static UiPress P(PointerEventData e)
        {
            var kb = Keyboard.current;
            return new UiPress
            {
                Button = e.button == PointerEventData.InputButton.Left ? 0 : e.button == PointerEventData.InputButton.Right ? 1 : 2,
                Screen = e.position, Shift = kb != null && kb.shiftKey.isPressed, Ctrl = kb != null && (kb.ctrlKey.isPressed || kb.leftCommandKey.isPressed),
            };
        }
        public void OnPointerDown(PointerEventData e) => Down?.Invoke(P(e));
        public void OnPointerClick(PointerEventData e) => Click?.Invoke(P(e));
        public void OnPointerEnter(PointerEventData e)
        {
            Enter?.Invoke(e.position);
            if (!string.IsNullOrEmpty(Tip) && ShowTip != null) { ShowTip(Tip, e.position); tipShown = true; }
        }
        public void OnPointerMove(PointerEventData e) { Move?.Invoke(e.position); if (tipShown) MoveTip?.Invoke(e.position); }
        public void OnPointerExit(PointerEventData e) { Exit?.Invoke(); if (tipShown) { tipShown = false; HideTip?.Invoke(); } }
        void OnDisable() { if (tipShown) { tipShown = false; HideTip?.Invoke(); } }
        public void ClearHandlers() { Down = null; Click = null; Enter = null; Move = null; Exit = null; }
    }
}
