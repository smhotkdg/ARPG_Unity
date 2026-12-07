// web ui/CodexPanel.ts(도감 K) · ui/SkillInfo.ts(스킬 정보 C/S)
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class CodexPanel
    {
        public readonly VisualElement Root;
        readonly VisualElement body;
        readonly Func<Profile> profile; readonly Func<ItemCtx> ctx;
        string tab = "runewords";
        public bool IsOpen { get; private set; }

        public CodexPanel(VisualElement layer, Func<Profile> profile, Func<ItemCtx> ctx)
        {
            this.profile = profile; this.ctx = ctx;
            Root = El.Div("panel codex-panel info-panel", layer, PickingMode.Position);
            var head = El.Div("panel-head", Root);
            El.Text("panel-title", head, "도감");
            El.Btn("close", head, "✕", () => Toggle(false));
            var sv = new ScrollView(); sv.AddToClassList("codex-body"); Root.Add(sv); body = sv;
            Root.style.display = DisplayStyle.None;
        }
        public void Toggle(bool? v = null)
        {
            var on = v ?? !IsOpen;
            if (on == IsOpen) { if (on) UiStack.Instance.Push(new UiEntry { Id = "codex", Close = () => Toggle(false) }); return; }
            IsOpen = on;
            Root.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (on) { UiStack.Instance.Push(new UiEntry { Id = "codex", Close = () => Toggle(false) }); Render(); }
            else { UiStack.Instance.Remove("codex"); TooltipView.Instance?.Hide(); }
        }
        static string N(double v) => JsFmt.Num(v);

        public void Render()
        {
            if (!IsOpen) return;
            var p = profile();
            body.Clear();
            // 진행 바
            int n = Resonance.CodexCount(p), total = Resonance.CodexTotal();
            var next = Resonance.NextMilestone(p);
            var box = El.Div("codex-progress", body);
            var bar = El.Div("cp-bar", box);
            El.Div("cp-fill", bar).style.width = Length.Percent(100f * n / total);
            foreach (var m in Resonance.MILESTONES)
            {
                var tick = El.Div("cp-tick" + (n >= m.Count ? " on" : ""), bar, PickingMode.Position);
                tick.style.left = Length.Percent((float)(m.Count / total * 100)); tick.tooltip = $"{N(m.Count)}종: {m.Text}"; El.HoverTip(tick);
            }
            El.Text("cp-text", box, $"등록 <b>{n}</b> / {total} (고대 주문 + 공명) · 해독 노트 누적 <b>{N(p.Fragments)}</b> · " + (next != null ? $"다음 보상 <b>{N(next.Count)}종</b>: {next.Text}" : "<b>모든 보상 해금</b>"));
            var tabs = El.Div("town-tabs codex-tabs", body);
            var rwFound = GameData.RUNEWORDS.Count(rw => p.Codex.Contains(rw.Id));
            foreach (var (id, label) in new[] { ("runewords", $"고대 주문 {rwFound}/{GameData.RUNEWORDS.Count}"), ("resonance", $"주문 공명 {p.Resonances.Count}/{Resonance.RESONANCES.Count}"), ("runes", "석판 사전"), ("reactions", $"상태 반응 {p.Reactions.Count}/{Combat.REACTION_DEFS.Count}") })
            {
                var t = El.Text("town-tab" + (tab == id ? " on" : ""), tabs, label, PickingMode.Position);
                t.RegisterCallback<ClickEvent>(_ => { tab = id; Render(); });
            }
            var page = El.Div("codex-page", body);
            if (tab == "runewords") Runewords(page, p);
            else if (tab == "resonance") Resonances(page, p);
            else if (tab == "reactions") Reactions(page, p);
            else Runes(page);
        }
        static string Dots(int lvl, int n) => string.Concat(Enumerable.Range(0, n).Select(i => i < lvl ? "<color=#ffd84a>●</color>" : "<color=#5a5048>○</color>"));
        static void Line(VisualElement lines, string label, string value, bool open)
        {
            var r = El.Div("cc-line" + (open ? "" : " locked"), lines);
            El.Text("", r, label); El.Text("", r, $"<b>{(open ? value : "🔒 ???")}</b>");
        }
        void Runewords(VisualElement page, Profile p)
        {
            El.Text("hint codex-note", page, "정예·보스가 드랍하는 해독 노트마다 미발견 고대 주문 힌트가 1단계 공개됩니다 (고대 주문을 다 알면 공명 힌트).");
            var grid = El.Div("codex-grid", page);
            foreach (var rw in GameData.RUNEWORDS)
            {
                var known = p.Codex.Contains(rw.Id);
                var lvl = known ? 3 : (int)p.Hints.Get(rw.Id, 0);
                var card = El.Div("codex-card" + (known ? " known" : ""), grid);
                El.Text("cc-name", card, known ? rw.Name : "???");
                El.Text("cc-dots", card, known ? "<color=#d4af37>✦ 발견</color>" : "힌트 " + Dots(lvl, 3));
                var lines = El.Div("cc-lines", card);
                Line(lines, "베이스", Slots.SLOT_NAMES.Get(rw.Slot), lvl >= 1);
                Line(lines, "석판 개수", $"{rw.Sockets}홈", lvl >= 2);
                Line(lines, "석판 순서", string.Join(" → ", rw.Runes.Select(r => $"{GameData.GetRune(r).Glyph} {GameData.GetRune(r).Name}")), lvl >= 3);
                if (known)
                {
                    var eff = El.Div("cc-eff", card);
                    foreach (var e in rw.Effects) El.Text("", eff, StatCalc.DescribeRange(e.Stat, e.Value[0], e.Value[1]));
                    El.Text("cc-desc", card, rw.Description);
                }
            }
        }
        void Resonances(VisualElement page, Profile p)
        {
            El.Text("hint codex-note", page, "두 고대 주문을 동시에 착용하면 공명이 일어납니다. 처음 발동하면 도감에 등록됩니다.");
            var grid = El.Div("codex-grid", page);
            foreach (var r in Resonance.RESONANCES)
            {
                var known = p.Resonances.Contains(r.Id);
                var lvl = known ? 2 : (int)p.ResonanceHints.Get(r.Id, 0);
                var card = El.Div("codex-card res" + (known ? " known" : ""), grid);
                El.Text("cc-name", card, known ? $"◈ {r.Name}" : "◇ ???");
                El.Text("cc-dots", card, known ? "<color=#d4af37>✦ 발견</color>" : "힌트 " + Dots(lvl, 2));
                var lines = El.Div("cc-lines", card);
                Line(lines, "고대 주문 1", GameData.GetRuneword(r.Runewords[0]).Name, lvl >= 1);
                Line(lines, "고대 주문 2", GameData.GetRuneword(r.Runewords[1]).Name, lvl >= 2);
                if (known)
                {
                    var eff = El.Div("cc-eff", card);
                    foreach (var e in r.Effects) El.Text("", eff, StatCalc.DescribeEffect(e));
                    El.Text("cc-desc", card, r.Description);
                }
            }
        }
        static readonly Dictionary<string, string> NEED = new Dictionary<string, string> { ["frozen"] = "빙결", ["bleed"] = "출혈", ["burn"] = "화염", ["poison"] = "독", ["stun|staggered"] = "기절·무력화", ["knockdown"] = "넘어짐" };
        static readonly Dictionary<string, string> HIT = new Dictionary<string, string> { ["strong"] = "강한 타격", ["crit"] = "치명타", ["execute"] = "처형 계열", ["trap"] = "함정" };
        void Reactions(VisualElement page, Profile p)
        {
            El.Text("hint codex-note", page, "상태끼리 섞으면 반응이 일어납니다. 처음 일으킨 반응은 여기 기록됩니다. 장비·패시브로 반응을 강화할 수 있습니다.");
            var grid = El.Div("codex-grid", page);
            foreach (var r in Combat.REACTION_DEFS)
            {
                var known = p.Reactions.Contains(r.Id);
                var card = El.Div("codex-card reaction" + (known ? " known" : ""), grid);
                El.Text("cc-name", card, known ? $"<color={r.Color}>{r.Name}</color>" : "???");
                El.Text("cc-dots", card, known ? "<color=#d4af37>✦ 발견</color>" : "아직 일으키지 않음");
                var combo = string.Join(" + ", r.Need.Select(x => NEED.TryGetValue(x, out var v) ? v : x).Concat(r.Hit.Select(h => HIT.TryGetValue(h, out var v) ? v : h)));
                var lines = El.Div("cc-lines", card);
                Line(lines, "조합", combo, true); Line(lines, "효과", r.Description, known);
            }
        }
        void Runes(VisualElement page)
        {
            var runes = El.Div("rune-dict", page);
            foreach (var r in GameData.RUNES)
            {
                var chip = El.Text($"rune-dict-item t-{r.Tier}", runes, $"<color=#ff9a3a>{r.Glyph}</color> {r.Name}", PickingMode.Position);
                var it = new RuneItem { RuneId = r.Id, Uid = -1 };
                chip.RegisterCallback<PointerEnterEvent>(e => TooltipView.Instance?.Show(ItemTooltip.Build(it, ctx()), e.position));
                chip.RegisterCallback<PointerLeaveEvent>(_ => TooltipView.Instance?.Hide());
            }
        }
        public void Destroy() { UiStack.Instance.Remove("codex"); Root.RemoveFromHierarchy(); }
    }

    public class SkillInfoPanel
    {
        public readonly VisualElement Root;
        readonly VisualElement body;
        readonly GameSession s; readonly Action<EquipItem> onItem; readonly Action<string> sfx;
        public bool IsOpen { get; private set; }
        static readonly Dictionary<string, string> PARAM_NAMES = new Dictionary<string, string>
        {
            ["damage"] = "피해%", ["radius"] = "반경", ["range"] = "사거리", ["angle"] = "각도", ["width"] = "폭", ["count"] = "개수", ["duration"] = "지속(초)", ["stun"] = "기절(초)", ["slow"] = "둔화(초)",
            ["cooldown"] = "재사용", ["hits"] = "타수", ["jumps"] = "연쇄", ["waves"] = "파 수", ["dashes"] = "돌격 수", ["speed"] = "속도", ["projectiles"] = "발 수", ["pierce"] = "관통", ["length"] = "길이",
            ["bleed"] = "출혈%", ["vuln"] = "받는 피해%", ["threshold"] = "기준%", ["damagePct"] = "공격력%", ["mana"] = "기력", ["freeze"] = "빙결(초)",
            ["armor"] = "방어도", ["arrows"] = "총탄 수", ["atkSpeed"] = "공격 속도", ["attackSpeedPct"] = "공격 속도%", ["attackSpeedPerStack"] = "중첩당 공속%", ["bonus"] = "추가%",
            ["chains"] = "연쇄 수", ["critChance"] = "치명타%", ["critDamage"] = "치명 피해%", ["damageReductionPct"] = "피해 감소%", ["distance"] = "거리", ["far"] = "최대 거리",
            ["hpRegen"] = "체력 재생", ["interval"] = "간격(초)", ["knockback"] = "밀쳐내기", ["lifestealPct"] = "흡혈%", ["manaRefund"] = "기력 환급", ["maxBonus"] = "최대 보너스%",
            ["maxStacks"] = "최대 중첩", ["moveSpeedPct"] = "이동 속도%", ["near"] = "최소 거리", ["offset"] = "거리", ["refundPct"] = "환급%", ["root"] = "속박(초)", ["spread"] = "퍼짐", ["traps"] = "덫 수",
            ["burn"] = "화상%", ["poison"] = "중독%", ["freezeChance"] = "빙결 확률%", ["knockdown"] = "넘어뜨림", ["weaken"] = "적 공격력 -%", ["field"] = "불바다(초)", ["delay"] = "지연(초)", ["place"] = "설치 거리",
            ["restore"] = "기력 회복", ["manaGenPct"] = "기력 생성%", ["bleedChance"] = "출혈 확률%", ["fireSkillPct"] = "화염 계열%", ["poisonSkillPct"] = "독 계열%", ["bleedSkillPct"] = "출혈 계열%",
            ["arterialDamagePct"] = "동맥 절단%", ["potionHealPct"] = "구급 상자 회복%", ["potionManaPct"] = "구급 상자 기력%", ["procMul"] = "발동 확률 +%(곱)", ["convertBonus"] = "변환 비율 +%p",
            ["convertDamage"] = "변환 피해%", ["window"] = "강화 시간(초)", ["manaGenMul"] = "기력 생성 배수",
        };
        static string Fmt(double n) => Math.Abs(n - JsMath.Round(n)) < 1e-6 ? JsFmt.Num(JsMath.Round(n)) : JsFmt.Fixed(n, 2);

        public SkillInfoPanel(VisualElement layer, GameSession s, Action<EquipItem> onItem, Action<string> sfx)
        {
            this.s = s; this.onItem = onItem; this.sfx = sfx;
            Root = El.Div("panel skill-info info-panel", layer, PickingMode.Position);
            var head = El.Div("panel-head", Root);
            El.Text("panel-title", head, "스킬 정보");
            El.Btn("close", head, "✕", () => Toggle(false));
            var sv = new ScrollView(); sv.AddToClassList("si-body"); Root.Add(sv); body = sv;
            Root.style.display = DisplayStyle.None;
        }
        public void Toggle(bool? v = null)
        {
            IsOpen = v ?? !IsOpen;
            Root.style.display = IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            if (IsOpen) { UiStack.Instance.Push(new UiEntry { Id = "skillInfo", Close = () => Toggle(false) }); Render(); sfx("ui"); }
            else UiStack.Instance.Remove("skillInfo");
        }
        public void Render()
        {
            if (!IsOpen) return;
            body.Clear();
            var run = s.Run; var p = s.World.Player; var eqCards = p.EquipCards ?? new JsDict<double>();
            var main = Weapons.MainSkillOf(run.Equipment);
            var ids = new List<string>(); if (main != null) ids.Add(main);
            ids.AddRange(run.Slots.Where(x => x != null)); ids.AddRange(run.Skills.Where(x => GameData.GetSkill(x).Kind == "passive"));
            El.Text("hint", body, "기본 수치 → 강화 카드 → 장비 → <b>최종</b>. 장비 줄을 누르면 그 장비를 가방·장비창에서 보여 준다.");
            foreach (var id in ids.Distinct())
            {
                var def = GameData.GetSkill(id);
                var card = El.Div("si-card", body);
                var nCards = Skills.CardCount(id, run.Cards);
                var fam = def.Family != null && def.Family != "physical" ? def.Family : null;
                var famPct = fam != null ? Skills.FamilyBonus(fam, run.Cards, p.Stats.ToDict()) : 0;
                var head = El.Div("si-head", card);
                var ic = El.Text("si-icon", head, HudView.SkillGlyph(id)); ic.style.backgroundColor = El.SkillBg(HudView.SkillColor(id));
                var kind = def.Kind == "main" ? "주력" : def.Kind == "passive" ? "패시브" : "액티브";
                El.Text("", head, $"<b>{def.Name}</b> <color=#9a917e><size=11>{kind}{(def.Mana > 0 ? $" · 기력 {JsFmt.Num(def.Mana.Value)}" : "")}{(def.Cooldown > 0 ? $" · 재사용 {JsFmt.Num(def.Cooldown.Value)}s" : "")} · 카드 {JsFmt.Num(nCards)}장</size></color>"
                    + (fam != null ? $" <color={Skills.FAMILY_COLORS.Get(fam)}>[{Skills.FAMILY_NAMES.Get(fam)} 계열{(famPct != 0 ? $" +{JsFmt.Num(JsMath.Round(famPct))}%" : "")}]</color>" : ""));
                var bas = Skills.SkillParams(id, new JsDict<double>(), new JsDict<double>()); var withCards = Skills.SkillParams(id, run.Cards, new JsDict<double>()); var fin = Skills.SkillParams(id, run.Cards, eqCards);
                var tbl = El.Div("si-table", card);
                void Row(string cls, params string[] cells) { var r = El.Div("si-row " + cls, tbl); foreach (var c in cells) El.Text("si-cell", r, c); }
                Row("si-th", "", "기본", "카드", "장비", "최종");
                foreach (var kv in fin)
                {
                    var k = kv.Key; var c = withCards.Get(k, 0) - bas.Get(k, 0); var e = kv.Value - withCards.Get(k, 0);
                    Row(e != 0 ? "eq" : "", PARAM_NAMES.TryGetValue(k, out var nm) ? nm : k, Fmt(bas.Get(k, 0)), c != 0 ? (c > 0 ? "+" : "") + Fmt(c) : "·", e != 0 ? $"<color=#8fd8ff>{(e > 0 ? "+" : "")}{Fmt(e)}</color>" : "·", $"<b>{Fmt(kv.Value)}</b>");
                }
                var all = new JsDict<double>(run.Cards); foreach (var kv in eqCards) all[kv.Key] = kv.Value;
                var mods = Skills.SkillMods(id, all);
                if (mods.Count > 0) El.Text("si-mods", card, string.Join("\n", mods.Select(m => $"◆ {m.Card.Name} — {m.Card.Text}{(run.Cards.Get(m.Card.Id, 0) > 0 ? "" : " <color=#8fd8ff>(장비)</color>")}")));
                foreach (var src in ItemSkills.EquipSourcesFor(run.Equipment, id))
                {
                    var r = El.Text("si-src", card, $"⚙ 장비: <b>{src.Item.Name}</b> — {src.Text}", PickingMode.Position);
                    var it = src.Item; r.RegisterCallback<ClickEvent>(_ => onItem(it));
                }
            }
        }
        public void Destroy() { UiStack.Instance.Remove("skillInfo"); Root.RemoveFromHierarchy(); }
    }
}
