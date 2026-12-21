// u0.20.0 제목 화면 (docs/design/ux-polish-u0.20.md §5): 게임을 켰을 때 한 번. 뒤에는 걷는 베이스캠프가 그대로 보인다.
// 원정 시작(또는 아무 키) → 0.4초에 걷히고 마을을 걷기 시작한다.
using System;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime.UI
{
    public class TitlePresenter
    {
        public const string ID = "title";
        const float FADE = 0.4f;
        readonly UiRoot root; readonly GameRunner g; readonly TitleView v; readonly Action onStart;
        float fade = -1, opened;
        public bool Open => v && fade < 0;

        public TitlePresenter(UiRoot root, GameRunner g, Action onStart)
        {
            this.root = root; this.g = g; this.onStart = onStart;
            v = root.Show<TitleView>(ID);
            opened = Time.unscaledTime;
            if (!v) { onStart?.Invoke(); return; }
            var runs = g.Profile.Stats.Runs;
            v.SetTitle("저주받은 원정대", "다크 고고학 핵앤슬래시");
            v.SetMenu(new[] { runs > 0 ? "원정 계속" : "원정 시작", "설정", Application.isEditor ? null : "게임 종료" });
            v.SetInfo($"{Application.version} · 원정 {JsFmt.Num(runs)}회", "아무 키나 누르면 시작");
            v.SetAlpha(1);
            v.ItemClicked += i => { if (i == 0) Start(); else if (i == 1) g.Ui?.OpenPause(); else if (i == 2) Application.Quit(); };
        }

        void Start() { if (fade >= 0) return; fade = 0; g.Audio?.Play("ui", 1, 1, g.Profile.Settings); }

        public void Update()
        {
            if (!v) return;
            if (fade < 0)
            {
                // 아무 키 = 원정 시작 (메뉴 위 클릭·Esc·설정 창이 열린 동안은 제외, 연 직후 0.3초 무시)
                var kb = Keyboard.current;
                if (g.Ui?.Pause == null && Time.unscaledTime - opened > 0.3f && kb != null && kb.anyKey.wasPressedThisFrame && !kb.escapeKey.wasPressedThisFrame) Start();
                return;
            }
            fade += Time.unscaledDeltaTime;
            v.SetAlpha(1 - Mathf.Clamp01(fade / FADE));
            if (fade >= FADE) { root.Hide(ID); fade = 99; onStart?.Invoke(); }
        }
        public bool Done => fade >= 99;
        public void Destroy() => root.Hide(ID);
    }
}
