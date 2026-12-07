// web ui/Hud.ts 이식: 체력·기력 구슬, 경험치, 우클릭·좌클릭·스킬·구르기 칸(재사용 부채꼴), 버프, 대상·보스 체력바, 맵 정보,
// 스킬 실패 문구, 벨트 구급 상자, 저체력 비네트. 골격은 UI/Hud/Hud.uxml, 모양은 Hud.uss.
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class HudView
    {
        /// <summary>스킬 아이콘 글리프 (skills.json icon 키)</summary>
        public static readonly Dictionary<string, string> ICON_GLYPH = new Dictionary<string, string>
        {
            ["whirl"] = "❂", ["cleave"] = "⚔", ["sweep"] = "〰", ["smash"] = "⚒", ["quake"] = "≋", ["shock"] = "◈", ["thrust"] = "↣", ["bash"] = "⚒", ["shield"] = "⛨", ["rend"] = "✂",
            ["arrow"] = "➶", ["fist"] = "✊", ["leap"] = "⤒", ["charge"] = "⛨", ["hook"] = "⚓", ["tremor"] = "◎", ["execute"] = "☠", ["counter"] = "⛉", ["rush"] = "≫",
            ["rain"] = "☂", ["barrage"] = "⋙", ["boom"] = "✹", ["trap"] = "⊛", ["disengage"] = "↶", ["mark"] = "⌖", ["cry"] = "✶", ["taunt"] = "❗", ["banner"] = "⚑", ["axe"] = "⚚",
            ["rage"] = "♨", ["iron"] = "⛊", ["blood"] = "❦", ["berserk"] = "✺", ["haste"] = "➹", ["blade"] = "†", ["flow"] = "∞", ["eye"] = "◉",
            ["bloodreap"] = "☾", ["venomspear"] = "☣", ["ember"] = "♨", ["frostshot"] = "❄", ["flamecleave"] = "🜂", ["groundslam"] = "⛰", ["frenzy"] = "✹", ["icecrush"] = "❅", ["venomslash"] = "☠",
            ["sunstrike"] = "☀", ["brand"] = "⛧", ["sandwhirl"] = "🌀", ["incendiary"] = "✸", ["frostvolley"] = "❆", ["dart"] = "➵", ["ricochet"] = "↯", ["flare"] = "✦", ["charge2"] = "✴",
            ["sentry"] = "⛯", ["familiar"] = "❁", ["ironwill"] = "⛨", ["tonic"] = "⚗", ["emberexp"] = "🔥", ["venomexp"] = "☘", ["bloodexp"] = "❣", ["tide"] = "≈", ["reload"] = "↻", ["medic"] = "✚", ["trigger"] = "⚙", ["alchemy"] = "⚗",
        };
        public static string SkillGlyph(string id) { var d = GameData.GetSkill(id); return d.Icon != null && ICON_GLYPH.TryGetValue(d.Icon, out var g) ? g : d.Name.Substring(0, 1); }
        public static string SkillColor(string id) => GameData.GetSkill(id).Color ?? "#888888";
        static readonly Dictionary<string, string> BUFF_NAMES = new Dictionary<string, string> { ["battle_cry"] = "함성", ["haste"] = "가속", ["counter"] = "반격" };

        class Slot { public VisualElement Box; public CooldownElement Cd; public Label Charges; public string Key = "__init__"; public string Id; public string KeyLabel; }

        public readonly VisualElement Root;
        readonly VisualElement hpFill, mpFill, xpFill, mpOrb, skillRow, rcBox, lmb, dashBox, buffs, target, targetFill, boss, bossFill, bossStg, bossStgFill, vignette, potionBox;
        readonly Label hpText, mpText, xpText, inactive, targetName, bossName, info, failBox;
        readonly CooldownElement dashCd;
        readonly List<Slot> slots = new List<Slot>();
        readonly List<bool?> ready = new List<bool?>();
        readonly GameRunner g;
        string lmbId = "", rcKey = "", potionKey = "", buffKey = "", infoKey = "";
        CooldownElement rcCd; VisualElement rcBar; Label rcText;
        float failUntil, mpGainUntil;
        readonly Dictionary<VisualElement, float> pulses = new Dictionary<VisualElement, float>();

        public HudView(UiRoot ui, GameRunner g)
        {
            this.g = g;
            var tree = ui.Assets?.Tree("Hud");
            Root = tree != null ? tree.Instantiate() : new VisualElement();
            Root.pickingMode = PickingMode.Ignore; Root.style.position = Position.Absolute;
            Root.style.left = 0; Root.style.top = 0; Root.style.right = 0; Root.style.bottom = 0;
            ui.HudLayer.Add(Root);
            T Q<T>(string n) where T : VisualElement => Root.Q<T>(n);
            hpFill = Q<VisualElement>("hp-fill"); hpText = Q<Label>("hp-text");
            mpFill = Q<VisualElement>("mp-fill"); mpText = Q<Label>("mp-text"); mpOrb = Q<VisualElement>("orb-mp");
            xpFill = Q<VisualElement>("xp-fill"); xpText = Q<Label>("xp-text");
            skillRow = Q<VisualElement>("skill-row"); inactive = Q<Label>("inactive");
            buffs = Q<VisualElement>("buffs");
            target = Q<VisualElement>("target"); targetName = Q<Label>("target-name"); targetFill = Q<VisualElement>("target-fill");
            boss = Q<VisualElement>("boss"); bossName = Q<Label>("boss-name"); bossFill = Q<VisualElement>("boss-fill");
            bossStg = Q<VisualElement>("boss-stagger"); bossStgFill = Q<VisualElement>("boss-stagger-fill");
            vignette = Q<VisualElement>("lowhp"); info = Q<Label>("info"); failBox = Q<Label>("fail"); potionBox = Q<VisualElement>("potions");
            if (skillRow == null) { Debug.LogWarning("[HUD] Hud.uxml을 찾지 못했다 — Tools/Setup/UI assets (U3)"); return; }
            info.enableRichText = true; inactive.enableRichText = true;

            rcBox = El.Div("skill-slot rc-slot", skillRow, PickingMode.Position);
            lmb = El.Div("skill-slot lmb", skillRow, PickingMode.Position);
            foreach (var k in SkillKeyLabels())
            {
                var box = El.Div("skill-slot", skillRow, PickingMode.Position);
                slots.Add(new Slot { Box = box, KeyLabel = k }); ready.Add(null);
            }
            dashBox = El.Div("skill-slot dash", skillRow, PickingMode.Position);
            El.Text("sk-glyph", dashBox, "»"); El.Text("sk-key", dashBox, KeyOf("dash"));
            dashBox.tooltip = "회피 구르기 (무적)";
            dashCd = new CooldownElement(); dashBox.Add(dashCd);
            El.HoverTip(rcBox); El.HoverTip(lmb); El.HoverTip(dashBox); foreach (var sl in slots) El.HoverTip(sl.Box);
        }

        JsDict<string> Keymap => g.Input.Keymap ?? Keybinds.KeymapOf(g.Profile.Settings.ControlMode ?? "action", g.Profile.Settings.Keybinds);
        string KeyOf(string action) => Keybinds.KeyLabel(Keymap.Get(action));
        List<string> SkillKeyLabels() => Keybinds.SKILL_ACTIONS.Select(KeyOf).ToList();

        /// <summary>키 설정이 바뀌면</summary>
        public void RefreshKeys()
        {
            var l = SkillKeyLabels(); for (int i = 0; i < slots.Count; i++) slots[i].KeyLabel = l[i];
            var dk = dashBox?.Q<Label>(className: "sk-key"); if (dk != null) dk.text = KeyOf("dash");
            Invalidate();
        }
        public void Invalidate() { foreach (var s in slots) s.Key = "__dirty__"; lmbId = ""; rcKey = ""; }

        static void SetBg(VisualElement e, string css) { e.style.backgroundColor = css == null ? new StyleColor(StyleKeyword.Null) : new StyleColor(El.SkillBg(css)); }
        static Length Pct(double r) => Length.Percent((float)(Mathf.Clamp01((float)r) * 100));

        public void Update(GameSession s)
        {
            if (skillRow == null || s == null) return;
            var w = s.World; var p = w.Player; var run = s.Run; var ctrl = s.Ctrl;
            RenderPotions(run, w.Specials?.PotionSlots ?? 0);
            RenderSlots(s);
            RenderRc(s);
            var hpR = System.Math.Max(0, p.Hp / p.MaxHp);
            hpFill.style.height = Pct(hpR);
            hpText.text = $"{JsFmt.Num(System.Math.Ceiling(p.Hp))} / {JsFmt.Num(p.MaxHp)}";
            var mpR = System.Math.Max(0, p.Mana / p.Stats.MaxMana);
            mpFill.style.height = Pct(mpR);
            mpText.text = $"{JsFmt.Num(System.Math.Floor(p.Mana))} / {JsFmt.Num(p.Stats.MaxMana)}";
            var need = StatCalc.XpToNext(run.Level);
            xpFill.style.width = Pct(System.Math.Min(1, run.Xp / need));
            xpText.text = $"Lv {JsFmt.Num(run.Level)}  ·  {JsFmt.Num(run.Xp)} / {JsFmt.Num(need)}";
            for (int i = 0; i < slots.Count; i++)
            {
                var sl = slots[i]; var id = i < run.Slots.Count ? run.Slots[i] : null;
                if (id == null) continue;
                var def = GameData.GetSkill(id);
                var charges = ctrl.Runner.Charges(id);
                var left = p.SkillCd.Get(id, 0) - w.Time;
                var cd = ctrl.Runner.Cooldown(id);
                var r = charges <= 0 && cd > 0 && left > 0 ? System.Math.Min(1, left / cd) : 0;
                if (sl.Cd != null) sl.Cd.Frac = (float)r;
                sl.Box.EnableInClassList("no-mana", (def.Mana ?? 0) > p.Mana);
                var ok = !ctrl.SlotLocked(i) && (def.Mana ?? 0) <= p.Mana && charges > 0;
                if (ok && ready[i] == false) { Pulse(sl.Box, "sk-ready", 0.6f); g.Audio?.Play("mana_ready", 1, 1, g.Profile.Settings); }
                ready[i] = ok;
                if (sl.Charges != null) sl.Charges.text = JsFmt.Num(charges);
            }
            var dl = p.DashCd - w.Time;
            dashCd.Frac = dl > 0 ? (float)(dl / 1.1) : 0;
            // 버프
            var parts = new List<(string text, string cls)>();
            foreach (var b in p.Buffs) parts.Add(($"{(BUFF_NAMES.TryGetValue(b.Id, out var bn) ? bn : b.Id)} {JsFmt.Num(System.Math.Ceiling(b.Until - w.Time))}s", "buff"));
            if (p.BannerEffects.Count > 0) parts.Add(("깃발", "buff"));
            if (p.RageStacks > 0) parts.Add(($"분노 ×{JsFmt.Num(p.RageStacks)}", "buff rage"));
            var bk = string.Join("|", parts.Select(x => x.text));
            if (bk != buffKey) { buffKey = bk; buffs.Clear(); foreach (var (t, c) in parts) El.Text(c, buffs, t); }
            // 대상 프레임 (보스 제외)
            var tg = ctrl.Hovered;
            if (tg != null && !tg.Dead && !tg.IsBoss)
            {
                target.style.display = DisplayStyle.Flex;
                var name = tg.Elite != null ? $"{tg.Elite.Name} {tg.Def.Name}" : tg.Def.Name;
                if (targetName.text != name) targetName.text = name;
                targetName.EnableInClassList("elite", tg.Elite != null);
                targetFill.style.width = Pct(tg.Hp / tg.MaxHp);
            }
            else target.style.display = DisplayStyle.None;
            var bo = w.Monsters.FirstOrDefault(m => m.IsBoss && !m.Dead && m.Aggro);
            if (bo != null)
            {
                boss.style.display = DisplayStyle.Flex;
                bossName.text = bo.Def.Name;
                bossFill.style.width = Pct(bo.Hp / bo.MaxHp);
                var st = bo.Stagger; var on = st != null && w.Time < st.Until;
                bossStgFill.style.width = Pct(st != null ? (on ? 1 : st.Value / st.Max) : 0);
                bossStg.EnableInClassList("active", on);
            }
            else boss.style.display = DisplayStyle.None;
            var ik = $"<b>{s.MapName}</b>\n처치 {JsFmt.Num(run.Kills)} · 골드 {JsFmt.Num(run.Gold)}";
            if (ik != infoKey) { infoKey = ik; info.text = ik; }
            // 저체력 비네트 (웹 .beat 박동: 1.1초 주기)
            var k = (float)g.LowHp;
            vignette.style.opacity = k > 0 ? (0.35f + k * 0.6f) * (0.75f + 0.25f * Mathf.Sin(Time.time * Mathf.PI * 2 / 1.1f)) : 0;
            // 실패 문구·반짝임 시간
            if (failUntil > 0 && Time.time > failUntil) { failUntil = 0; failBox.RemoveFromClassList("show"); }
            if (mpGainUntil > 0 && Time.time > mpGainUntil) { mpGainUntil = 0; mpOrb.RemoveFromClassList("mp-gain"); }
            if (pulses.Count > 0)
                foreach (var kv in pulses.ToList()) if (Time.time > kv.Value) { pulses.Remove(kv.Key); kv.Key.RemoveFromClassList("sk-ready"); kv.Key.RemoveFromClassList("sk-cast"); kv.Key.RemoveFromClassList("sk-fail"); }
        }

        void Pulse(VisualElement e, string cls, float sec)
        {
            e.RemoveFromClassList("sk-ready"); e.RemoveFromClassList("sk-cast"); e.RemoveFromClassList("sk-fail");
            e.AddToClassList(cls); pulses[e] = Time.time + sec;
        }

        void RenderPotions(RunState run, double cap)
        {
            var key = $"{JsFmt.Num(run.Potions)}/{JsFmt.Num(cap)}/{KeyOf("potion")}";
            if (key == potionKey) return; potionKey = key;
            potionBox.style.display = cap > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            potionBox.Clear();
            for (int i = 0; i < cap; i++) El.Div(i < run.Potions ? "pt full" : "pt", potionBox);
            El.Text("pt-key", potionBox, KeyOf("potion"));
        }

        void RenderRc(GameSession s)
        {
            if (s.Rc == null) return;
            var st = s.Rc.Hud(); var key = KeyOf("rightClick");
            var k = $"{st.Action}:{key}:{st.ResKind}";
            var b = rcBox;
            if (k != rcKey)
            {
                rcKey = k; b.Clear();
                El.Text("sk-glyph", b, st.Glyph ?? "?"); El.Text("sk-name", b, st.Name ?? "");
                El.Text("sk-key", b, key);
                rcCd = new CooldownElement { Shade = new Color(0, 0, 0, 0.65f) }; b.Add(rcCd);
                rcBar = st.ResKind == "oil" || st.ResKind == "mana" || st.ResKind == "charge" ? El.Div($"rc-bar rc-{st.ResKind}", El.Div("rc-bar-bg", b)) : null;
                rcText = El.Text("rc-res", b, "");
                var how = st.Style == "hold" ? "누르고 있기" : st.Style == "release" ? "누르고 있다 떼기" : "누르기";
                b.tooltip = $"우클릭 행동: {st.Name} ({how}) — 키 {key}\n우선순위: 발굴 흔적 위 → 보조구(한손 무기) → 무기 특수 → 밀쳐내기";
            }
            b.EnableInClassList("rc-active", st.Active);
            rcCd.Frac = st.ResKind == "cd" && st.Frac > 0 ? (float)st.Frac : 0;
            if (rcBar != null) rcBar.style.width = Pct(st.Frac);
            if (rcText.text != st.Text) rcText.text = st.Text;
            b.EnableInClassList("no-mana", (st.ResKind == "oil" && st.Frac <= 0.005) || (st.ResKind == "mana" && st.Frac <= 0.15));
        }

        void RenderSlots(GameSession s)
        {
            var run = s.Run; var ctrl = s.Ctrl; var p = s.World.Player;
            var main = Weapons.MainSkillOf(run.Equipment);
            var mkey = $"{main}:{JsFmt.Num(Skills.CardCount(main, run.Cards))}";
            if (lmbId != mkey)
            {
                lmbId = mkey; lmb.Clear();
                SetBg(lmb, SkillColor(main));
                El.Text("sk-glyph", lmb, SkillGlyph(main)); El.Text("sk-name", lmb, GameData.GetSkill(main).Name);
                var n = Skills.CardCount(main, run.Cards);
                if (n > 0) El.Text("sk-rank", lmb, JsFmt.Num(n));
                El.Text("sk-key", lmb, "좌클릭");
                lmb.tooltip = $"주력: {GameData.GetSkill(main).Name} — {Skills.DescribeSkill(main, run.Cards, p.EquipCards)}\n\n강화 출처\n· 카드 {JsFmt.Num(n)}장";
            }
            for (int i = 0; i < slots.Count; i++)
            {
                var sl = slots[i]; var id = i < run.Slots.Count ? run.Slots[i] : null;
                var locked = ctrl.SlotLocked(i);
                var key = $"{id}:{locked}:{(id != null ? JsFmt.Num(Skills.CardCount(id, run.Cards)) : "0")}:{(id != null ? JsFmt.Num(ctrl.Runner.MaxCharges(id)) : "0")}:{sl.KeyLabel}";
                if (sl.Key == key) continue;
                sl.Key = key; sl.Id = id; sl.Box.Clear(); sl.Charges = null;
                sl.Box.EnableInClassList("locked", locked);
                if (id != null)
                {
                    var def = GameData.GetSkill(id);
                    SetBg(sl.Box, SkillColor(id));
                    El.Text("sk-glyph", sl.Box, SkillGlyph(id)); El.Text("sk-name", sl.Box, def.Name);
                    var n = Skills.CardCount(id, run.Cards);
                    if (n > 0) El.Text("sk-rank", sl.Box, JsFmt.Num(n));
                    if (locked) El.Text("sk-lock", sl.Box, "🔒");
                    sl.Box.tooltip = locked ? $"{def.Name} — 지금 무기로는 쓸 수 없습니다 ({(def.Tag == "ranged" ? "원거리 전용" : "근접 무기 전용")})"
                        : $"{def.Name} (기력 {JsFmt.Num(def.Mana ?? 0)}) — {Skills.DescribeSkill(id, run.Cards, p.EquipCards)}\n\n강화 출처\n· 카드 {JsFmt.Num(n)}장";
                }
                else { SetBg(sl.Box, null); sl.Box.tooltip = "빈 슬롯"; }
                El.Text("sk-key", sl.Box, sl.KeyLabel);
                sl.Cd = new CooldownElement(); sl.Box.Add(sl.Cd);
                if (id != null && ctrl.Runner.MaxCharges(id) > 1) sl.Charges = El.Text("sk-charges", sl.Box, "");
            }
            var ia = Weapons.InactiveMainCards(run.Cards, main);
            var t = ia > 0 ? $"비활성 카드 {JsFmt.Num(ia)}장 <color=#9a917e><size=10>(다른 주력 스킬 — 그 무기를 다시 들면 켜짐)</size></color>" : "";
            if (inactive.text != t) inactive.text = t;
        }

        /// <summary>스킬 사용 (성공: 반짝임 / 실패: 붉은 테)</summary>
        public void PulseSlot(GameSession s, string id, bool fail = false)
        {
            VisualElement box = null;
            if (id == "__dash") box = dashBox;
            else { var i = s.Run.Slots.IndexOf(id); if (i >= 0 && i < slots.Count) box = slots[i].Box; }
            if (box != null) Pulse(box, fail ? "sk-fail" : "sk-cast", 0.25f);
        }
        /// <summary>스킬 실패 이유: 같은 자리·같은 모양으로</summary>
        public void ShowFail(string id, string reason, double? extra)
        {
            if (failBox == null) return;
            var name = id == "__dash" ? "구르기" : GameData.GetSkill(id).Name;
            failBox.text = reason == "cd" ? $"{name} — 재사용 대기{(extra.HasValue && extra.Value != 0 ? $" {JsFmt.Fixed(extra.Value, 1)}초" : "")}" : reason == "mana" ? $"{name} — 기력 부족"
                : reason == "target" ? $"{name} — 대상 없음" : $"{name} — 지금 무기로는 쓸 수 없음";
            failBox.AddToClassList("show"); failUntil = Time.time + 1.1f;
        }
        public void ManaSparkle() { if (mpOrb == null) return; mpOrb.AddToClassList("mp-gain"); mpGainUntil = Time.time + 0.4f; }
    }
}
