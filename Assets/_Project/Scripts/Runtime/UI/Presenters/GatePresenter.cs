// web ui/Overlays.ts 포탈·출구 확인창: 내려가기는 0.9초 잠금, 머무르기는 바로.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;

namespace Game.Runtime.UI
{
    public class GatePresenter
    {
        public const string ID = "gate";
        readonly UiRoot root;
        GateView v;
        readonly ChoiceGuard guard = new ChoiceGuard();
        Action onGo, onStay; Action<bool> onOnlyRare;
        bool done = true, wired;
        public bool Open => !done;
        public GatePresenter(UiRoot root) { this.root = root; }

        void Wire()
        {
            if (wired) return; wired = true;
            v.Go.Pressed += () => guard.Down("go");
            v.Go.Clicked += () => { if (!done && guard.Click("go")) { var cb = onGo; Close(); cb?.Invoke(); } };
            v.Stay.Clicked += () => { if (!done) { var cb = onStay; Close(); cb?.Invoke(); } };
            if (v.OnlyRare) v.OnlyRare.Changed += b => onOnlyRare?.Invoke(b);
        }

        public void Show(GateInfo info, Action go, Action stay, Action<bool> onlyRare)
        {
            Close();
            v = root.Show<GateView>(ID); if (!v) return;
            Wire();
            onGo = go; onStay = stay; onOnlyRare = onlyRare; done = false; guard.Restart();
            var mode = info.Mode;
            var title = mode == "extract" ? "탈출 밧줄 — 지상으로" : mode == "deeper" ? $"심연의 균열 — 지하 {JsFmt.Num(info.NextDepth)}층" : info.ZoneBoss ? "보스방 — 저주받은 대제사장" : $"지하 {JsFmt.Num(info.Depth)}층 다음 구역";   // ▼는 위 큰 아이콘이 이미 보여 준다
            var sub = mode == "extract" ? $"지하 {JsFmt.Num(info.Depth)}층의 저주받은 대제사장이 쓰러졌다. 지금 올라가면 가진 것을 전부 가져간다."
                : mode == "deeper" ? "더 내려가면 보상이 커지지만, 죽으면 반입 장비까지 잃는다."
                : $"{info.ZoneNextName ?? "다음 구역"}(으)로 내려간다 — <b>이 구역으로는 돌아올 수 없다</b>";
            var lines = new List<string>();
            if (mode == "extract" && info.Summary != null)
            {
                var sm = info.Summary;
                var order = new[] { "runeword", "unique", "rare", "magic", "normal" };
                var counts = string.Join(" · ", order.Where(k => sm.ByRarity.Get(k, 0) > 0).Select(k => $"<color={LootModel.RarityCss(k)}>{Items.RARITY_NAMES.Get(k)} {JsFmt.Num(sm.ByRarity.Get(k, 0))}</color>"));
                if (counts == "") counts = "<color=#9a917e>장비 없음</color>";
                var runes = sm.Runes.Count > 0 ? string.Join(" ", sm.Runes.Select(r => GameData.GetRune(r).Glyph)) : "<color=#9a917e>없음</color>";
                lines.Add("가방·장비·석판·골드를 <b>전부</b> 창고로 가져간다."); lines.Add($"장비: {counts}"); lines.Add($"석판: {runes}");
                lines.Add($"이번 판 골드: <b><color=#e8d070>{JsFmt.Num(sm.Gold)}</color></b>"); lines.Add($"추정 가치: <b><color=#e8d070>{JsFmt.Num(sm.Value)} 골드</color></b>");
            }
            else if (mode == "deeper")
            {
                lines.Add($"몬스터 체력·피해 <b>×{JsFmt.Fixed(info.NextMonsterMul, 1)}</b>"); lines.Add($"새 보상: {info.NextUnlockText}");
                lines.Add("<color=#ff6a6a>죽으면 반입 장비까지 전부 잃는다 — 안전 주머니만 남는다</color>");
            }
            else if (mode == "zone" && info.HasZone)
            {
                lines.Add($"열지 않은 드문 오브젝트: <b>{info.ZoneRareObjects}</b>"); lines.Add($"처치하지 않은 정예: <b>{info.ZoneElites}</b>"); lines.Add($"탐험률: <b>{JsFmt.Num(info.ZoneExplored)}%</b>");
            }
            var warn = info.LeftN > 0 ? $"⚠ 바닥에 남은 아이템 <b>{info.LeftN}개</b>{(info.LeftRare > 0 ? $" (희귀 이상 <b>{info.LeftRare}개</b>)" : "")}" : "<color=#9a917e>바닥에 남은 아이템 없음</color>";
            v.Set(mode, title, sub, mode == "extract" ? "⌂" : mode == "deeper" ? "✦" : "▼", string.Join("\n", lines), warn, mode == "extract" ? "탈출한다" : "내려간다");
            v.SetOnlyRare(mode == "zone" && onlyRare != null, " 희귀 이상 아이템이 남아 있을 때만 묻기 (설정 › 구역 이동 확인)", info.OnlyRare);
            v.SetArm(0);
            UiStack.Instance.Push(new UiEntry { Id = ID, Close = () => { var cb = onStay; Close(); cb?.Invoke(); } });
        }

        public void Close()
        {
            if (done) return; done = true;
            UiStack.Instance.Remove(ID);
            if (v) root.Hide(ID);
        }

        public void Update() { if (!done && v) v.SetArm(guard.Tick()); }
    }
}
