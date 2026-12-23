// types.ts — 공통 타입. 문자열 유니언(Slot·Rarity·Quality…)은 JSON과 1:1이 되도록 string 그대로 쓴다.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    // ---------- 효과 ----------
    /// <summary>발동 조건: hit / struck / kill / dash / potion</summary>
    public class ProcMeta { public string Trigger; public string Skill; }
    /// <summary>피해 변환: skill = 스킬 id | 'all' | 'melee' | 'ranged', to = fire | cold</summary>
    public class ConvertMeta { public string Skill; public string To; }
    /// <summary>효과 {stat, value} + (v0.12.0) 발동·변환·변형 부여 메타</summary>
    public class Effect
    {
        public string Stat;
        public double Value;
        public ProcMeta Proc;
        public ConvertMeta Convert;
        public string Grant;
        public Effect() { }
        public Effect(string stat, double value) { Stat = stat; Value = value; }
    }

    public static class Slots
    {
        public static string[] SLOTS = { "weapon", "helm", "armor", "shield", "gloves", "amulet", "ring1", "ring2", "belt", "boots" };
        public static string[] BASE_SLOTS = { "weapon", "helm", "armor", "shield", "gloves", "amulet", "ring", "belt", "boots" };
        public static JsDict<string> SLOT_NAMES = new JsDict<string>
        {
            ["weapon"] = "무기", ["helm"] = "모자", ["armor"] = "작업복", ["shield"] = "보조구", ["gloves"] = "장갑",
            ["amulet"] = "목걸이", ["ring"] = "반지", ["ring1"] = "반지", ["ring2"] = "반지", ["belt"] = "벨트", ["boots"] = "신발",
        };
        /// <summary>베이스 부위가 장비 칸에 들어가는가</summary>
        public static bool FitsSlot(string b, string s) => b == "ring" ? s == "ring1" || s == "ring2" : b == s;
        /// <summary>베이스 부위 → 장착할 칸 (반지는 빈 칸 우선, 둘 다 차 있으면 첫 번째)</summary>
        public static string EquipSlotFor(string b, Equipment eq = null)
        {
            if (b != "ring") return b;
            if (eq == null || eq.Get("ring1") == null) return "ring1";
            if (eq.Get("ring2") == null) return "ring2";
            return "ring1";
        }
        /// <summary>장비 칸 → 베이스 부위</summary>
        public static string BaseSlotOf(string s) => s == "ring1" || s == "ring2" ? "ring" : s;
    }

    // ---------- 데이터 정의 (src/data/*.json, 필드 이름 그대로) ----------
    public class RuneDef
    {
        public string Id, Name, NameEn, Glyph, Tier, Lore;
        public double Order;
        public bool InPrototype;
        public bool? BossOnly;
        public List<Effect> Weapon = new List<Effect>();
        public List<Effect> Armor = new List<Effect>();
    }
    public class RunewordEffect { public string Stat; public double[] Value; }
    public class RunewordDef
    {
        public string Id, Name, Slot, Description;
        public int Sockets;
        public List<string> Runes = new List<string>();
        public List<RunewordEffect> Effects = new List<RunewordEffect>();
        public List<string> LegacyRunes;
    }
    /// <summary>u0.17.0 무기 고정 특성: 글 · 스탯 · 연쇄 동작(uniques.json mechanics 형식)</summary>
    public class ImplicitDef { public string Text; public List<Effect> Stats; public Newtonsoft.Json.Linq.JObject Mechanic; }
    public class QualityDef { public string Id, Name; public double Chance, StatMul, SocketBonus, RwFloor; }
    public class BaseItemDef
    {
        public string Id, Name, Slot, Icon, WeaponType;
        public int W, H, MaxSockets;
        public List<Effect> Stats = new List<Effect>();
        public int? PotionSlots;
        // u0.17.0 무기 형태 (weaponForms.json에서 생성)
        public string Form, Hold; public int? Tier, Hands; public double? CartoonLength; public bool? Locked;
        public JsDict<double> MainsOverride; public List<string> CardAffinity; public ImplicitDef Implicit;
    }
    public class AffixDef
    {
        public string Id, Type, Name, Stat;
        public double Min, Max;
        public List<string> Slots;
        public ProcMeta Proc;
        public ConvertMeta Convert;
    }
    public class UniqueDef
    {
        public string Id, Name, Base, Flavor; public List<Effect> Effects = new List<Effect>(); public double? MinDepth;
        /// <summary>u0.16.0 유물 등급(연쇄 무기·반지): 일반 유니크 드랍에서는 빠지고 유물 드랍(깊이 2+·보스·도박·수집가)으로만 나온다</summary>
        public bool? Relic;
        /// <summary>u0.16.0 연쇄 동작: { on: main|skill|kill|struck|cascade, chance, element, pct, mods: [ChainMod], … } 또는 special</summary>
        public JObject Mechanics;
        /// <summary>그림 키 (relic_&lt;id&gt;)</summary>
        public string Art;
    }

    public class MonsterDash { public double MinRange, MaxRange, Telegraph, Speed, Distance, Cooldown, DamageMul; }
    public class MonsterBomb { public double Trigger, Fuse, Radius, DamageMul; }
    public class BossSlam { public double Radius, Telegraph, Count; public double[] Damage; }
    public class BossSummon { public string Monster; public double Count, Max; public double? EnragedCount, EnragedMax; }
    public class BossSandpool { public double Count, Radius, Telegraph, Duration, Spread; public double[] Damage; }
    public class BossCharge { public double Speed, Distance, Telegraph, Width; public double[] Damage; }
    public class BossDef { public double PatternCooldown; public BossSlam Slam; public BossSummon Summon; public BossSandpool Sandpool; public BossCharge Charge; }
    public class MonsterDef
    {
        public double? ParryWindowBonus, FrontBlock, FrontArc, TurnRate;
        public MonsterDash Dash;
        public MonsterBomb Bomb;
        public string Id, Name, Behavior, Drop, Color;
        public double Hp, Speed, AttackRange, AttackCooldown, AggroRange, Xp, Radius;
        public double[] Damage;
        public double? ProjectileSpeed, KeepDistance, DespawnAfter;
        public double[] GroupSize;
        public BossDef Boss;
        public bool? Cursed;
        public double? RetreatMaxTime, RetreatCooldown, RetreatSpeedMul, PanicRange, MeleeWindup, HitStagger;
        public double[] MeleeDamage;
    }
    public class ElitePrefixEffects { public double? SpeedMul, AttackCooldownMul, DamageTakenMul, DeathExplosion; public double[] FireDamage; }
    public class ElitePrefixDef { public string Id, Name; public ElitePrefixEffects Effects; }

    public class SkillDef
    {
        public string Id, Name, Kind, Tag, Icon, Shape, Target, Description, Fx, Color, Family, Anim, Impl;
        public double? Mana, Cooldown, Stagger;
        public JsDict<double> Params = new JsDict<double>();
        public bool? Hidden;
        public List<string> StatParams;
        /// <summary>u0.16.0 연쇄: 원소(lightning·fire·cold·poison·bleed·water·curse·physical)와 체인 변형 목록</summary>
        public string Element;
        public List<ChainMod> Mods;
    }
    /// <summary>u0.16.0 체인 변형 { "mod": "chain", "n": 3, … } — chain·bounce·split·spread·detonate·tether·echo·pull. 빈 값은 cascade.json mods 기본값</summary>
    public class ChainMod
    {
        public string Mod; public double? N, Range, Radius, Pct, Delay, Mul, Interval, Force, Share;
        public ChainMod Clone() => (ChainMod)MemberwiseClone();
    }
    /// <summary>스킬 강화 카드: num(수치, 중첩) / variant(변형, 그룹 배타)</summary>
    public class SkillCardDef
    {
        public string Id, Skill, Kind, Name, Text, Param, Group, Mod;
        public double? Mul, Add, Max;
        public JsDict<double> ModParams;
        public JsDict<double> Params;
    }
    public class WeaponTypeDef { public string Name, Tag; public bool TwoHanded; public JsDict<double> Mains = new JsDict<double>(); }

    // ---------- 런타임 아이템 ----------
    public class AffixRoll
    {
        public string AffixId;
        public string Stat;
        public double Value;
    }
    public class SkillModRoll { public string Card; public double Stacks; }
    public class RelicInfo
    {
        public double Seed;
        public double Depth;
        public int Stage;
        public int Size;
        public bool? ForcedJackpot;
    }

    [JsonConverter(typeof(ItemConverter))]
    public abstract class Item
    {
        [JsonProperty(Order = -10)] public string Kind;
        [JsonProperty(Order = -9)] public int Uid;
        public bool? Locked;
        [JsonIgnore] public EquipItem AsEquip => this as EquipItem;
        [JsonIgnore] public RuneItem AsRune => this as RuneItem;
        [JsonIgnore] public ConsumableItem AsConsumable => this as ConsumableItem;
    }
    public class EquipItem : Item
    {
        public string BaseId;
        public string Rarity;
        public string Name;
        public List<AffixRoll> Affixes = new List<AffixRoll>();
        public string UniqueId;
        /// <summary>각인 홈 수 (일반 등급만)</summary>
        public int Sockets;
        /// <summary>박힌 석판 id (순서대로)</summary>
        public List<string> Socketed = new List<string>();
        public string Runeword;
        public List<double> RwRolls;
        public string Quality;
        public string MainSkill;
        public int? MainRerolls;
        public SkillModRoll SkillMod;
        public SkillModRoll SkillMod2;
        public bool? Unid;
        public bool? Bought;
        public bool? Supply;
        public double? Seed;
        public List<string> HintSkills;
        public bool? Corrupted;
        /// <summary>u0.21.0 세트 장비 id (sets.json) — 등급 "set"</summary>
        public string SetId;
        /// <summary>u0.21.0 고대의: 유니크·세트의 상위 변종 (수치 ×ancient.mul)</summary>
        public bool? Ancient;
        /// <summary>u0.21.0 유니크·세트 효과 굴림 (0~1, 효과 순서대로) — 비면 고정값(옛 세이브)</summary>
        public List<double> URolls;
        /// <summary>u0.21.0 나온 층 (옵션 상한 배율 depths.json affixMul) — 비면 1층과 같음</summary>
        public double? Ilvl;
        public EquipItem() { Kind = "equip"; }
    }
    public class RuneItem : Item
    {
        public string RuneId;
        public RuneItem() { Kind = "rune"; }
    }
    /// <summary>소모품: identify_scroll · sealed_chest · relic</summary>
    public class ConsumableItem : Item
    {
        public string Cid;
        public int? Tier;
        public RelicInfo Relic;
        public ConsumableItem() { Kind = "consumable"; }
    }

    /// <summary>kind로 아이템 종류를 고르는 변환기 (쓰기는 기본 직렬화)</summary>
    public class ItemConverter : JsonConverter
    {
        public override bool CanConvert(Type t) => t == typeof(Item);
        public override bool CanWrite => false;
        public override void WriteJson(JsonWriter w, object v, JsonSerializer s) => throw new NotSupportedException();
        public override object ReadJson(JsonReader r, Type t, object existing, JsonSerializer s)
        {
            if (r.TokenType == JsonToken.Null) return null;
            var jo = JObject.Load(r);
            var kind = (string)jo["kind"];
            Item it = kind == "rune" ? new RuneItem() : kind == "consumable" ? (Item)new ConsumableItem() : new EquipItem();
            using (var sr = jo.CreateReader()) s.Populate(sr, it);
            return it;
        }
    }

    /// <summary>장비 칸 → 아이템 (Partial&lt;Equipment&gt;도 같은 타입: 없는 칸 = null)</summary>
    public class Equipment : JsDict<EquipItem>
    {
        public Equipment() { }
        public Equipment(IEnumerable<KeyValuePair<string, EquipItem>> src) : base(src) { }
        public EquipItem Weapon => Get("weapon");
        public EquipItem Shield => Get("shield");
        public new Equipment Clone() => new Equipment(this);
    }
}
