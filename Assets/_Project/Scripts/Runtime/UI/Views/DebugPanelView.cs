// u0.13.0 디버그 패널 (F1) + 치트 콘솔 (`) — 프리팹 Screens/DebugPanel.prefab. 값은 DebugPresenter가 넣는다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    public class DebugPanelView : ViewBase
    {
        [Header("접힌 버튼 (오른쪽 아래)")]
        [SerializeField] Button openButton;
        [SerializeField] TMP_Text openLabel;
        [Header("패널")]
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text info;
        [SerializeField] ButtonRowView buttons;
        [SerializeField, Optional] Button closeButton;
        [Header("콘솔")]
        [SerializeField] GameObject console;
        [SerializeField] TMP_InputField input;
        [SerializeField] TMP_Text log;
        [SerializeField, Optional] TMP_Text suggest;

        public event Action OpenClicked, CloseClicked;
        public event Action<string> Submitted, InputChanged;

        void Awake()
        {
            if (openButton) openButton.onClick.AddListener(() => OpenClicked?.Invoke());
            if (closeButton) closeButton.onClick.AddListener(() => CloseClicked?.Invoke());
            if (input)
            {
                input.onSubmit.AddListener(s => Submitted?.Invoke(s));
                input.onValueChanged.AddListener(s => InputChanged?.Invoke(s));
            }
        }

        public void SetOpen(bool open) { UiText.Show(panel, open); if (openButton) UiText.Show(openButton, !open); }
        public void SetCollapsedLabel(string s) { if (Has(openLabel, "openLabel")) UiText.Set(openLabel, s); }
        public void SetInfo(string s) { if (Has(info, "info")) UiText.Set(info, s); }
        public void SetButtons(IReadOnlyList<BtnData> list) { if (Has(buttons, "buttons")) buttons.Set(list); }

        public bool ConsoleOpen => console && console.activeSelf;
        public bool Typing => ConsoleOpen && input && input.isFocused;
        public void SetConsoleOpen(bool open)
        {
            if (!Has(console, "console")) return;
            UiText.Show(console, open);
            if (open && input) { input.ActivateInputField(); input.Select(); }
            else if (input) input.DeactivateInputField();
        }
        /// <summary>입력 줄 바꾸기 (커서는 끝으로) — 이벤트는 다시 부르지 않는다</summary>
        public void SetInput(string s)
        {
            if (!Has(input, "input")) return;
            input.SetTextWithoutNotify(s ?? "");
            input.caretPosition = input.text.Length; input.ActivateInputField();
        }
        public void SetLog(string s) { if (Has(log, "log")) UiText.Set(log, s); }
        public void SetSuggest(string s) { if (suggest) { UiText.Set(suggest, s); UiText.Show(suggest, !string.IsNullOrEmpty(s)); } }

        public override void PreviewSample()
        {
            SetOpen(true); SetCollapsedLabel("HUD (F1)");
            SetInfo("<b>지하 1층 · 유적 1구역</b>  FPS 120\nHP 91/130  마나 50  Lv 3 (12/40)  처치 9\n몬스터 12  투사체 3  전리품 4  이펙트 18");
            SetButtons(new[] { new BtnData("레벨업", null), new BtnData("다음 맵", null), new BtnData("한 층 ↓", null), new BtnData("새 판", null, null, "danger"), new BtnData("캠프", null) });
            if (console) console.SetActive(true);
            SetLog("> spawn mummy_laborer 5\nmummy_laborer ×5\n> god\n무적 켬"); SetSuggest("spawn · item · killall");
        }
    }
}
