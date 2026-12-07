// 골든 장면: tools/golden/export.ts의 장면을 같은 순서·같은 시드로 C#에서 다시 계산한다.
// 장면 함수는 { 케이스 id → 결과 JToken } 을 돌려주고, 비교는 GoldenTests(NUnit)·하네스가 한다.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using static Game.Core.Tests.Golden.G;

namespace Game.Core.Tests.Golden
{
    public static partial class Scenarios
    {
        static readonly Dictionary<string, Dictionary<string, JToken>> cache = new Dictionary<string, Dictionary<string, JToken>>();
        public static Dictionary<string, JToken> Run(string module)
        {
            lock (cache)
            {
                if (cache.TryGetValue(module, out var c)) return c;
                Prepare();
                Func<Dictionary<string, JToken>> f;
                switch (module)
                {
                    case "rng": f = RngS; break;
                    case "iso": f = IsoS; break;
                    case "items": f = ItemsS; break;
                    case "stats": f = StatsS; break;
                    case "skills": f = SkillsS; break;
                    case "runewords": f = RunewordsS; break;
                    case "inventory": f = InventoryS; break;
                    case "mapgen": f = MapgenS; break;
                    case "pathfinding": f = PathS; break;
                    case "labels": f = LabelsS; break;
                    case "progression": f = ProgressionS; break;
                    case "gamble": f = GambleS; break;
                    case "relic": f = RelicS; break;
                    case "economy": f = EconomyS; break;
                    case "dig": f = DigS; break;
                    case "save": f = SaveS; break;
                    case "handAnims": f = HandAnimsS; break;
                    case "misc": f = MiscS; break;
                    default: throw new ArgumentException(module);
                }
                c = f();
                cache[module] = c;
                return c;
            }
        }

        // ===================== rng =====================
        static Dictionary<string, JToken> RngS()
        {
            var o = new Dictionary<string, JToken>();
            foreach (var seed in new double[] { 1, 42, 12345, 3735928559, 2147483647 })
            {
                var r = new Rng(seed); var v = new JArray();
                for (int i = 0; i < 2000; i++) v.Add(r.Next());
                o[$"seq_{N(seed)}"] = v;
            }
            {
                var r = new Rng(7); var ops = new JArray();
                for (int i = 0; i < 50; i++) ops.Add(r.Int(1, 6));
                for (int i = 0; i < 20; i++) ops.Add(r.Range(-3, 5));
                for (int i = 0; i < 20; i++) ops.Add(r.Chance(0.3));
                for (int i = 0; i < 20; i++) ops.Add(r.Pick(new[] { "a", "b", "c" }));
                var w = new JsDict<double> { ["a"] = 1, ["b"] = 2, ["c"] = 3.5 };
                for (int i = 0; i < 30; i++) ops.Add(r.Weighted(w));
                for (int i = 0; i < 5; i++) ops.Add(J(r.Shuffle(Enumerable.Range(0, 10).Select(x => (double)x).ToList())));
                o["ops_7"] = ops;
            }
            foreach (var seed in new double[] { -1, 4294967296 + 5, 1.7e12 })
            {
                var q = new Rng(seed);
                o[$"seed_{N(seed)}"] = A(q.Next(), q.Next(), q.Next());
            }
            return o;
        }

        // ===================== iso =====================
        static Dictionary<string, JToken> IsoS()
        {
            var o = new Dictionary<string, JToken>();
            for (int i = -3; i <= 3; i++) for (int j = -3; j <= 3; j++)
                {
                    double tx = i * 1.25, ty = j * 0.75;
                    var s = Iso.TileToScreen(tx, ty);
                    o[$"p_{i}_{j}"] = new JObject
                    {
                        ["screen"] = V(s),
                        ["tile"] = V(Iso.ScreenToTile(s.X + 7.3, s.Y - 3.1)),
                        ["idx"] = V(Iso.ScreenToTileIndex(s.X + 7.3, s.Y - 3.1)),
                        ["depth"] = Iso.DepthOf(tx, ty, 0.5),
                        ["dist"] = Iso.Dist(new Vec(tx, ty), new Vec(0.3, -0.2)),
                    };
                }
            return o;
        }

        // ===================== items =====================
        static JObject DropOut(Drop d)
        {
            var o = new JObject { ["type"] = d.Type, ["item"] = Ser(d.Item) };
            if (d.Amount != null) o["amount"] = d.Amount.Value;
            if (d.Item != null)
            {
                o["value"] = Items.ItemValue(d.Item); o["name"] = Items.ItemDisplayName(d.Item); o["color"] = Items.ItemColorKey(d.Item);
                var (w, h) = Items.ItemSize(d.Item); o["size"] = new JObject { ["w"] = w, ["h"] = h };
            }
            return o;
        }
        static JObject DropPlain(Drop d)
        {
            var o = new JObject { ["type"] = d.Type, ["item"] = Ser(d.Item) };
            if (d.Amount != null) o["amount"] = d.Amount.Value;
            return o;
        }
        static Dictionary<string, JToken> ItemsS()
        {
            var o = new Dictionary<string, JToken>();
            var cats = GameData.DROPTABLES.Categories.KeysInOrder();
            int nd = GameData.DepthCount;
            var skills = GameData.SKILLS.Where(s => s.Kind == "active").Select(s => s.Id).ToList();
            for (int i = 0; i < 1000; i++)
            {
                int seed = 1000 + i; var category = cats[i % cats.Count]; int depth = 1 + (i % nd);
                var ctx = new DropContext { Depth = depth, MagicFind = (i % 7) * 20, GoldFind = (i % 3) * 25, ItemQuantity = i % 4 == 0 ? 30 : 0, UniqueFind = (i % 5) * 10, Unidentified = i % 2 == 0, SmartSkills = i % 3 == 0 ? new List<string> { skills[i % skills.Count] } : null };
                var drops = Items.RollDrops(new Rng(seed), category, ctx);
                o[$"drop_{i}"] = new JArray(drops.Select(DropOut));
            }
            for (int i = 0; i < 300; i++)
            {
                int seed = 5000 + i;
                var opts = new GenOptions { Depth = 1 + (i % 4), MagicFind = (i % 5) * 30, Rarity = i % 10 == 0 ? "unique" : null, MinRarity = i % 7 == 0 ? "rare" : null, Unidentified = i % 3 == 0 };
                var it = Items.GenerateItem(new Rng(seed), opts);
                var res = new JObject { ["item"] = Ser(it), ["value"] = Items.ItemValue(it), ["name"] = Items.ItemDisplayName(it), ["maxSockets"] = Items.MaxSocketsFor(it) };
                if (it.Unid == true) { Items.IdentifyItem(it, 3, 0.15); res["identified"] = Ser(it); }
                res["quality"] = Items.IdentifyQuality(it);
                res["links"] = J(ItemSkills.ItemSkillLinks(it));
                res["rc"] = J(RightClick.RcLinks(it));
                o[$"gen_{i}"] = res;
            }
            var wts = new JArray();
            for (int d = 1; d <= nd + 1; d++) wts.Add(new JObject { ["depth"] = d, ["rw"] = J(Items.RarityWeights(d, 50, 20)), ["rt"] = J(Items.RuneTierWeights(d)) });
            o["weights"] = wts;
            {
                var r = new Rng(99); var misc = new JArray();
                for (int i = 0; i < 100; i++)
                {
                    var a = new JArray();
                    a.Add(Items.RollRarity(r, 1 + (i % 4), i, i % 3 != 0 ? "normal" : "magic", (i % 2) * 50));
                    a.Add(J(Items.RollSkillMod(r, i % 2 != 0 ? new List<string> { skills[0] } : new List<string>())));
                    a.Add(Items.RollQuality(r)); a.Add(Items.RollRune(r, 1 + (i % 5))); a.Add(Items.RollChestTier(r, 1 + (i % 5))); a.Add(Items.RollSockets(r, i % 6));
                    misc.Add(a);
                }
                o["misc_rolls"] = misc;
            }
            return o;
        }

        // ===================== stats =====================
        static JObject DiffOut(StatDiff d) => new JObject { ["label"] = d.Label, ["before"] = d.Before, ["after"] = d.After, ["delta"] = d.Delta };
        static Dictionary<string, JToken> StatsS()
        {
            var o = new Dictionary<string, JToken>();
            for (int i = 0; i < 150; i++)
            {
                int seed = 7000 + i; var r = new Rng(seed);
                var eq = MakeEquipment(r, 1 + (i % 4), i);
                int level = 1 + (i % 30);
                var buffs = i % 5 == 0 ? new List<Effect> { new Effect("damagePct", 20), new Effect("attackSpeedPct", 15) } : null;
                var s = StatCalc.ComputeStats(new StatInput { Level = level, Equipment = eq, Buffs = buffs });
                var b = StatCalc.ComputeStats(new StatInput { Level = level, Equipment = Save.EmptyEquipment() });
                o[$"stats_{i}"] = new JObject
                {
                    ["stats"] = J(s),
                    ["diff"] = new JArray(StatCalc.DiffStats(b, s).Select(DiffOut)),
                    ["specials"] = J(ItemSkills.GetEquipSpecials(eq)),
                    ["main"] = Weapons.MainSkillOf(eq),
                    ["tag"] = Weapons.WeaponTag(eq),
                };
            }
            for (int i = 0; i < Resonance.RESONANCES.Count; i++)
            {
                var res = Resonance.RESONANCES[i];
                Reseed(100 + i);
                var r = new Rng(300 + i);
                var eq = Save.EmptyEquipment();
                foreach (var rw in res.Runewords) { var it = MakeRunewordItem(rw, r); eq[Slots.EquipSlotFor(GameData.GetBase(it.BaseId).Slot, eq)] = it; }
                o[$"res_{res.Id}"] = new JObject { ["stats"] = J(StatCalc.ComputeStats(new StatInput { Level = 5, Equipment = eq })), ["active"] = J(Resonance.ActiveResonances(eq).Select(x => x.Id)) };
            }
            var xp = new JArray(); for (int l = 1; l <= 60; l++) xp.Add(StatCalc.XpToNext(l));
            o["xp"] = xp;
            var labels = new JObject();
            foreach (var k in StatCalc.STAT_LABELS.Keys) labels[k] = A(StatCalc.DescribeEffect(new Effect(k, 12.5)), StatCalc.DescribeEffect(new Effect(k, -3)), StatCalc.DescribeRange(k, 8, 14));
            o["labels"] = labels;
            var ar = new JArray(); for (int a = 0; a <= 500; a += 7) ar.Add(StatCalc.ArmorReduction(a));
            o["armor"] = ar;
            return o;
        }

        // ===================== skills =====================
        static Dictionary<string, JToken> SkillsS()
        {
            var o = new Dictionary<string, JToken>();
            for (int i = 0; i < GameData.SKILLS.Count; i++)
            {
                var s = GameData.SKILLS[i];
                var r = new Rng(800 + i); var cards = new CardStacks();
                foreach (var c in Skills.CardsOfSkill(s.Id)) if (r.Chance(0.5)) cards[c.Id] = c.Kind == "num" ? r.Int(1, c.Max ?? 3) : 1;
                var extra = new JsDict<double>();
                foreach (var c in Skills.CardsOfSkill(s.Id)) if (c.Kind == "num" && r.Chance(0.3)) extra[c.Id] = r.Int(1, 2);
                o[$"skill_{s.Id}"] = new JObject
                {
                    ["params"] = J(Skills.SkillParams(s.Id, cards, extra)),
                    ["plain"] = J(Skills.SkillParams(s.Id)),
                    ["desc"] = Skills.DescribeSkill(s.Id, cards, extra),
                    ["mods"] = new JArray(Skills.SkillMods(s.Id, cards).Select(m => new JObject { ["mod"] = m.Mod, ["params"] = J(m.Params), ["card"] = m.Card.Id })),
                    ["count"] = Skills.CardCount(s.Id, cards),
                    ["mastery"] = Skills.FamilyMastery(s.Family, cards),
                    ["avail"] = J(Skills.CardsOfSkill(s.Id).Select(c => Skills.CardAvailable(c, cards)).ToList()),
                };
            }
            o["cards"] = new JArray(GameData.CARDS.Select(c => A(Skills.DescribeCard(c.Id), Skills.DescribeCard(c.Id, 2))));
            return o;
        }

        // ===================== runewords =====================
        static Dictionary<string, JToken> RunewordsS()
        {
            var o = new Dictionary<string, JToken>();
            for (int i = 0; i < GameData.RUNEWORDS.Count; i++)
            {
                var rw = GameData.RUNEWORDS[i];
                var r = new Rng(900 + i);
                var q = GameData.QUALITIES[i % GameData.QUALITIES.Count].Id;
                var it = MakeRunewordItem(rw.Id, r, q);
                var ranges = new JArray(); for (int k = 0; k < rw.Effects.Count; k++) { var (lo, hi) = Runewords.RollRange(it, k); ranges.Add(A(lo, hi)); }
                var empty = Items.CreateItem(GameData.BASES.First(x => x.Slot == rw.Slot).Id, "normal", rw.Sockets);
                var none = new List<string>(); var has = new List<string> { rw.Id };
                var previews = new JArray
                {
                    J(Runewords.SocketPreview(empty, rw.Runes[0], none, new JsDict<double>())),
                    J(Runewords.SocketPreview(empty, rw.Runes[0], has, new JsDict<double>())),
                    J(Runewords.SocketPreview(empty, rw.Runes[0], none, new JsDict<double> { [rw.Id] = 1 })),
                    J(Runewords.SocketPreview(empty, rw.Runes[0], none, new JsDict<double> { [rw.Id] = 3 })),
                    J(Runewords.SocketPreview(empty, GameData.RUNES[(i * 5) % GameData.RUNES.Count].Id, has, new JsDict<double>())),
                };
                o[$"rw_{rw.Id}"] = new JObject
                {
                    ["item"] = Ser(it), ["ranges"] = ranges, ["perfect"] = Runewords.IsPerfectRuneword(it), ["match"] = Runewords.MatchRuneword(it)?.Id,
                    ["previews"] = previews, ["effects"] = J(StatCalc.ItemEffects(it)), ["links"] = J(ItemSkills.ItemSkillLinks(it)),
                    ["resOf"] = J(Resonance.ResonancesOf(rw.Id).Select(x => x.Id).ToList()),
                };
            }
            return o;
        }

        // ===================== inventory =====================
        static Dictionary<string, JToken> InventoryS()
        {
            var o = new Dictionary<string, JToken>();
            for (int i = 0; i < 20; i++)
            {
                int seed = 1100 + i; var r = new Rng(seed); var inv = new Inventory(10, 6); var log = new JArray();
                for (int k = 0; k < 60; k++)
                {
                    var op = r.Int(0, 3);
                    if (op <= 1)
                    {
                        Item it = r.Chance(0.2) ? (Item)Items.CreateRune(r.Pick(GameData.RUNES).Id) : Items.GenerateItem(r, new GenOptions { Depth = 1 + (k % 4) });
                        log.Add(A("add", inv.Add(it)));
                    }
                    else if (op == 2 && inv.Entries.Count > 0)
                    {
                        var e = inv.Entries[r.IntI(0, inv.Entries.Count - 1)]; int x = r.IntI(0, 10), y = r.IntI(0, 6);
                        var placed = inv.Place(e.Item, x, y);
                        log.Add(A("place", placed, inv.Overlapping(e.Item, x, y).Count));
                    }
                    else if (inv.Entries.Count > 0)
                    {
                        var e = inv.Entries[r.IntI(0, inv.Entries.Count - 1)];
                        log.Add(A("remove", inv.Remove(e.Item.Uid) != null));
                    }
                    else log.Add(A("noop"));
                }
                var data = inv.ToData();
                var back = Inventory.FromData(data, 8, 8);
                o[$"inv_{i}"] = new JObject
                {
                    ["log"] = log, ["data"] = data, ["back"] = back.inv.ToData(), ["overflow"] = back.overflow.Count,
                    ["at"] = A(inv.ItemAt(0, 0) != null ? 1 : 0, inv.ItemAt(5, 3) != null ? 1 : 0),
                };
            }
            return o;
        }
    }
}
