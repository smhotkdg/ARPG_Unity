// stats.ts — 스탯 계산은 이 모듈에서만 (computeStats, diffStats, xpToNext)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Game.Core
{
    public class Stats
    {
        public double MinDamage, MaxDamage, AttacksPerSecond;
        public double DamagePct, FireDamage, ColdDamage;
        public double MaxHp, MaxMana, HpRegen, ManaRegen, LifeOnKill;
        public double Armor, DamageReduction, FireRes, ColdRes;
        public double MoveSpeed, MoveSpeedPct, AttackSpeedPct;
        public double GoldFind, MagicFind, BleedChance, ReflectPct;
        public double CritChance, CritDamage, FireExplodeChance, FreezeOnHitChance, SlowOnHit;
        public double FrostShardOnKill, LowHpDamagePct, ManaOnKill, DamageReductionPct, UniqueFind;
        public double CursedDamagePct, XpPct, ItemQuantity, CooldownReduction, SkillDamagePct;
        public double HailstormOnKill, LightLanceChance, HealAura, MainSkillDamagePct, LanternSlow;
        public double DashDistancePct, DashCdPct, DashEmpowerPct, DashShockwave;
        public double PotionHealPct, PotionHastePct, PotionManaPct, MeleeSkillDamagePct, RangedSkillDamagePct;
        public double ManaGenPct, StaggerPct, ShatterDamagePct, ArterialDamagePct, ToxicBlastDamagePct, ExecCritDamagePct;
        public double FireSkillPct, ColdSkillPct, PoisonSkillPct, BleedSkillPct, EarthSkillPct, LightSkillPct, CurseSkillPct;
        public double ParryHealPct, BlockDrPct, LightDamagePct, OilEfficiencyPct, ChargeStaggerPct, ChargeSpeedPct;
        public double PullStunSec, PullCdPct, AimCritDamagePct, KickPushPct, DigLuckPct;
        /// <summary>활성 주문 공명 id</summary>
        public List<string> Resonances = new List<string>();

        static Dictionary<string, FieldInfo> fields = typeof(Stats).GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(f => f.FieldType == typeof(double)).ToDictionary(f => char.ToLowerInvariant(f.Name[0]) + f.Name.Substring(1), f => f);
        /// <summary>stats[key] (TS 키 이름: 'maxHp' …). 없는 키는 null (undefined)</summary>
        public double? Get(string key) => fields.TryGetValue(key, out var f) ? (double)f.GetValue(this) : (double?)null;
        /// <summary>Record&lt;string, number&gt;로 보기 (familyBonus 등)</summary>
        public JsDict<double> ToDict() { var d = new JsDict<double>(); foreach (var kv in fields) d[kv.Key] = (double)kv.Value.GetValue(this); return d; }
    }

    public class StatInput
    {
        public double Level;
        public Equipment Equipment = new Equipment();
        /// <summary>전투 함성 등 일시 효과</summary>
        public List<Effect> Buffs;
    }

    public class StatDiff { public string Label; public double Before, After, Delta; public Func<double, string> Fmt; }

    public static class StatCalc
    {
        public static class PLAYER_BASE
        {
            public const double maxHp = 130, maxMana = 50, hpRegen = 1.4, critChance = 5, critDamage = 50, moveSpeed = 5.0;
            public static double manaRegen = (double)Db.Raw("combat")["resource"]["manaRegen"];
            public const double unarmedMin = 1, unarmedMax = 3, unarmedAttackSpeed = 1.3;
        }
        public const double RES_CAP = 75;
        /// <summary>기본 스탯 상한</summary>
        public const double CAP_DamageReductionPct = 50, CAP_CooldownReduction = 40;

        static Dictionary<string, AffixDef> affixMap = GameData.AFFIXES.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.Last());
        static AffixDef AffixById(string id) => id != null && affixMap.TryGetValue(id, out var a) ? a : null;

        /// <summary>품질이 반영된 베이스 스탯 (피해·방어도에 배율, 공격 속도는 그대로)</summary>
        public static List<Effect> BaseStats(EquipItem item)
        {
            var mul = GameData.GetQuality(item.Quality).StatMul;
            return GameData.GetBase(item.BaseId).Stats.Select(e => e.Stat == "attackSpeed" ? e : new Effect(e.Stat, JsMath.Round(e.Value * mul))).ToList();
        }
        /// <summary>고대 주문 효과 (굴린 값, 없으면 범위 하한)</summary>
        public static List<Effect> RunewordEffects(EquipItem item)
        {
            if (string.IsNullOrEmpty(item.Runeword)) return new List<Effect>();
            return GameData.GetRuneword(item.Runeword).Effects.Select((e, i) =>
                new Effect(e.Stat, item.RwRolls != null && i < item.RwRolls.Count ? item.RwRolls[i] : e.Value[0])).ToList();
        }

        /// <summary>아이템 하나가 주는 모든 효과 (베이스 + 옵션 + 유니크 + 석판 + 고대 주문)</summary>
        public static List<Effect> ItemEffects(EquipItem item)
        {
            var b = GameData.GetBase(item.BaseId);
            var outL = BaseStats(item);
            foreach (var a in item.Affixes)
            {
                var def = !string.IsNullOrEmpty(a.AffixId) ? AffixById(a.AffixId) : null;
                outL.Add(new Effect(a.Stat, a.Value) { Proc = def?.Proc, Convert = def?.Convert });
            }
            if (!string.IsNullOrEmpty(item.UniqueId)) outL.AddRange(Items.UniqueEffects(item));   // u0.21.0 굴림·고대의
            if (!string.IsNullOrEmpty(item.SetId)) outL.AddRange(Sets.PieceEffects(item));   // u0.21.0 세트 조각
            if (b.Implicit?.Stats != null) outL.AddRange(b.Implicit.Stats);   // u0.17.0 무기 고정 특성
            var weaponTable = b.Slot == "weapon";
            foreach (var r in item.Socketed) outL.AddRange(weaponTable ? GameData.GetRune(r).Weapon : GameData.GetRune(r).Armor);
            outL.AddRange(RunewordEffects(item));
            return outL;
        }

        static string[] WEAPON_BASE_KEYS = { "minDamage", "maxDamage", "attackSpeed" };

        public static JsDict<double> SumEffects(IEnumerable<Effect> effects)
        {
            var s = new JsDict<double>();
            foreach (var e in effects) s[e.Stat] = s.Get(e.Stat, 0) + e.Value;
            return s;
        }

        public static Stats ComputeStats(StatInput input)
        {
            var level = input.Level; var equipment = input.Equipment ?? new Equipment();
            var weapon = equipment.Get("weapon");
            var all = new List<Effect>();
            var wt = weapon != null ? GameData.GetBase(weapon.BaseId).WeaponType : null;
            var twoHanded = weapon != null && !string.IsNullOrEmpty(wt) && Weapons.IsTwoHanded(weapon);
            foreach (var slot in Slots.SLOTS)
            {
                var it = equipment.Get(slot);
                if (it == null) continue;
                if (slot == "shield" && twoHanded) continue;   // 양손 무기면 보조구 무효
                foreach (var e in ItemEffects(it))
                {
                    if (slot == "weapon" && WEAPON_BASE_KEYS.Contains(e.Stat)) continue;
                    all.Add(e);
                }
            }
            if (input.Buffs != null) all.AddRange(input.Buffs);
            all.AddRange(Sets.ActiveBonuses(equipment));   // u0.21.0 세트 보너스
            var res = Resonance.ActiveResonances(equipment);
            foreach (var r in res) all.AddRange(r.Effects);
            var per = GameData.SKILL_CONFIG.PerLevel;
            var lv = Math.Max(0, level - 1);
            all.Add(new Effect("maxHp", per.MaxHp * lv)); all.Add(new Effect("maxMana", per.MaxMana * lv)); all.Add(new Effect("damagePct", per.DamagePct * lv));
            var s = SumEffects(all);
            double v(string k) => s.Get(k, 0);

            double baseMin = PLAYER_BASE.unarmedMin, baseMax = PLAYER_BASE.unarmedMax, baseAps = PLAYER_BASE.unarmedAttackSpeed;
            if (weapon != null)
            {
                var ws = SumEffects(BaseStats(weapon));
                baseMin = ws.ContainsKey("minDamage") ? ws["minDamage"] : baseMin;
                baseMax = ws.ContainsKey("maxDamage") ? ws["maxDamage"] : baseMax;
                baseAps = ws.ContainsKey("attackSpeed") ? ws["attackSpeed"] : baseAps;
            }
            var dmgMul = 1 + v("damagePct") / 100;
            var minDamage = Math.Max(1, JsMath.Round((baseMin + v("flatDamage") + v("minDamage")) * dmgMul));
            var maxDamage = Math.Max(minDamage, JsMath.Round((baseMax + v("flatDamage") + v("maxDamage")) * dmgMul));
            var armor = Math.Max(0, v("armor"));
            return new Stats
            {
                MinDamage = minDamage, MaxDamage = maxDamage,
                AttacksPerSecond = Round2(baseAps * Math.Max(0.3, 1 + v("attackSpeedPct") / 100)),
                DamagePct = v("damagePct"),
                FireDamage = v("fireDamage"), ColdDamage = v("coldDamage"),
                MaxHp = JsMath.Round(PLAYER_BASE.maxHp + v("maxHp")),
                MaxMana = JsMath.Round(PLAYER_BASE.maxMana + v("maxMana")),
                HpRegen = Round2((PLAYER_BASE.hpRegen + v("hpRegen")) * (1 + v("hpRegenPct") / 100) + v("healAura")),
                ManaRegen = Round2(PLAYER_BASE.manaRegen + v("manaRegen")),
                LifeOnKill = v("lifeOnKill"),
                Armor = armor, DamageReduction = ArmorReduction(armor),
                FireRes = Math.Min(RES_CAP, v("fireRes") + v("allRes")), ColdRes = Math.Min(RES_CAP, v("coldRes") + v("allRes")),
                MoveSpeedPct = v("moveSpeedPct"), AttackSpeedPct = v("attackSpeedPct"),
                MoveSpeed = Round2(PLAYER_BASE.moveSpeed * Math.Max(0.5, 1 + v("moveSpeedPct") / 100)),
                GoldFind = v("goldFind"), MagicFind = v("magicFind"),
                BleedChance = Math.Min(100, v("bleedChance")), ReflectPct = v("reflectPct"),
                CritChance = Math.Min(75, PLAYER_BASE.critChance + v("critChance")), CritDamage = PLAYER_BASE.critDamage + v("critDamage"),
                FireExplodeChance = v("fireExplodeChance"), FreezeOnHitChance = v("freezeOnHitChance"), SlowOnHit = v("slowOnHit") > 0 ? 1 : 0,
                FrostShardOnKill = Math.Min(100, v("frostShardOnKill")), LowHpDamagePct = v("lowHpDamagePct"), ManaOnKill = v("manaOnKill"),
                DamageReductionPct = Math.Min(CAP_DamageReductionPct, v("damageReductionPct")), UniqueFind = v("uniqueFind"),
                CursedDamagePct = v("cursedDamagePct"), XpPct = v("xpPct"), ItemQuantity = v("itemQuantity"),
                CooldownReduction = Math.Min(CAP_CooldownReduction, v("cooldownReduction")), SkillDamagePct = v("skillDamagePct"),
                HailstormOnKill = Math.Min(100, v("hailstormOnKill")), LightLanceChance = Math.Min(100, v("lightLanceChance")), HealAura = v("healAura"),
                MainSkillDamagePct = v("mainSkillDamagePct"), LanternSlow = v("lanternSlow"),
                DashDistancePct = v("dashDistancePct"), DashCdPct = Math.Min(60, v("dashCdPct")), DashEmpowerPct = v("dashEmpowerPct"), DashShockwave = v("dashShockwave"),
                PotionHealPct = v("potionHealPct"), PotionHastePct = v("potionHastePct"), PotionManaPct = v("potionManaPct"),
                MeleeSkillDamagePct = v("meleeSkillDamagePct"), RangedSkillDamagePct = v("rangedSkillDamagePct"),
                ManaGenPct = v("manaGenPct"), StaggerPct = v("staggerPct"),
                ShatterDamagePct = v("shatterDamagePct"), ArterialDamagePct = v("arterialDamagePct"), ToxicBlastDamagePct = v("toxicBlastDamagePct"), ExecCritDamagePct = v("execCritDamagePct"),
                FireSkillPct = v("fireSkillPct"), ColdSkillPct = v("coldSkillPct"), PoisonSkillPct = v("poisonSkillPct"), BleedSkillPct = v("bleedSkillPct"),
                EarthSkillPct = v("earthSkillPct"), LightSkillPct = v("lightSkillPct"), CurseSkillPct = v("curseSkillPct"),
                ParryHealPct = v("parryHealPct"), BlockDrPct = Math.Min(20, v("blockDrPct")), LightDamagePct = v("lightDamagePct"), OilEfficiencyPct = Math.Min(60, v("oilEfficiencyPct")),
                ChargeStaggerPct = v("chargeStaggerPct"), ChargeSpeedPct = Math.Min(60, v("chargeSpeedPct")), PullStunSec = v("pullStunSec"), PullCdPct = Math.Min(50, v("pullCdPct")),
                AimCritDamagePct = v("aimCritDamagePct"), KickPushPct = v("kickPushPct"), DigLuckPct = Math.Min(60, v("digLuckPct")),
                Resonances = res.Select(r => r.Id).ToList(),
            };
        }

        /// <summary>방어도 → 물리 피해 감소율 (최대 60%)</summary>
        public static double ArmorReduction(double armor) => Math.Min(0.6, armor / (armor + 90));

        public static double Round2(double n) => JsMath.Round(n * 100) / 100;

        public class CompareKey { public string Key, Label; public Func<double, string> Fmt; public CompareKey(string k, string l, Func<double, string> f = null) { Key = k; Label = l; Fmt = f; } }
        /// <summary>비교 툴팁용: 장착 교체 시 스탯 변화</summary>
        public static CompareKey[] COMPARE_KEYS =
        {
            new CompareKey("minDamage", "최소 피해"), new CompareKey("maxDamage", "최대 피해"),
            new CompareKey("attacksPerSecond", "초당 공격", n => JsFmt.Fixed(n, 2)),
            new CompareKey("fireDamage", "화염 피해"), new CompareKey("coldDamage", "냉기 피해"),
            new CompareKey("maxHp", "최대 체력"), new CompareKey("maxMana", "최대 기력"),
            new CompareKey("armor", "방어도"), new CompareKey("hpRegen", "체력 재생/s", n => JsFmt.Fixed(n, 1)),
            new CompareKey("manaRegen", "기력 회복/s", n => JsFmt.Fixed(n, 1)), new CompareKey("lifeOnKill", "처치 시 체력"),
            new CompareKey("fireRes", "화염 저항%"), new CompareKey("coldRes", "냉기 저항%"),
            new CompareKey("moveSpeed", "이동 속도", n => JsFmt.Fixed(n, 2)),
            new CompareKey("goldFind", "골드 획득%"), new CompareKey("magicFind", "매직 발견%"),
            new CompareKey("critChance", "치명타%"), new CompareKey("bleedChance", "출혈 확률%"), new CompareKey("reflectPct", "피해 반사%"),
            new CompareKey("fireExplodeChance", "화염 폭발%"), new CompareKey("freezeOnHitChance", "피격 빙결%"),
            new CompareKey("damageReductionPct", "피해 감소%"), new CompareKey("cooldownReduction", "재사용 감소%"),
            new CompareKey("skillDamagePct", "스킬 피해%"), new CompareKey("cursedDamagePct", "망령 추가 피해%"),
            new CompareKey("lowHpDamagePct", "위기 시 피해%"), new CompareKey("manaOnKill", "처치 시 기력"),
            new CompareKey("uniqueFind", "유니크 발견%"), new CompareKey("itemQuantity", "아이템 수량%"), new CompareKey("xpPct", "경험치%"),
            new CompareKey("frostShardOnKill", "처치 냉기 파편%"), new CompareKey("hailstormOnKill", "처치 우박 폭풍%"),
            new CompareKey("lightLanceChance", "빛의 창%"), new CompareKey("mainSkillDamagePct", "주력 스킬 피해%"),
            new CompareKey("dashDistancePct", "구르기 거리%"), new CompareKey("dashCdPct", "구르기 재사용 감소%"), new CompareKey("dashEmpowerPct", "구르기 후 강타%"),
            new CompareKey("manaGenPct", "기력 생성%"), new CompareKey("staggerPct", "무력화%"),
            new CompareKey("potionHealPct", "구급 상자 회복%"), new CompareKey("meleeSkillDamagePct", "근접 스킬 피해%"), new CompareKey("rangedSkillDamagePct", "원거리 스킬 피해%"),
        };

        public static List<StatDiff> DiffStats(Stats before, Stats after)
        {
            var outL = new List<StatDiff>();
            foreach (var c in COMPARE_KEYS)
            {
                var a = after.Get(c.Key); if (a == null) continue;
                var b = before.Get(c.Key) ?? double.NaN;
                var d = Round2(a.Value - b);
                if (d != 0) outL.Add(new StatDiff { Label = c.Label, Before = b, After = a.Value, Delta = d, Fmt = c.Fmt });
            }
            return outL;
        }

        /// <summary>경험치 곡선: 다음 레벨까지 필요한 경험치</summary>
        public static double XpToNext(double level)
        {
            var c = GameData.SKILL_CONFIG.XpCurve;
            return JsMath.Round(c.Base * Math.Pow(level, c.Exponent));
        }

        /// <summary>문구 자리 값: 숫자 또는 문자열('8~14'). TS sign(v)는 문자열이면 v >= 0 이 false라 부호 없이 그대로</summary>
        public struct LV
        {
            public string Text; public bool Numeric; public double Num; public bool Range;
            public LV(double v) { Num = v; Numeric = true; Range = false; Text = JsFmt.Num(v); }
            public LV(string s) { Num = double.NaN; Numeric = false; Range = false; Text = s; }
            /// <summary>범위 'lo~hi' — 부호는 lo 기준</summary>
            public LV(double lo, double hi) { Num = lo; Numeric = false; Range = true; Text = $"{JsFmt.Num(lo)}~{JsFmt.Num(hi)}"; }
            public static implicit operator LV(double v) => new LV(v);
            public override string ToString() => Text;
        }
        // u0.9.0 (U4b 수정 3): TS describeRange는 문자열 '8~14'를 숫자 자리에 넣어 sign()이 '+'를 빼먹었다('피해 8~14%').
        // Unity는 범위도 하한이 0 이상이면 '+'를 붙인다('피해 +8~14%') — describeEffect(숫자)와 같은 모양.
        static string Sign(LV v) => (v.Numeric || v.Range) && v.Num >= 0 ? "+" + v.Text : v.Text;
        static string N(LV v) => v.Text;
        /// <summary>스탯 문구. value는 숫자를 문자열로 (describeRange는 '8~14'를 넣는다)</summary>
        public static Dictionary<string, Func<LV, string>> STAT_LABELS = new Dictionary<string, Func<LV, string>>
        {
            ["minDamage"] = v => $"최소 피해 +{N(v)}", ["maxDamage"] = v => $"최대 피해 +{N(v)}", ["attackSpeed"] = v => $"공격 속도 {N(v)}",
            ["flatDamage"] = v => $"피해 +{N(v)}", ["damagePct"] = v => $"피해 {Sign(v)}%",
            ["fireDamage"] = v => $"화염 피해 +{N(v)}", ["coldDamage"] = v => $"냉기 피해 +{N(v)}",
            ["attackSpeedPct"] = v => $"공격 속도 {Sign(v)}%", ["moveSpeedPct"] = v => $"이동 속도 {Sign(v)}%",
            ["maxHp"] = v => $"최대 체력 {Sign(v)}", ["maxMana"] = v => $"최대 기력 {Sign(v)}",
            ["hpRegen"] = v => $"체력 재생 +{N(v)}/s", ["manaRegen"] = v => $"기력 회복 +{N(v)}/s", ["lifeOnKill"] = v => $"처치 시 체력 회복 +{N(v)}",
            ["armor"] = v => $"방어도 {Sign(v)}", ["fireRes"] = v => $"화염 저항 +{N(v)}%", ["coldRes"] = v => $"냉기 저항 +{N(v)}%",
            ["goldFind"] = v => $"골드 획득 +{N(v)}%", ["magicFind"] = v => $"매직 아이템 발견 +{N(v)}%",
            ["bleedChance"] = v => $"출혈 확률 {N(v)}%", ["reflectPct"] = v => $"받은 피해 {N(v)}% 반사",
            ["critChance"] = v => $"치명타 확률 +{N(v)}%", ["critDamage"] = v => $"치명타 피해 +{N(v)}%",
            ["fireExplodeChance"] = v => $"타격 시 {N(v)}% 화염 폭발", ["freezeOnHitChance"] = v => $"피격 시 {N(v)}% 주변 빙결", ["slowOnHit"] = v => "타격 시 둔화",
            ["frostShardOnKill"] = v => $"처치 시 {N(v)}% 냉기 파편", ["lowHpDamagePct"] = v => $"체력 35% 이하일 때 피해 +{N(v)}%",
            ["manaOnKill"] = v => $"처치 시 기력 +{N(v)}", ["damageReductionPct"] = v => $"받는 피해 -{N(v)}%",
            ["uniqueFind"] = v => $"유니크 발견 +{N(v)}%", ["allRes"] = v => $"모든 저항 +{N(v)}%", ["cursedDamagePct"] = v => $"망령에게 피해 +{N(v)}%",
            ["hpRegenPct"] = v => $"체력 재생 +{N(v)}%", ["xpPct"] = v => $"경험치 +{N(v)}%", ["itemQuantity"] = v => $"아이템 드랍 수량 +{N(v)}%",
            ["cooldownReduction"] = v => $"재사용 대기시간 -{N(v)}%", ["skillDamagePct"] = v => $"스킬 피해 +{N(v)}%",
            ["hailstormOnKill"] = v => $"처치 시 {N(v)}% 우박 폭풍", ["lightLanceChance"] = v => $"타격 시 {N(v)}% 빛의 창", ["healAura"] = v => $"회복 오라: 체력 +{N(v)}/s", ["mainSkillDamagePct"] = v => $"주력 스킬 피해 +{N(v)}%", ["lanternSlow"] = v => $"랜턴 불빛: 주변 {N(v)}타일 적 둔화",
            ["procChance"] = v => $"{N(v)}% 확률로 스킬 발동", ["convertPct"] = v => $"피해의 {N(v)}%를 속성으로 변환", ["grantVariant"] = v => "스킬 변형 부여",
            ["dashDistancePct"] = v => $"구르기 거리 +{N(v)}%", ["dashCdPct"] = v => $"구르기 재사용 -{N(v)}%", ["dashEmpowerPct"] = v => $"구르기 후 1초간 다음 공격 피해 +{N(v)}%", ["dashShockwave"] = v => $"구르기 끝에 충격파 ({N(v)}% 피해)",
            ["potionHealPct"] = v => $"구급 상자 회복량 +{N(v)}%", ["potionHastePct"] = v => $"구급 상자 사용 시 3초간 공격 속도 +{N(v)}%", ["potionManaPct"] = v => $"구급 상자 사용 시 기력 {N(v)}% 회복",
            ["meleeSkillDamagePct"] = v => $"근접 스킬 피해 +{N(v)}%", ["rangedSkillDamagePct"] = v => $"원거리 스킬 피해 +{N(v)}%",
            ["manaGenPct"] = v => $"주력 적중 시 기력 생성 +{N(v)}%", ["staggerPct"] = v => $"무력화 게이지 축적 +{N(v)}%",
            ["shatterDamagePct"] = v => $"파쇄 피해 +{N(v)}%", ["arterialDamagePct"] = v => $"동맥 절단 피해 +{N(v)}%", ["toxicBlastDamagePct"] = v => $"독연 폭발 피해 +{N(v)}%", ["execCritDamagePct"] = v => $"확정 치명타 피해 +{N(v)}%",
            ["fireSkillPct"] = v => $"화염 계열 피해 +{N(v)}%", ["coldSkillPct"] = v => $"냉기 계열 피해 +{N(v)}%", ["poisonSkillPct"] = v => $"독 계열 피해 +{N(v)}%", ["bleedSkillPct"] = v => $"출혈 계열 피해 +{N(v)}%",
            ["earthSkillPct"] = v => $"대지 계열 피해 +{N(v)}%", ["lightSkillPct"] = v => $"빛 계열 피해 +{N(v)}%", ["curseSkillPct"] = v => $"저주 계열 피해 +{N(v)}%",
            ["parryHealPct"] = v => $"패링 시 체력 {N(v)}% 회복", ["blockDrPct"] = v => $"막기 피해 감소 +{N(v)}%p", ["lightDamagePct"] = v => $"비추는 적에게 피해 +{N(v)}%", ["oilEfficiencyPct"] = v => $"랜턴 기름 소모 -{N(v)}%",
            ["chargeStaggerPct"] = v => $"차지 강타 무력화 +{N(v)}%", ["chargeSpeedPct"] = v => $"차지 속도 +{N(v)}%", ["pullStunSec"] = v => $"끌어당긴 적 {N(v)}초 기절", ["pullCdPct"] = v => $"끌어당기기 재사용 -{N(v)}%",
            ["aimCritDamagePct"] = v => $"정조준 치명타 피해 +{N(v)}%", ["kickPushPct"] = v => $"밀쳐내기 거리·피해 +{N(v)}%", ["digLuckPct"] = v => $"발굴 좋은 구간 +{N(v)}%",
        };
        public static string DescribeEffect(Effect e) => STAT_LABELS[e.Stat](e.Value);
        /// <summary>범위 표기 (도감: '화염 폭발 8~14%')</summary>
        public static string DescribeRange(string stat, double lo, double hi) => STAT_LABELS[stat](new LV(lo, hi));
    }
}
