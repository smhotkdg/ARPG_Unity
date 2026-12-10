// web ui/CodexPanel.ts(도감 K) · ui/SkillInfo.ts(스킬 정보 C/S) — DocScreenView "codex" · "skillInfo"
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;

namespace Game.Runtime.UI
{
    public class CodexPresenter
    {
        public const string ID = "codex";
        readonly UiRoot root; readonly Func<Profile> profile; readonly Func<ItemCtx> ctx;
        DocScreenView v;
        string tab = "runewords";
        public bool IsOpen { get; private set; }

        public CodexPresenter(UiRoot root, Func<Profile> profile, Func<ItemCtx> ctx) { this.root = root; this.profile = profile; this.ctx = ctx; }
        public void Toggle(bool? on = null)
        {
            var want = on ?? !IsOpen;
            if (want == IsOpen) { if (want) UiStack.Instance.Push(new UiEntry { Id = ID, Close = () => Toggle(false) }); return; }
            IsOpen = want;
            if (want)
            {
                v = root.Show<DocScreenView>(ID); if (!v) { IsOpen = false; return; }
                v.CloseClicked -= Hide; v.CloseClicked += Hide;
                UiStack.Instance.Push(new UiEntry { Id = ID, Close = () => Toggle(false) }); Render(true);
            }
            else { UiStack.Instance.Remove(ID); root.Hide(ID); TooltipPresenter.Instance?.Hide(); }
        }
        void Hide() => Toggle(false);
        /// <summary>그 탭으로 연다 (runewords·resonance·runes·reactions·combos)</summary>
        public void ShowTab(string t) { tab = t; if (IsOpen) Render(true); else Toggle(true); }
        static string N(double v) => JsFmt.Num(v);

        public void Render(bool top = false)
        {
            if (!IsOpen || !v) return;
            var p = profile();
            v.SetTitle("도감");
            var d = new Doc();
            int n = Resonance.CodexCount(p), total = Resonance.CodexTotal();
            var next = Resonance.NextMilestone(p);
            d.Bar("", (float)n / total, "");
            d.T(string.Join("  ", Resonance.MILESTONES.Select(m => n >= m.Count ? $"<color=#ffd84a>◆ {N(m.Count)}</color>" : $"<color=#5a5048>◇ {N(m.Count)}</color>")), "Hint").Tip = string.Join("\n", Resonance.MILESTONES.Select(m => $"{N(m.Count)}종: {m.Text}"));
            d.T($"등록 <b>{n}</b> / {total} (고대 주문 + 공명) · 해독 노트 누적 <b>{N(p.Fragments)}</b> · " + (next != null ? $"다음 보상 <b>{N(next.Count)}종</b>: {next.Text}" : "<b>모든 보상 해금</b>"), "Sub");
            var rwFound = GameData.RUNEWORDS.Count(rw => p.Codex.Contains(rw.Id));
            d.Tabs(new[] { ("runewords", $"고대 주문 {rwFound}/{GameData.RUNEWORDS.Count}"), ("resonance", $"주문 공명 {p.Resonances.Count}/{Resonance.RESONANCES.Count}"), ("runes", "석판 사전"), ("reactions", $"상태 반응 {p.Reactions.Count}/{Combat.REACTION_DEFS.Count}"), ("combos", $"조합 {p.Combos.Count}/{CascadeData.COMBOS.Count}"), ("weapons", $"무기 {WeaponCodex.Count(p)}/{WeaponCodex.Total}") }
                .Select(t => new BtnData(t.Item2, () => { tab = t.Item1; Render(true); }) { On = tab == t.Item1 }).ToList());
            if (tab == "runewords") Runewords(d, p);
            else if (tab == "resonance") Resonances(d, p);
            else if (tab == "reactions") Reactions(d, p);
            else if (tab == "combos") Combos(d, p);
            else if (tab == "weapons") WeaponsTab(d, p);
            else Runes(d);
            v.SetBody(d, top);
        }
        static string Dots(int lvl, int n) => string.Concat(Enumerable.Range(0, n).Select(i => i < lvl ? "<color=#ffd84a>●</color>" : "<color=#5a5048>○</color>"));
        static Blk Line(string label, string value, bool open) => Blk.Kv(label, $"<b>{(open ? value : "🔒 ???")}</b>", open ? null : "Locked");
        /// <summary>카드 두 장씩 한 줄 (web .codex-grid 2열)</summary>
        static void Grid(Doc d, List<Blk> cards) { for (int i = 0; i < cards.Count; i += 2) d.Columns(cards.Skip(i).Take(2).ToArray()); }

        void Runewords(Doc d, Profile p)
        {
            d.T("정예·보스가 드랍하는 해독 노트마다 미발견 고대 주문 힌트가 1단계 공개됩니다 (고대 주문을 다 알면 공명 힌트).", "Hint");
            var cards = new List<Blk>();
            foreach (var rw in GameData.RUNEWORDS)
            {
                var known = p.Codex.Contains(rw.Id);
                var lvl = known ? 3 : (int)p.Hints.Get(rw.Id, 0);
                var c = new List<Blk> { Blk.T(known ? rw.Name : "???", "Title"), Blk.T(known ? "<color=#d4af37>✦ 발견</color>" : "힌트 " + Dots(lvl, 3), "Hint"),
                    Line("베이스", Slots.SLOT_NAMES.Get(rw.Slot), lvl >= 1), Line("석판 개수", $"{rw.Sockets}홈", lvl >= 2),
                    Line("석판 순서", string.Join(" → ", rw.Runes.Select(r => $"{GameData.GetRune(r).Glyph} {GameData.GetRune(r).Name}")), lvl >= 3) };
                if (known) { foreach (var e in rw.Effects) c.Add(Blk.T(StatCalc.DescribeRange(e.Stat, e.Value[0], e.Value[1]), "Mod")); c.Add(Blk.T(rw.Description, "Note")); }
                cards.Add(Blk.Card(known ? "Known" : "Normal", c.ToArray()));
            }
            Grid(d, cards);
        }
        void Resonances(Doc d, Profile p)
        {
            d.T("두 고대 주문을 동시에 착용하면 공명이 일어납니다. 처음 발동하면 도감에 등록됩니다.", "Hint");
            var cards = new List<Blk>();
            foreach (var r in Resonance.RESONANCES)
            {
                var known = p.Resonances.Contains(r.Id);
                var lvl = known ? 2 : (int)p.ResonanceHints.Get(r.Id, 0);
                var c = new List<Blk> { Blk.T(known ? $"◈ {r.Name}" : "◇ ???", "Title"), Blk.T(known ? "<color=#d4af37>✦ 발견</color>" : "힌트 " + Dots(lvl, 2), "Hint"),
                    Line("고대 주문 1", GameData.GetRuneword(r.Runewords[0]).Name, lvl >= 1), Line("고대 주문 2", GameData.GetRuneword(r.Runewords[1]).Name, lvl >= 2) };
                if (known) { foreach (var e in r.Effects) c.Add(Blk.T(StatCalc.DescribeEffect(e), "Mod")); c.Add(Blk.T(r.Description, "Note")); }
                cards.Add(Blk.Card(known ? "Known" : "Normal", c.ToArray()));
            }
            Grid(d, cards);
        }
        static readonly Dictionary<string, string> NEED = new Dictionary<string, string> { ["frozen"] = "빙결", ["bleed"] = "출혈", ["burn"] = "화염", ["poison"] = "독", ["stun|staggered"] = "기절·무력화", ["knockdown"] = "넘어짐" };
        static readonly Dictionary<string, string> HIT = new Dictionary<string, string> { ["strong"] = "강한 타격", ["crit"] = "치명타", ["execute"] = "처형 계열", ["trap"] = "함정" };
        void Reactions(Doc d, Profile p)
        {
            d.T("상태끼리 섞으면 반응이 일어납니다. 처음 일으킨 반응은 여기 기록됩니다. 장비·패시브로 반응을 강화할 수 있습니다.", "Hint");
            var cards = new List<Blk>();
            foreach (var r in Combat.REACTION_DEFS)
            {
                var known = p.Reactions.Contains(r.Id);
                var combo = string.Join(" + ", r.Need.Select(x => NEED.TryGetValue(x, out var val) ? val : x).Concat(r.Hit.Select(h => HIT.TryGetValue(h, out var val) ? val : h)));
                cards.Add(Blk.Card(known ? "Known" : "Normal", Blk.T(known ? $"<color={r.Color}>{r.Name}</color>" : "???", "Title"), Blk.T(known ? "<color=#d4af37>✦ 발견</color>" : "아직 일으키지 않음", "Hint"),
                    Line("조합", combo, true), Line("효과", r.Description, known)));
            }
            Grid(d, cards);
        }
        /// <summary>u0.16.0 조합: 모르면 실루엣(■■■) + 힌트, 알면 이름·조건·보너스. 아래에 연쇄 반응 6종</summary>
        void Combos(Doc d, Profile p)
        {
            d.T("한 연쇄 안에서 원소·체인 변형·반응·유물이 맞으면 조합이 터집니다. 처음 터뜨린 조합은 여기 기록됩니다.", "Hint");
            var cards = new List<Blk>();
            foreach (var c in CascadeData.COMBOS)
            {
                var known = p.Combos.Contains(c.Id);
                var sil = new string('■', Math.Max(2, c.Name.Replace(" ", "").Length));
                var b = c.Bonus; var bonus = new List<string>();
                if (b?.DamagePct is double dp) bonus.Add($"연쇄 피해 +{N(dp)}%");
                if (b?.Explode != null) bonus.Add($"{N(b.Explode.Radius)}타일 폭발 {N(b.Explode.Pct)}%");
                if (b?.HealPct is double hp) bonus.Add($"체력 {N(hp)}% 회복");
                if (b?.Mana is double mn) bonus.Add($"기력 +{N(mn)}");
                cards.Add(Blk.Card(known ? "Known" : "Normal", Blk.T(known ? $"<color={c.Color}>{c.Name}</color>" : $"<color=#5a5048>{sil}</color>", "Title"),
                    Blk.T(known ? "<color=#d4af37>✦ 발견</color>" : $"힌트: {c.Hint}", "Hint"),
                    Line("조건", CascadeText.Requirement(c), known), Line("효과", string.Join(" · ", bonus), known)));
            }
            Grid(d, cards);
            d.T("연쇄 반응 — 연쇄 타격이 남긴 상태끼리 만나면 일어난다", "Sub");
            var rc = new List<Blk>();
            foreach (var r in CascadeData.REACTIONS)
                rc.Add(Blk.Card("Normal", Blk.T($"<color={r.Color}>{r.Name}</color>", "Title"), Line("조합", string.Join(" + ", r.Need.Select(CascadeText.StatusName)), true), Line("효과", r.Description, true)));
            Grid(d, rc);
        }
        /// <summary>u0.17.0 무기 도감: 계열마다 형태 5 × 단계 4. 못 찾은 것은 실루엣</summary>
        void WeaponsTab(Doc d, Profile p)
        {
            int n = WeaponCodex.Count(p);
            d.Bar("", WeaponCodex.Total > 0 ? (float)n / WeaponCodex.Total : 0, $"{n}/{WeaponCodex.Total}");
            d.T(string.Join("  ", WeaponCodex.MILESTONES.Select(m => n >= m.Count ? $"<color=#ffd84a>◆ {m.Count} {m.Text}</color>" : $"<color=#5a5048>◇ {m.Count} {m.Text}</color>")), "Hint");
            if (WeaponCodex.Unlocked(p, "startWeapon"))
            {
                var cur = WeaponCodex.StartWeapon(p);
                d.Opts("기본 보급 무기", new[] { new BtnData("기본", () => { p.StartWeapon = null; Render(); }) { On = cur == null } }
                    .Concat(WeaponCodex.StartChoices(p).Select(b => new BtnData(b.Name, () => { p.StartWeapon = b.Id; Render(); }) { On = cur == b.Id })).ToList());
            }
            foreach (var fam in WeaponCodex.All.Select(b => b.WeaponType).Distinct())
            {
                var wt = GameData.WEAPON_TYPES[fam];
                d.T($"{wt.Name} — {WeaponCodex.All.Count(b => b.WeaponType == fam && WeaponCodex.Found(p, b.Id))}/{WeaponCodex.All.Count(b => b.WeaponType == fam)}", "Sub");
                var cells = new List<CellData>();
                foreach (var b in WeaponCodex.All.Where(x => x.WeaponType == fam))
                {
                    var found = WeaponCodex.Found(p, b.Id);
                    var icon = ItemArt.Texture(Items.CreateItem(b.Id, "normal"));
                    cells.Add(new CellData
                    {
                        Icon = found ? icon : ItemArt.Silhouette(icon), Name = found ? b.Name : "???", Count = $"T{b.Tier}", State = found ? "Full" : "Empty",
                        Tip = found ? $"{b.Name} · T{b.Tier} · {(WeaponForms.HandsOf(b) == 2 ? "양손" : "한 손")}\n{b.Hold}\n고정 특성: {b.Implicit?.Text}" : $"미발견 · T{b.Tier} ({wt.Name})",
                    });
                }
                d.Grid(cells, "Gallery");
            }
        }
        void Runes(Doc d)
        {
            var cells = new List<CellData>();
            foreach (var r in GameData.RUNES)
            {
                var it = new RuneItem { RuneId = r.Id, Uid = -1 };
                cells.Add(new CellData { Glyph = r.Glyph, Name = r.Name, State = r.Tier == "greater" ? "Greater" : r.Tier == "middle" ? "Middle" : "Lesser",
                    Hover = pos => TooltipPresenter.Instance?.Show(ItemTooltip.Build(it, ctx()), null, pos), Leave = () => TooltipPresenter.Instance?.Hide() });
            }
            d.Grid(cells, "Runes");
        }
        public void Destroy() { UiStack.Instance.Remove(ID); if (IsOpen) root.Hide(ID); IsOpen = false; }
    }

    public class SkillInfoPresenter
    {
        public const string ID = "skillInfo";
        readonly UiRoot root; readonly GameSession s; readonly Action<EquipItem> onItem; readonly Action<string> sfx;
        DocScreenView v;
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
            ["modN"] = "연쇄 수 +", ["depthBonus"] = "최대 깊이 +", ["falloff"] = "깊이 감소 배율", ["shockedPct"] = "감전 피해%", ["reactionPct"] = "반응 피해%", ["chainChance"] = "반응 연쇄%", ["echoChance"] = "메아리 확률%", ["echoMul"] = "메아리 피해%",
        };
        static string Fmt(double n) => Math.Abs(n - JsMath.Round(n)) < 1e-6 ? JsFmt.Num(JsMath.Round(n)) : JsFmt.Fixed(n, 2);

        public SkillInfoPresenter(UiRoot root, GameSession s, Action<EquipItem> onItem, Action<string> sfx) { this.root = root; this.s = s; this.onItem = onItem; this.sfx = sfx; }
        public void Toggle(bool? on = null)
        {
            IsOpen = on ?? !IsOpen;
            if (IsOpen)
            {
                v = root.Show<DocScreenView>(ID); if (!v) { IsOpen = false; return; }
                v.CloseClicked -= Hide; v.CloseClicked += Hide;
                UiStack.Instance.Remove(ID); UiStack.Instance.Push(new UiEntry { Id = ID, Close = () => Toggle(false) }); Render(true); sfx("ui");
            }
            else { UiStack.Instance.Remove(ID); root.Hide(ID); }
        }
        void Hide() => Toggle(false);
        public void Render(bool top = false)
        {
            if (!IsOpen || !v) return;
            v.SetTitle("스킬 정보");
            var d = new Doc();
            var run = s.Run; var p = s.World.Player; var eqCards = p.EquipCards ?? new JsDict<double>();
            var main = Weapons.MainSkillOf(run.Equipment);
            var ids = new List<string>(); if (main != null) ids.Add(main);
            ids.AddRange(run.Slots.Where(x => x != null)); ids.AddRange(run.Skills.Where(x => GameData.GetSkill(x).Kind == "passive"));
            d.T("기본 수치 → 강화 카드 → 장비 → <b>최종</b>. 장비 줄을 누르면 그 장비를 가방·장비창에서 보여 준다.", "Hint");
            foreach (var id in ids.Distinct())
            {
                var def = GameData.GetSkill(id);
                var card = d.Card();
                var nCards = Skills.CardCount(id, run.Cards);
                var fam = def.Family != null && def.Family != "physical" ? def.Family : null;
                var famPct = fam != null ? Skills.FamilyBonus(fam, run.Cards, p.Stats.ToDict()) : 0;
                var kind = def.Kind == "main" ? "주력" : def.Kind == "passive" ? "패시브" : "액티브";
                card.T($"<mark={SkillArt.ColorCss(id)}55> {SkillArt.Glyph(id)} </mark> <b>{def.Name}</b> <color=#9a917e><size=11>{kind}{(def.Mana > 0 ? $" · 기력 {JsFmt.Num(def.Mana.Value)}" : "")}{(def.Cooldown > 0 ? $" · 재사용 {JsFmt.Num(def.Cooldown.Value)}s" : "")} · 카드 {JsFmt.Num(nCards)}장</size></color>"
                    + (fam != null ? $" <color={Skills.FAMILY_COLORS.Get(fam)}>[{Skills.FAMILY_NAMES.Get(fam)} 계열{(famPct != 0 ? $" +{JsFmt.Num(JsMath.Round(famPct))}%" : "")}]</color>" : ""), "Title");
                var bas = Skills.SkillParams(id, new JsDict<double>(), new JsDict<double>()); var withCards = Skills.SkillParams(id, run.Cards, new JsDict<double>()); var fin = Skills.SkillParams(id, run.Cards, eqCards);
                card.Table("Head", "", "기본", "카드", "장비", "최종");
                foreach (var kv in fin)
                {
                    var k = kv.Key; var c = withCards.Get(k, 0) - bas.Get(k, 0); var e = kv.Value - withCards.Get(k, 0);
                    card.Table(e != 0 ? "Eq" : "Normal", PARAM_NAMES.TryGetValue(k, out var nm) ? nm : k, Fmt(bas.Get(k, 0)), c != 0 ? (c > 0 ? "+" : "") + Fmt(c) : "·", e != 0 ? $"<color=#8fd8ff>{(e > 0 ? "+" : "")}{Fmt(e)}</color>" : "·", $"<b>{Fmt(kv.Value)}</b>");
                }
                var all = new JsDict<double>(run.Cards); foreach (var kv in eqCards) all[kv.Key] = kv.Value;
                var mods = Skills.SkillMods(id, all);
                if (mods.Count > 0) card.T(string.Join("\n", mods.Select(m => $"◆ {m.Card.Name} — {m.Card.Text}{(run.Cards.Get(m.Card.Id, 0) > 0 ? "" : " <color=#8fd8ff>(장비)</color>")}")), "Mods");
                var cl = CascadeText.SkillLines(def);   // u0.16.0 원소·체인 변형·조합 후보
                if (cl.Count > 0) card.T(string.Join("\n", cl), "Mods");
                foreach (var src in ItemSkills.EquipSourcesFor(run.Equipment, id))
                {
                    var it = src.Item;
                    card.T($"⚙ 장비: <b>{src.Item.Name}</b> — {src.Text}", "Link").Click = () => onItem(it);
                }
            }
            // u0.16.0 장착한 유물의 연쇄 동작
            foreach (var kv in run.Equipment)
            {
                var it = kv.Value; if (it?.UniqueId == null || !Items.IsRelic(it)) continue;
                var u = GameData.GetUnique(it.UniqueId);
                var card = d.Card();
                card.T($"<color=#ff5ad0>◆ 유물</color> <b>{u.Name}</b>", "Title");
                card.T(string.Join("\n", CascadeText.Mechanics(u)), "Mods");
            }
            v.SetBody(d, top);
        }
        public void Destroy() { UiStack.Instance.Remove(ID); if (IsOpen) root.Hide(ID); IsOpen = false; }
    }
}
