// u0.19.2 바닥 라벨 가독성 (플레이 점검: 몬스터가 많을 때 아이템 라벨이 몬스터와 겹쳐 읽히지 않았다).
// - 줌을 바꿔도 라벨은 화면에서 같은 크기 (labels.json view.baseZoom 기준 배율)
// - 전투 중(가까이 살아 있는 적)에는 글자 라벨을 모두 숨기고 레어 이상만 빛기둥으로 (2차 점검: 싸울 때 라벨이 거슬렸다).
//   적이 사라지고 combatCalm초 뒤 라벨이 돌아온다. Alt(모두 보기)·커서 대기는 그대로
// - 골드는 커서를 대야 보인다 (자동 줍기)
// - 카툰 라벨: 등급을 점 대신 글자색·바탕으로 (일반 = 잉크, 매직 = 파랑, 레어 = 금색 굵게, 유니크·유물·석판 = 뒤집힌 진한 꼬리표)
using System;
using Game.Core;
using Game.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Runtime
{
    public partial class EntityViews
    {
        static JToken LabelView => Db.Raw("labels")?["view"];
        static double LV(string k, double d) => (double?)LabelView?[k] ?? d;
        static bool GoldOnHover => (bool?)LabelView?["goldOnHover"] ?? true;

        float labelK = 1; bool lastCombat, lastModal; float calmT;
        Vector3 collapsedBase; Vector3 lootLabelBase;

        /// <summary>화면에서 같은 크기가 되게 하는 라벨 배율: 지금 카메라 세로 / 기준 줌의 세로</summary>
        static float LabelScreenK()
        {
            var cam = Camera.main; if (cam == null || !cam.orthographic) return 1;
            var refOrtho = 540f / 2 / Coords.PPU / (float)LV("baseZoom", 0.955) * CameraRig.WideFit(cam.aspect);
            var k = cam.orthographicSize / refOrtho;
            return Mathf.Clamp(Mathf.Round(k * 20) / 20, (float)LV("minK", 0.8), (float)LV("maxK", 1.6));
        }

        /// <summary>플레이어 가까이(combatRadius 타일)에 살아 있는 적이 있는가</summary>
        bool InCombat()
        {
            var p = s.World.Player; var r = LV("combatRadius", 5);
            foreach (var m in s.World.Monsters)
            {
                if (m.Dead || m.Breakable != null) continue;
                double dx = m.X - p.X, dy = m.Y - p.Y;
                if (dx * dx + dy * dy <= r * r) return true;
            }
            return false;
        }

        /// <summary>전투 중에는 레어가 없는 접힌 더미 라벨을 뺀다 ("더미 N개"가 몬스터 무리 위에 쌓였다). 커서를 대면 더미가 펼쳐진다 (UpdateReveal은 아이템 거리로 찾음)</summary>
        void DropPlainPiles(LayoutResult res)
        {
            if (lastModal) { res.Labels.Clear(); res.Collapsed.Clear(); return; }
            if (!lastCombat || lastShowAll) return;
            if (CombatHidesAll) { res.Collapsed.Clear(); return; }
            if ((bool?)LabelView?["combatPlainPiles"] ?? false) return;
            res.Collapsed.RemoveAll(c => (c.Notable ?? 0) <= 0);
        }

        /// <summary>매 프레임: 배율·전투 상태가 바뀌면 다시 배치</summary>
        /// <summary>전투 중 라벨: "none" = 글자를 모두 숨기고 빛기둥만 (기본), "rare" = 레어 이상 글자는 보임 (이전 동작)</summary>
        /// <summary>u0.20.0 지금 화면이 전투 상태인가 (라벨 숨김과 같은 판정 — 클릭 우선순위가 이것을 쓴다)</summary>
        public bool CombatView => lastCombat && !lastModal;
        /// <summary>u0.20.0 전투 중 클릭 값 (labels.json view.combatClick)</summary>
        public static double CombatClick(string k, double d) => (double?)LabelView?["combatClick"]?[k] ?? d;
        static bool CombatHidesAll => ((string)LabelView?["combatLabels"] ?? "none") == "none";

        void LabelState(float dt)
        {
            var k = LabelScreenK();
            if (Mathf.Abs(k - labelK) > 0.001f)
            {
                labelK = k;
                foreach (var lv in Loot.Values) ScaleLabel(lv);
                foreach (var ct in collapsedTexts.Values) if (ct.t) ct.t.transform.localScale = collapsedBase * labelK;
                labelsDirty = true;
            }
            // 적이 잠깐 범위를 벗어날 때 라벨이 깜박이지 않게: 전투가 끝나고 combatCalm초 지나야 라벨이 돌아온다
            var raw = InCombat(); calmT = raw ? 0 : calmT + dt;
            var combat = raw || (lastCombat && calmT < LV("combatCalm", 1.2));
            if (combat != lastCombat) { lastCombat = combat; labelsDirty = true; }
            var modal = s.Modal || s.Paused;   // u0.19.2 레벨업·일시정지 같은 모달이 떠 있으면 바닥 라벨을 숨긴다 (제목·카드 사이로 비쳤다)
            if (modal != lastModal) { lastModal = modal; labelsDirty = true; }
        }

        void ScaleLabel(LootView lv)
        {
            if (lv.Label == null) return;
            // 라벨 부품은 풀에서 다시 쓰여 이미 배율이 붙어 있을 수 있다 — 처음 본 (새) 라벨의 크기를 모두의 기준으로
            if (lootLabelBase == Vector3.zero) lootLabelBase = lv.Label.transform.localScale;
            lv.LabelBase = lootLabelBase;
            lv.Label.transform.localScale = lv.LabelBase * labelK;
        }

        /// <summary>늘 보이는 라벨인가 (커서를 대면 더미 전체가 보이는 것은 그대로)</summary>
        bool LabelNotable(GroundItem gi, double rank)
        {
            // u0.21.0 평소에는 마법·홈 달린 흰 장비·해독 노트까지 늘 보인다 (전에는 레어 이상만, 나머지는 커서를 대야 보였다). 홈 없는 흰 장비·골드는 커서를 대면
            if (!gi.Notable && !(gi.Drop.Type != "gold" && rank >= LV("shownRank", 2))) return false;
            if (gi.Drop.Type == "gold" && GoldOnHover) return false;
            if (lastCombat && (CombatHidesAll || rank < LV("combatMinRank", 6))) return false;
            return true;
        }

        /// <summary>빛기둥: 전투 중에는 라벨 대신 레어 이상(combatMinRank), u0.21.0부터 평소에도 석판·유니크 이상(beams.minRank)은 라벨과 함께.
        /// 높이는 등급별(beams.px), 대박(유물·고대 주문·상급 석판·고대의)은 굵고 번진 기둥</summary>
        void Beacons(Gfx g, LayoutResult res)
        {
            if (lastModal) return;
            var bm = LabelView?["beams"];
            var combat = lastCombat && !lastShowAll;
            var min = combat ? LV("combatMinRank", 6) : (double?)bm?["minRank"] ?? 7;
            foreach (var lv in Loot.Values)
            {
                var gi = lv.G; if (!gi.Landed || lv.Label == null) continue;
                if (combat && lv.Label.gameObject.activeSelf) continue;
                if (s.Loot.Candidate(gi).Rank < min) continue;
                var great = LootModel.Great(gi);
                var key = gi.Drop.Type == "rune" ? "rune" : gi.ColorKey ?? "rare";
                var hPx = ((double?)bm?["px"]?[great ? "great" : key] ?? LV("beaconPx", 34)) * labelK;
                var c = InkStyle.UiDark ? InkStyle.UiRarity(key) : Coords.Css(gi.Css ?? "#ffe14a");
                var col = ((uint)(c.r * 255) << 16) | ((uint)(c.g * 255) << 8) | (uint)(c.b * 255);
                var p = Iso.TileToScreen(gi.X, gi.Y); double x = p.X, y0 = p.Y - 6, y1 = y0 - hPx;
                // 바닥 빛 웅덩이: 라벨 묶음이 기둥을 가려도 어느 것이 좋은 물건인지 바닥에서 보인다
                double gr = (great ? 22 : 14) * labelK, gi2 = (great ? 12 : 8) * labelK;
                g.FillEllipse(x, p.Y, gr * 2, gr, col, great ? 0.45 : 0.32, 28);
                g.FillEllipse(x, p.Y, gi2 * 2, gi2, col, great ? 0.6 : 0.45, 20);
                if (great) { g.Line(x, y0, x, y1 - 10 * labelK, 14 * labelK, col, 0.18); g.Line(x, y0, x, y1, 8 * labelK, col, 0.3); }
                g.Line(x, y0, x, y1, (great ? 7.5 : 5.5) * labelK, 0x0E0C0A, 0.6);
                g.Line(x, y0, x, y1, (great ? 5 : 3.6) * labelK, col, 1);
                g.FillCircle(x, y1, (great ? 5 : 3.6) * labelK, 0x0E0C0A, 0.8);
                g.FillCircle(x, y1, (great ? 3.6 : 2.4) * labelK, col, 1);
            }
        }

        (double w, double h) LabelSizeK(TMPro.TextMeshPro t)
        {
            // 다크 꼬리표 그림은 양 끝 장식이 있어 글자에 붙었다 → 여백 padX·padY (labels.json view.tag, 웹 px)
            var b = WorldText.SizePx(t); var tag = LabelView?["tag"];
            double px = InkStyle.UiDark ? (double?)tag?["darkPadX"] ?? 22 : 10, py = InkStyle.UiDark ? (double?)tag?["darkPadY"] ?? 6 : 4;
            return (b.x + px * labelK, b.y + py * labelK);
        }
        Rect4 CollapsedSize() => new Rect4(0, 0, LV("collapsedW", 150) * labelK, LV("collapsedH", 20) * labelK);

        /// <summary>u0.19.2 카툰 라벨 = 종이 꼬리표. 등급은 글자색·바탕으로 (점 하나로는 읽히지 않았다)</summary>
        void PaperLabel(LootView lv)
        {
            if (InkStyle.UiDark) { DarkLabel(lv); return; }
            var g = lv.G; var text = g.Text; var fg = InkStyle.Ink; var bgc = 0xFFFFFFu; var bold = false; var tag = "normal";
            var key = g.ColorKey ?? "common";
            if (g.Drop.Type == "gold") text = $"<color=#{Hex(InkStyle.Coin)}>●</color> {JsFmt.Num(g.Drop.Amount ?? 0)}";
            else if (g.Drop.Type == "crystal") { fg = 0x7A4FB0; bold = true; }
            else if (g.Drop.Type == "rune") { bgc = InkStyle.Ink; fg = InkStyle.Paper; bold = true; tag = "tablet"; }
            else if (key == "unique") { bgc = InkStyle.RarityColor(key); fg = InkStyle.Paper; bold = true; tag = "unique"; }
            else if (key == "runeword" || key == "set" || key == "relic") { bgc = InkStyle.RarityColor(key); fg = InkStyle.Paper; bold = true; }
            else if (key == "rare") { fg = InkStyle.RarityColor("rare"); bold = true; tag = "rare"; }
            else if (key == "magic") { fg = InkStyle.RarityColor("magic"); tag = "magic"; }
            else fg = 0x4A4640;
            WorldText.Set(lv.Label, bold ? $"<b>{text}</b>" : text, InkStyle.C(fg), null);
            WorldText.ShadowOff(lv.Label);
            var bg = lv.LabelBg; var art = TagSprite(tag);
            bg.sprite = art ?? ArtLib.PaperTag(); bg.drawMode = SpriteDrawMode.Sliced;
            // 그림 꼬리표: 유니크·석판은 그림에 색이 있어 흰색, 고대 주문·세트·유물은 기본 꼬리표를 등급 색으로 물들인다
            bg.color = art != null && (tag == "unique" || tag == "tablet" || bgc == 0xFFFFFFu) ? Color.white : InkStyle.C(bgc);
            lv.PaperTag = true;
        }

        /// <summary>u0.19.2 다크 UI 라벨: 어두운 꼬리표 + 등급 색 글자(웹 원래 색) + 레어 이상은 등급 색 테. 밝은 종이 바닥 위에서 가장 눈에 띈다</summary>
        void DarkLabel(LootView lv)
        {
            var g = lv.G; var text = g.Text; var key = g.ColorKey ?? "common"; var bold = false;
            Color fg = InkStyle.C(InkStyle.DarkText), edge = InkStyle.C(InkStyle.DarkEdge);
            if (g.Drop.Type == "gold") { text = $"<color=#{Hex(InkStyle.Coin)}>●</color> {JsFmt.Num(g.Drop.Amount ?? 0)}"; }
            else if (g.Drop.Type == "crystal") { fg = Coords.Col(0xb080ff); bold = true; }
            else if (g.Drop.Type == "rune") { fg = InkStyle.UiRarity("rune"); edge = fg; bold = true; }
            else if (key == "unique" || key == "runeword" || key == "set" || key == "relic") { fg = InkStyle.UiRarity(key); edge = fg; bold = true; }
            else if (key == "rare") { fg = InkStyle.UiRarity("rare"); edge = InkStyle.C(InkStyle.DarkEdgeHi); bold = true; }
            else if (key == "magic") fg = InkStyle.UiRarity("magic");
            WorldText.Set(lv.Label, bold ? $"<b>{text}</b>" : text, fg, null);
            WorldText.ShadowOff(lv.Label);
            var bg = lv.LabelBg; var art = TagSprite(key == "unique" ? "unique" : key == "rare" ? "rare" : key == "magic" ? "magic" : g.Drop.Type == "rune" ? "tablet" : "normal");
            bg.sprite = art ?? ArtLib.DarkTag(); bg.drawMode = SpriteDrawMode.Sliced;
            bg.color = art != null ? Color.white : edge;
            lv.PaperTag = true;
        }

        /// <summary>접힌 더미 라벨 글자 (카툰 = 종이 꼬리표 위 잉크, 희귀 수만 금색)</summary>
        static string PileText(PlacedLabel c, bool cartoon)
        {
            var n = JsFmt.Num(c.Count ?? 0); var rare = c.Notable ?? 0;
            if (!cartoon) return $"유물 더미 · {n}개{(rare > 0 ? $" (희귀 {JsFmt.Num(rare)})" : "")} ▾";
            var rc = InkStyle.UiDark ? ColorUtility.ToHtmlStringRGB(InkStyle.UiRarity("rare")) : Hex(InkStyle.RarityColor("rare"));
            return $"더미 {n}개{(rare > 0 ? $" · <color=#{rc}><b>희귀 {JsFmt.Num(rare)}</b></color>" : "")} ▾";
        }
        static void PilePaper(SpriteRenderer bg)
        {
            var art = TagSprite(InkStyle.UiDark ? "pile" : "normal");
            bg.sprite = art ?? (InkStyle.UiDark ? ArtLib.DarkTag() : ArtLib.PaperTag()); bg.drawMode = SpriteDrawMode.Sliced;
            bg.color = art == null && InkStyle.UiDark ? InkStyle.C(InkStyle.DarkEdgeHi) : Color.white;
        }

        /// <summary>u0.19.2 바닥 골드(양에 따라 소·중·대)·회복 구슬(병) 그림 ui_pickup_*. 폭 = 코드 그림 폭 × labels.json view.pickup 배율. 없으면 null</summary>
        static Sprite PickupSprite(GroundItem g, Sprite code)
        {
            var pv = LabelView?["pickup"]; if (pv == null || code == null) return null;
            string key; double mul;
            if (g.Drop.Type == "globe") { key = "ui_pickup_health"; mul = (double?)pv["globe"] ?? 1; }
            else
            {
                var a = g.Drop.Amount ?? 0; var t = pv["goldSteps"] as JArray;
                double s1 = t != null && t.Count > 1 ? (double)t[0] : 30, s2 = t != null && t.Count > 1 ? (double)t[1] : 150;
                key = a < s1 ? "ui_pickup_gold_s" : a < s2 ? "ui_pickup_gold_m" : "ui_pickup_gold_l"; mul = (double?)pv["gold"] ?? 1;
            }
            var probe = ArtLib.CartoonSpritePpu(key, 100); if (probe == null) return null;
            var w = code.bounds.size.x * mul; if (w <= 0) return null;
            return ArtLib.CartoonSpritePpu(key, Math.Round(probe.rect.width / w, 1));
        }

        /// <summary>u0.19.2 그림 꼬리표 Art/Cartoon/ui/ui_label_&lt;종류&gt;.png (9칸, labels.json view.tag). 없으면 null → 코드 꼬리표</summary>
        static Sprite TagSprite(string kind)
        {
            var t = LabelView?["tag"]; if (t == null) return null;
            var b = t["border"] as JArray; var border = b != null && b.Count == 4 ? new Vector4((float)b[0], (float)b[1], (float)b[2], (float)b[3]) : new Vector4(22, 16, 22, 16);
            var px = (float)((double?)t["borderWebPx"] ?? 5);   // 왼쪽 테가 화면에서 웹 몇 px인가
            return ArtLib.CartoonSliced(ArtLib.UiKey("ui_label_" + kind), border, border.x * Coords.PPU / px, 0, 0.5f);
        }
    }
}
