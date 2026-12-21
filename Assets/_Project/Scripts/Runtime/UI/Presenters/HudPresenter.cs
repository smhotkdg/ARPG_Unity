// web ui/Hud.ts 이식: 세션 상태 → HudView 값. 바뀐 값만 넘긴다 (키 문자열 비교).
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class HudPresenter
    {
        static readonly Dictionary<string, string> BUFF_NAMES = new Dictionary<string, string> { ["battle_cry"] = "함성", ["haste"] = "가속", ["counter"] = "반격" };
        class Slot { public SkillSlotView V; public string Key = "__init__"; public string KeyLabel; public float PulseUntil; }

        public readonly HudView V;
        readonly GameRunner g;
        readonly List<Slot> slots = new List<Slot>();
        readonly List<bool?> ready = new List<bool?>();
        string lmbId = "", rcKey = "", potionKey = "", buffKey = "", dashKey = "";
        float failUntil, mpGainUntil, dashPulse, rcPulse;

        public HudPresenter(HudView view, GameRunner g)
        {
            V = view; this.g = g;
            var keys = SkillKeyLabels();
            for (int i = 0; i < view.Skills.Count; i++) { slots.Add(new Slot { V = view.Skills[i], KeyLabel = i < keys.Count ? keys[i] : "" }); ready.Add(null); }
            view.SetFail("", 0);
        }

        JsDict<string> Keymap => g.Input.Keymap ?? Keybinds.KeymapOf(g.Profile.Settings.ControlMode ?? "action", g.Profile.Settings.Keybinds);
        string KeyOf(string action) => Keybinds.KeyLabel(Keymap.Get(action));
        /// <summary>u0.16.0 연쇄 스킬 툴팁: 원소·체인 변형·조합 후보</summary>
        static string CascadeTip(SkillDef def) { var l = CascadeText.SkillLines(def); return l.Count == 0 ? "" : "\n" + string.Join("\n", l); }
        List<string> SkillKeyLabels() => Keybinds.SKILL_ACTIONS.Select(KeyOf).ToList();

        public void RefreshKeys()
        {
            var l = SkillKeyLabels(); for (int i = 0; i < slots.Count; i++) slots[i].KeyLabel = l[i];
            Invalidate();
        }
        public void Invalidate() { foreach (var s in slots) s.Key = "__dirty__"; lmbId = ""; rcKey = ""; dashKey = ""; potionKey = ""; }

        static float F(double v) => (float)v;

        public void Update(GameSession s)
        {
            if (!V || s == null) return;
            var w = s.World; var p = w.Player; var run = s.Run; var ctrl = s.Ctrl;
            RenderPotions(run, w.Specials?.PotionSlots ?? 0);
            RenderSlots(s);
            RenderRc(s);
            V.SetHp(F(System.Math.Max(0, p.Hp / p.MaxHp)), $"{JsFmt.Num(System.Math.Ceiling(p.Hp))} / {JsFmt.Num(p.MaxHp)}");
            V.SetMp(F(System.Math.Max(0, p.Mana / p.Stats.MaxMana)), $"{JsFmt.Num(System.Math.Floor(p.Mana))} / {JsFmt.Num(p.Stats.MaxMana)}");
            var need = StatCalc.XpToNext(run.Level);
            V.SetXp(F(System.Math.Min(1, run.Xp / need)), $"Lv {JsFmt.Num(run.Level)}  ·  {JsFmt.Num(run.Xp)} / {JsFmt.Num(need)}");
            var now = Time.time;
            for (int i = 0; i < slots.Count; i++)
            {
                var sl = slots[i]; var id = i < run.Slots.Count ? run.Slots[i] : null;
                if (sl.PulseUntil > 0 && now > sl.PulseUntil) { sl.PulseUntil = 0; sl.V.SetPulse("None"); }
                if (id == null) continue;
                var def = GameData.GetSkill(id);
                var charges = ctrl.Runner.Charges(id);
                var left = p.SkillCd.Get(id, 0) - w.Time;
                var cd = ctrl.Runner.Cooldown(id);
                sl.V.SetCooldown(charges <= 0 && cd > 0 && left > 0 ? F(System.Math.Min(1, left / cd)) : 0);
                var locked = ctrl.SlotLocked(i);
                sl.V.SetAvail(locked ? "Locked" : (def.Mana ?? 0) > p.Mana ? "NoMana" : "Normal");
                var ok = !locked && (def.Mana ?? 0) <= p.Mana && charges > 0;
                if (ok && ready[i] == false) { Pulse(sl, "Ready", 0.6f); g.Audio?.Play("mana_ready", 1, 1, g.Profile.Settings); }
                ready[i] = ok;
                if (ctrl.Runner.MaxCharges(id) > 1) sl.V.SetCharges(JsFmt.Num(charges));
            }
            var dl = p.DashCd - w.Time;
            V.Dash.SetCooldown(dl > 0 ? F(dl / 1.1) : 0);
            if (dashPulse > 0 && now > dashPulse) { dashPulse = 0; V.Dash.SetPulse("None"); }
            if (rcPulse > 0 && now > rcPulse) { rcPulse = 0; V.RightClick.SetPulse("None"); }
            // 버프
            var parts = new List<(string text, string state)>();
            foreach (var b in p.Buffs) parts.Add(($"{(BUFF_NAMES.TryGetValue(b.Id, out var bn) ? bn : b.Id)} {JsFmt.Num(System.Math.Ceiling(b.Until - w.Time))}s", "Buff"));
            if (p.BannerEffects.Count > 0) parts.Add(("깃발", "Buff"));
            if (p.RageStacks > 0) parts.Add(($"분노 ×{JsFmt.Num(p.RageStacks)}", "Rage"));
            var bk = string.Join("|", parts.Select(x => x.text));
            if (bk != buffKey) { buffKey = bk; V.SetBuffs(parts); }
            // 대상 프레임 (보스 제외)
            var tg = ctrl.Hovered;
            if (tg != null && !tg.Dead && !tg.IsBoss) V.SetTarget(true, tg.Elite != null ? $"{tg.Elite.Name} {tg.Def.Name}" : tg.Def.Name, tg.Elite != null, F(tg.Hp / tg.MaxHp));
            else V.SetTarget(false, null, false, 0);
            var bo = w.Monsters.FirstOrDefault(m => m.IsBoss && !m.Dead && m.Aggro);
            if (bo != null)
            {
                var st = bo.Stagger; var on = st != null && w.Time < st.Until;
                V.SetBoss(true, bo.Def.Name, F(bo.Hp / bo.MaxHp), st != null ? (on ? 1 : F(st.Value / st.Max)) : 0, on);
            }
            else V.SetBoss(false, null, 0, 0, false);
            V.SetInfo($"<b>{s.MapName}</b>\n처치 {JsFmt.Num(run.Kills)} · 골드 {JsFmt.Num(run.Gold)}");
            // 저체력 비네트 (웹 .beat 박동: 1.1초 주기)
            var k = (float)g.LowHp;
            V.SetLowHp(k > 0 ? (0.35f + k * 0.6f) * (0.75f + 0.25f * Mathf.Sin(Time.time * Mathf.PI * 2 / 1.1f)) : 0);
            if (failUntil > 0) { var left = failUntil - now; if (left <= 0) { failUntil = 0; V.SetFail(null, 0); } else V.SetFail(null, Mathf.Clamp01(left / 0.25f)); }
            if (mpGainUntil > 0 && now > mpGainUntil) { mpGainUntil = 0; V.SetMpGain(false); }
        }

        void Pulse(Slot sl, string st, float sec) { sl.V.SetPulse(st); sl.PulseUntil = Time.time + sec; }

        void RenderPotions(RunState run, double cap)
        {
            var key = $"{JsFmt.Num(run.Potions)}/{JsFmt.Num(cap)}/{KeyOf("potion")}";
            if (key == potionKey) return; potionKey = key;
            V.SetPotions((int)cap, (int)run.Potions, KeyOf("potion"));
        }

        void RenderRc(GameSession s)
        {
            if (s.Rc == null) return;
            var st = s.Rc.Hud(); var key = KeyOf("rightClick"); var b = V.RightClick;
            var k = $"{st.Action}:{key}:{st.ResKind}";
            if (k != rcKey)
            {
                rcKey = k;
                b.SetLook(st.Glyph ?? "?", st.Name ?? "", key, null);
                var how = st.Style == "hold" ? "누르고 있기" : st.Style == "release" ? "누르고 있다 떼기" : "누르기";
                b.SetTip($"우클릭 행동: {st.Name} ({how}) — 키 {key}\n우선순위: 발굴 흔적 위 → 보조구(한손 무기) → 무기 특수 → 밀쳐내기");
            }
            var res = st.ResKind == "oil" ? "Oil" : st.ResKind == "mana" ? "Mana" : st.ResKind == "charge" ? "Charge" : "None";
            b.SetResource(res, F(st.Frac), st.Text);
            b.SetCooldown(st.ResKind == "cd" && st.Frac > 0 ? F(st.Frac) : 0);
            var noMana = (st.ResKind == "oil" && st.Frac <= 0.005) || (st.ResKind == "mana" && st.Frac <= 0.15);
            b.SetAvail(st.Active ? "Active" : noMana ? "NoMana" : "Normal");
        }

        void RenderSlots(GameSession s)
        {
            var run = s.Run; var ctrl = s.Ctrl; var p = s.World.Player;
            var main = Weapons.MainSkillOf(run.Equipment);
            var mkey = $"{main}:{JsFmt.Num(Skills.CardCount(main, run.Cards))}";
            if (lmbId != mkey)
            {
                lmbId = mkey;
                var n = Skills.CardCount(main, run.Cards);
                V.Main.SetLook(SkillArt.Glyph(main), GameData.GetSkill(main).Name, "좌클릭", SkillArt.BgOf(main), SkillArt.Icon(main));
                V.Main.SetRank(n > 0 ? JsFmt.Num(n) : "");
                V.Main.SetTip($"주력: {GameData.GetSkill(main).Name} — {Skills.DescribeSkill(main, run.Cards, p.EquipCards)}\n\n강화 출처\n· 카드 {JsFmt.Num(n)}장");
            }
            var dk = KeyOf("dash");
            if (dashKey != dk) { dashKey = dk; V.Dash.SetLook("»", "", dk, null); V.Dash.SetTip("회피 구르기 (무적)"); }
            for (int i = 0; i < slots.Count; i++)
            {
                var sl = slots[i]; var id = i < run.Slots.Count ? run.Slots[i] : null;
                var locked = ctrl.SlotLocked(i);
                var key = $"{id}:{locked}:{(id != null ? JsFmt.Num(Skills.CardCount(id, run.Cards)) : "0")}:{(id != null ? JsFmt.Num(ctrl.Runner.MaxCharges(id)) : "0")}:{sl.KeyLabel}";
                if (sl.Key == key) continue;
                sl.Key = key; var v = sl.V;
                v.SetLocked(id != null && locked); v.SetCharges(""); v.SetCooldown(0);
                if (id != null)
                {
                    var def = GameData.GetSkill(id); var n = Skills.CardCount(id, run.Cards);
                    v.SetLook(SkillArt.Glyph(id), def.Name, sl.KeyLabel, SkillArt.BgOf(id), SkillArt.Icon(id));
                    v.SetRank(n > 0 ? JsFmt.Num(n) : "");
                    v.SetTip(locked ? $"{def.Name} — 지금 무기로는 쓸 수 없습니다 ({(def.Tag == "ranged" ? "원거리 전용" : "근접 무기 전용")})"
                        : $"{def.Name} (기력 {JsFmt.Num(def.Mana ?? 0)}) — {Skills.DescribeSkill(id, run.Cards, p.EquipCards)}{CascadeTip(def)}\n\n강화 출처\n· 카드 {JsFmt.Num(n)}장");
                }
                else { v.SetLook("", "", sl.KeyLabel, null); v.SetRank(""); v.SetAvail("Empty"); v.SetTip("빈 슬롯"); }
            }
            var ia = Weapons.InactiveMainCards(run.Cards, main);
            V.SetInactive(ia > 0 ? $"비활성 카드 {JsFmt.Num(ia)}장 <color=#9a917e><size=10>(다른 주력 스킬 — 그 무기를 다시 들면 켜짐)</size></color>" : "");
        }

        /// <summary>스킬 사용 (성공: 반짝임 / 실패: 붉은 테)</summary>
        public void PulseSlot(GameSession s, string id, bool fail = false)
        {
            if (!V) return;
            var st = fail ? "Fail" : "Cast";
            if (id == "__dash") { V.Dash.SetPulse(st); dashPulse = Time.time + 0.25f; return; }
            var i = s.Run.Slots.IndexOf(id);
            if (i >= 0 && i < slots.Count) Pulse(slots[i], st, 0.25f);
        }
        /// <summary>스킬 실패 이유: 같은 자리·같은 모양으로</summary>
        public void ShowFail(string id, string reason, double? extra)
        {
            if (!V) return;
            var name = id == "__dash" ? "구르기" : GameData.GetSkill(id).Name;
            V.SetFail(reason == "cd" ? $"{name} — 재사용 대기{(extra.HasValue && extra.Value != 0 ? $" {JsFmt.Fixed(extra.Value, 1)}초" : "")}" : reason == "mana" ? $"{name} — 기력 부족"
                : reason == "target" ? $"{name} — 대상 없음" : $"{name} — 지금 무기로는 쓸 수 없음", 1);
            failUntil = Time.time + 1.1f;
        }
        public void ManaSparkle() { if (!V) return; V.SetMpGain(true); mpGainUntil = Time.time + 0.4f; }
    }
}
