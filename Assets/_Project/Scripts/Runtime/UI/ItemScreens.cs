// web ui/Identify.ts(감정 연출) · ui/BulkCleanup.ts(일괄 정리)
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    /// <summary>감정: 미감정 장비가 카드처럼 한 장씩 뒤집히며 옵션 공개</summary>
    public class IdentifyView
    {
        readonly VisualElement o; readonly Button btn; readonly Action onDone; readonly ItemCtx ctx; readonly Func<string, bool> sfx;
        readonly List<(EquipItem it, VisualElement card, VisualElement front)> cards = new List<(EquipItem, VisualElement, VisualElement)>();
        int i; bool finished; IVisualElementScheduledItem timer;

        public IdentifyView(VisualElement layer, List<EquipItem> items, ItemCtx ctx, Action<string> playSfx, Action persist, Action onDone, string title = "감정", Action<string, string> jackpot = null)
        {
            this.onDone = onDone; this.ctx = ctx;
            o = El.Div("overlay identify", layer, PickingMode.Position);
            El.Text("overlay-title", o, title);
            El.Text("hint", o, $"{items.Count}점 — 카드를 한 장씩 뒤집는다").style.marginBottom = 12;
            var row = new ScrollView(ScrollViewMode.Horizontal); row.AddToClassList("id-row"); o.Add(row);
            foreach (var it in items)
            {
                var c = El.Div("id-card", row);
                var back = El.Div("id-back", c); El.Text("id-q", back, "?"); El.Text("", back, it.Name);
                var front = El.Div("id-front", c); front.style.display = DisplayStyle.None;
                cards.Add((it, c, front));
            }
            btn = El.Btn("", o, "건너뛰기 ▶▶", null); btn.style.marginTop = 16;
            void Reveal(int k)
            {
                var (it, c, front) = cards[k];
                Gamble.Appraise(ctx.Profile, it);
                var q = Items.IdentifyQuality(it);
                front.Clear(); front.Add(ItemTooltip.Build(it, ctx)); front.style.display = DisplayStyle.Flex;
                c.Q(className: "id-back").style.display = DisplayStyle.None;
                c.AddToClassList("flipped"); c.AddToClassList("q-" + q);
            }
            void Flip()
            {
                if (i >= cards.Count) { Finish(); return; }
                var k = i++; Reveal(k);
                var q = Items.IdentifyQuality(cards[k].it);
                if (q == "great") { playSfx("jackpot"); jackpot?.Invoke("감정 대성공!", cards[k].it.Name); } else playSfx(q == "good" ? "dropRare" : "drop");
                timer = o.schedule.Execute(Flip).StartingIn(q == "great" ? 1500 : 750);
            }
            void Finish()
            {
                if (finished) return;
                finished = true; timer?.Pause();
                for (; i < cards.Count; i++) Reveal(i);
                persist();
                btn.text = "베이스캠프로 ▶";
                UiStack.Instance.Remove("identify");
                UiStack.Instance.Push(new UiEntry { Id = "identify", Close = Close });
            }
            btn.clicked += () => { if (finished) Close(); else Finish(); };
            UiStack.Instance.Push(new UiEntry { Id = "identify", Close = Finish });
            timer = o.schedule.Execute(Flip).StartingIn(600);
        }
        void Close() { UiStack.Instance.Remove("identify"); o.RemoveFromHierarchy(); onDone(); }
    }

    /// <summary>일괄 정리: 조건 선택 → 대상 미리보기 → 판매/분해</summary>
    public class BulkCleanupView
    {
        static readonly BulkFilter filter = new BulkFilter { MaxRarity = "magic", MaxQuality = "any", UnrelatedOnly = false, NoSocketsOnly = false };
        static string mode = "salvage";
        static readonly Dictionary<string, string> MAT_NAMES = new Dictionary<string, string> { ["scrap"] = "고철", ["parts"] = "정제 부품", ["essence"] = "고대 정수" };
        readonly VisualElement o, box; readonly Profile profile; readonly Action<string> sfx; readonly Action persist; readonly Action<string, double> toast; readonly Action onDone;

        public BulkCleanupView(VisualElement layer, Profile profile, Action<string> sfx, Action persist, Action<string, double> toast, Action onDone)
        {
            this.profile = profile; this.sfx = sfx; this.persist = persist; this.toast = toast; this.onDone = onDone;
            o = El.Div("overlay bulk-cleanup", layer, PickingMode.Position);
            box = El.Div("panel pause-box bulk-box", o, PickingMode.Position);
            UiStack.Instance.Push(new UiEntry { Id = "bulk", Close = Close });
            Render();
        }
        void Close() { UiStack.Instance.Remove("bulk"); o.RemoveFromHierarchy(); onDone?.Invoke(); }
        void Render()
        {
            box.Clear();
            El.Text("overlay-title", box, "일괄 정리");
            var opts = El.Div("settings", box);
            void Row(string label, params (string n, Func<bool> on, Action fn)[] ch)
            {
                var r = El.Div("set-row", opts); El.Text("set-label", r, label); var gg = El.Div("set-opts", r);
                foreach (var (n, on, fn) in ch) { var b = El.Btn("small" + (on() ? " on" : ""), gg, n, () => { fn(); sfx("ui"); Render(); }); }
            }
            Row("등급", ("일반만", () => filter.MaxRarity == "normal", () => filter.MaxRarity = "normal"), ("마법 이하", () => filter.MaxRarity == "magic", () => filter.MaxRarity = "magic"), ("레어 이하", () => filter.MaxRarity == "rare", () => filter.MaxRarity = "rare"));
            Row("품질", ("조잡만", () => filter.MaxQuality == "crude", () => filter.MaxQuality = "crude"), ("일반 이하", () => filter.MaxQuality == "normal", () => filter.MaxQuality = "normal"), ("전부", () => filter.MaxQuality == "any", () => filter.MaxQuality = "any"));
            Row("지금 빌드와 관련 없는 것만", ("예", () => filter.UnrelatedOnly, () => filter.UnrelatedOnly = true), ("아니오", () => !filter.UnrelatedOnly, () => filter.UnrelatedOnly = false));
            Row("각인 홈 없는 것만", ("예", () => filter.NoSocketsOnly, () => filter.NoSocketsOnly = true), ("아니오", () => !filter.NoSocketsOnly, () => filter.NoSocketsOnly = false));
            Row("처리 방식", ("분해", () => mode == "salvage", () => mode = "salvage"), ("판매", () => mode == "sell", () => mode = "sell"));
            var res = Salvage.BulkTargets(profile, filter);
            var targets = res.Targets;
            var exText = string.Join(", ", res.Excluded.Select(kv => $"{kv.Key} {JsFmt.Num(kv.Value)}"));
            El.Text("town-sec", box, $"대상 {targets.Count}개{(exText != "" ? $" <color=#9a917e><size=11>· 제외 {JsFmt.Num(res.Excluded.Sum(kv => kv.Value))}개 ({exText})</size></color>" : "")} <color=#9a917e><size=11>· 반입 장비·박물관 진열품은 대상이 아님</size></color>");
            var list = new ScrollView(ScrollViewMode.Vertical); list.AddToClassList("bulk-list"); box.Add(list);
            double gold = 0, runes = 0; var mats = new Dictionary<string, double[]> { ["scrap"] = new double[2], ["parts"] = new double[2], ["essence"] = new double[2] };
            foreach (var it in targets)
            {
                var r = El.Div("hx-item", list);
                var img = new Image { image = ItemIcons.Texture(it), scaleMode = ScaleMode.ScaleToFit }; img.style.width = 22; img.style.height = 22; r.Add(img);
                El.Text("", r, $"<color={LootModel.RarityCss(Items.ItemColorKey(it))}>{Items.ItemDisplayName(it)}</color>");
                gold += Hideout.SellPrice(it);
                var pv = Salvage.SalvagePreview(it);
                if (pv != null) { foreach (var m in Salvage.MATERIAL_IDS) { var x = pv.Mats.Get(m); if (x != null) { mats[m][0] += x[0]; mats[m][1] += x[1]; } } runes += pv.Runes; }
            }
            if (targets.Count == 0) El.Text("hint", list, "조건에 맞는 장비가 없다.");
            var matText = string.Join(" · ", Salvage.MATERIAL_IDS.Where(m => mats[m][1] != 0).Select(m => $"{MAT_NAMES[m]} {JsFmt.Num(mats[m][0])}~{JsFmt.Num(mats[m][1])}"));
            var sum = mode == "sell" ? $"판매 합계 <b><color=#e8d070>{JsFmt.Num(gold)} 골드</color></b>"
                : $"분해 결과 {(matText != "" ? matText : "없음")}{(runes > 0 ? $" · 석판 {JsFmt.Num(runes)}개 회수" : "")}";
            El.Text("desc", box, sum);
            var btns = El.Div("confirm-row", box);
            var go = El.Btn(mode == "sell" ? "go" : "danger", btns, $"{targets.Count}개 {(mode == "sell" ? "판매" : "분해")}", () =>
            {
                var r = Salvage.BulkApply(profile, targets, mode, GlobalRng.Instance);
                persist(); sfx(mode == "sell" ? "gold" : "runeword");
                var ms = Salvage.FormatMaterials(r.Mats);
                toast(mode == "sell" ? $"{JsFmt.Num(r.Count)}개 판매 +{JsFmt.Num(r.Gold)} 골드" : $"{JsFmt.Num(r.Count)}개 분해 — {(string.IsNullOrEmpty(ms) ? "재료 없음" : ms)}{(r.Runes.Count > 0 ? $" · 석판 {string.Join(", ", r.Runes.Select(x => GameData.GetRune(x).Name))}" : "")}", 3500);
                Close();
            });
            go.SetEnabled(targets.Count > 0);
            El.Btn("", btns, "닫기", Close);
        }
    }
}
