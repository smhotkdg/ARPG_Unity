// web scenes/ResultScene.ts: 탈출·사망 결과 (DocScreenView "result")
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;

namespace Game.Runtime.UI
{
    public class ResultPresenter
    {
        public const string ID = "result";
        readonly UiRoot root;
        public ResultPresenter(UiRoot root) { this.root = root; }
        public bool Open => root.IsShown(ID);

        public void Show(RunResultData data, Action<bool> onTown)
        {
            var v = root.Show<DocScreenView>(ID); if (!v) return;
            var title = data.Outcome == "extract" ? (data.Via == "sealed" ? "탈출 성공 — 무너진 갱" : "탈출 성공") : "사망";
            v.SetTitle(title, data.Outcome == "death" ? "Death" : "Extract");
            // u0.19.2 카툰 도장: 사망 > 신기록 > 탈출 (그림이 없으면 숨김)
            v.SetStamp(ArtLib.IsCartoon ? ArtLib.CartoonSprite(data.Outcome == "death" ? "ui_stamp_death" : data.Records.Count > 0 ? "ui_stamp_record" : "ui_stamp_cleared") : null);
            var d = new Doc();
            var t = (long)JsMath.Round(data.TimeMs / 1000);
            if (data.Outcome == "extract") d.Kv("가져온 것 총 가치", $"<b><color=#e8d070><size=18>{JsFmt.Num(data.TotalValue)} 골드</size></color></b>");
            d.Kv("도달한 층", $"지하 {JsFmt.Num(data.Depth)}층");
            d.Kv("처치 수 · 레벨", $"{JsFmt.Num(data.Kills)} · Lv {JsFmt.Num(data.Level)}");
            d.Kv("플레이 시간", $"{t / 60}분 {(t % 60).ToString("00")}초");
            if (data.Records.Count > 0) d.Kv("신기록", string.Join(" ", data.Records.Select(r => $"<color=#ffd870>★ {r}</color>")));
            if (data.Quests.Count > 0) d.Kv("의뢰 완료", string.Join(" ", data.Quests.Select(q => $"<color=#9fe39f>✔ {Hideout.DescribeQuest(q)}</color>")));
            if (data.CodexNew > 0) d.Kv("도감 갱신", $"<color=#ffd870>+{JsFmt.Num(data.CodexNew)}종</color>");
            if (data.CrystalsKept != 0 || data.CrystalsLost != 0) d.Kv("심연 파편", data.CrystalsKept != 0 ? $"<color=#c8a0ff>+{JsFmt.Num(data.CrystalsKept)}</color>" : $"<color=#ff8080>-{JsFmt.Num(data.CrystalsLost)} (잃음)</color>");
            d.Kv("완성 고대 주문", data.Runewords.Count > 0 ? string.Join(" ", data.Runewords.Select(id => $"<color=#d4af37>{GameData.GetRuneword(id).Name}</color>")) : "<color=#9a917e>없음</color>");
            Blk List(string ttl, List<Item> items, double gold, string state)
            {
                var c = new List<Blk>();
                var total = items.Sum(Items.ItemValue) + gold;
                c.Add(Blk.T($"{ttl} <color=#9a917e><size=11>추정 {JsFmt.Num(total)} 골드</size></color>", "Section"));
                if (gold != 0) c.Add(Blk.T($"<color=#e8d070>{JsFmt.Num(gold)} 골드</color>", "Item"));
                foreach (var it in items) c.Add(Blk.T($"<color={LootModel.RarityCss(Items.ItemColorKey(it))}>{Items.ItemDisplayName(it)}</color>", "Item"));
                if (items.Count == 0 && gold == 0) c.Add(Blk.T("없음", "Hint"));
                return Blk.Card(state, c.ToArray());
            }
            d.Columns(List("가져온 것", data.Brought, data.GoldKept, "Kept"), List("잃은 것", data.Lost, data.GoldLost, "Lost"));
            if (data.AutoSold.Count > 0) d.T("창고가 가득 차 자동 판매: " + string.Join(", ", data.AutoSold.Select(a => $"{Items.ItemDisplayName(a.Item)}({JsFmt.Num(a.Value)})")), "Hint");
            if (data.Overflow > 0) d.T($"창고가 가득 차 <b>{JsFmt.Num(data.Overflow)}개</b>가 임시 보관함으로 갔다 — 다음 출발 전에 정리해야 한다", "Warn");
            if (data.JunkCart) d.T("🛒 <b>고물상 수레가 왔다</b> — 보급관에서 특정 장비를 웃돈 주고 산다", "Note");
            v.SetBody(d, true);
            var btns = new List<BtnData> { new BtnData(data.UnidUids.Count > 0 ? $"감정하기 ({data.UnidUids.Count}) ▶" : "베이스캠프로", () => { Close(); onTown(false); }, null, "go") };
            if (data.Outcome == "extract") btns.Add(new BtnData("일괄 정리 ▶", () => { Close(); onTown(true); }) { Tip = "베이스캠프로 가서 바로 일괄 정리 창을 연다" });
            v.SetFooter(btns);
        }
        public void Close() => root.Hide(ID);
    }
}
