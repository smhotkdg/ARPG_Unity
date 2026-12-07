// web ui/Overlays.ts (레벨업 3지선다 · 포탈/출구 확인창) + scenes/ResultScene.ts (결과 화면) + 일시정지 메뉴.
// 0.9초 잠금(연타 오작동 방지) 규칙은 웹과 같다: 잠금 중 입력 무시, 잠금 뒤 새로 누른 것만 인정, 숫자키 반복 무시.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    /// <summary>0.9초 잠금</summary>
    public class ChoiceGuard
    {
        public const float ARM_MS = 900;
        readonly VisualElement o; readonly VisualElement bar; readonly float start;
        public bool Armed { get; private set; }
        VisualElement downOn;
        public ChoiceGuard(VisualElement overlay)
        {
            o = overlay; start = Time.unscaledTime;
            o.AddToClassList("arming");
            bar = El.Div("arm-bar", o); bar.style.width = 0;
            o.RegisterCallback<PointerDownEvent>(e => downOn = Armed ? e.target as VisualElement : null, TrickleDown.TrickleDown);
        }
        public void Tick()
        {
            if (Armed) return;
            var k = (Time.unscaledTime - start) * 1000 / ARM_MS;
            bar.style.width = Length.Percent(Mathf.Clamp01(k) * 100);
            if (k >= 1) { Armed = true; o.RemoveFromClassList("arming"); bar.RemoveFromHierarchy(); }
        }
        public void Bind(VisualElement card, Action fn)
        {
            card.pickingMode = PickingMode.Position;
            card.RegisterCallback<ClickEvent>(_ =>
            {
                if (!Armed || downOn == null || !(card == downOn || card.Contains(downOn))) return;
                fn();
            });
        }
    }

    public class OverlayViews
    {
        static readonly Dictionary<string, string> TAG_NAMES = new Dictionary<string, string> { ["melee"] = "근접", ["ranged"] = "원거리(활)", ["common"] = "공용" };
        static readonly Dictionary<string, string> CAT_NAMES = new Dictionary<string, string> { ["mainCard"] = "주력 강화", ["ownedCard"] = "스킬 강화", ["newSkill"] = "새 스킬", ["passive"] = "패시브" };
        readonly UiRoot ui; readonly GameRunner g;
        VisualElement levelUp, gate, result, pause;
        ChoiceGuard lvGuard, gateGuard;
        List<Choice> lvChoices; bool lvReplacing;
        Action<int> lvPickIndex;

        public OverlayViews(UiRoot ui, GameRunner g) { this.ui = ui; this.g = g; }
        public bool AnyOpen => levelUp != null || gate != null || result != null || pause != null;
        public bool LevelUpOpen => levelUp != null;
        public bool PauseOpen => pause != null;

        VisualElement Overlay(string cls)
        {
            var o = El.Div("overlay " + cls, ui.OverlayLayer, PickingMode.Position);
            return o;
        }
        static string FamilyTag(string f) => f != null && f != "physical" ? $" · <color={Skills.FAMILY_COLORS.Get(f)}>{Skills.FAMILY_NAMES.Get(f)}</color>" : "";
        static VisualElement Icon(VisualElement parent, string skillId)
        {
            var icon = El.Text("icon", parent, HudView.SkillGlyph(skillId));
            icon.style.backgroundColor = El.SkillBg(HudView.SkillColor(skillId));
            return icon;
        }

        // ---------------- 레벨업 ----------------
        public void ShowLevelUp(double level, List<Choice> first, Action<Choice, int?> onPick)
        {
            CloseLevelUp();
            var s = g.Session; var run = s.Run;
            var synergy = new HashSet<string>(run.Equipment.Values.Where(it => it != null).SelectMany(it => ItemSkills.ItemSkillLinks(it).Where(l => l.Kind != "main").Select(l => l.Skill)));
            var o = levelUp = Overlay("levelup");
            El.Text("overlay-title", o, $"레벨 {JsFmt.Num(level)}");
            var sub = El.Text("hint", o, "하나를 선택하세요"); sub.style.marginBottom = 14;
            var row = El.Div("choice-row", o);
            var foot = El.Div("lv-foot", o);
            lvGuard = new ChoiceGuard(o);
            var refreshes = run.RefreshesLeft;
            lvChoices = first;
            void Done(Choice c, int? slot) { CloseLevelUp(); onPick(c, slot); }
            void Pick(Choice c) { if (c.Type == "newSkill" && c.Replace) RenderReplace(c); else Done(c, null); }
            void RenderChoices()
            {
                row.Clear(); foot.Clear(); lvReplacing = false;
                sub.text = "하나를 선택하세요";
                for (int i = 0; i < lvChoices.Count; i++)
                {
                    var c = lvChoices[i];
                    var inf = Progression.ChoiceInfo(c); var def = GameData.GetSkill(inf.SkillId); var card = inf.Card;
                    var e = El.Div($"choice cat-{c.Type} {(card?.Kind == "variant" ? "variant" : "")}", row, PickingMode.Position);
                    Icon(e, inf.SkillId);
                    El.Text("cat", e, (CAT_NAMES.TryGetValue(c.Type, out var cn) ? cn : c.Type) + (c.Type == "newSkill" && c.Replace ? " · 슬롯 교체" : ""));
                    if (synergy.Contains(inf.SkillId)) El.Text("synergy-badge", e, "⚙ 장비 시너지");
                    El.Text("title", e, def.Name);
                    if (card != null)
                    {
                        El.Text("card-name", e, card.Kind == "variant" ? $"◆ {card.Name} <color=#9a917e><size=11>(변형 · 택1)</size></color>" : $"{card.Name} <color=#9a917e><size=11>{JsFmt.Num(run.Cards.Get(card.Id, 0) + 1)}/{JsFmt.Num(card.Max ?? 3)}</size></color>");
                        El.Text("desc", e, card.Text);
                    }
                    else
                    {
                        El.Text("tag", e, $"{(def.Kind == "passive" ? "패시브" : "액티브")} · {(TAG_NAMES.TryGetValue(def.Tag ?? "common", out var tn) ? tn : def.Tag)}{FamilyTag(def.Family)}");
                        El.Text("desc", e, Skills.DescribeSkill(inf.SkillId, run.Cards));
                        if (def.Kind == "active") El.Text("hint", e, $"기력 {JsFmt.Num(def.Mana ?? 0)} · 재사용 {JsFmt.Num(def.Cooldown ?? 0)}s");
                    }
                    El.Text("hint", e, $"[{i + 1}]");
                    var cc = c; lvGuard.Bind(e, () => Pick(cc));
                }
                var rb = El.Btn("small refresh", foot, $"↻ 새로고침 (남은 {JsFmt.Num(refreshes)})", null);
                rb.SetEnabled(refreshes > 0);
                lvGuard.Bind(rb, () =>
                {
                    if (refreshes <= 0) return;
                    var next = s.RerollChoices(); if (next == null) return;
                    refreshes--; lvChoices = next;
                    lvGuard.Tick(); var bar = o.Q(className: "arm-bar"); bar?.RemoveFromHierarchy();
                    lvGuard = new ChoiceGuard(o); RenderChoices();
                });
            }
            void RenderReplace(Choice c)
            {
                row.Clear(); foot.Clear(); lvReplacing = true;
                sub.text = $"<b>{GameData.GetSkill(c.SkillId).Name}</b>을(를) 넣을 슬롯을 고르세요 — <color=#ff8080>교체된 스킬과 그 강화 카드는 사라집니다</color>";
                for (int i = 0; i < run.Slots.Count; i++)
                {
                    var id = run.Slots[i]; if (id == null) continue;
                    var def = GameData.GetSkill(id);
                    var b = El.Div("choice small slot-pick", row, PickingMode.Position);
                    Icon(b, id);
                    El.Text("title", b, def.Name);
                    El.Text("tag", b, $"슬롯 {i + 1} · 카드 {JsFmt.Num(Skills.CardCount(id, run.Cards))}장");
                    var si = i; lvGuard.Bind(b, () => Done(c, si));
                }
                var back = El.Btn("small", foot, "← 다른 카드 고르기", null);
                lvGuard.Bind(back, RenderChoices);
            }
            lvPickIndex = i => { if (lvGuard.Armed && !lvReplacing && i < lvChoices.Count) Pick(lvChoices[i]); };
            RenderChoices();
        }
        public void CloseLevelUp() { levelUp?.RemoveFromHierarchy(); levelUp = null; lvGuard = null; lvPickIndex = null; }

        // ---------------- 포탈·출구 확인창 ----------------
        public void ShowGate(GateInfo info, Action onGo, Action onStay, Action<bool> onOnlyRare)
        {
            CloseGate(false);
            var mode = info.Mode;
            var o = gate = Overlay($"return-stone gate gate-{mode}");
            var title = mode == "extract" ? "탈출 밧줄 — 지상으로" : mode == "deeper" ? $"심연의 균열 — 지하 {JsFmt.Num(info.NextDepth)}층" : info.ZoneBoss ? "보스방 — 저주받은 대제사장" : $"▼ 지하 {JsFmt.Num(info.Depth)}층 다음 구역";
            El.Text("overlay-title", o, title);
            var subT = mode == "extract" ? $"지하 {JsFmt.Num(info.Depth)}층의 저주받은 대제사장이 쓰러졌다. 지금 올라가면 가진 것을 전부 가져간다."
                : mode == "deeper" ? "더 내려가면 보상이 커지지만, 죽으면 반입 장비까지 잃는다."
                : $"{info.ZoneNextName ?? "다음 구역"}(으)로 내려간다 — <b>이 구역으로는 돌아올 수 없다</b>";
            El.Text("hint", o, subT).style.marginBottom = 14;
            var row = El.Div("choice-row", o);
            gateGuard = new ChoiceGuard(o);
            bool done = false;
            void Close() { if (done) return; done = true; UiStack.Instance.Remove("gate"); gate?.RemoveFromHierarchy(); gate = null; gateGuard = null; }
            var card = El.Div("choice wide gate-card", row);
            var icon = El.Text("icon", card, mode == "extract" ? "⌂" : mode == "deeper" ? "✦" : "▼");
            icon.style.color = El.Css(mode == "extract" ? "#ffc070" : mode == "deeper" ? "#c090ff" : "#9fd0ff");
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
            El.Text("desc", card, string.Join("\n", lines));
            var warn = info.LeftN > 0 ? $"⚠ 바닥에 남은 아이템 <b>{info.LeftN}개</b>{(info.LeftRare > 0 ? $" (희귀 이상 <b>{info.LeftRare}개</b>)" : "")}" : "<color=#9a917e>바닥에 남은 아이템 없음</color>";
            El.Text("gate-left", card, warn);
            var foot = El.Div("gate-row", o);
            var go = El.Btn("go gate-go", foot, mode == "extract" ? "탈출한다" : "내려간다", null);
            var stay = El.Btn("gate-stay", foot, "머무른다 (Esc)", null);
            gateGuard.Bind(go, () => { Close(); onGo(); });
            // 머무르기는 잠금 없이 바로
            stay.clicked += () => { if (!done) { Close(); onStay(); } };
            if (mode == "zone" && onOnlyRare != null)
            {
                var t = new Toggle(" 희귀 이상 아이템이 남아 있을 때만 묻기 (설정 › 구역 이동 확인)") { value = info.OnlyRare };
                t.AddToClassList("gate-check");
                t.RegisterValueChangedCallback(e => onOnlyRare(e.newValue));
                o.Add(t);
            }
            UiStack.Instance.Push(new UiEntry { Id = "gate", Close = () => { Close(); onStay(); } });
        }
        public void CloseGate(bool notify = true) { if (gate == null) return; UiStack.Instance.Remove("gate"); gate.RemoveFromHierarchy(); gate = null; gateGuard = null; }

        // ---------------- 결과 화면 ----------------
        public void ShowResult(RunResultData data, Action onTown)
        {
            CloseResult();
            var o = result = Overlay("result");
            o.style.backgroundColor = new Color(7 / 255f, 6 / 255f, 10 / 255f, 0.96f);
            var title = data.Outcome == "extract" ? (data.Via == "sealed" ? "탈출 성공 — 무너진 갱" : "탈출 성공") : "사망";
            var h = El.Text("overlay-title", o, title);
            if (data.Outcome == "death") h.style.color = El.Css("#ff5a5a");
            var panel = El.Div("panel result-panel", o);
            var t = (long)JsMath.Round(data.TimeMs / 1000);
            void Row(string k, string v) { var r = El.Div("res-row", panel); El.Text("k", r, k); El.Text("v", r, v); }
            if (data.Outcome == "extract") Row("가져온 것 총 가치", $"<b><color=#e8d070><size=18>{JsFmt.Num(data.TotalValue)} 골드</size></color></b>");
            Row("도달한 층", $"지하 {JsFmt.Num(data.Depth)}층");
            Row("처치 수 · 레벨", $"{JsFmt.Num(data.Kills)} · Lv {JsFmt.Num(data.Level)}");
            Row("플레이 시간", $"{t / 60}분 {(t % 60).ToString("00")}초");
            if (data.Records.Count > 0) Row("신기록", string.Join(" ", data.Records.Select(r => $"<color=#ffd870>★ {r}</color>")));
            if (data.Quests.Count > 0) Row("의뢰 완료", string.Join(" ", data.Quests.Select(q => $"<color=#9fe39f>✔ {Hideout.DescribeQuest(q)}</color>")));
            if (data.CodexNew > 0) Row("도감 갱신", $"<color=#ffd870>+{JsFmt.Num(data.CodexNew)}종</color>");
            if (data.CrystalsKept != 0 || data.CrystalsLost != 0) Row("심연 파편", data.CrystalsKept != 0 ? $"<color=#c8a0ff>+{JsFmt.Num(data.CrystalsKept)}</color>" : $"<color=#ff8080>-{JsFmt.Num(data.CrystalsLost)} (잃음)</color>");
            Row("완성 고대 주문", data.Runewords.Count > 0 ? string.Join(" ", data.Runewords.Select(id => $"<color=#d4af37>{GameData.GetRuneword(id).Name}</color>")) : "<color=#9a917e>없음</color>");
            var cols = El.Div("res-cols", panel);
            void List(string ttl, List<Item> items, double gold, string cls)
            {
                var c = El.Div($"res-col {cls}", cols);
                var total = items.Sum(Items.ItemValue) + gold;
                El.Text("res-col-title", c, $"{ttl} <color=#9a917e><size=11>추정 {JsFmt.Num(total)} 골드</size></color>");
                var box = new ScrollView(ScrollViewMode.Vertical); box.AddToClassList("res-list"); c.Add(box);
                if (gold != 0) El.Text("res-item", box, $"<color=#e8d070>{JsFmt.Num(gold)} 골드</color>");
                foreach (var it in items) El.Text("res-item", box, $"<color={LootModel.RarityCss(Items.ItemColorKey(it))}>{Items.ItemDisplayName(it)}</color>");
                if (items.Count == 0 && gold == 0) El.Text("hint", box, "없음");
            }
            List("가져온 것", data.Brought, data.GoldKept, "kept");
            List("잃은 것", data.Lost, data.GoldLost, "lost");
            if (data.AutoSold.Count > 0) El.Text("hint", panel, "창고가 가득 차 자동 판매: " + string.Join(", ", data.AutoSold.Select(a => $"{Items.ItemDisplayName(a.Item)}({JsFmt.Num(a.Value)})"))).style.whiteSpace = WhiteSpace.Normal;
            if (data.Overflow > 0) El.Text("res-note warn", panel, $"창고가 가득 차 <b>{JsFmt.Num(data.Overflow)}개</b>가 임시 보관함으로 갔다 — 다음 출발 전에 정리해야 한다");
            if (data.JunkCart) El.Text("res-note", panel, "🛒 <b>고물상 수레가 왔다</b> — 보급관에서 특정 장비를 웃돈 주고 산다");
            var btnRow = El.Div("confirm-row", o); btnRow.style.marginTop = 18;
            // 감정(U3b)·베이스캠프(U3c)가 붙기 전에는 '다시 출발'로 새 판
            El.Btn("go", btnRow, data.UnidUids.Count > 0 ? $"베이스캠프로 (미감정 {data.UnidUids.Count})" : "베이스캠프로", () => { CloseResult(); onTown(); });
        }
        public void CloseResult() { result?.RemoveFromHierarchy(); result = null; }

        // ---------------- 일시정지 ----------------
        public void TogglePause(bool v, Action onResume, Action onRestart)
        {
            if (!v) { pause?.RemoveFromHierarchy(); pause = null; UiStack.Instance.Remove("pause"); onResume?.Invoke(); return; }
            if (pause != null) return;
            var o = pause = Overlay("pause");
            El.Text("overlay-title", o, "일시정지");
            var p = El.Div("panel pause-menu", o, PickingMode.Position);
            El.Btn("go", p, "계속하기 (Esc)", () => TogglePause(false, onResume, onRestart));
            El.Btn("", p, "포기하고 새 판", () => { TogglePause(false, null, null); onRestart?.Invoke(); });
            El.Text("hint", p, "설정·키 설정·도감은 U3c에서 붙는다").style.marginTop = 6;
            UiStack.Instance.Push(new UiEntry { Id = "pause", Close = () => TogglePause(false, onResume, onRestart) });
        }

        public void Update()
        {
            lvGuard?.Tick(); gateGuard?.Tick();
            if (levelUp != null && lvPickIndex != null && Keyboard.current != null)
            {
                // 숫자키 (반복 무시 = 이번 프레임에 눌린 것만)
                var keys = new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
                for (int i = 0; i < keys.Length; i++) if (Keyboard.current[keys[i]].wasPressedThisFrame) { lvPickIndex(i); break; }
            }
        }
    }
}
