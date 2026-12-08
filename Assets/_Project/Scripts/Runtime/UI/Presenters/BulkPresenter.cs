// web ui/BulkCleanup.ts: 일괄 정리 — 조건 선택 → 대상 미리보기 → 판매/분해 (DocScreenView "bulk")
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;

namespace Game.Runtime.UI
{
    public class BulkPresenter
    {
        public const string ID = "bulk";
        static readonly BulkFilter filter = new BulkFilter { MaxRarity = "magic", MaxQuality = "any", UnrelatedOnly = false, NoSocketsOnly = false };
        static string mode = "salvage";
        static readonly Dictionary<string, string> MAT_NAMES = new Dictionary<string, string> { ["scrap"] = "고철", ["parts"] = "정제 부품", ["essence"] = "고대 정수" };
        readonly UiRoot root; DocScreenView v;
        Profile profile; Action<string> sfx; Action persist; Action<string, double> toast; Action onDone;
        public BulkPresenter(UiRoot root) { this.root = root; }
        public bool Open => root.IsShown(ID);

        public void Show(Profile p, Action<string> playSfx, Action save, Action<string, double> toastFn, Action done)
        {
            v = root.Show<DocScreenView>(ID); if (!v) return;
            profile = p; sfx = playSfx; persist = save; toast = toastFn; onDone = done;
            v.CloseClicked -= Close; v.CloseClicked += Close;
            UiStack.Instance.Remove(ID);
            UiStack.Instance.Push(new UiEntry { Id = ID, Close = Close });
            Render(true);
        }
        void Close() { if (!Open) return; UiStack.Instance.Remove(ID); root.Hide(ID); onDone?.Invoke(); }

        void Render(bool top = false)
        {
            v.SetTitle("일괄 정리");
            var d = new Doc();
            void Row(string label, params (string n, Func<bool> on, Action fn)[] ch)
                => d.Opts(label, ch.Select(c => new BtnData(c.n, () => { c.fn(); sfx("ui"); Render(); }) { On = c.on() }).ToList());
            Row("등급", ("일반만", () => filter.MaxRarity == "normal", () => filter.MaxRarity = "normal"), ("마법 이하", () => filter.MaxRarity == "magic", () => filter.MaxRarity = "magic"), ("레어 이하", () => filter.MaxRarity == "rare", () => filter.MaxRarity = "rare"));
            Row("품질", ("조잡만", () => filter.MaxQuality == "crude", () => filter.MaxQuality = "crude"), ("일반 이하", () => filter.MaxQuality == "normal", () => filter.MaxQuality = "normal"), ("전부", () => filter.MaxQuality == "any", () => filter.MaxQuality = "any"));
            Row("지금 빌드와 관련 없는 것만", ("예", () => filter.UnrelatedOnly, () => filter.UnrelatedOnly = true), ("아니오", () => !filter.UnrelatedOnly, () => filter.UnrelatedOnly = false));
            Row("각인 홈 없는 것만", ("예", () => filter.NoSocketsOnly, () => filter.NoSocketsOnly = true), ("아니오", () => !filter.NoSocketsOnly, () => filter.NoSocketsOnly = false));
            Row("처리 방식", ("분해", () => mode == "salvage", () => mode = "salvage"), ("판매", () => mode == "sell", () => mode = "sell"));
            var res = Salvage.BulkTargets(profile, filter);
            var targets = res.Targets;
            var exText = string.Join(", ", res.Excluded.Select(kv => $"{kv.Key} {JsFmt.Num(kv.Value)}"));
            d.T($"대상 {targets.Count}개{(exText != "" ? $" <color=#9a917e><size=11>· 제외 {JsFmt.Num(res.Excluded.Sum(kv => kv.Value))}개 ({exText})</size></color>" : "")} <color=#9a917e><size=11>· 반입 장비·박물관 진열품은 대상이 아님</size></color>", "Section");
            double gold = 0, runes = 0; var mats = new Dictionary<string, double[]> { ["scrap"] = new double[2], ["parts"] = new double[2], ["essence"] = new double[2] };
            var chips = new List<ChipData>();
            foreach (var it in targets)
            {
                chips.Add(new ChipData { Icon = ItemArt.Texture(it), Text = $"<color={LootModel.RarityCss(Items.ItemColorKey(it))}>{Items.ItemDisplayName(it)}</color>" });
                gold += Hideout.SellPrice(it);
                var pv = Salvage.SalvagePreview(it);
                if (pv != null) { foreach (var m in Salvage.MATERIAL_IDS) { var x = pv.Mats.Get(m); if (x != null) { mats[m][0] += x[0]; mats[m][1] += x[1]; } } runes += pv.Runes; }
            }
            foreach (var c in chips) d.Row(new List<ChipData> { c });
            if (targets.Count == 0) d.T("조건에 맞는 장비가 없다.", "Hint");
            var matText = string.Join(" · ", Salvage.MATERIAL_IDS.Where(m => mats[m][1] != 0).Select(m => $"{MAT_NAMES[m]} {JsFmt.Num(mats[m][0])}~{JsFmt.Num(mats[m][1])}"));
            d.T(mode == "sell" ? $"판매 합계 <b><color=#e8d070>{JsFmt.Num(gold)} 골드</color></b>"
                : $"분해 결과 {(matText != "" ? matText : "없음")}{(runes > 0 ? $" · 석판 {JsFmt.Num(runes)}개 회수" : "")}", "Desc");
            v.SetBody(d, top);
            v.SetFooter(new List<BtnData>
            {
                new BtnData($"{targets.Count}개 {(mode == "sell" ? "판매" : "분해")}", () =>
                {
                    var r = Salvage.BulkApply(profile, targets, mode, GlobalRng.Instance);
                    persist(); sfx(mode == "sell" ? "gold" : "runeword");
                    var ms = Salvage.FormatMaterials(r.Mats);
                    toast(mode == "sell" ? $"{JsFmt.Num(r.Count)}개 판매 +{JsFmt.Num(r.Gold)} 골드" : $"{JsFmt.Num(r.Count)}개 분해 — {(string.IsNullOrEmpty(ms) ? "재료 없음" : ms)}{(r.Runes.Count > 0 ? $" · 석판 {string.Join(", ", r.Runes.Select(x => GameData.GetRune(x).Name))}" : "")}", 3500);
                    Close();
                }, targets.Count > 0 ? null : "대상이 없다", mode == "sell" ? "go" : "danger"),
                new BtnData("닫기", Close),
            });
        }
    }
}
