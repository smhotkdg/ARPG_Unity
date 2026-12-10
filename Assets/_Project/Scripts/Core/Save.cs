// save.ts — 계정 영구 저장. 형식·버전·마이그레이션은 웹과 같다. 저장 위치만 ISaveStore로 추상화 (웹: localStorage).
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    /// <summary>저장소 (localStorage의 getItem/setItem). 없는 키는 null</summary>
    public interface ISaveStore { string GetItem(string key); void SetItem(string key, string value); }
    public class MemorySaveStore : ISaveStore
    {
        public readonly Dictionary<string, string> Data = new Dictionary<string, string>();
        public string GetItem(string key) => Data.TryGetValue(key, out var v) ? v : null;
        public void SetItem(string key, string value) => Data[key] = value;
    }

    public class ProfileStats { public double Runs, BossKills, Deaths, MaxDepth, Extracts; }
    public class JackpotRecord { public string Kind, Text; public double At; }
    public class Records { public double BestExtractValue, BestDepthRecorded; public List<JackpotRecord> Jackpots = new List<JackpotRecord>(); }
    public class Donation { public string Name; public double Fame, At; }
    public class Museum { public double Fame; public List<Donation> Donations = new List<Donation>(); }
    public class StockEntry { public Item Item; public double Price; }
    public class Vendor { public List<StockEntry> Stock = new List<StockEntry>(); public double SoldGold; }
    public class JunkOffer { public string Slot, Rarity; public double Left; }
    public class JunkCart { public List<JunkOffer> Offers = new List<JunkOffer>(); public double ArrivedAt; }
    /// <summary>수집가 요청 (type: mainSkill | eliteQuality | runes | rareSlot | bulk)</summary>
    public class CollectorRequest
    {
        public string Type, Skill, WeaponType, Slot, Rune, Rarity;
        public double? Count;
    }
    public class Quest { public double Id; public string Type; public double? Depth, Count; public bool Done; }

    /// <summary>v0.9.0 설정. 모르는 키는 Extra로 보존 (TS의 스프레드)</summary>
    public class Settings
    {
        public string ControlMode = "action";
        public bool AutoPickup = true, AlwaysLabels = false;
        public double Shake = 1;
        public string CastMode = "instant";
        public JsDict<JsDict<string>> Keybinds = new JsDict<JsDict<string>>();
        public bool Minimap = true;
        public string MinimapSize = "m";
        public List<string> TutorialsSeen = new List<string>();
        public bool ZoomFx = true;
        public bool? ShakeV11 = true;
        public string SocketDisplay = "always";
        public bool PixelCrisp = true;
        public string PlayerArt, MoveFacing;
        public double MasterVolume = 0.8, SfxVolume = 0.9, AmbientVolume = 0.55;
        public bool Muted = false;
        public string DamageNumbers = "merged";
        public bool LowHpFx = true, WhiffGuard = true;
        public string RangeDisplay = "attack", ExitConfirm = "always";
        public bool DigAssist = false;
        [JsonExtensionData] public IDictionary<string, JToken> Extra = new Dictionary<string, JToken>();
    }

    /// <summary>런타임 프로필 (아이템은 Inventory/Equipment 객체로 들고 있고, 저장할 때만 직렬화)</summary>
    public class Profile
    {
        public int Version = 2;
        public JsDict<double> RuneStorage = new JsDict<double>();
        public List<string> Codex = new List<string>();
        public JsDict<double> Hints = new JsDict<double>();
        public double Fragments;
        public List<string> Pouch = new List<string>();
        public double Gold;
        public Inventory Stash, SafePouch;
        public Equipment Loadout = Save.EmptyEquipment();
        public double StashUpgrades;
        public List<string> Resonances = new List<string>();
        public JsDict<double> ResonanceHints = new JsDict<double>();
        public string Title;
        public double Crystals;
        public JsDict<double> Facilities = new JsDict<double> { ["stash"] = 0, ["blacksmith"] = 0, ["appraiser"] = 0, ["altar"] = 0 };
        public Vendor Vendor = new Vendor();
        public List<CollectorRequest> Collector = new List<CollectorRequest>();
        public List<Quest> Quests = new List<Quest>();
        public double QuestRerollUsed;
        public List<Item> Gallery = new List<Item>();
        public Records Records = new Records();
        public JsDict<double> Pity = new JsDict<double>();
        public Museum Museum = new Museum();
        public JsDict<double> Materials = Salvage.EmptyMaterials();
        public List<Item> Overflow = new List<Item>();
        public JunkCart JunkCart;
        public ProfileStats Stats = new ProfileStats();
        public Settings Settings = new Settings();
        public List<string> Reactions = new List<string>();
        /// <summary>u0.16.0 발견한 조합 id (combos.json). 비어 있으면 저장하지 않는다 (웹 세이브와 같은 모양)</summary>
        public List<string> Combos = new List<string>();
        /// <summary>u0.17.0 무기 도감 (바탕 id) · 고른 시작 무기. 비어 있으면 저장 안 함</summary>
        public List<string> Weapons = new List<string>(); public string StartWeapon;
        public bool? SupplyMigrated;
    }

    public class FragmentResult { public string RunewordId, ResonanceId; public double Level; }
    public class SynthCostInfo { public double Runes, Gold; public double? Bonus; }

    public static class Save
    {
        public const string SAVE_KEY = "rune-arpg/save/v3";
        public const string SAVE_KEY_V2 = "rune-arpg/save/v2";
        public const string SAVE_KEY_V1 = "rune-arpg/save/v1";

        public static Settings DefaultSettings() => new Settings();
        public static Equipment EmptyEquipment()
        {
            var e = new Equipment();
            foreach (var s in Slots.SLOTS) e[s] = null;
            return e;
        }
        public static Profile DefaultProfile() => new Profile
        {
            Stash = new Inventory(GameData.ECONOMY.Stash.Cols, GameData.ECONOMY.Stash.Rows),
            SafePouch = new Inventory(GameData.ECONOMY.SafePouch.Cols, GameData.ECONOMY.SafePouch.Rows),
        };

        static JToken Ser(object o) => Json.From(o);
        static JArray Items(IEnumerable<Item> l) => new JArray(l.Select(Game.Core.Items.SerializeItem));

        public static JObject ToSaved(Profile p)
        {
            var loadout = new JObject();
            foreach (var s in Slots.SLOTS) { var it = p.Loadout.Get(s); loadout[s] = it != null ? (JToken)Game.Core.Items.SerializeItem(it) : JValue.CreateNull(); }
            var o = new JObject
            {
                ["version"] = 2, ["runeStorage"] = Ser(p.RuneStorage), ["codex"] = Ser(p.Codex), ["hints"] = Ser(p.Hints), ["fragments"] = Ser(p.Fragments),
                ["pouch"] = Ser(p.Pouch), ["gold"] = Ser(p.Gold),
                ["stash"] = p.Stash.ToData(), ["safePouch"] = p.SafePouch.ToData(), ["loadout"] = loadout, ["stashUpgrades"] = Ser(p.StashUpgrades),
                ["resonances"] = Ser(p.Resonances), ["resonanceHints"] = Ser(p.ResonanceHints), ["stats"] = Ser(p.Stats), ["settings"] = Ser(p.Settings),
                ["crystals"] = Ser(p.Crystals), ["facilities"] = Ser(p.Facilities),
                ["vendor"] = new JObject { ["stock"] = new JArray(p.Vendor.Stock.Select(e => new JObject { ["item"] = Game.Core.Items.SerializeItem(e.Item), ["price"] = Ser(e.Price) })), ["soldGold"] = Ser(p.Vendor.SoldGold) },
                ["collector"] = Ser(p.Collector), ["quests"] = Ser(p.Quests), ["gallery"] = Items(p.Gallery), ["records"] = Ser(p.Records), ["pity"] = Ser(p.Pity), ["museum"] = Ser(p.Museum),
                ["materials"] = Ser(p.Materials), ["overflow"] = Items(p.Overflow), ["junkCart"] = Ser(p.JunkCart), ["reactions"] = Ser(p.Reactions), ["supplyMigrated"] = true,
            };
            if (p.Combos != null && p.Combos.Count > 0) o["combos"] = Ser(p.Combos);   // u0.16.0 (비어 있으면 웹과 같은 모양)
            if (p.Weapons != null && p.Weapons.Count > 0) o["weapons"] = Ser(p.Weapons);   // u0.17.0
            if (p.StartWeapon != null) o["startWeapon"] = p.StartWeapon;
            return o;
        }

        static JToken F(JObject s, string k) { var t = s?[k]; return t == null || t.Type == JTokenType.Null ? null : t; }
        static double Num(JObject s, string k, double def = 0) { var t = F(s, k); return t == null ? def : (double)t; }
        static List<T> ListOf<T>(JObject s, string k) => F(s, k) is JArray a ? a.Select(x => Json.To<T>(x)).ToList() : new List<T>();
        static List<Item> ItemList(JObject s, string k) => F(s, k) is JArray a ? a.Select(Game.Core.Items.DeserializeItem).ToList() : new List<Item>();
        /// <summary>{ ...기본값, ...저장값 } (얕은 병합) 후 형으로</summary>
        static T Merge<T>(T def, JToken over)
        {
            var j = (JObject)Json.From(def);
            if (over is JObject o) foreach (var pr in o.Properties()) j[pr.Name] = pr.Value.DeepClone();
            return Json.To<T>(j);
        }
        /// <summary>u0.9.0 (U4b 수정 4): 설정 병합. TS `{...defaults, ...saved}`는 저장된 null 값이 기본값을 덮어
        /// 설정이 null이 됐다(수동 편집·옛 버전·다른 도구가 쓴 세이브). Unity는 null 값은 건너뛰고 기본값을 둔다.</summary>
        static T MergeSettings<T>(T def, JToken over)
        {
            var j = (JObject)Json.From(def);
            if (over is JObject o) foreach (var pr in o.Properties()) if (pr.Value.Type != JTokenType.Null) j[pr.Name] = pr.Value.DeepClone();
            return Json.To<T>(j);
        }
        static JsDict<double> NumDict(JToken t)
        {
            var d = new JsDict<double>();
            if (t is JObject o) foreach (var pr in o.Properties()) d[pr.Name] = pr.Value.Type == JTokenType.Null ? double.NaN : (double)pr.Value;
            return d;
        }

        public static Profile FromSaved(JObject s)
        {
            s ??= new JObject();
            var d = DefaultProfile();
            var stash = Inventory.FromData(F(s, "stash"), GameData.ECONOMY.Stash.Cols, GameData.ECONOMY.Stash.Rows);
            var safe = Inventory.FromData(F(s, "safePouch"), GameData.ECONOMY.SafePouch.Cols, GameData.ECONOMY.SafePouch.Rows);
            var settingsIn = F(s, "settings") as JObject;
            var settings = MergeSettings(d.Settings, settingsIn);
            settings.Keybinds = Json.To<JsDict<JsDict<string>>>(settingsIn?["keybinds"]) ?? new JsDict<JsDict<string>>();
            settings.TutorialsSeen = Json.To<List<string>>(settingsIn?["tutorialsSeen"]) ?? new List<string>();
            var vendor = F(s, "vendor") as JObject;
            var museum = F(s, "museum") as JObject;
            var p = new Profile
            {
                RuneStorage = NumDict(F(s, "runeStorage")), Codex = ListOf<string>(s, "codex"), Hints = NumDict(F(s, "hints")),
                Fragments = Num(s, "fragments"), Pouch = ListOf<string>(s, "pouch"), Gold = Num(s, "gold"),
                Stash = stash.inv, SafePouch = safe.inv, Loadout = EmptyEquipment(), StashUpgrades = Num(s, "stashUpgrades"),
                Resonances = ListOf<string>(s, "resonances"), ResonanceHints = NumDict(F(s, "resonanceHints")),
                Stats = Merge(d.Stats, F(s, "stats")), Settings = settings,
                Crystals = Num(s, "crystals"), Facilities = Merge(d.Facilities, F(s, "facilities")),
                Vendor = new Vendor
                {
                    Stock = F(vendor, "stock") is JArray st ? st.Select(e => new StockEntry { Item = Game.Core.Items.DeserializeItem(e["item"]), Price = (double)e["price"] }).ToList() : new List<StockEntry>(),
                    SoldGold = Num(vendor, "soldGold"),
                },
                Collector = ListOf<CollectorRequest>(s, "collector"), Quests = ListOf<Quest>(s, "quests"), QuestRerollUsed = 0,
                Gallery = ItemList(s, "gallery"),
                Records = Merge(d.Records, F(s, "records")), Pity = NumDict(F(s, "pity")),
                Museum = new Museum { Fame = Num(museum, "fame"), Donations = ListOf<Donation>(museum, "donations") },
                Materials = Merge(d.Materials, F(s, "materials")), Overflow = ItemList(s, "overflow"), JunkCart = Json.To<JunkCart>(F(s, "junkCart")),
                Reactions = ListOf<string>(s, "reactions"),
                Combos = ListOf<string>(s, "combos"), Weapons = ListOf<string>(s, "weapons"), StartWeapon = (string)s["startWeapon"],
            };
            // v0.11.0: 흔들림 단계가 4단계로 바뀌며 기존 프로필도 한 번 '약하게'로 맞춘다
            if (!(settingsIn?["shakeV11"] is JValue sv && JsTruthy(sv))) { p.Settings.Shake = 1; p.Settings.ShakeV11 = true; }
            var loadout = F(s, "loadout") as JObject;
            foreach (var slot in Slots.SLOTS)
            {
                var it = F(loadout, slot);
                if (it != null && JsTruthy(it)) p.Loadout[slot] = (EquipItem)Game.Core.Items.DeserializeItem(it);
            }
            foreach (var it0 in Slots.SLOTS.Select(sl => (Item)p.Loadout.Get(sl)).Concat(p.Stash.AllItems()))
            {
                if (!(it0 is EquipItem it)) continue;
                // v0.4.0 이전 고대 주문 아이템: 수치 범위가 생겼으므로 한 번 굴려 준다
                if (!string.IsNullOrEmpty(it.Runeword) && it.RwRolls == null) Runewords.RollRunewordValues(it);
                // v0.6.0: 무기에 주력 스킬 부여, 이름이 바뀐 베이스·유니크 정리
                var b = GameData.GetBase(it.BaseId);
                if (!string.IsNullOrEmpty(b.WeaponType) && string.IsNullOrEmpty(it.MainSkill)) it.MainSkill = Weapons.RollMainSkill(GlobalRng.Instance, b.WeaponType, null, b.Id);
                if (!string.IsNullOrEmpty(it.UniqueId)) it.Name = GameData.GetUnique(it.UniqueId).Name;
                else if (!string.IsNullOrEmpty(it.Runeword)) it.Name = GameData.GetRuneword(it.Runeword).Name;
                else if (it.Rarity == "normal" && it.Unid != true) it.Name = b.Name;
            }
            // v0.17.0 옛 세이브: 기본 보급품에 보급품 표시 (한 번만)
            if (!(F(s, "supplyMigrated") is JToken sm && JsTruthy(sm)))
                foreach (var it in Slots.SLOTS.Select(sl => (Item)p.Loadout.Get(sl)).Concat(p.Stash.AllItems()).Concat(p.Overflow))
                    if (it != null && Game.Core.Items.LooksLikeSupply(it)) ((EquipItem)it).Supply = true;
            p.SupplyMigrated = true;
            // 저장된 자리에 못 놓은 아이템은 창고 빈자리에 다시 넣는다
            foreach (var it in stash.overflow.Concat(safe.overflow)) StoreItem(p, it);
            Resonance.ApplyMilestones(p);
            return p;
        }

        /// <summary>JS 참/거짓 판정</summary>
        public static bool JsTruthy(JToken t)
        {
            if (t == null) return false;
            switch (t.Type)
            {
                case JTokenType.Null: case JTokenType.Undefined: return false;
                case JTokenType.Boolean: return (bool)t;
                case JTokenType.Integer: case JTokenType.Float: { var d = (double)t; return d != 0 && !double.IsNaN(d); }
                case JTokenType.String: return ((string)t).Length > 0;
                default: return true;
            }
        }

        /// <summary>v1 → v2 마이그레이션: 석판 보관함·도감·힌트·조각·통계·설정은 유지하고, 석판 가방의 석판은 창고로 되돌린다</summary>
        public static Profile MigrateV1(JObject v1)
        {
            var p = DefaultProfile();
            p.RuneStorage = NumDict(F(v1, "runeStorage"));
            if (F(v1, "pouch") is JArray pouch) foreach (var r in pouch) { var k = (string)r; p.RuneStorage[k] = p.RuneStorage.Get(k, 0) + 1; }
            p.Codex = ListOf<string>(v1, "codex");
            p.Hints = NumDict(F(v1, "hints"));
            p.Fragments = Num(v1, "fragments");
            p.Stats = Merge(p.Stats, F(v1, "stats"));
            p.Settings = MergeSettings(p.Settings, F(v1, "settings"));
            return p;
        }

        public static Profile LoadProfile(ISaveStore kv)
        {
            try
            {
                var raw = kv?.GetItem(SAVE_KEY);
                if (!string.IsNullOrEmpty(raw)) return FromSaved(JObject.Parse(raw));
                // v0.8.0: v2 세이브는 id 매핑 표로 변환
                var v2 = kv?.GetItem(SAVE_KEY_V2);
                if (!string.IsNullOrEmpty(v2))
                {
                    var p = FromSaved((JObject)IdMap.MigrateSaveV2toV3(JObject.Parse(v2)));
                    SaveProfile(p, kv);
                    return p;
                }
                var old = kv?.GetItem(SAVE_KEY_V1);
                if (!string.IsNullOrEmpty(old))
                {
                    var v1 = JObject.Parse(old);
                    var mapped = (JObject)IdMap.MigrateSaveV2toV3(new JObject { ["runeStorage"] = v1["runeStorage"]?.DeepClone(), ["pouch"] = v1["pouch"]?.DeepClone(), ["codex"] = v1["codex"]?.DeepClone(), ["hints"] = v1["hints"]?.DeepClone() });
                    var merged = (JObject)v1.DeepClone();
                    foreach (var pr in mapped.Properties()) merged[pr.Name] = pr.Value;
                    var p = MigrateV1(merged);
                    SaveProfile(p, kv);
                    return p;
                }
                return DefaultProfile();
            }
            catch (Exception) { return DefaultProfile(); }
        }
        public static void SaveProfile(Profile p, ISaveStore kv)
        {
            try { kv?.SetItem(SAVE_KEY, ToSaved(p).ToString(Formatting.None)); } catch (Exception) { /* 저장 불가 환경 무시 */ }
        }

        /// <summary>아이템을 계정에 보관: 석판은 석판 보관함, 장비는 창고 그리드. 창고가 가득 차면 false</summary>
        public static bool StoreItem(Profile p, Item item)
        {
            if (item is EquipItem e && e.Supply == true) return false;
            if (item is RuneItem r) { AddRunes(p, new[] { r.RuneId }); return true; }
            return p.Stash.Add(item);
        }

        // ---------- 도감 / 힌트 ----------
        public static bool IsDiscovered(Profile p, string id) => p.Codex.Contains(id);
        public static bool DiscoverRuneword(Profile p, string id)
        {
            if (p.Codex.Contains(id)) return false;
            p.Codex.Add(id); p.Hints[id] = 3;
            return true;
        }
        /// <summary>해독 노트 1개 획득: 아직 모르는 고대 주문 하나의 힌트를 한 단계 공개 (진행 중 우선)</summary>
        public static FragmentResult AddFragment(Profile p)
        {
            p.Fragments++;
            var candidates = GameData.RUNEWORDS.Where(rw => !p.Codex.Contains(rw.Id) && p.Hints.Get(rw.Id, 0) < 3).ToList();
            if (candidates.Count == 0)
            {
                var res = JsSort.Sort(Resonance.RESONANCES.Where(r => !p.Resonances.Contains(r.Id) && p.ResonanceHints.Get(r.Id, 0) < 2).ToList(),
                    (a, b) => p.ResonanceHints.Get(b.Id, 0) - p.ResonanceHints.Get(a.Id, 0));
                if (res.Count == 0) return null;
                p.ResonanceHints[res[0].Id] = p.ResonanceHints.Get(res[0].Id, 0) + 1;
                return new FragmentResult { ResonanceId = res[0].Id, Level = p.ResonanceHints[res[0].Id] };
            }
            JsSort.Sort(candidates, (a, b) => p.Hints.Get(b.Id, 0) - p.Hints.Get(a.Id, 0));
            var target = candidates[0];
            p.Hints[target.Id] = p.Hints.Get(target.Id, 0) + 1;
            return new FragmentResult { RunewordId = target.Id, Level = p.Hints[target.Id] };
        }

        // ---------- 석판 보관함 / 합성 ----------
        public static void AddRunes(Profile p, IEnumerable<string> runeIds) { foreach (var r in runeIds) p.RuneStorage[r] = p.RuneStorage.Get(r, 0) + 1; }
        public static bool TakeRune(Profile p, string runeId)
        {
            if (!(p.RuneStorage.Get(runeId, 0) > 0)) return false;
            p.RuneStorage[runeId]--;
            if (p.RuneStorage[runeId] == 0) p.RuneStorage.Remove(runeId);
            return true;
        }
        public static double PouchSize(Profile p = null) => GameData.ECONOMY.RunePouch + (p != null ? Resonance.GetMilestoneBonuses(p).RunePouch : 0);
        public static bool PutInPouch(Profile p, string runeId)
        {
            if (p.Pouch.Count >= PouchSize(p) || !TakeRune(p, runeId)) return false;
            p.Pouch.Add(runeId);
            return true;
        }
        public static void RemoveFromPouch(Profile p, int index)
        {
            if (index < 0 || index >= p.Pouch.Count) return;
            var r = p.Pouch[index]; p.Pouch.RemoveAt(index);
            if (!string.IsNullOrEmpty(r)) AddRunes(p, new[] { r });
        }
        public const double SYNTH_COST = 3;
        static JObject altarFx = (JObject)Db.Raw("facilities")["facilities"]["altar"]["effects"];
        /// <summary>합성 비용 (해독 탁자 단계 반영)</summary>
        public static SynthCostInfo SynthCost(Profile p = null)
        {
            if (p == null) return new SynthCostInfo { Runes = SYNTH_COST, Gold = 0 };
            var lv = (int)p.Facilities.Get("altar", 0);
            double At(string k) { var a = (JArray)altarFx[k]; return lv >= 0 && lv < a.Count && a[lv].Type != JTokenType.Null ? (double)a[lv] : double.NaN; }
            return new SynthCostInfo { Runes = At("synthCost"), Gold = At("synthGold"), Bonus = At("synthBonusChance") };
        }
        /// <summary>같은 석판 3개 → 다음 순번 석판 1개. 결과 석판의 효과가 아직 없으면 불가</summary>
        public static RuneDef SynthTarget(string runeId)
        {
            var next = GameData.RuneByOrder(GameData.GetRune(runeId).Order + 1);
            return next != null && Game.Core.Items.RuneImplemented(next.Id) ? next : null;
        }
        public static string Synthesize(Profile p, string runeId, Rng rng = null)
        {
            rng ??= GlobalRng.Instance;
            var next = SynthTarget(runeId);
            var c = SynthCost(p);
            if (next == null || p.RuneStorage.Get(runeId, 0) < c.Runes || p.Gold < c.Gold) return null;
            p.RuneStorage[runeId] -= c.Runes;
            p.Gold -= c.Gold;
            if (p.RuneStorage[runeId] == 0) p.RuneStorage.Remove(runeId);
            var bonus = c.Bonus ?? 0;
            var n = bonus != 0 && !double.IsNaN(bonus) && rng.Chance(bonus) ? 2 : 1;
            p.RuneStorage[next.Id] = p.RuneStorage.Get(next.Id, 0) + n;
            return next.Id;
        }
    }
}
