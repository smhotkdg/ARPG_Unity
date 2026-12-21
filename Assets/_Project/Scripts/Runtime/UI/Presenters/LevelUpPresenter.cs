// web ui/Overlays.ts 레벨업 3지선다 (+ 슬롯 교체). 닫을 수 없는 창: Esc는 흔들기만.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine.InputSystem;

namespace Game.Runtime.UI
{
    public class LevelUpPresenter
    {
        public const string ID = "levelup";
        static readonly Dictionary<string, string> TAG_NAMES = new Dictionary<string, string> { ["melee"] = "근접", ["ranged"] = "원거리(활)", ["common"] = "공용" };
        static readonly Dictionary<string, string> CAT_NAMES = new Dictionary<string, string> { ["mainCard"] = "주력 강화", ["ownedCard"] = "스킬 강화", ["newSkill"] = "새 스킬", ["passive"] = "패시브" };
        static readonly Dictionary<string, string> KIND = new Dictionary<string, string> { ["mainCard"] = "Main", ["ownedCard"] = "Owned", ["newSkill"] = "NewSkill", ["passive"] = "Passive" };
        readonly UiRoot root; readonly GameRunner g;
        LevelUpView v;
        readonly ChoiceGuard guard = new ChoiceGuard();
        List<Choice> choices; bool replacing; Choice pending; double refreshes, level; HashSet<string> synergy;
        Action<Choice, int?> onPick;
        readonly List<Action> cardActs = new List<Action>();
        public bool Open => v && root.IsShown(ID);

        public LevelUpPresenter(UiRoot root, GameRunner g) { this.root = root; this.g = g; }

        static string FamilyTag(string f) => f != null && f != "physical" ? $" · <color={Skills.FAMILY_COLORS.Get(f)}>{Skills.FAMILY_NAMES.Get(f)}</color>" : "";

        public void Show(double level, List<Choice> first, Action<Choice, int?> pick)
        {
            Close();
            v = root.Show<LevelUpView>(ID); if (!v) return;
            v.CardPressed -= OnCardPressed; v.CardClicked -= OnCardClicked; v.CardPressed += OnCardPressed; v.CardClicked += OnCardClicked;
            v.Refresh.Pressed -= OnRefreshPressed; v.Refresh.Clicked -= OnRefresh; v.Refresh.Pressed += OnRefreshPressed; v.Refresh.Clicked += OnRefresh;
            v.Back.Pressed -= OnBackPressed; v.Back.Clicked -= OnBack; v.Back.Pressed += OnBackPressed; v.Back.Clicked += OnBack;
            var run = g.Session.Run;
            synergy = new HashSet<string>(run.Equipment.Values.Where(it => it != null).SelectMany(it => ItemSkills.ItemSkillLinks(it).Where(l => l.Kind != "main").Select(l => l.Skill)));
            refreshes = run.RefreshesLeft; choices = first; this.level = level; onPick = pick;
            guard.Restart();
            RenderChoices();
        }
        public void Close() { if (v) root.Hide(ID); onPick = null; }
        public void Shake() { if (Open) v.Shake(); }

        void OnCardPressed(int i) => guard.Down("card" + i);
        void OnCardClicked(int i) { if (guard.Click("card" + i) && i < cardActs.Count) cardActs[i](); }
        void OnRefreshPressed() => guard.Down("refresh");
        void OnBackPressed() => guard.Down("back");
        void OnBack() { if (guard.Click("back")) RenderChoices(); }
        void OnRefresh()
        {
            if (!guard.Click("refresh") || refreshes <= 0) return;
            var next = g.Session.RerollChoices(); if (next == null) return;
            refreshes--; choices = next; guard.Restart(); RenderChoices();
        }

        void Done(Choice c, int? slot) { var cb = onPick; Close(); cb?.Invoke(c, slot); }
        void Pick(Choice c) { if (c.Type == "newSkill" && c.Replace) RenderReplace(c); else Done(c, null); }

        void RenderChoices()
        {
            replacing = false; pending = null; cardActs.Clear();
            var run = g.Session.Run; var list = new List<ChoiceCardData>();
            v.SetTitle($"레벨 {JsFmt.Num(level)}", "하나를 선택하세요");
            for (int i = 0; i < choices.Count; i++)
            {
                var c = choices[i];
                var inf = Progression.ChoiceInfo(c); var def = GameData.GetSkill(inf.SkillId); var card = inf.Card;
                var d = new ChoiceCardData
                {
                    Glyph = SkillArt.Glyph(inf.SkillId), Icon = SkillArt.Icon(inf.SkillId), NewBadge = c.Type == "newSkill" && ArtLib.IsCartoon ? ArtLib.CartoonSprite("ui_stamp_new") : null, IconColor = SkillArt.BgOf(inf.SkillId),
                    Cat = (CAT_NAMES.TryGetValue(c.Type, out var cn) ? cn : c.Type) + (c.Type == "newSkill" && c.Replace ? " · 슬롯 교체" : ""),
                    Title = def.Name, Synergy = synergy.Contains(inf.SkillId), Key = $"[{i + 1}]",
                    Kind = card?.Kind == "variant" ? "Variant" : KIND.TryGetValue(c.Type, out var k) ? k : "Owned",
                };
                // u0.19.2 카드 종류를 머리 도장으로 (위 작은 글자만으로는 차이가 읽히지 않았다)
                if (ArtLib.IsCartoon) d.Head = ArtLib.UiSprite(d.Kind == "Variant" ? "ui_card_head_transform" : d.Kind == "NewSkill" ? "ui_card_head_new" : "ui_card_head_upgrade");
                if (card != null)
                {
                    d.CardName = card.Kind == "variant" ? $"◆ {card.Name} <color=#9a917e><size=11>(변형 · 택1)</size></color>" : $"{card.Name} <color=#9a917e><size=11>{JsFmt.Num(run.Cards.Get(card.Id, 0) + 1)}/{JsFmt.Num(card.Max ?? 3)}</size></color>";
                    d.Desc = card.Text;
                }
                else
                {
                    d.Tag = $"{(def.Kind == "passive" ? "패시브" : "액티브")} · {(TAG_NAMES.TryGetValue(def.Tag ?? "common", out var tn) ? tn : def.Tag)}{FamilyTag(def.Family)}";
                    d.Desc = Skills.DescribeSkill(inf.SkillId, run.Cards);
                    if (def.Kind == "active") d.Cost = $"기력 {JsFmt.Num(def.Mana ?? 0)} · 재사용 {JsFmt.Num(def.Cooldown ?? 0)}s";
                }
                list.Add(d);
                var cc = c; cardActs.Add(() => Pick(cc));
            }
            v.SetCards(list);
            v.SetFooter(true, $"↻ 새로고침 (남은 {JsFmt.Num(refreshes)})", refreshes > 0, false);
        }

        void RenderReplace(Choice c)
        {
            replacing = true; pending = c; cardActs.Clear();
            var run = g.Session.Run; var list = new List<ChoiceCardData>();
            v.SetTitle($"레벨 {JsFmt.Num(level)}", $"<b>{GameData.GetSkill(c.SkillId).Name}</b>을(를) 넣을 슬롯을 고르세요 — <color=#ff8080>교체된 스킬과 그 강화 카드는 사라집니다</color>");
            for (int i = 0; i < run.Slots.Count; i++)
            {
                var id = run.Slots[i]; if (id == null) continue;
                var def = GameData.GetSkill(id);
                list.Add(new ChoiceCardData { Glyph = SkillArt.Glyph(id), Icon = SkillArt.Icon(id), IconColor = SkillArt.BgOf(id), Title = def.Name, Tag = $"슬롯 {i + 1} · 카드 {JsFmt.Num(Skills.CardCount(id, run.Cards))}장", Kind = "Slot" });
                var si = i; cardActs.Add(() => Done(c, si));
            }
            v.SetCards(list);
            v.SetFooter(false, "", false, true);
        }

        public void Update()
        {
            if (!Open) return;
            v.SetArm(guard.Tick());
            // 숫자키 (반복 무시 = 이번 프레임에 눌린 것만)
            if (Keyboard.current == null || !guard.Armed || replacing || DebugHud.Typing) return;
            var keys = new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
            for (int i = 0; i < keys.Length; i++) if (Keyboard.current[keys[i]].wasPressedThisFrame) { if (i < choices.Count) Pick(choices[i]); break; }
        }
    }
}
