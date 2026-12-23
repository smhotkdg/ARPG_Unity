// data.ts — JSON 데이터 로더. 모든 밸런스 수치는 Data/*.json(웹 src/data 동기화본)에서만 온다.
// 읽는 방법은 Db.Reader로 바꿀 수 있다 (기본: Assets/_Project/Data 폴더를 위로 찾아 파일로 읽기).
// Unity 런타임에서는 처음 쓰기 전에 Db.Reader = name => (TextAsset 내용) 으로 바꾼다 (U2).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Game.Core
{
    /// <summary>JSON 직렬화 설정 (TS 필드 이름 그대로: camelCase, undefined = 생략)</summary>
    public static class Json
    {
        public static JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy { ProcessDictionaryKeys = false, OverrideSpecifiedNames = false } },
            NullValueHandling = NullValueHandling.Ignore,
            FloatParseHandling = FloatParseHandling.Double,
            Converters = { new JsNumberConverter() },
        };
        public static JsonSerializer Serializer = JsonSerializer.Create(Settings);
        public static T Parse<T>(string json) => JsonConvert.DeserializeObject<T>(json, Settings);
        public static T To<T>(JToken t) => t == null || t.Type == JTokenType.Null ? default : t.ToObject<T>(Serializer);
        public static JToken From(object o) => o == null ? JValue.CreateNull() : JToken.FromObject(o, Serializer);
        public static string Stringify(object o) => JsonConvert.SerializeObject(o, Formatting.None, Settings);
        /// <summary>JSON.parse(JSON.stringify(x)) — 깊은 복사 (undefined 필드는 사라진다)</summary>
        public static T DeepCopy<T>(T o) => To<T>(From(o));
    }

    /// <summary>double을 JS JSON.stringify처럼 쓴다: 정수 값은 소수점 없이 (100.0 → 100), NaN/Infinity → null</summary>
    public class JsNumberConverter : JsonConverter
    {
        public override bool CanConvert(Type t) => t == typeof(double) || t == typeof(double?);
        public override bool CanRead => false;
        public override object ReadJson(JsonReader r, Type t, object existing, JsonSerializer s) => throw new NotSupportedException();
        public override void WriteJson(JsonWriter w, object v, JsonSerializer s)
        {
            if (v == null) { w.WriteNull(); return; }
            var d = (double)v;
            if (double.IsNaN(d) || double.IsInfinity(d)) w.WriteNull();
            else if (d == Math.Floor(d) && Math.Abs(d) < 9007199254740992.0 && !(d == 0 && double.IsNegative(d))) w.WriteValue((long)d);
            else if (d == 0) w.WriteValue(0L);
            else w.WriteValue(d);
        }
    }

    public static class Db
    {
        /// <summary>데이터 파일 이름(확장자 없음) → JSON 문자열</summary>
        [KeepOnReload, KeepOnPlay("데이터 읽기 함수 — 플레이와 무관")] public static Func<string, string> Reader = DefaultReader;
        static Dictionary<string, JObject> cache = new Dictionary<string, JObject>();

        [KeepOnReload] public static string DataDir;
        static string DefaultReader(string name)
        {
            if (DataDir == null)
            {
                var d = new DirectoryInfo(Directory.GetCurrentDirectory());
                while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "_Project", "Data"))) d = d.Parent;
                if (d == null) throw new DirectoryNotFoundException("Assets/_Project/Data 를 찾을 수 없습니다 — Db.DataDir 또는 Db.Reader를 지정하세요");
                DataDir = Path.Combine(d.FullName, "Assets", "_Project", "Data");
            }
            return File.ReadAllText(Path.Combine(DataDir, name + ".json"));
        }
        /// <summary>data/&lt;name&gt;.json 원본 (캐시)</summary>
        public static JObject Raw(string name)
        {
            lock (cache)
            {
                if (!cache.TryGetValue(name, out var j)) { j = JObject.Parse(Reader(name)); cache[name] = j; }
                return j;
            }
        }
        /// <summary>u0.21.0 없어도 되는 데이터: 파일이 없으면 null (골든 고정 데이터에는 새 파일이 없다)</summary>
        public static JObject TryRaw(string name)
        {
            lock (cache) { if (cache.TryGetValue(name, out var j)) return j; }
            try { return Raw(name); } catch (Exception) { lock (cache) cache[name] = null; return null; }
        }
        /// <summary>읽어 둔 JSON을 버린다 (DataReload가 부른다)</summary>
        public static void ClearCache() { lock (cache) cache.Clear(); }
        public static T Get<T>(string name, string path = null)
        {
            JToken t = Raw(name);
            if (path != null) t = t.SelectToken(path);
            return Json.To<T>(t);
        }
    }

    public class DropCategoryDef
    {
        public double ItemChance, ItemCount, GoldChance, RuneChance, FragmentChance;
        public double[] Gold;
        public double? HealthGlobeChance, ExtraLesserRunes;
        public List<string> GuaranteedRunes;
        public string MinRarity;
    }
    public class DropTables
    {
        public class SocketCfg { public double Chance, Min; }
        public SocketCfg Socket;
        public JsDict<double[]> AffixCount;
        public JsDict<DropCategoryDef> Categories;
        public JsDict<double> RuneWeights;
        public JObject HealthGlobe;
    }
    public class DepthDef
    {
        public double Depth;
        public JsDict<double> Rarity;
        /// <summary>u0.21.0 이 층에서 나온 마법·레어 옵션 상한 배율 (없으면 1)</summary>
        public double? AffixMul;
        public double MaxSockets;
        public JsDict<double> RuneTierWeights;
        public double HealthGlobeMul, FragmentMul, GoldMul;
        public double? UniqueMinDepth, XpMul;
        public string UnlockText;
        public JObject Biome;
        /// <summary>getDepth가 채운다</summary>
        [JsonIgnore] public double MonsterMul;
        public DepthDef Clone() => (DepthDef)MemberwiseClone();
    }
    public class SkillModCfg { public double Chance, SmartChance; public double[] Stacks; public List<string> Rarities; public double? RingLines; }
    public class LevelUpCfg { public double Choices, Refreshes, ReplaceChance; public JsDict<double> Weights; public bool FirstSkillGuaranteed; }
    public class SkillConfig
    {
        public double ActiveSlots, MaxLevel;
        public double? LevelUpHealPct;
        public class Curve { public double Base, Exponent; }
        public class PerLevelCfg { public double MaxHp, MaxMana, DamagePct; }
        public class MasteryCfg { public double PerCard, Max; }
        public Curve XpCurve;
        public PerLevelCfg PerLevel;
        public MasteryCfg FamilyMastery;
        public LevelUpCfg LevelUp;
    }
    public class MainComboCfg { public double Every, DamageMul, KnockbackMul, ResetAfter; }
    public class RareNames { public List<string> First, Second; }

    public class HideoutCfg
    {
        public class CrystalsCfg { public double BossMinDepth, EliteMinDepth, EliteChance, PerDepth; public double[] BossAmount, EliteAmount; }
        public class ScrollCfg { public JsDict<double> DropChance; public double Price; }
        public class StockKind { public string Kind; public double Weight; public double? Price; }
        public class VendorCfg { public double SellPct, StockSize; public List<double> Reputation; public List<StockKind> Stock; }
        public class CollectorType { public string Type; public double Weight; public double? Count; public JObject Reward; }
        public class CollectorCfg { public double Requests; public List<CollectorType> Types; }
        public class QuestType { public string Type; public double Weight; public JToken Depth; public double[] Count; public JObject Reward; }
        public class QuestsCfg { public double Active, RerollsPerVisit; public List<QuestType> Types; }
        public class GalleryCfg { public double Slots, JackpotLog; }
        public class MuseumCfg { public double FamePct; public List<double> Tiers, QuestRewardMul, VendorDepthBonus, DisplaySlots; public List<string> TierNames; }
        public CrystalsCfg Crystals;
        public ScrollCfg IdentifyScroll;
        public VendorCfg Vendor;
        public CollectorCfg Collector;
        public QuestsCfg Quests;
        public GalleryCfg Gallery;
        public MuseumCfg Museum;
    }
    public class EconomyCfg
    {
        public class Grid { public int Cols, Rows; }
        public class ItemValueCfg { public JsDict<double> Rarity; public double PerSocket, RunewordBonus, RuneBase, RuneGrowth; public JsDict<double> QualityMul; }
        public class ConsumableDef { public string Name, Icon; public int W, H; public double? Value; public JsDict<double> ValueByTier; }
        public Grid Stash, SafePouch;
        public double RunePouch;
        public List<string> BasicKit;
        public ItemValueCfg ItemValue;
        public JsDict<ConsumableDef> Consumables;
        public string BasicKitQuality;
    }

    /// <summary>data.ts의 상수·조회 함수</summary>
    public static class GameData
    {
        static T Load<T>(string file, string path) => Db.Get<T>(file, path);

        public static List<RuneDef> RUNES = Load<List<RuneDef>>("runes", "runes");
        public static List<RunewordDef> RUNEWORDS = Load<List<RunewordDef>>("runewords", "runewords");
        public static List<BaseItemDef> BASES = Load<List<BaseItemDef>>("items", "bases");
        public static List<QualityDef> QUALITIES = Load<List<QualityDef>>("items", "qualities");
        public static List<AffixDef> AFFIXES = Load<List<AffixDef>>("affixes", "affixes");
        public static RareNames RARE_NAMES = Load<RareNames>("affixes", "rareNames");
        public static SkillModCfg SKILL_MOD = Load<SkillModCfg>("affixes", "skillMod");
        public static List<UniqueDef> UNIQUES = Load<List<UniqueDef>>("uniques", "uniques");
        public static List<MonsterDef> MONSTERS = Load<List<MonsterDef>>("monsters", "monsters");
        public static List<ElitePrefixDef> ELITE_PREFIXES = Load<List<ElitePrefixDef>>("monsters", "elitePrefixes");
        public static JObject ELITE = (JObject)Db.Raw("monsters")["elite"];
        public static JObject SCALING = (JObject)Db.Raw("monsters")["scaling"];
        public static JObject SPAWNS = (JObject)Db.Raw("monsters")["spawns"];
        public static List<SkillDef> SKILLS = Load<List<SkillDef>>("skills", "skills");
        public static SkillConfig SKILL_CONFIG = Load<SkillConfig>("skills", null);
        public static MainComboCfg MAIN_COMBO = Load<MainComboCfg>("skills", "mainCombo");
        public static List<SkillCardDef> CARDS = Load<List<SkillCardDef>>("skillCards", "cards");
        public static JsDict<WeaponTypeDef> WEAPON_TYPES = Load<JsDict<WeaponTypeDef>>("items", "weaponTypes");
        public static DropTables DROPTABLES = Load<DropTables>("droptables", null);
        public static HideoutCfg HIDEOUT = Load<HideoutCfg>("hideout", null);
        public static EconomyCfg ECONOMY = Load<EconomyCfg>("economy", null);
        static List<DepthDef> DEPTHS = Load<List<DepthDef>>("depths", "depths");
        static double MonsterMulBase = (double)Db.Raw("depths")["monsterMulBase"];
        static double MonsterMulPerDepth = (double)Db.Raw("depths")["monsterMulPerDepth"];

        static Dictionary<string, T> ById<T>(List<T> l, Func<T, string> id) { var d = new Dictionary<string, T>(); foreach (var x in l) d[id(x)] = x; return d; }
        static Dictionary<string, RuneDef> runeMap = ById(RUNES, x => x.Id);
        static Dictionary<string, RunewordDef> runewordMap = ById(RUNEWORDS, x => x.Id);
        static Dictionary<string, BaseItemDef> baseMap = ById(BASES, x => x.Id);
        static Dictionary<string, UniqueDef> uniqueMap = ById(UNIQUES, x => x.Id);
        static Dictionary<string, MonsterDef> monsterMap = ById(MONSTERS, x => x.Id);
        static Dictionary<string, SkillDef> skillMap = ById(SKILLS, x => x.Id);
        static Dictionary<string, SkillCardDef> cardMap = ById(CARDS, x => x.Id);

        static T Must<T>(Dictionary<string, T> m, string id, string kind)
        {
            if (id != null && m.TryGetValue(id, out var v) && v != null) return v;
            throw new ArgumentException($"Unknown {kind}: {id ?? "undefined"}");
        }
        public static RuneDef GetRune(string id) => Must(runeMap, id, "rune");
        public static RunewordDef GetRuneword(string id) => Must(runewordMap, id, "runeword");
        public static BaseItemDef GetBase(string id) => Must(baseMap, id, "base item");
        public static UniqueDef GetUnique(string id) => Must(uniqueMap, id, "unique");
        public static MonsterDef GetMonster(string id) => Must(monsterMap, id, "monster");
        public static SkillDef GetSkill(string id) => Must(skillMap, id, "skill");
        public static SkillCardDef GetCard(string id) => Must(cardMap, id, "skill card");
        /// <summary>getQuality(q ?? 'normal')</summary>
        public static QualityDef GetQuality(string q) => QUALITIES.First(x => x.Id == (q ?? "normal"));

        /// <summary>깊이(1부터) 설정. 표의 마지막 항목은 더 깊은 곳에도 적용되고, 몬스터 배율은 공식으로 계속 증가</summary>
        public static DepthDef GetDepth(double depth)
        {
            var d = Math.Max(1, Math.Floor(depth));
            var row = DEPTHS[(int)Math.Min(d, DEPTHS.Count) - 1].Clone();
            row.Depth = d;
            row.MonsterMul = MonsterMulBase + MonsterMulPerDepth * (d - 1);
            return row;
        }
        public static int DepthCount => DEPTHS.Count;

        public static RuneDef RuneByOrder(double order) => RUNES.FirstOrDefault(r => r.Order == order);
    }
}
