// 웹 tests/*.test.ts 이식 (1): inventory · v0191 · sprites · data-integrity · skills016 · migration
// 각 클래스 = TS 파일 하나, 각 [Test] = it() 하나. 기대값은 TS 테스트와 같다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/inventory.test.ts</summary>
    public class InventoryTests
    {
        [SetUp] public void Init() => T.Reset();

        [Test] public void 크기_있는_아이템_배치_충돌()
        {
            var inv = new Inventory(10, 6);
            var sword = Items.CreateItem("rusty_machete");   // 1x3
            Assert.IsTrue(inv.Place(sword, 0, 0));
            var axe = Items.CreateItem("dig_pickaxe");   // 2x3
            Assert.IsFalse(inv.CanPlace(axe, 0, 0));
            Assert.IsTrue(inv.CanPlace(axe, 1, 0));
            Assert.IsFalse(inv.CanPlace(axe, 9, 0));   // 경계 밖
            Assert.IsFalse(inv.CanPlace(axe, 0, 4));
            Assert.AreEqual(sword.Uid, inv.ItemAt(0, 2)?.Item.Uid);
        }
        [Test] public void 가득_차면_add_실패()
        {
            var inv = new Inventory(2, 3);
            Assert.IsTrue(inv.Add(Items.CreateItem("dig_pickaxe")));
            Assert.IsFalse(inv.Add(Items.CreateRune("scarab")));
        }
        [Test] public void 이동_시_자기_자신은_충돌_무시()
        {
            var inv = new Inventory(4, 4);
            var helm = Items.CreateItem("pith_helmet");
            inv.Place(helm, 0, 0);
            Assert.IsTrue(inv.Place(helm, 1, 1));
            var e = inv.Get(helm.Uid);
            Assert.AreEqual(1, e.X); Assert.AreEqual(1, e.Y);
        }
    }

    /// <summary>tests/v0191.test.ts</summary>
    public class V0191Tests
    {
        [SetUp] public void Init() => T.Reset();

        [Test] public void 무기_내려_들기_바라보는_쪽_아래로()
        {
            var d = (double)HandAnims.HAND["rig"]["carry"]["downDeg"]["one"];
            Assert.AreEqual(d, HandAnims.CarryAngle("one", false));
            Assert.AreEqual(180 - d, HandAnims.CarryAngle("one", true));
            foreach (var c in new[] { "one", "two", "pistol", "rifle" }) { var a = HandAnims.CarryAngle(c, false).Value; Assert.Greater(a, 0); Assert.Less(a, 90); }
            Assert.IsNull(HandAnims.CarryAngle("none", false));
        }
        [Test] public void 각도_보간은_짧은_쪽으로()
        {
            T.Close(-180, HandAnims.LerpDeg(-170, 170, 0.5));
            T.Close(20, HandAnims.LerpDeg(10, 50, 0.25));
            T.Close(120, HandAnims.LerpDeg(0, 120, 1));
        }
        [Test] public void 패링_창_보너스_스카라베_떼()
        {
            var sw = GameData.GetMonster("scarab_swarm");
            Assert.AreEqual(0.2, sw.ParryWindowBonus);
            Assert.IsFalse(RightClick.IsParry(0, 0.3));
            Assert.IsTrue(RightClick.IsParry(0, 0.3, (double)RightClick.RC["block"]["parryWindow"] + sw.ParryWindowBonus.Value));
        }
    }

    /// <summary>tests/sprites.test.ts — 아틀라스는 tools/sync가 Assets/_Project/Art 로 복사한 것을 읽는다</summary>
    public class SpritesTests
    {
        static JObject Art(string rel) => JObject.Parse(File.ReadAllText(Path.Combine(T.ProjectDir, "Assets", "_Project", "Art", rel)));
        static readonly JObject A = Db.Raw("weaponAnchors");

        [Test] public void 모든_동작_방향_프레임이_아틀라스_손덮개_앵커에_있다()
        {
            var atlas = (JObject)Art("player/player.json")["frames"]; var hands = (JObject)Art("player/hands.json")["frames"];
            foreach (var p in ((JObject)A["anims"]).Properties())
            {
                if (p.Name == "reference") continue;
                int frames = (int)p.Value["frames"]; var cell = p.Value["cell"];
                foreach (var dir in new[] { "se", "ne" }) for (int i = 0; i < frames; i++)
                    {
                        var key = $"{p.Name}_{dir}_{i}";
                        Assert.IsNotNull(atlas[key], key); Assert.IsNotNull(hands[key], key);
                        var f = A["frames"][key];
                        Assert.IsNotNull(f, key);
                        CollectionAssert.Contains(new[] { "front", "back" }, (string)f["weaponLayer"]);
                        Assert.GreaterOrEqual((double)f["mainHand"]["x"], 0); Assert.Less((double)f["mainHand"]["x"], (double)cell[0]);
                        Assert.GreaterOrEqual((double)f["mainHand"]["y"], 0); Assert.Less((double)f["mainHand"]["y"], (double)cell[1]);
                    }
            }
        }
        [Test] public void 기획_프레임_수와_일치()
        {
            var want = new Dictionary<string, int> { ["idle"] = 4, ["run"] = 6, ["slash"] = 5, ["heavy"] = 5, ["thrust"] = 4, ["shoot"] = 4, ["roll"] = 5, ["hit"] = 2, ["death"] = 6, ["cast"] = 4 };
            foreach (var kv in want) Assert.AreEqual(kv.Value, (int)A["anims"][kv.Key]["frames"], kv.Key);
        }
        [Test] public void 무기_종류_베이스_보조구가_모두_그림을_가진다()
        {
            var W = Art("weapons/weapons.json");
            foreach (var p in ((JObject)A["weaponTypes"]).Properties()) { Assert.IsTrue(GameData.WEAPON_TYPES.ContainsKey(p.Name), p.Name); Assert.AreEqual(16, (int?)W[(string)p.Value]?["rot"]?["dirs"], (string)p.Value); }
            foreach (var p in ((JObject)A["byBase"]).Properties()) Assert.IsNotNull(W[(string)p.Value]?["rot"], (string)p.Value);
            foreach (var p in ((JObject)A["offhands"]).Properties()) Assert.IsNotNull(W[(string)p.Value], (string)p.Value);
            var bases = new HashSet<string>(GameData.BASES.Select(b => b.Id));
            foreach (var b in ((JObject)A["byBase"]).Properties().Concat(((JObject)A["offhands"]).Properties()).Select(p => p.Name)) Assert.IsTrue(bases.Contains(b), b);
            foreach (var b in GameData.BASES) if (b.Slot == "shield") Assert.IsNotNull(A["offhands"][b.Id], b.Id);
        }
        [Test] public void 무기_공격_동작은_4계열_중_하나_쥐는_점은_그림_안()
        {
            var W = Art("weapons/weapons.json");
            foreach (var p in ((JObject)A["weapons"]).Properties())
            {
                if ((bool?)p.Value["offhand"] == true) continue;
                CollectionAssert.Contains(new[] { "slash", "heavy", "thrust", "shoot" }, (string)p.Value["attackAnim"]);
                Assert.GreaterOrEqual((double)p.Value["grip"]["x"], 0); Assert.Less((double)p.Value["grip"]["x"], (double)W[p.Name]["size"][0]);
            }
        }
    }

    /// <summary>tests/data-integrity.test.ts</summary>
    public class DataIntegrityTests
    {
        public static readonly string[] SPECIAL_GRANTS = { "__dash_teleport", "__potion_poison" };

        [Test] public void 규모()
        {
            Assert.GreaterOrEqual(GameData.BASES.Count, 45);
            Assert.GreaterOrEqual(GameData.AFFIXES.Count, 40);
            Assert.GreaterOrEqual(GameData.UNIQUES.Count, 20);
            foreach (var s in new[] { "amulet", "ring", "belt", "boots" }) Assert.GreaterOrEqual(GameData.BASES.Count(b => b.Slot == s), 4, s);
        }
        [Test] public void 베이스_부위_구급상자칸_반지목걸이_홈()
        {
            foreach (var b in GameData.BASES)
            {
                CollectionAssert.Contains(Slots.BASE_SLOTS, b.Slot, b.Id);
                if (b.Slot == "belt") Assert.GreaterOrEqual(b.PotionSlots ?? -1, 1, b.Id); else Assert.IsNull(b.PotionSlots, b.Id);
                if (b.Slot == "ring" || b.Slot == "amulet") Assert.LessOrEqual(b.MaxSockets, 2, b.Id);
            }
        }
        [Test] public void 옵션_슬롯_발동_변환()
        {
            foreach (var a in GameData.AFFIXES)
            {
                foreach (var s in a.Slots ?? new List<string>()) CollectionAssert.Contains(Slots.BASE_SLOTS, s, a.Id);
                if (a.Stat == "procChance") { Assert.IsNotNull(a.Proc, a.Id); CollectionAssert.Contains(new[] { "proc", "active" }, GameData.GetSkill(a.Proc.Skill).Kind); }
                if (a.Stat == "convertPct") { Assert.IsNotNull(a.Convert, a.Id); CollectionAssert.Contains(new[] { "fire", "cold" }, a.Convert.To); }
                Assert.LessOrEqual(a.Min, a.Max);
            }
        }
        [Test] public void 유니크_베이스_변형부여()
        {
            var skip = new[] { "lost_foreman_pick", "vanished_leader_helm", "burnt_surveyor_coat", "abyss_witness_gloves" };
            foreach (var u in GameData.UNIQUES.Where(x => !skip.Contains(x.Id)))
            {
                Assert.DoesNotThrow(() => GameData.GetBase(u.Base), u.Id);
                var grants = u.Effects.Where(e => e.Stat == "grantVariant").ToList();
                Assert.GreaterOrEqual(grants.Count, 1, u.Id);
                foreach (var g in grants)
                {
                    if (SPECIAL_GRANTS.Contains(g.Grant)) continue;
                    var c = GameData.CARDS.FirstOrDefault(x => x.Id == g.Grant);
                    Assert.IsNotNull(c, $"{u.Id} → {g.Grant}");
                    Assert.AreEqual("variant", c.Kind);
                }
                foreach (var e in u.Effects) if (e.Stat == "procChance") Assert.DoesNotThrow(() => GameData.GetSkill(e.Proc.Skill));
            }
        }
        [Test] public void 고대주문_석판_슬롯_조합()
        {
            var seen = new HashSet<string>();
            foreach (var rw in GameData.RUNEWORDS)
            {
                CollectionAssert.Contains(Slots.BASE_SLOTS, rw.Slot, rw.Id);
                foreach (var r in rw.Runes) Assert.IsTrue(GameData.RUNES.Any(x => x.Id == r), $"{rw.Id}: {r}");
                Assert.AreEqual(rw.Sockets, rw.Runes.Count);
                var key = $"{rw.Slot}:{string.Join("-", rw.Runes)}"; Assert.IsFalse(seen.Contains(key), key); seen.Add(key);
                Assert.IsTrue(GameData.BASES.Any(b => b.Slot == rw.Slot && b.MaxSockets >= rw.Sockets), $"{rw.Id}: 각인 홈 {rw.Sockets}개를 받을 베이스");
            }
        }
        [Test] public void 스킬_설명_param_발동전용()
        {
            foreach (var s in GameData.SKILLS)
                foreach (Match m in Regex.Matches(s.Description, @"\{(\w+)\}")) Assert.IsTrue(s.Params.ContainsKey(m.Groups[1].Value), $"{s.Id}: {{{m.Groups[1].Value}}}");
            Assert.GreaterOrEqual(GameData.SKILLS.Count(s => s.Kind == "proc"), 6);
        }
        [Test] public void 카드_대상_스킬이_존재()
        {
            foreach (var c in GameData.CARDS) Assert.DoesNotThrow(() => GameData.GetSkill(c.Skill), c.Id);
        }
    }

    /// <summary>tests/skills016.test.ts</summary>
    public class Skills016Tests
    {
        static BuildState St(string tag = "melee", string main = "cleave", List<string> skills = null, List<string> slots = null, JsDict<double> cards = null) =>
            new BuildState { Skills = skills ?? new List<string>(), Slots = slots ?? new List<string> { null, null, null, null }, Cards = cards ?? new CardStacks(), MainSkill = main, Tag = tag };

        [Test] public void 무기_종류마다_주력_후보_4종()
        {
            foreach (var kv in GameData.WEAPON_TYPES)
            {
                var mains = kv.Value.Mains.KeysInOrder();
                Assert.AreEqual(4, mains.Count, kv.Key);
                foreach (var m in mains) { Assert.AreEqual("main", GameData.GetSkill(m).Kind, m); Assert.AreEqual(kv.Value.Tag, GameData.GetSkill(m).Tag, m); }
            }
        }
        [Test] public void 계열_태그_누락_없음()
        {
            foreach (var s in GameData.SKILLS)
            {
                Assert.IsFalse(string.IsNullOrEmpty(s.Family), s.Id);
                Assert.IsTrue(Skills.FAMILY_NAMES.ContainsKey(s.Family), s.Id);
                if (s.Family != "physical") Assert.IsTrue(StatCalc.STAT_LABELS.ContainsKey(Skills.FAMILY_STAT[s.Family]), s.Id);
            }
            foreach (var f in new[] { "fire", "cold", "poison", "bleed", "earth", "light", "curse" }) Assert.GreaterOrEqual(GameData.SKILLS.Count(s => s.Kind == "active" && s.Family == f), 1, f);
        }
        [Test] public void 새_액티브는_impl_몸체_동작은_5계열()
        {
            var impls = new HashSet<string> { "cone", "nova", "blast", "line", "projectile", "field", "buff", "turret", "summon" };
            foreach (var s in GameData.SKILLS.Where(x => x.Kind == "active"))
            {
                if (!string.IsNullOrEmpty(s.Anim)) CollectionAssert.Contains(new[] { "slash", "heavy", "thrust", "shoot", "cast" }, s.Anim, s.Id);
                if (!string.IsNullOrEmpty(s.Impl)) Assert.IsTrue(impls.Contains(s.Impl), s.Id);
            }
            Assert.AreEqual(18, GameData.SKILLS.Count(s => !string.IsNullOrEmpty(s.Impl)));
        }
        [Test] public void 패시브_statParams는_params에_있고_실제_스탯_키()
        {
            foreach (var s in GameData.SKILLS.Where(x => x.StatParams != null))
                foreach (var k in s.StatParams) { Assert.IsTrue(s.Params.ContainsKey(k), $"{s.Id}.{k}"); Assert.IsTrue(StatCalc.STAT_LABELS.ContainsKey(k), k); }
        }
        [Test] public void 계열_숙련()
        {
            Assert.AreEqual(0, Skills.FamilyMastery("fire", new CardStacks()));
            Assert.AreEqual(6, Skills.FamilyMastery("fire", new CardStacks { ["ember_slash.dmg"] = 2, ["flame_cleave.dmg"] = 1 }));
            Assert.AreEqual(0, Skills.FamilyMastery("cold", new CardStacks { ["ember_slash.dmg"] = 2 }));
            var many = new CardStacks(); foreach (var c in GameData.CARDS.Where(c => GameData.GetSkill(c.Skill).Family == "fire")) many[c.Id] = 3;
            Assert.AreEqual(30, Skills.FamilyMastery("fire", many));
            Assert.AreEqual(0, Skills.FamilyMastery("physical", new CardStacks { ["cleave.dmg"] = 3 }));
        }
        [Test] public void 계열_보너스는_숙련_더하기_계열_피해_스탯()
        {
            Assert.AreEqual(22, Skills.FamilyBonus("fire", new CardStacks { ["ember_slash.dmg"] = 1 }, new JsDict<double> { ["fireSkillPct"] = 20 }));
            Assert.AreEqual(0, Skills.FamilyBonus("poison", new CardStacks(), new JsDict<double> { ["fireSkillPct"] = 20 }));
        }
        [Test] public void 삼지선다_태그_잠금과_비율_순서()
        {
            var pools = Progression.ChoicePools(St(tag: "ranged", main: "rapid_shot"));
            foreach (var c in pools.NewSkill.Concat(pools.Passive)) Assert.IsTrue(Weapons.SkillUsable(c.Id, "ranged"), c.Id);
            Assert.IsFalse(pools.NewSkill.Any(c => c.Tag == "melee"));
            var rng = new Rng(7); int n = 20000; var cnt = new Dictionary<string, double>();
            var s0 = St(skills: new List<string> { "leap", "rage" }, slots: new List<string> { "leap", null, null, null });
            for (int i = 0; i < n; i++) foreach (var c in Progression.RollChoices(rng, s0)) cnt[c.Type] = (cnt.TryGetValue(c.Type, out var v) ? v : 0) + 1;
            var tot = cnt.Values.Sum();
            Assert.Greater(cnt["mainCard"] / tot, cnt["passive"] / tot);
            Assert.Greater(cnt["mainCard"] / tot, cnt["newSkill"] / tot);
        }
    }

    /// <summary>tests/migration.test.ts</summary>
    public class MigrationTests
    {
        [SetUp] public void Init() => T.Reset();

        static void Check(Dictionary<string, string> map, int n, Action<string> exists)
        {
            Assert.AreEqual(n, map.Count);
            Assert.AreEqual(n, new HashSet<string>(map.Values).Count);
            foreach (var v in map.Values) Assert.DoesNotThrow(() => exists(v), v);
        }
        [Test] public void 모든_기존_id가_새_id로_대응()
        {
            Check(IdMap.TABLET_IDS, GameData.RUNES.Count, id => GameData.GetRune(id));
            Check(IdMap.INCANTATION_IDS, GameData.RUNEWORDS.Count - 3, id => GameData.GetRuneword(id));
            Check(IdMap.RESONANCE_IDS, Resonance.RESONANCES.Count, id => { if (!Resonance.RESONANCES.Any(r => r.Id == id)) throw new Exception(id); });
            Check(IdMap.BASE_IDS, 27 - 1, id => GameData.GetBase(id));
            Check(IdMap.UNIQUE_IDS, 4, id => GameData.GetUnique(id));
            Check(IdMap.MONSTER_IDS, GameData.MONSTERS.Count(m => m.Id != "shield_mummy" && m.Id != "blast_scarab"), id => GameData.GetMonster(id));
            Check(IdMap.WEAPON_TYPE_IDS, GameData.WEAPON_TYPES.Count, id => { if (!GameData.WEAPON_TYPES.ContainsKey(id)) throw new Exception(id); });
        }
        [Test] public void v2_세이브를_변환하면_그대로_로드된다()
        {
            var kv = new MemorySaveStore();
            var sword = new JObject { ["kind"] = "equip", ["baseId"] = "short_sword", ["rarity"] = "normal", ["name"] = "불씨", ["affixes"] = new JArray(), ["sockets"] = 2, ["socketed"] = new JArray("kenaz", "raidho"), ["runeword"] = "ember", ["rwRolls"] = new JArray(10, 9), ["mainSkill"] = "bash" };
            var uniq = new JObject { ["kind"] = "equip", ["baseId"] = "war_axe", ["rarity"] = "unique", ["name"] = "묘지기의 망치", ["uniqueId"] = "gravekeeper_axe", ["affixes"] = new JArray(), ["sockets"] = 0, ["socketed"] = new JArray(), ["mainSkill"] = "smash" };
            var helm = new JObject { ["kind"] = "equip", ["baseId"] = "iron_helm", ["rarity"] = "normal", ["name"] = "철 투구", ["affixes"] = new JArray(), ["sockets"] = 0, ["socketed"] = new JArray() };
            kv.SetItem(Save.SAVE_KEY_V2, new JObject
            {
                ["version"] = 2, ["runeStorage"] = new JObject { ["fehu"] = 2, ["isa"] = 1 }, ["pouch"] = new JArray("kenaz"), ["codex"] = new JArray("ember", "frost_oath"), ["hints"] = new JObject { ["dawn"] = 2 }, ["fragments"] = 3, ["gold"] = 777,
                ["resonances"] = new JArray("steam_burst"), ["resonanceHints"] = new JObject { ["light_thorns"] = 1 },
                ["stash"] = new JObject { ["cols"] = 10, ["rows"] = 8, ["entries"] = new JArray(new JObject { ["item"] = uniq, ["x"] = 0, ["y"] = 0 }, new JObject { ["item"] = new JObject { ["kind"] = "rune", ["runeId"] = "othala" }, ["x"] = 3, ["y"] = 0 }) },
                ["safePouch"] = new JObject { ["cols"] = 2, ["rows"] = 2, ["entries"] = new JArray() }, ["loadout"] = new JObject { ["weapon"] = sword, ["helm"] = helm },
                ["collector"] = new JArray(new JObject { ["type"] = "runes", ["rune"] = "gebo", ["count"] = 3 }, new JObject { ["type"] = "mainSkill", ["skill"] = "pierce", ["weaponType"] = "spear" }),
                ["gallery"] = new JArray(helm.DeepClone()), ["stats"] = new JObject { ["runs"] = 5, ["maxDepth"] = 3 },
            }.ToString(Newtonsoft.Json.Formatting.None));
            var p = Save.LoadProfile(kv);
            T.Eq(new { scarab = 2, moon = 1 }, p.RuneStorage);
            T.Eq(new[] { "flame" }, p.Pouch);
            T.Eq(new[] { "sun_ember", "moon_oath" }, p.Codex);
            T.Eq(new { morning_star = 2 }, p.Hints);
            T.Eq(new[] { "sun_moon_clash" }, p.Resonances);
            T.Eq(new { stinging_dawn = 1 }, p.ResonanceHints);
            var w = p.Loadout.Weapon;
            Assert.AreEqual("rusty_machete", w.BaseId);
            T.Eq(new[] { "flame", "falcon" }, w.Socketed);
            Assert.AreEqual("sun_ember", w.Runeword);
            Assert.AreEqual("태양신의 불씨", w.Name);
            Assert.AreEqual("pith_helmet", p.Loadout["helm"].BaseId);
            var all = p.Stash.AllItems(); var u = (EquipItem)all[0]; var r = (RuneItem)all[1];
            Assert.AreEqual("lost_foreman_pick", u.UniqueId);
            Assert.AreEqual("dig_pickaxe", u.BaseId);
            Assert.AreEqual("abyss_gate", r.RuneId);
            Assert.AreEqual("scales", p.Collector[0].Rune);
            Assert.AreEqual("harpoon", p.Collector[1].WeaponType);
            Assert.AreEqual("pith_helmet", ((EquipItem)p.Gallery[0]).BaseId);
            Assert.AreEqual(777, p.Gold);
            Assert.IsNotNull(kv.GetItem(Save.SAVE_KEY));
            var q = Save.LoadProfile(kv);
            Assert.AreEqual("sun_ember", q.Loadout.Weapon.Runeword);
            T.Eq(new { scarab = 2, moon = 1 }, q.RuneStorage);
        }
    }
}
