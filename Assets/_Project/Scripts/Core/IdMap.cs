// idmap.ts — v0.8.0 기존 id → 새 id 매핑 + v2 → v3 세이브 변환 (세이브 JSON을 그대로 다루므로 JObject 사용)
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public static class IdMap
    {
        public static readonly Dictionary<string, string> TABLET_IDS = new Dictionary<string, string>
        {
            ["fehu"] = "scarab", ["uruz"] = "bull", ["thurisaz"] = "scorpion", ["ansuz"] = "eye", ["raidho"] = "falcon", ["kenaz"] = "flame",
            ["gebo"] = "scales", ["wunjo"] = "ankh", ["hagalaz"] = "storm", ["naudiz"] = "jackal", ["isa"] = "moon", ["jera"] = "sheaf",
            ["eihwaz"] = "pillar", ["perthro"] = "fate_thread", ["algiz"] = "wing", ["sowilo"] = "sun_disc", ["tiwaz"] = "kings_spear", ["berkano"] = "life_tree",
            ["ehwaz"] = "feathered_serpent", ["mannaz"] = "kings_face", ["laguz"] = "wave", ["ingwaz"] = "golden_mask", ["dagaz"] = "dawn_star", ["othala"] = "abyss_gate",
        };
        public static readonly Dictionary<string, string> INCANTATION_IDS = new Dictionary<string, string>
        {
            ["ember"] = "sun_ember", ["merchants_blessing"] = "pharaoh_wealth", ["crown_of_thorns"] = "scorpion_crown", ["frost_oath"] = "moon_oath",
            ["winters_gate"] = "storm_gate", ["sunspear"] = "sun_disc_spear", ["dawn"] = "morning_star", ["twilight_king"] = "abyss_king",
        };
        public static readonly Dictionary<string, string> RESONANCE_IDS = new Dictionary<string, string>
        {
            ["steam_burst"] = "sun_moon_clash", ["light_thorns"] = "stinging_dawn", ["frozen_vault"] = "moonlit_treasury",
            ["dawnspear"] = "first_light", ["eternal_winter"] = "endless_night", ["regal_thorns"] = "abyssal_majesty",
        };
        public static readonly Dictionary<string, string> BASE_IDS = new Dictionary<string, string>
        {
            ["short_sword"] = "rusty_machete", ["broad_sword"] = "field_machete", ["knight_sword"] = "officers_sabre", ["claymore"] = "rusty_cleaver",
            ["grand_blade"] = "great_cleaver", ["flanged_mace"] = "hand_pick", ["war_axe"] = "dig_pickaxe", ["maul"] = "great_pickaxe",
            ["short_spear"] = "crowbar", ["pike"] = "harpoon", ["halberd"] = "whaling_harpoon", ["short_bow"] = "six_shooter",
            ["long_bow"] = "lever_rifle", ["war_bow"] = "double_shotgun", ["leather_cap"] = "miners_cap", ["iron_helm"] = "pith_helmet",
            ["great_helm"] = "leaders_pith", ["quilted_armor"] = "khaki_coveralls", ["chain_mail"] = "leather_vest", ["plate_cuirass"] = "canvas_duster",
            ["buckler"] = "leather_shield", ["round_shield"] = "iron_plate_shield", ["tower_shield"] = "storm_lantern", ["leather_gloves"] = "leather_gloves",
            ["chain_gloves"] = "work_gloves", ["gauntlets"] = "brass_gloves",
        };
        public static readonly Dictionary<string, string> UNIQUE_IDS = new Dictionary<string, string>
        {
            ["gravekeeper_axe"] = "lost_foreman_pick", ["crownless_king"] = "vanished_leader_helm", ["ashen_cuirass"] = "burnt_surveyor_coat", ["deepwarden_grip"] = "abyss_witness_gloves",
        };
        public static readonly Dictionary<string, string> MONSTER_IDS = new Dictionary<string, string>
        {
            ["skeleton_warrior"] = "mummy_laborer", ["skeleton_archer"] = "cursed_marksman", ["ghoul"] = "sand_jackal", ["bat"] = "scarab_swarm",
            ["treasure_goblin"] = "tomb_robber", ["grave_lord"] = "cursed_high_priest",
        };
        public static readonly Dictionary<string, string> WEAPON_TYPE_IDS = new Dictionary<string, string>
        {
            ["greatsword"] = "cleaver", ["hammer"] = "pickaxe", ["spear"] = "harpoon", ["sword"] = "machete", ["bow"] = "firearm",
        };

        static bool Truthy(JToken t) => t != null && t.Type != JTokenType.Null && t.Type != JTokenType.Undefined
            && !(t.Type == JTokenType.Boolean && !(bool)t) && !(t.Type == JTokenType.String && (string)t == "")
            && !((t.Type == JTokenType.Integer || t.Type == JTokenType.Float) && ((double)t == 0 || double.IsNaN((double)t)));

        /// <summary>m(table, id): 문자열이면 표에서 바꾸고, 아니면 그대로</summary>
        static JToken M(Dictionary<string, string> table, JToken id)
        {
            if (id != null && id.Type == JTokenType.String) { var s = (string)id; return table.TryGetValue(s, out var v) ? v : s; }
            return id?.DeepClone();
        }
        static JObject MapKeys(Dictionary<string, string> table, JToken o)
        {
            var outObj = new JObject();
            if (o is JObject jo) foreach (var p in jo.Properties()) outObj[table.TryGetValue(p.Name, out var v) ? v : p.Name] = p.Value.DeepClone();
            return outObj;
        }
        static JArray MapArr(Dictionary<string, string> table, JToken arr)
        {
            var a = new JArray();
            if (arr is JArray ja) foreach (var x in ja) a.Add(M(table, x) ?? JValue.CreateNull());
            return a;
        }
        static void SetOrRemove(JObject o, string key, JToken v) { if (v == null) o.Remove(key); else o[key] = v; }

        /// <summary>저장된 아이템 1개의 id 변환</summary>
        public static JToken MigrateItemIds(JToken itTok)
        {
            if (!Truthy(itTok) || !(itTok is JObject it)) return itTok;
            var kind = (string)it["kind"];
            if (kind == "rune") { var o = (JObject)it.DeepClone(); SetOrRemove(o, "runeId", M(TABLET_IDS, it["runeId"])); return o; }
            if (kind != "equip") return it;
            var r = (JObject)it.DeepClone();
            SetOrRemove(r, "baseId", M(BASE_IDS, it["baseId"]));
            SetOrRemove(r, "uniqueId", Truthy(it["uniqueId"]) ? M(UNIQUE_IDS, it["uniqueId"]) : null);
            SetOrRemove(r, "runeword", Truthy(it["runeword"]) ? M(INCANTATION_IDS, it["runeword"]) : null);
            r["socketed"] = MapArr(TABLET_IDS, it["socketed"] is JArray ? it["socketed"] : new JArray());
            return r;
        }
        static JToken MigrateGrid(JToken g)
        {
            if (!Truthy(g) || !(g is JObject go)) return g;
            var o = (JObject)go.DeepClone();
            var entries = new JArray();
            if (go["entries"] is JArray ea) foreach (var e in ea)
                {
                    var ne = e is JObject eo ? (JObject)eo.DeepClone() : new JObject();
                    var mi = MigrateItemIds(e?["item"]);
                    SetOrRemove(ne, "item", mi);
                    entries.Add(ne);
                }
            o["entries"] = entries;
            return o;
        }

        /// <summary>v2 세이브(JSON) → v3: 석판·주문·공명·베이스·유니크·무기 종류 id 변환</summary>
        public static JObject MigrateSaveV2toV3(JObject s)
        {
            var loadout = new JObject();
            if (s["loadout"] is JObject lo) foreach (var p in lo.Properties()) loadout[p.Name] = Truthy(p.Value) ? MigrateItemIds(p.Value) : JValue.CreateNull();
            var collector = new JArray();
            if (s["collector"] is JArray ca) foreach (var r in ca)
                {
                    var o = r is JObject ro ? (JObject)ro.DeepClone() : new JObject();
                    if (Truthy(r?["rune"])) o["rune"] = M(TABLET_IDS, r["rune"]);
                    if (Truthy(r?["weaponType"])) o["weaponType"] = M(WEAPON_TYPE_IDS, r["weaponType"]);
                    collector.Add(o);
                }
            var vendor = s["vendor"];
            var outObj = (JObject)s.DeepClone();
            outObj["version"] = 3;
            outObj["runeStorage"] = MapKeys(TABLET_IDS, s["runeStorage"]);
            outObj["pouch"] = MapArr(TABLET_IDS, s["pouch"]);
            outObj["codex"] = MapArr(INCANTATION_IDS, s["codex"]);
            outObj["hints"] = MapKeys(INCANTATION_IDS, s["hints"]);
            outObj["resonances"] = MapArr(RESONANCE_IDS, s["resonances"]);
            outObj["resonanceHints"] = MapKeys(RESONANCE_IDS, s["resonanceHints"]);
            SetOrRemove(outObj, "stash", MigrateGrid(s["stash"])?.DeepClone());
            SetOrRemove(outObj, "safePouch", MigrateGrid(s["safePouch"])?.DeepClone());
            outObj["loadout"] = loadout;
            if (Truthy(vendor) && vendor is JObject vo)
            {
                var nv = (JObject)vo.DeepClone();
                var stock = new JArray();
                if (vo["stock"] is JArray sa) foreach (var e in sa)
                    {
                        var ne = e is JObject eo ? (JObject)eo.DeepClone() : new JObject();
                        SetOrRemove(ne, "item", MigrateItemIds(e?["item"]));
                        stock.Add(ne);
                    }
                nv["stock"] = stock;
                outObj["vendor"] = nv;
            }
            else SetOrRemove(outObj, "vendor", vendor?.DeepClone());
            outObj["collector"] = collector;
            var gallery = new JArray();
            if (s["gallery"] is JArray ga) foreach (var g in ga) gallery.Add(MigrateItemIds(g)?.DeepClone() ?? JValue.CreateNull());
            outObj["gallery"] = gallery;
            return outObj;
        }
    }
}
