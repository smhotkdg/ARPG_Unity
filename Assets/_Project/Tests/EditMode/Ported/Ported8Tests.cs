// 웹 tests/*.test.ts 이식 (8): progression
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/progression.test.ts</summary>
    public class ProgressionTests
    {
        const int N = 100_000;
        [SetUp] public void Init() => T.Reset();
        static BuildState St(string tag = "melee", string main = "cleave", List<string> skills = null, List<string> slots = null, JsDict<double> cards = null) =>
            new BuildState { Skills = skills ?? new List<string>(), Slots = slots ?? new List<string> { null, null, null, null }, Cards = cards ?? new CardStacks(), MainSkill = main, Tag = tag };
        static List<string> L(params string[] xs) => xs.ToList();

        [Test] public void 카드가_존재하는_스킬을_가리키고_param이_있다()
        {
            var ids = new HashSet<string>(GameData.SKILLS.Select(s => s.Id));
            foreach (var c in GameData.CARDS)
            {
                Assert.IsTrue(ids.Contains(c.Skill), c.Id);
                if (c.Kind == "num") { Assert.IsTrue(GameData.GetSkill(c.Skill).Params.ContainsKey(c.Param), c.Id); Assert.IsTrue(c.Mul != null || c.Add != null, c.Id); }
                else { Assert.IsFalse(string.IsNullOrEmpty(c.Group), c.Id); Assert.IsFalse(string.IsNullOrEmpty(c.Mod), c.Id); }
                if (c.Params != null) foreach (var k in c.Params.Keys) Assert.IsTrue(GameData.GetSkill(c.Skill).Params.ContainsKey(k), $"{c.Id}.{k}");
            }
            Assert.AreEqual(GameData.CARDS.Count, GameData.CARDS.Select(c => c.Id).Distinct().Count());
        }
        [Test] public void 설명의_param_태그_종류()
        {
            foreach (var s in GameData.SKILLS)
            {
                foreach (Match m in Regex.Matches(s.Description, @"\{(\w+)\}")) Assert.IsTrue(s.Params.ContainsKey(m.Groups[1].Value), $"{s.Id}:{{{m.Groups[1].Value}}}");
                CollectionAssert.Contains(new[] { "melee", "ranged", "common" }, s.Tag);
                CollectionAssert.Contains(new[] { "main", "active", "passive", "proc" }, s.Kind);
                if (s.Kind == "main") Assert.IsFalse(string.IsNullOrEmpty(s.Shape), s.Id);
                if (s.Kind == "active") { Assert.Greater(s.Mana, 0, s.Id); Assert.Greater(s.Cooldown, 0, s.Id); Assert.IsFalse(string.IsNullOrEmpty(s.Target), s.Id); }
            }
        }
        [Test] public void 주력_카드_6장_이상_변형_그룹()
        {
            foreach (var s in GameData.SKILLS)
            {
                if (s.Hidden == true || s.Kind == "proc") continue;
                var cs = Skills.CardsOfSkill(s.Id);
                Assert.GreaterOrEqual(cs.Count, s.Kind == "main" ? 6 : 4, s.Id);
                var groups = cs.Where(c => c.Kind == "variant").GroupBy(c => c.Group).Select(g => g.Count());
                Assert.IsTrue(groups.Any(n => n >= 2), s.Id);
            }
        }
        [Test] public void 명세_목록()
        {
            var vis = GameData.SKILLS.Where(s => s.Hidden != true).ToList();
            Assert.AreEqual(20, vis.Count(s => s.Kind == "main"));
            var act = vis.Where(s => s.Kind == "active").ToList();
            Assert.AreEqual(16, act.Count(s => s.Tag == "melee"));
            Assert.AreEqual(12, act.Count(s => s.Tag == "ranged"));
            Assert.AreEqual(8, act.Count(s => s.Tag == "common"));
            Assert.AreEqual(16, vis.Count(s => s.Kind == "passive"));
            var procs = GameData.SKILLS.Count(s => s.Kind == "proc");
            Assert.GreaterOrEqual(procs, 6); Assert.LessOrEqual(procs, 8);
        }
        [Test] public void 무기_종류와_베이스()
        {
            foreach (var kv in GameData.WEAPON_TYPES)
            {
                var bases = GameData.BASES.Count(b => b.WeaponType == kv.Key);
                Assert.GreaterOrEqual(bases, 2, kv.Key); Assert.LessOrEqual(bases, 4, kv.Key);
                foreach (var id in kv.Value.Mains.Keys) { Assert.AreEqual("main", GameData.GetSkill(id).Kind); Assert.AreEqual(kv.Value.Tag, GameData.GetSkill(id).Tag); }
            }
            foreach (var b in GameData.BASES.Where(x => x.Slot == "weapon")) Assert.IsFalse(string.IsNullOrEmpty(b.WeaponType), b.Id);
        }
        [Test] public void 주력_굴림_분포()
        {
            foreach (var kv in GameData.WEAPON_TYPES)
            {
                var rng = new Rng(kv.Key.Length * 101); var counts = new Dictionary<string, int>();
                for (int i = 0; i < N; i++) { var m = Weapons.RollMainSkill(rng, kv.Key); counts[m] = (counts.TryGetValue(m, out var v) ? v : 0) + 1; }
                var total = kv.Value.Mains.Values.Sum();
                foreach (var m in kv.Value.Mains) Assert.LessOrEqual(Math.Abs(counts[m.Key] / (double)N * 100 - m.Value / total * 100), 1, $"{kv.Key}.{m.Key}");
            }
        }
        [Test] public void 생성된_무기는_주력_스킬을_가진다()
        {
            var rng = new Rng(7);
            for (int i = 0; i < 2000; i++)
            {
                var it = Items.GenerateItem(rng);
                var w = GameData.BASES.First(b => b.Id == it.BaseId).WeaponType;
                if (w != null) CollectionAssert.Contains(GameData.WEAPON_TYPES[w].Mains.Keys, it.MainSkill);
                else Assert.IsNull(it.MainSkill);
            }
        }
        [Test] public void 무기_없음은_맨손_활은_원거리()
        {
            Assert.AreEqual("fists", Weapons.MainSkillOf(Save.EmptyEquipment()));
            var eq = Save.EmptyEquipment(); eq["weapon"] = Items.CreateItem("lever_rifle"); eq.Weapon.MainSkill = "spread_shot";
            Assert.AreEqual("spread_shot", Weapons.MainSkillOf(eq));
            Assert.AreEqual("ranged", Weapons.WeaponTag(eq));
        }
        [Test] public void 수치형은_최대_3중첩_변형형은_그룹에서_하나()
        {
            var cards = new CardStacks();
            for (int i = 0; i < 5; i++) Skills.AddCard(cards, "gs_whirl.radius");
            Assert.AreEqual(3, cards["gs_whirl.radius"]);
            T.Close(1.6 * 1.6, Skills.SkillParams("gs_whirl", cards)["radius"], 2);
            Assert.IsTrue(Skills.AddCard(cards, "gs_whirl.pull"));
            Assert.IsFalse(Skills.AddCard(cards, "gs_whirl.bleed"));
            Assert.IsFalse(Skills.CardAvailable(GameData.CARDS.First(c => c.Id == "gs_whirl.bleed"), cards));
        }
        [Test] public void 변형_카드의_params_덮어쓰기()
        {
            Assert.AreEqual(3, Skills.SkillParams("triple_thrust", new CardStacks())["hits"]);
            Assert.AreEqual(4, Skills.SkillParams("triple_thrust", new CardStacks { ["triple_thrust.four"] = 1 })["hits"]);
        }
        [Test] public void 장비_스킬_옵션은_추가_중첩()
        {
            Assert.AreEqual(3 + 5, Skills.SkillParams("pierce_arrow", new CardStacks { ["pierce_arrow.pierce"] = 3 }, new JsDict<double> { ["pierce_arrow.pierce"] = 2 })["pierce"]);
        }
        [Test] public void 선택지_종류_분포()
        {
            var rng = new Rng(11); var counts = new Dictionary<string, double> { ["mainCard"] = 0, ["ownedCard"] = 0, ["newSkill"] = 0, ["passive"] = 0 }; double total = 0;
            for (int i = 0; i < 20000; i++)
                foreach (var c in Progression.RollChoices(rng, St(skills: L("leap", "charge"), slots: L("leap", "charge", null, null)))) { counts[c.Type]++; total++; }
            var w = GameData.SKILL_CONFIG.LevelUp.Weights; var wt = w.Values.Sum();
            foreach (var k in w.Keys) Assert.LessOrEqual(Math.Abs(counts[k] / total * 100 - w[k] / wt * 100), 3, k);
        }
        [Test] public void 세_장_중복_없음_같은_종류만은_아님()
        {
            var rng = new Rng(3);
            for (int i = 0; i < 3000; i++)
            {
                var cs = Progression.RollChoices(rng, St(skills: L("leap"), slots: L("leap", null, null, null)));
                Assert.AreEqual(3, cs.Count);
                Assert.AreEqual(3, cs.Select(c => c.CardId ?? c.SkillId).Distinct().Count());
                Assert.Greater(cs.Select(c => c.Type).Distinct().Count(), 1);
            }
        }
        [Test] public void 액티브가_없으면_새_스킬_1장_보장()
        {
            var rng = new Rng(5);
            for (int i = 0; i < 500; i++) Assert.IsTrue(Progression.RollChoices(rng, St()).Any(c => c.Type == "newSkill"));
        }
        [Test] public void 태그_필터()
        {
            var rng = new Rng(9);
            string Id(Choice c) => c.CardId != null ? GameData.CARDS.First(x => x.Id == c.CardId).Skill : c.SkillId;
            for (int i = 0; i < 3000; i++)
            {
                foreach (var c in Progression.RollChoices(rng, St(tag: "ranged", main: "rapid_shot", skills: L("leap", "arrow_rain"), slots: L("leap", "arrow_rain", null, null)))) Assert.IsTrue(Weapons.SkillUsable(Id(c), "ranged"), Id(c));
                foreach (var c in Progression.RollChoices(rng, St(tag: "melee", skills: L("arrow_rain", "leap"), slots: L("arrow_rain", "leap", null, null)))) Assert.AreNotEqual("ranged", GameData.GetSkill(Id(c)).Tag, Id(c));
            }
        }
        [Test] public void 슬롯이_가득_차면_교체로만_등장()
        {
            var rng = new Rng(13);
            var full = St(skills: L("leap", "charge", "tremor", "rush"), slots: L("leap", "charge", "tremor", "rush"));
            int withNew = 0; const int R = 4000;
            for (int i = 0; i < R; i++) { var n = Progression.RollChoices(rng, full).FirstOrDefault(c => c.Type == "newSkill"); if (n != null) { withNew++; Assert.IsTrue(n.Replace); } }
            Assert.Less(withNew / (double)R, GameData.SKILL_CONFIG.LevelUp.ReplaceChance + 0.03);
            Assert.Greater(withNew, 0);
            var s2 = St(skills: L("leap", "charge", "tremor", "rush"), slots: L("leap", "charge", "tremor", "rush"), cards: new CardStacks { ["charge.dmg"] = 2, ["leap.dmg"] = 1 });
            Assert.AreEqual(1, Progression.ApplyChoice(s2, new Choice { Type = "newSkill", SkillId = "fissure", Replace = true }, 1));
            T.Eq(new[] { "leap", "fissure", "tremor", "rush" }, s2.Slots);
            CollectionAssert.DoesNotContain(s2.Skills, "charge");
            Assert.IsFalse(s2.Cards.ContainsKey("charge.dmg"));
            Assert.AreEqual(1, s2.Cards["leap.dmg"]);
        }
        [Test] public void 후보_풀_주력_카드는_현재_주력_것만()
        {
            var pools = Progression.ChoicePools(St(main: "pierce"));
            Assert.IsTrue(pools.MainCard.All(c => c.Skill == "pierce"));
            Assert.AreEqual(Skills.CardsOfSkill("pierce").Count, pools.MainCard.Count);
        }
        [Test] public void 주력_카드는_주력별로_보관()
        {
            var cards = new CardStacks { ["cleave.dmg"] = 2, ["cleave.radius"] = 1, ["pierce.dmg"] = 1 };
            Assert.AreEqual(3, Weapons.InactiveMainCards(cards, "pierce"));
            Assert.AreEqual(1, Weapons.InactiveMainCards(cards, "cleave"));
            var eq = Save.EmptyEquipment(); eq["weapon"] = Items.CreateItem("crowbar"); eq.Weapon.MainSkill = "pierce";
            var back = Items.CreateItem("rusty_cleaver"); back.MainSkill = "cleave";
            var pv = Weapons.SwapPreview(eq, back, L("leap"), cards);
            Assert.IsTrue(pv.MainChanges);
            Assert.AreEqual(3, pv.RestoredCards);
            Assert.AreEqual(0, pv.Locked.Count);
        }
        [Test] public void 근접_활_교체시_전용_스킬_잠김()
        {
            var eq = Save.EmptyEquipment(); eq["weapon"] = Items.CreateItem("rusty_cleaver"); eq.Weapon.MainSkill = "cleave";
            var bow = Items.CreateItem("lever_rifle"); bow.MainSkill = "rapid_shot";
            var pv = Weapons.SwapPreview(eq, bow, L("leap", "battle_cry", "charge", "rage"), new CardStacks());
            Assert.IsTrue(pv.TagChanges);
            CollectionAssert.AreEqual(new[] { "charge", "leap" }, pv.Locked.OrderBy(x => x, StringComparer.Ordinal));
        }
        [Test] public void 스마트_드랍_비율()
        {
            var rng = new Rng(17); int smart = 0;
            for (int i = 0; i < N; i++) { var r = Items.RollSkillMod(rng, L("cleave", "leap")); if (r.Smart) { smart++; CollectionAssert.Contains(new[] { "cleave", "leap" }, r.Card.Split('.')[0]); } }
            Assert.LessOrEqual(Math.Abs(smart / (double)N * 100 - 30), 1);
        }
        [Test] public void 레어에만_아이템당_최대_1줄_수치형()
        {
            var rng = new Rng(19); int n = 0;
            for (int i = 0; i < 5000; i++)
            {
                var it = Items.GenerateItem(rng);
                if (it.SkillMod != null) { n++; Assert.AreEqual("rare", it.Rarity); Assert.AreEqual("num", GameData.CARDS.First(c => c.Id == it.SkillMod.Card).Kind); }
            }
            Assert.Greater(n, 0);
        }
        [Test] public void 경험치_곡선_단조_증가()
        {
            for (int l = 1; l < 30; l++) Assert.Greater(StatCalc.XpToNext(l + 1), StatCalc.XpToNext(l));
        }
        [Test] public void 세이브_마이그레이션_v0_6_0()
        {
            var kv = new MemorySaveStore();
            JObject Eq(string baseId, string rarity, string name, string uniqueId = null) { var o = new JObject { ["kind"] = "equip", ["baseId"] = baseId, ["rarity"] = rarity, ["name"] = name, ["affixes"] = new JArray(), ["sockets"] = 0, ["socketed"] = new JArray() }; if (uniqueId != null) o["uniqueId"] = uniqueId; return o; }
            kv.SetItem(Save.SAVE_KEY, new JObject
            {
                ["version"] = 2, ["loadout"] = new JObject(),
                ["stash"] = new JObject { ["cols"] = 10, ["rows"] = 8, ["entries"] = new JArray(
                    new JObject { ["item"] = Eq("dig_pickaxe", "normal", "전투 도끼"), ["x"] = 0, ["y"] = 0 },
                    new JObject { ["item"] = Eq("dig_pickaxe", "unique", "묘지기의 도끼", "lost_foreman_pick"), ["x"] = 2, ["y"] = 0 },
                    new JObject { ["item"] = Eq("pith_helmet", "magic", "튼튼한 철 투구"), ["x"] = 4, ["y"] = 0 }) },
            }.ToString());
            var p = Save.LoadProfile(kv);
            var all = p.Stash.AllItems().Cast<EquipItem>().ToList();
            var axe = all[0]; var uniq = all[1]; var h = all[2];
            CollectionAssert.Contains(GameData.WEAPON_TYPES["pickaxe"].Mains.Keys, axe.MainSkill);
            Assert.AreEqual("원정대 곡괭이", axe.Name);
            Assert.AreEqual("실종된 발굴반장의 곡괭이", uniq.Name);
            Assert.IsFalse(string.IsNullOrEmpty(uniq.MainSkill));
            Assert.IsNull(h.MainSkill);
            Assert.AreEqual("튼튼한 철 투구", h.Name);
        }
    }
}
