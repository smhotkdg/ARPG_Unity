// web ui/Tooltip.ts 이식: 아이템 툴팁 내용(리치 텍스트 줄) + 장착 비교. 화면 표시는 TooltipPresenter → TooltipView.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime.UI
{
    /// <summary>툴팁이 보는 상태 (판 중: Run 있음, 베이스캠프: Run 없음)</summary>
    public class ItemCtx
    {
        public Profile Profile; public RunState Run; public Equipment Equipment; public double Level = 1;
        public Func<string, string> KeyOf = a => a;
        /// <summary>지금 가진 스킬: 판 중이면 주력 + 얻은 스킬, 베이스캠프면 반입 무기의 주력만</summary>
        public HashSet<string> Owned(Equipment eq = null)
        {
            var inRun = Run != null && (eq == null || eq == Run.Equipment);
            var e = eq ?? Equipment;
            var main = e?.Get("weapon") != null ? Weapons.MainSkillOf(e) : null;
            var s = new HashSet<string>(); if (main != null) s.Add(main);
            if (inRun) foreach (var k in Run.Skills) s.Add(k);
            return s;
        }
    }
    public class TooltipOpts { public bool Compare; public string Hint; public Equipment Equipment; public double? Level; public List<string> Extra; }

    public static class ItemTooltip
    {
        static readonly Dictionary<string, string> TRIG = new Dictionary<string, string> { ["hit"] = "적중", ["struck"] = "피격", ["kill"] = "처치", ["dash"] = "구르기", ["potion"] = "구급 상자 사용" };
        static readonly Dictionary<string, string> TIER_NAMES = new Dictionary<string, string> { ["lesser"] = "하급", ["middle"] = "중급", ["greater"] = "상급" };
        static Dictionary<string, AffixDef> affixMeta;
        const string OWN = "<color=#9fe39f><size=10>보유 중</size></color>", NOOWN = "<color=#9a917e><size=10>미보유 — 3지선다에서 얻으면 적용</size></color>";

        static string SkIc(string id, bool dim = false)
        {
            string color = "#888888"; try { color = GameData.GetSkill(id).Color ?? color; } catch { }
            return $"<color={(dim ? "#777777" : color)}>{SkillArt.Glyph(id)}</color>";
        }
        static string T(string g, Dictionary<string, string> d) => g != null && d.TryGetValue(g, out var v) ? v : g;

        /// <summary>스킬과 연결된 옵션 한 줄</summary>
        static List<(string cls, string text)> Linked(Effect e, HashSet<string> owned, string cls)
        {
            if (e.Stat == "procChance" && e.Proc != null)
            {
                var sk = GameData.GetSkill(e.Proc.Skill);
                return new List<(string, string)> { (cls + " link", $"{SkIc(sk.Id)} {T(e.Proc.Trigger, TRIG)} 시 {JsFmt.Num(e.Value)}% 확률로 <b>{sk.Name}</b> 발동"), ("tt-proc-desc", Skills.DescribeSkill(sk.Id)) };
            }
            if (e.Stat == "convertPct" && e.Convert != null)
            {
                var who = e.Convert.Skill == "all" ? "모든" : e.Convert.Skill == "melee" ? "근접" : e.Convert.Skill == "ranged" ? "원거리·총기" : GameData.GetSkill(e.Convert.Skill).Name;
                var fire = e.Convert.To == "fire";
                return new List<(string, string)> { (cls, $"{who} 피해의 {JsFmt.Num(e.Value)}%를 <b><color={(fire ? "#ff9a50" : "#9fd8ff")}>{(fire ? "화염" : "냉기")}</color></b>으로 변환 <color=#9a917e><size=10>(석판·주문의 속성 효과와 연동)</size></color>") };
            }
            if (e.Stat == "grantVariant" && e.Grant != null)
            {
                if (ItemSkills.SPECIAL_GRANTS.TryGetValue(e.Grant, out var sg)) return new List<(string, string)> { (cls + " link", $"✦ {sg}") };
                var c = GameData.CARDS.FirstOrDefault(x => x.Id == e.Grant); if (c == null) return null;
                var own = owned.Contains(c.Skill);
                return new List<(string, string)> { (cls + " link" + (own ? "" : " off"), $"{SkIc(c.Skill, !own)} <b>{GameData.GetSkill(c.Skill).Name}</b> 변형: {c.Name} — {c.Text} {(own ? OWN : NOOWN)}") };
            }
            return null;
        }

        /// <summary>툴팁 줄 (클래스, 리치 텍스트)</summary>
        /// <summary>u0.21.0 세트 툴팁: 조각 효과(굴림 범위) · 세트 이름(입은 수/전체) · 조각 목록(입은 것 초록) · 보너스(열린 것 초록)</summary>
        static void SetLines(EquipItem it, Equipment eq, Action<string, string> add)
        {
            var piece = Sets.Piece(it.SetId); var set = Sets.SetOf(it.SetId); if (piece == null || set == null) return;
            const string ON = "#46d84a", OFF = "#7a7268";
            var pe = Sets.PieceEffects(it); var mul = it.Ancient == true ? Ancient.Mul : 1;
            for (int i = 0; i < pe.Count; i++)
            {
                var v = piece.Effects[i].Value;
                add("tt-mod unique", $"<color={ON}>{StatCalc.DescribeEffect(pe[i])}</color> <color=#9a917e><size=10>[{JsFmt.Num(JsMath.Round(v[0] * mul))}–{JsFmt.Num(JsMath.Round(v[v.Length - 1] * mul))}]</size></color>");
            }
            var counts = Sets.Counts(eq); var n = counts.TryGetValue(set.Id, out var c) ? c : 0;
            var worn = new HashSet<string>();
            if (eq != null) foreach (var sl in Slots.SLOTS) { var e = eq.Get(sl); if (e?.SetId != null) worn.Add(e.SetId); }
            add("tt-mod unique", $"<color={ON}><b>{set.Name}</b></color> <color=#9a917e>({n}/{set.Pieces.Count} 착용)</color>");
            foreach (var p in set.Pieces) add("tt-mod unique", $"<size=11><color={(worn.Contains(p.Id) ? ON : OFF)}>  {(worn.Contains(p.Id) ? "●" : "○")} {p.Name}</color></size>");
            foreach (var b in set.Bonuses.OrderBy(x => x.Key))
            {
                var on = int.TryParse(b.Key, out var need) && n >= need;
                add("tt-mod unique", $"<size=11><color={(on ? ON : OFF)}>({b.Key}개) {string.Join(" · ", b.Value.Select(StatCalc.DescribeEffect))}</color></size>");
            }
            if (!string.IsNullOrEmpty(set.Flavor)) add("tt-flavor", $"\"{set.Flavor}\"");
        }

        public static List<(string cls, string text)> Lines(Item item, ItemCtx ctx, TooltipOpts opts = null)
        {
            opts = opts ?? new TooltipOpts();
            var h = new List<(string, string)>();
            void Add(string cls, string t) => h.Add((cls, t));
            var ck = Items.ItemColorKey(item); var color = LootModel.RarityCss(ck);
            Add("tt-name", $"<color={color}>{Items.ItemDisplayName(item)}</color>");
            if (item is RuneItem ri)
            {
                var r = GameData.GetRune(ri.RuneId);
                Add("tt-sub", $"{T(r.Tier, TIER_NAMES)} 석판 · 순번 {JsFmt.Num(r.Order)} · {r.NameEn} {r.Glyph}");
                if (!string.IsNullOrEmpty(r.Lore)) Add("tt-flavor", r.Lore);
                Add("tt-sec", "무기"); foreach (var e in r.Weapon) Add("tt-mod", StatCalc.DescribeEffect(e));
                Add("tt-sec", "방어구 (모자·작업복·보조구·장갑)"); foreach (var e in r.Armor) Add("tt-mod", StatCalc.DescribeEffect(e));
                Add("tt-hint", "각인 홈이 있는 일반 아이템에 끌어다 놓아 장착 (빼낼 수 없음)");
                return h;
            }
            if (item is ConsumableItem ci)
            {
                if (ci.Cid == "identify_scroll") { Add("tt-sub", "소모품"); Add("tt-mod", "미감정 레어 장비 하나를 바로 감정한다."); Add("tt-hint", "미감정 아이템 위로 끌어다 놓아 사용"); }
                else { Add("tt-sub", $"{JsFmt.Num(ci.Tier ?? 0)}등급 봉인된 석관 · 가방 2×2"); Add("tt-mod", "베이스캠프의 <b>도박 › 봉인된 석관</b>에서 골드를 내고 연다."); Add("tt-hint", "죽으면 잃는다 — 안전 주머니에 넣으면 지킬 수 있다"); }
                return h;
            }
            var it = (EquipItem)item;
            var b = GameData.GetBase(it.BaseId);
            var rarityName = it.Runeword != null ? "고대 주문" : Items.IsRelic(it) ? Items.RARITY_NAMES.Get("relic") : Items.RARITY_NAMES.Get(it.Rarity);
            var q = GameData.GetQuality(it.Quality);
            var wt = b.WeaponType != null ? GameData.WEAPON_TYPES.Get(b.WeaponType) : null;
            Add("tt-sub", $"{b.Name} · {(wt != null ? wt.Name + (b.Form != null ? $" · {WeaponForms.FormName(b.Form)} T{b.Tier}" : "") + (Weapons.IsTwoHanded(it) ? " (양손)" : "") : Slots.SLOT_NAMES.Get(b.Slot))} · {rarityName}");
            if (b.Implicit?.Text != null) Add("tt-mod unique", $"고정 특성: {b.Implicit.Text}");   // u0.17.0
            var owned = ctx.Owned(opts.Equipment);
            if (it.MainSkill != null)
            {
                var ms = GameData.GetSkill(it.MainSkill);
                Add("tt-main", $"{SkIc(ms.Id)} 주력: <b>{ms.Name}</b>{(it.MainRerolls > 0 ? $" <color=#9a917e><size=10>(재굴림 {it.MainRerolls})</size></color>" : "")}");
                Add("tt-main-desc", Skills.DescribeSkill(it.MainSkill));
                if (ms.Family != null && ms.Family != "physical") Add("tt-fam", $"<color={Skills.FAMILY_COLORS.Get(ms.Family)}>{Skills.FAMILY_NAMES.Get(ms.Family)} 계열</color>");
            }
            Add("tt-quality q-" + q.Id, $"품질: {(string.IsNullOrEmpty(q.Name) ? "일반" : q.Name)}{(q.StatMul != 1 ? $" (기본 스탯 ×{JsFmt.Num(q.StatMul)})" : "")}{(q.SocketBonus != 0 ? $" · 최대 각인 홈 +{JsFmt.Num(q.SocketBonus)}" : "")}");
            var bsList = StatCalc.BaseStats(it); var bs = new Dictionary<string, double>(); foreach (var s in bsList) bs[s.Stat] = s.Value;
            if (b.Slot == "weapon") { Add("tt-base", $"피해: {JsFmt.Num(bs.GetValueOrDefault("minDamage"))} - {JsFmt.Num(bs.GetValueOrDefault("maxDamage"))}"); Add("tt-base", $"초당 공격: {JsFmt.Num(bs.GetValueOrDefault("attackSpeed"))}"); }
            else if (bs.ContainsKey("armor")) Add("tt-base", $"방어도: {JsFmt.Num(bs["armor"])}");
            if (b.PotionSlots > 0) Add("tt-base", $"구급 상자 칸 {b.PotionSlots} <color=#9a917e><size=10>(주운 구급 상자를 보관 → {ctx.KeyOf("potion")}로 사용)</size></color>");
            foreach (var s in bsList) if (!new[] { "minDamage", "maxDamage", "attackSpeed", "armor" }.Contains(s.Stat)) Add("tt-base", StatCalc.DescribeEffect(s));
            if (it.Rarity == "normal" && it.Runeword == null) Add("tt-base dim", $"최대 각인 홈 {Items.MaxSocketsFor(it)}");
            if (it.Unid == true) Add("tt-unid", "미감정 — 옵션 숨김 (감정 전엔 기본 스탯만 적용)\n탈출 후 감정되거나, 현장 감정 키트로 바로 감정");
            if (it.Corrupted == true) Add("tt-corrupt", "저주받음 — 대장간·재각인 불가");
            if (it.Bought == true) Add("tt-supply", "보급관에게 산 물건 — 수집가 납품 불가");
            if (it.Supply == true) Add("tt-supply", "보급품 — 가치 없음 · 판매·분해·납품·기증 불가\n<color=#9a917e><size=10>창고에 둘 수 없고, 탈출하면 장착 중이 아닌 보급품은 반납된다</size></color>");
            if (affixMeta == null) { affixMeta = new Dictionary<string, AffixDef>(); foreach (var a in GameData.AFFIXES) affixMeta[a.Id] = a; }
            foreach (var a in it.Affixes)
            {
                affixMeta.TryGetValue(a.AffixId ?? "", out var meta);
                var lk = Linked(new Effect { Stat = a.Stat, Value = a.Value, Proc = meta?.Proc, Convert = meta?.Convert }, owned, "tt-mod");
                if (lk != null) h.AddRange(lk); else Add("tt-mod", StatCalc.DescribeEffect(new Effect(a.Stat, a.Value)));
            }
            foreach (var sm in new[] { it.SkillMod, it.SkillMod2 })
            {
                if (sm == null) continue;
                var c = GameData.CARDS.FirstOrDefault(x => x.Id == sm.Card); var own = c != null && owned.Contains(c.Skill);
                Add("tt-mod skillmod link" + (own ? "" : " off"), $"{(c != null ? SkIc(c.Skill, !own) : "✦")} {Skills.DescribeCard(sm.Card, sm.Stacks)} {(c != null ? (own ? OWN : NOOWN) : "")}");
            }
            if (it.Ancient == true) Add("tt-mod unique", $"<color=#ffd36a><b>고대의</b> — 모든 고유 수치 ×{JsFmt.Num(Ancient.Mul)}</color>");   // u0.21.0
            if (it.UniqueId != null)
            {
                var u = GameData.GetUnique(it.UniqueId);
                var ue = Items.UniqueEffects(it);   // u0.21.0 굴림값 (범위는 작게)
                for (int ui = 0; ui < ue.Count; ui++)
                {
                    var e = ue[ui]; var rg = Items.UniqueRange(it, ui);
                    var rt = rg != null ? $" <color=#9a917e><size=10>[{JsFmt.Num(rg.Value.lo)}–{JsFmt.Num(rg.Value.hi)}]</size></color>" : "";
                    var lk = Linked(e, owned, "tt-mod unique"); if (lk != null) h.AddRange(lk); else Add("tt-mod unique", StatCalc.DescribeEffect(e) + rt);
                }
                foreach (var line in CascadeText.Mechanics(u)) Add("tt-mod unique", line);   // u0.16.0 연쇄 동작·조합
                Add("tt-flavor", $"\"{u.Flavor}\"");
            }
            if (it.SetId != null) SetLines(it, opts.Equipment ?? ctx.Equipment, Add);   // u0.21.0 세트
            if (it.Sockets > 0)
                foreach (var r in it.Socketed) { var rd = GameData.GetRune(r); foreach (var e in (b.Slot == "weapon" ? rd.Weapon : rd.Armor)) Add("tt-mod rune", $"{rd.Name}: {StatCalc.DescribeEffect(e)}"); }
            if (it.Runeword != null)
            {
                var rw = GameData.GetRuneword(it.Runeword);
                Add("tt-rw", $"'{string.Join(" · ", rw.Runes.Select(r => GameData.GetRune(r).Name))}'");
                for (int i = 0; i < rw.Effects.Count; i++)
                {
                    var e = rw.Effects[i];
                    var v = it.RwRolls != null && i < it.RwRolls.Count ? it.RwRolls[i] : e.Value[0];
                    var (lo, hi) = Runewords.RollRange(it, i);
                    var range = lo != e.Value[0] ? $"{JsFmt.Num(e.Value[0])}~{JsFmt.Num(hi)}, 하한 {JsFmt.Num(lo)}" : $"{JsFmt.Num(lo)}~{JsFmt.Num(hi)}";
                    Add("tt-mod rw" + (v >= hi ? " max" : ""), $"{StatCalc.DescribeEffect(new Effect(e.Stat, v))} <color=#9a917e><size=10>[{range}]</size></color>");
                }
                if (Runewords.IsPerfectRuneword(it)) Add("tt-perfect", "✦ 완벽 ✦");
                var eq = opts.Equipment ?? ctx.Equipment;
                var worn = new HashSet<string>(eq.Values.Where(x => x?.Runeword != null).Select(x => x.Runeword));
                foreach (var r in Resonance.ResonancesOf(rw.Id))
                {
                    var other = r.Runewords.First(x => x != rw.Id);
                    var active = worn.Contains(rw.Id) && worn.Contains(other) && eq.Values.Any(x => x?.Uid == it.Uid);
                    var known = ctx.Profile.Resonances.Contains(r.Id);
                    var hint = ctx.Profile.ResonanceHints.Get(r.Id, 0);
                    if (active) Add("tt-res on", $"◈ 공명 활성: {r.Name} — {r.Description}");
                    else if (known) Add("tt-res", $"◇ 공명: {r.Name} (+ {GameData.GetRuneword(other).Name})");
                    else if (hint > 0) Add("tt-res", "◇ 미지의 공명이 있다…");
                }
            }
            var links = ItemSkills.ItemSkillLinks(it).Where(l => l.Kind != "main").ToList();
            if (links.Count > 0)
            {
                var ids = links.Select(l => l.Skill).Distinct();
                Add("tt-links", "이 장비가 강화하는 스킬: " + string.Join(" ", ids.Select(id => { var on = owned.Contains(id) || GameData.GetSkill(id).Kind == "proc"; return $"<color={(on ? "#e8e0cc" : "#7a7268")}>{SkIc(id, !on)} {GameData.GetSkill(id).Name}</color>"; })));
            }
            var rl = RightClick.RcLinks(it);
            if (rl.Count > 0)
            {
                var eq0 = opts.Equipment ?? ctx.Equipment; var wpn = eq0.Get("weapon");
                var cur = RightClick.RcActionFor(eq0, Weapons.WeaponTypeOf(wpn), wpn != null && Weapons.IsTwoHanded(wpn));
                Add("tt-links", "이 장비가 강화하는 우클릭 행동: " + string.Join(" ", rl.Select(l => l.Action).Distinct().Select(a => $"<color={(a == cur || a == "dig" ? "#e8e0cc" : "#7a7268")}>{RightClick.RC_GLYPH.Get(a)} {RightClick.RC_NAMES.Get(a)}</color>")));
            }
            if (opts.Compare)
            {
                var eq = opts.Equipment ?? ctx.Equipment;
                var level = opts.Level ?? ctx.Level;
                var es = Slots.EquipSlotFor(b.Slot, eq);
                var cur = eq.Get(es);
                if (cur?.Uid != it.Uid)
                {
                    var before = StatCalc.ComputeStats(new StatInput { Level = level, Equipment = eq });
                    var next = new Equipment(eq); next[es] = it;
                    var after = StatCalc.ComputeStats(new StatInput { Level = level, Equipment = next });
                    var diff = StatCalc.DiffStats(before, after);
                    Add("tt-cmp-title", cur != null ? $"장착 중인 '{cur.Name}' 대비" : "장착 시 (빈 슬롯)");
                    // u0.17.0 무기 형태 비교: 형태·단계·손 수·고정 특성이 어떻게 바뀌는지
                    if (b.Slot == "weapon" && cur != null)
                    {
                        var cb = GameData.GetBase(cur.BaseId);
                        if (cb.Form != null || b.Form != null)
                        {
                            Add("tt-cmp", $"형태: {WeaponForms.Describe(cb) ?? cb.Name} → <b>{WeaponForms.Describe(b) ?? b.Name}</b>");
                            if (cb.Tier != b.Tier && cb.Tier.HasValue && b.Tier.HasValue) Add("tt-cmp " + (b.Tier > cb.Tier ? "up" : "down"), $"<color={(b.Tier > cb.Tier ? "#7fe07f" : "#ff7070")}>단계 T{cb.Tier} → T{b.Tier}</color>");
                            if (cb.Implicit?.Text != b.Implicit?.Text) Add("tt-cmp", $"고정 특성: <color=#9a917e>{cb.Implicit?.Text ?? "없음"}</color> → {b.Implicit?.Text ?? "없음"}");
                        }
                    }
                    if (diff.Count == 0) Add("tt-cmp", "변화 없음");
                    foreach (var d in diff)
                    {
                        Func<double, string> f = d.Fmt ?? (n => JsFmt.Num(n));
                        var up = d.Delta > 0;
                        Add("tt-cmp " + (up ? "up" : "down"), $"<color={(up ? "#7fe07f" : "#ff7070")}>{d.Label} {(up ? "▲" : "▼")} {(up ? "+" : "")}{f(d.Delta)}</color> <color=#9a917e><size=10>({f(d.Before)} → {f(d.After)})</size></color>");
                    }
                }
            }
            if (opts.Extra != null && opts.Extra.Count > 0) { Add("tt-cmp-title", "이 무기로 바꾸면"); foreach (var l in opts.Extra) Add("tt-swap", l); }
            if (!string.IsNullOrEmpty(opts.Hint)) Add("tt-hint", opts.Hint);
            return h;
        }

        /// <summary>줄 클래스(tt-…) → 툴팁 문서의 글줄 모양 이름</summary>
        public static string StyleOf(string cls)
        {
            var parts = cls.Split(' '); var b = parts[0].StartsWith("tt-") ? parts[0].Substring(3) : parts[0];
            bool Has(string x) => System.Array.IndexOf(parts, x) >= 0;
            switch (b)
            {
                case "mod": return Has("off") ? "ModOff" : Has("max") ? "RwMax" : Has("rw") ? "Rw" : Has("rune") ? "Rune" : Has("unique") ? "Unique" : "Mod";
                case "base": return Has("dim") ? "Dim" : "Base";
                case "res": return Has("on") ? "ResOn" : "Res";
                case "quality": return "Quality";
                case "rw": return "RwName";
            }
            return string.Concat(b.Split('-').Select(x => x.Length > 0 ? char.ToUpperInvariant(x[0]) + x.Substring(1) : x));
        }
        /// <summary>툴팁 문서 (큰 아이콘은 따로: Icon)</summary>
        public static Doc Build(Item item, ItemCtx ctx, TooltipOpts opts = null)
        {
            var d = new Doc();
            foreach (var (cls, text) in Lines(item, ctx, opts)) d.T(text, StyleOf(cls));
            return d;
        }
        public static ItemCellData Icon(Item item, ItemCtx ctx) => item is EquipItem ? ItemArt.Cell(item, Mathf.Round(ItemArt.CELL * 1.5f), true, ctx.Profile.Settings) : null;
    }
}
