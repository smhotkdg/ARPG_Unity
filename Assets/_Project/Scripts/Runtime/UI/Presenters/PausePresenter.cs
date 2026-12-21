// web ui/PauseMenu.ts: 일시정지 메뉴 (ESC) — 계속하기 / 조작 안내 / 설정 / 키 설정 / 원정 포기 / 게임 종료 (DocScreenView "pause")
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime.UI
{
    public class PausePresenter
    {
        public const string ID = "pause";
        readonly UiRoot root; readonly DocScreenView v;
        readonly bool inRun; readonly Action onResume, onAbandon, onSettingsChanged;
        readonly GameRunner g;
        string page = "main";
        string capturing;
        float captureFrom;
        bool closed;
        static readonly Dictionary<string, string> TITLES = new Dictionary<string, string> { ["main"] = "일시정지", ["guide"] = "조작 안내", ["settings"] = "설정", ["keys"] = "키 설정", ["abandon"] = "원정 포기" };
        public bool IsCapturing => capturing != null;

        public PausePresenter(UiRoot root, GameRunner g, bool inRun, Action onResume, Action onAbandon, Action onSettingsChanged)
        {
            this.root = root; this.g = g; this.inRun = inRun; this.onResume = onResume; this.onAbandon = onAbandon; this.onSettingsChanged = onSettingsChanged;
            v = root.Show<DocScreenView>(ID);
            if (v) { v.CloseClicked -= OnCloseClicked; v.CloseClicked += OnCloseClicked; }
            UiStack.Instance.Push(new UiEntry { Id = ID, Close = Close });
            Render(true);
        }
        [ResetOnPlay] static PausePresenter current;
        static void OnCloseClicked() => current?.Close();
        Settings S => g.Profile.Settings;
        void Sfx(string n) => g.Audio?.Play(n, 1, 1, S);
        void Go(string p)
        {
            page = p; capturing = null;
            if (p != "main") { UiStack.Instance.Remove("pause-sub"); UiStack.Instance.Push(new UiEntry { Id = "pause-sub", Close = () => Go("main") }); }
            else UiStack.Instance.Remove("pause-sub");
            Sfx("ui"); Render(true);
        }
        public void Close()
        {
            if (closed) return; closed = true;
            capturing = null; if (current == this) current = null;
            UiStack.Instance.Remove("pause-sub"); UiStack.Instance.Remove(ID);
            root.Hide(ID);
            onResume?.Invoke();
        }

        void Render(bool top = false)
        {
            if (!v || closed) return;
            current = this;
            v.SetTitle(TITLES[page], page == "main" ? "Main" : "Sub");
            var d = new Doc();
            if (page == "main") RenderMain(d);
            else if (page == "guide") RenderGuide(d);
            else if (page == "settings") RenderSettings(d);
            else if (page == "keys") RenderKeys(d);
            else RenderAbandon(d);
            v.SetBody(d, top);
            v.SetFooter(page != "main" ? new List<BtnData> { new BtnData("← 뒤로 (Esc)", () => Go("main")) } : null);
        }

        void RenderMain(Doc d)
        {
            var b = new List<BtnData> { new BtnData("계속하기", Close, null, "go"), new BtnData("조작 안내", () => Go("guide")), new BtnData("설정", () => Go("settings")), new BtnData("키 설정", () => Go("keys")) };
            if (inRun && onAbandon != null) b.Add(new BtnData("원정 포기 (사망 처리)", () => Go("abandon"), null, "danger"));
            if (!Application.isEditor) b.Add(new BtnData("게임 종료", Application.Quit));
            d.Btns(b.ToArray()).Style = "Column";
            d.T(inRun ? "일시정지 중 — 월드가 멈춰 있다" : "베이스캠프", "Hint");
        }

        void RenderGuide(Doc d)
        {
            var km = Keybinds.KeymapOf(S.ControlMode ?? "action", S.Keybinds);
            var action = S.ControlMode == "action";
            var rows = action
                ? new List<(string, string)> { ("WASD", "이동"), ("좌클릭 (유지)", "커서 방향 공격 · 아이템/출구 위에서는 줍기·이동") }
                : new List<(string, string)> { ("좌클릭", "이동 · 공격 · 줍기"), ("Shift+좌클릭", "제자리 공격") };
            foreach (var a in Keybinds.BIND_ACTIONS) rows.Add((Keybinds.KeyLabel(km.Get(a)), Keybinds.BIND_NAMES.Get(a)));
            rows.Add(("Alt (누르고 있기)", "바닥 아이템 이름 모두 보기")); rows.Add(("Esc", "맨 위 창 닫기 · 일시정지"));
            foreach (var (k, val) in rows) d.Kv(k, val, "Kbd");
            d.T("커서", "Section");
            var chips = new List<ChipData>();
            foreach (var (k, n) in new[] { ("default", "기본"), ("attack", "몬스터·파괴 오브젝트 위 (공격)"), ("item", "바닥 아이템 위 (줍기)"), ("interact", "출구·무너진 갱 위 (상호작용)") })
                chips.Add(new ChipData { Icon = CursorArt.Texture(k), Text = n });
            d.Row(chips);
            d.T("클릭 우선순위: 바닥 아이템 라벨 → 출구·무너진 갱 → 몬스터·파괴 오브젝트 → 빈 바닥. 누른 순간 정해지고 뗄 때까지 바뀌지 않는다.", "Hint");
        }

        void RenderSettings(Doc d)
        {
            var s = S;
            void Row(string label, string hint, params (string name, Func<bool> on, Action fn)[] opts)
                => d.Opts(label + (hint != "" ? $"\n<color=#9a917e><size=11>{hint}</size></color>" : ""),
                    opts.Select(o => new BtnData(o.name, () => { o.fn(); g.Persist(); Sfx("ui"); onSettingsChanged?.Invoke(); Render(); }) { On = o.on() }).ToList());
            Row("조작 모드", "액션: WASD 이동 + 좌클릭 유지 공격 / 클래식: 클릭 이동·공격", ("액션", () => s.ControlMode == "action", () => s.ControlMode = "action"), ("클래식", () => s.ControlMode == "classic", () => s.ControlMode = "classic"));
            Row("자동 줍기", "석판·해독 노트를 밟으면 줍는다 (골드·구급 상자·심연 파편은 항상)", ("켬", () => s.AutoPickup, () => s.AutoPickup = true), ("끔", () => !s.AutoPickup, () => s.AutoPickup = false));
            Row("바닥 라벨 항상 표시", "", ("켬", () => s.AlwaysLabels, () => s.AlwaysLabels = true), ("끔 (Alt)", () => !s.AlwaysLabels, () => s.AlwaysLabels = false));
            Row("화면 흔들림", "기본: 약하게", ("끔", () => s.Shake == 0, () => s.Shake = 0), ("약하게", () => s.Shake == 1, () => s.Shake = 1), ("보통", () => s.Shake == 2, () => s.Shake = 2), ("강하게", () => s.Shake == 3, () => s.Shake = 3));
            Row("내 이펙트 불투명도", "내 공격·스킬 이펙트만 옅게 (적 경고 표시는 그대로)", new[] { 0.25, 0.5, 0.75, 1.0 }.Select(v => ($"{v * 100}%", (Func<bool>)(() => Math.Abs(FxPrefs.Opacity(s) - v) < 0.13), (Action)(() => FxPrefs.SetOpacity(s, v)))).ToArray());
            Row("이펙트 품질", "파티클 수·바닥 잉크 얼룩 수·임팩트 프레임", ("낮음", () => FxPrefs.Quality(s) == "low", () => FxPrefs.SetQuality(s, "low")), ("보통", () => FxPrefs.Quality(s) == "med", () => FxPrefs.SetQuality(s, "med")), ("높음", () => FxPrefs.Quality(s) == "high", () => FxPrefs.SetQuality(s, "high")));
            Row("주변 어둡게", "플레이어 주변만 밝고 화면 가장자리는 어둡게", ("켬", () => FxPrefs.PlayerLight(s), () => FxPrefs.SetPlayerLight(s, true)), ("끔", () => !FxPrefs.PlayerLight(s), () => FxPrefs.SetPlayerLight(s, false)));
            Row("임팩트 프레임", "강한 타격 순간 1~2프레임 흑백 반전", ("켬", () => FxPrefs.ImpactFrame(s), () => FxPrefs.SetImpactFrame(s, true)), ("끔", () => !FxPrefs.ImpactFrame(s), () => FxPrefs.SetImpactFrame(s, false)));
            Row("줌 효과", "강한 타격 때 화면이 살짝 당겨짐", ("켬", () => s.ZoomFx, () => s.ZoomFx = true), ("끔", () => !s.ZoomFx, () => s.ZoomFx = false));
            Row("스킬 시전", "누르고 떼서: 누르는 동안 바닥에 범위 표시", ("즉시", () => s.CastMode == "instant", () => s.CastMode = "instant"), ("누르고 떼서", () => s.CastMode == "release", () => s.CastMode = "release"));
            Row("허공 공격 방지", "액션 모드: 적이 없는 바닥을 누르면 휘두르지 않고 걷는다 · Shift+클릭 = 제자리 공격", ("켬", () => s.WhiffGuard, () => s.WhiffGuard = true), ("끔", () => !s.WhiffGuard, () => s.WhiffGuard = false));
            Row("사거리 표시", "발밑에 주력 스킬 사거리 · 사거리 밖 적 위에서는 붉게", ("항상", () => s.RangeDisplay == "always", () => s.RangeDisplay = "always"), ("공격할 때만", () => s.RangeDisplay == "attack", () => s.RangeDisplay = "attack"), ("끄기", () => s.RangeDisplay == "off", () => s.RangeDisplay = "off"));
            Row("발굴 타이밍 보조", "발굴 미니게임의 좋은 구간을 넓힌다", ("켬", () => s.DigAssist, () => s.DigAssist = true), ("끔", () => !s.DigAssist, () => s.DigAssist = false));
            Row("구역 이동 확인", "다음 구역 계단을 누르면 바닥에 남은 아이템·정예·탐험률을 보여 준다", ("항상 묻기", () => s.ExitConfirm == "always", () => s.ExitConfirm = "always"), ("희귀 이상 남았을 때만", () => s.ExitConfirm == "rare", () => s.ExitConfirm = "rare"), ("묻지 않기", () => s.ExitConfirm == "never", () => s.ExitConfirm = "never"));
            Row("도트 선명 모드", "캐릭터 도트를 정수 배율로 — 끄면 조금 더 크지만 도트 크기가 고르지 않음 (다음 구역부터)", ("켬", () => s.PixelCrisp, () => s.PixelCrisp = true), ("끔", () => !s.PixelCrisp, () => s.PixelCrisp = false));
            Row("플레이어 그림", "손 분리형: 팔 없는 몸 + 떠 있는 두 손 · 기존: 무기별 몸체 그림 (다음 구역부터)", ("손 분리형", () => (s.PlayerArt ?? "hand") == "hand", () => s.PlayerArt = "hand"), ("기존", () => s.PlayerArt == "legacy", () => s.PlayerArt = "legacy"));
            Row("이동 중 바라보는 방향", "이동 방향: 공격·우클릭·시전 중에만 커서 쪽 · 항상 커서: WASD로 움직여도 커서를 겨눈 채", ("이동 방향", () => (s.MoveFacing ?? "move") == "move", () => s.MoveFacing = "move"), ("항상 커서 (트윈스틱)", () => s.MoveFacing == "cursor", () => s.MoveFacing = "cursor"));
            Row("각인 홈 표시", "아이템 그림 위에 홈·박힌 석판", ("항상", () => s.SocketDisplay == "always", () => s.SocketDisplay = "always"), ("마우스 올렸을 때", () => s.SocketDisplay == "hover", () => s.SocketDisplay = "hover"));
            (string, Func<bool>, Action)[] Lv(Func<double> get, Action<double> set) => new[] { 0, 0.25, 0.5, 0.75, 1 }.Select(v => ($"{v * 100}%", (Func<bool>)(() => Math.Abs(get() - v) < 0.13), (Action)(() => set(v)))).ToArray();
            Row("전체 볼륨", "", Lv(() => s.MasterVolume, v => s.MasterVolume = v));
            Row("효과음", "", Lv(() => s.SfxVolume, v => s.SfxVolume = v));
            Row("환경음", "층별 바람·물방울·벌레·심연의 웅웅거림", Lv(() => s.AmbientVolume, v => s.AmbientVolume = v));
            Row("음소거", "", ("켬", () => s.Muted, () => s.Muted = true), ("끔", () => !s.Muted, () => s.Muted = false));
            Row("피해 숫자", "합산: 같은 적에게 0.3초 안에 들어간 피해를 한 숫자로", ("전부", () => s.DamageNumbers == "all", () => s.DamageNumbers = "all"), ("합산", () => s.DamageNumbers == "merged", () => s.DamageNumbers = "merged"), ("치명타만", () => s.DamageNumbers == "crit", () => s.DamageNumbers = "crit"), ("끄기", () => s.DamageNumbers == "off", () => s.DamageNumbers = "off"));
            Row("저체력 경고", "체력 30% 이하: 화면 가장자리 붉은 빛 + 심장 박동", ("켬", () => s.LowHpFx, () => s.LowHpFx = true), ("끔", () => !s.LowHpFx, () => s.LowHpFx = false));
            Row("미니맵", "", ("켬", () => s.Minimap, () => s.Minimap = true), ("끔", () => !s.Minimap, () => s.Minimap = false));
            Row("미니맵 크기", "", ("작게", () => s.MinimapSize == "s", () => s.MinimapSize = "s"), ("보통", () => s.MinimapSize == "m", () => s.MinimapSize = "m"), ("크게", () => s.MinimapSize == "l", () => s.MinimapSize = "l"));
            Row("화면 배율", "Pixel Perfect 기준 해상도 (Unity 전용)", ("보통", () => g.ViewZoom == 0, () => g.ViewZoom = 0), ("크게", () => g.ViewZoom == 1, () => g.ViewZoom = 1));
            d.Btns(new BtnData("튜토리얼 전체 다시 보기 (초기화)", () => { TutorialsPresenter.Reset(); Sfx("ui"); g.Ui?.Notify.Toast("튜토리얼을 초기화했습니다 — 각 화면에 처음 들어갈 때 다시 나온다"); }),
                new BtnData("키 설정 ▶", () => Go("keys")));
        }

        void RenderKeys(Doc d)
        {
            var mode = S.ControlMode ?? "action";
            var km = Keybinds.KeymapOf(mode, S.Keybinds);
            d.T($"{(mode == "action" ? "액션" : "클래식")} 모드 키 — 버튼을 누른 뒤 새 키(또는 마우스 오른쪽·휠·옆 버튼)를 누르세요. 다른 행동이 쓰던 키면 서로 맞바꿉니다.{(mode == "action" ? " (WASD는 이동 전용)" : "")}", "Hint");
            foreach (var a in Keybinds.BIND_ACTIONS)
            {
                var act = a;
                d.Opts(Keybinds.BIND_NAMES.Get(a), new List<BtnData> { new BtnData(capturing == a ? "키를 누르세요…" : Keybinds.KeyLabel(km.Get(a)), () => { capturing = act; captureFrom = Time.unscaledTime; Render(); }) { On = capturing == a } });
            }
            d.Btns(new BtnData("기본값으로", () => { Keybinds.ResetKeybinds(S.Keybinds, mode); g.Persist(); Sfx("ui"); onSettingsChanged?.Invoke(); g.Ui?.Notify.Toast("키 설정을 기본값으로 되돌렸습니다"); Render(); }));
        }

        /// <summary>키 지정 대기 중이면 이번 프레임에 눌린 키를 받는다 (GameUi.Update가 부른다)</summary>
        public void PollCapture()
        {
            if (capturing == null || Time.unscaledTime - captureFrom < 0.1f) return;
            string key = null;
            var kb = Keyboard.current; var m = Mouse.current;
            if (kb != null) foreach (var k in kb.allKeys) if (k != null && k.wasPressedThisFrame) { key = KeyName(k.keyCode); if (key != null) break; }
            if (key == null && m != null)
            {
                if (m.rightButton.wasPressedThisFrame) key = "MOUSE2";
                else if (m.middleButton.wasPressedThisFrame) key = "MOUSE3";
                else if (m.backButton.wasPressedThisFrame) key = "MOUSE4";
                else if (m.forwardButton.wasPressedThisFrame) key = "MOUSE5";
            }
            if (key == null) return;
            var action = capturing; capturing = null;
            if (key == "ESCAPE") { Render(); return; }
            var r = Keybinds.Rebind(S.Keybinds, S.ControlMode ?? "action", action, key);
            if (!r.Ok) g.Ui?.Notify.Toast(r.Reason);
            else { g.Persist(); Sfx("ui"); if (r.SwappedWith != null) g.Ui?.Notify.Toast($"{Keybinds.BIND_NAMES.Get(r.SwappedWith)}과(와) 키를 맞바꿨습니다"); onSettingsChanged?.Invoke(); }
            Render();
        }

        /// <summary>Input System 키 → 웹 키 이름 (InputBridge.PathOf의 반대)</summary>
        public static string KeyName(Key k)
        {
            if (k >= Key.A && k <= Key.Z) return ((char)('A' + (k - Key.A))).ToString();
            if (k >= Key.Digit1 && k <= Key.Digit9) return ((char)('1' + (k - Key.Digit1))).ToString();
            if (k == Key.Digit0) return "0";
            if (k >= Key.F1 && k <= Key.F12) return "F" + (1 + (k - Key.F1));
            if (k >= Key.Numpad0 && k <= Key.Numpad9) return "NUM" + (k - Key.Numpad0);
            switch (k)
            {
                case Key.Space: return "SPACE"; case Key.Tab: return "TAB"; case Key.Escape: return "ESCAPE";
                case Key.LeftAlt: case Key.RightAlt: return "ALT";
                case Key.LeftShift: case Key.RightShift: return "SHIFT";
                case Key.LeftCtrl: case Key.RightCtrl: return "CTRL";
                case Key.CapsLock: return "CAPS"; case Key.Backquote: return "`"; case Key.Minus: return "-"; case Key.Equals: return "=";
                case Key.LeftBracket: return "["; case Key.RightBracket: return "]"; case Key.Semicolon: return ";"; case Key.Quote: return "'";
                case Key.Comma: return ","; case Key.Period: return "."; case Key.Slash: return "/"; case Key.Backslash: return "\\";
            }
            return null;
        }

        void RenderAbandon(Doc d)
        {
            d.T("원정을 포기하면 <b><color=#ff6a6a>사망과 똑같이 처리</color></b>됩니다 — 가방·반입 장비를 잃고 안전 주머니만 남습니다.", "Desc");
            d.Btns(new BtnData("포기한다", () => { var f = onAbandon; Close(); f?.Invoke(); }, null, "danger"), new BtnData("취소", () => Go("main"))).Style = "Column";
        }
    }
}
