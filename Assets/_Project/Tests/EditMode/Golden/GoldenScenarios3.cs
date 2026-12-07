// 골든 장면 3: gamble · relic · economy(대장간·은신처·분해·탈출) · dig(발굴·오브젝트)
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using static Game.Core.Tests.Golden.G;

namespace Game.Core.Tests.Golden
{
    public static partial class Scenarios
    {
        static readonly string[] RAR4 = { "normal", "magic", "rare", "unique" };
        static JObject WithItems(object res, List<Item> items)
        {
            var o = (JObject)J(res);
            o["items"] = items == null ? null : SerAll(items);
            return o;
        }

        static Dictionary<string, JToken> GambleS()
        {
            var o = new Dictionary<string, JToken>();
            var wtKeys = GameData.WEAPON_TYPES.KeysInOrder();
            var slots8 = new[] { "helm", "armor", "shield", "gloves", "amulet", "ring", "belt", "boots" };
            var tiers = new[] { "lesser", "middle", "greater" };
            for (int i = 0; i < 12; i++)
            {
                int seed = 2000 + i; var p = RichProfile(seed); var r = new Rng(seed + 1); var log = new JArray();
                for (int k = 0; k < 40; k++)
                {
                    int op = (k + i) % 4;
                    if (op == 0)
                    {
                        var chest = Items.CreateConsumable("sealed_chest", 1 + (k % 3));
                        var res = Gamble.OpenChest(p, chest, r); log.Add(WithItems(res, res.Items));
                    }
                    else if (op == 1)
                    {
                        var pick = k % 3 == 0 ? new GamblerPick { WeaponType = wtKeys[k % wtKeys.Count] } : new GamblerPick { Slot = slots8[k % 8] };
                        var res = Gamble.DoGamble(p, pick, r); var jo = WithItems(res, res.Items); jo["price"] = Gamble.GamblerPrice(p, pick); log.Add(jo);
                    }
                    else if (op == 2)
                    {
                        var tier = tiers[k % 3];
                        var pool = GameData.RUNES.Where(x => x.Tier == tier && p.RuneStorage.Get(x.Id, 0) > 0).ToList();
                        var three = new[] { r.Pick(pool)?.Id, r.Pick(pool)?.Id, r.Pick(pool)?.Id }.Where(x => x != null).ToList();
                        var res = Gamble.RollRuneDice(p, three, r);
                        var jo = new JObject { ["args"] = J(three) }; foreach (var prop in ((JObject)J(res)).Properties()) jo[prop.Name] = prop.Value;
                        log.Add(jo);
                    }
                    else
                    {
                        var it = Items.GenerateItem(r, new GenOptions { Depth = 2, Rarity = RAR4[k % 4] }); if (it.Unid == true) Gamble.Appraise(p, it);
                        var res = Gamble.Corrupt(p, it, r); log.Add(WithItems(res, res.Items));
                    }
                }
                var tables = new JObject();
                foreach (var kind in Gamble.GAMBLE_KINDS)
                    tables[kind] = new JArray(new double[] { 0, 5, 10, 20, 40 }.Select(ms => new JArray(Gamble.OutcomeTable(kind, ms, p, 2).Select(x => A(x.O.Id, x.Pct)))));
                o[$"gamble_{i}"] = new JObject { ["log"] = log, ["tables"] = tables, ["profile"] = ProfileOut(p) };
            }
            return o;
        }

        static JObject RelicResOut(RelicResult x)
        {
            var o = (JObject)J(x);
            o.Remove("rewardItem"); o.Remove("rewardRune");
            o["reward"] = x.RewardItem != null ? Ser(x.RewardItem) : (JToken)x.RewardRune;
            return o;
        }
        static Dictionary<string, JToken> RelicS()
        {
            var o = new Dictionary<string, JToken>();
            var cats = new[] { "normal", "elite", "boss", "goblin", "swarm" };
            for (int i = 0; i < 60; i++)
            {
                int seed = 2100 + i; var r = new Rng(seed); var it = Relic.CreateRelic(r, 1 + (i % 5));
                var p = Save.DefaultProfile(); p.Gold = 50000; p.Pity["relic"] = i % 12;
                var steps = new JArray();
                for (int k = 0; k < 4; k++)
                {
                    var st = new JObject
                    {
                        ["name"] = Items.ItemDisplayName(it), ["rev"] = J(Relic.Revealed(it)), ["ev"] = Relic.ExpectedValue(it), ["bm"] = Relic.BlackMarketPrice(it),
                        ["next"] = Relic.NextStageCost(it), ["value"] = Items.ItemValue(it), ["donate"] = Relic.CanDonate(it),
                    };
                    st["res"] = RelicResOut(Relic.AppraiseRelic(p, it, r));
                    steps.Add(st);
                }
                JToken fame = Relic.CanDonate(it) == null ? J(Relic.Donate(p, it, Items.ItemDisplayName(it))) : null;
                o[$"relic_{i}"] = new JObject
                {
                    ["item"] = Ser(it), ["steps"] = steps, ["final"] = A(Relic.FinalAuthentic(it), Relic.FinalJackpot(it)), ["fame"] = fame,
                    ["tier"] = Relic.MuseumTier(p), ["sell"] = Relic.SellRelic(p, it), ["profile"] = ProfileOut(p),
                    ["chance"] = J(cats.Select(c => Relic.RelicDropChance(c, 1 + (i % 5))).ToList()),
                };
            }
            return o;
        }

        static Dictionary<string, JToken> EconomyS()
        {
            var o = new Dictionary<string, JToken>();
            for (int i = 0; i < 10; i++)
            {
                int seed = 2200 + i; var p = RichProfile(seed); var r = new Rng(seed + 7);
                var log = new List<object[]>();   // 참조를 담아 두고 끝에 직렬화 (TS의 clean(log)와 같은 시점)
                Hideout.FillRequests(p, r); Hideout.FillQuests(p, r); Hideout.RefreshStock(p, r);
                log.Add(new object[] { "requests", p.Collector.Select(Hideout.DescribeRequest).ToList() });
                log.Add(new object[] { "quests", p.Quests.Select(Hideout.DescribeQuest).ToList() });
                var items = p.Stash.AllItems().OfType<EquipItem>().ToList();
                foreach (var it in items.Take(6))
                    log.Add(new object[] { "preview", Salvage.SalvagePreview(it), Blacksmith.CanPunch(it), Blacksmith.SocketPunchCost(it, p), Blacksmith.QualityUpgradeInfo(it, p), Blacksmith.MainRerollCost(it, p), Salvage.AltCost("socketPunch", it), Salvage.AltCost("qualityUpgrade", it), Hideout.SellPrice(it), Salvage.JunkPrice(it), Salvage.RelatedToBuild(p, it) });
                foreach (var it in items.Take(4))
                {
                    var odd = it.Sockets % 2 == 1;
                    log.Add(new object[] { "punch", Blacksmith.PunchSocket(p, it, odd) });
                    log.Add(new object[] { "quality", Blacksmith.UpgradeQuality(p, it, r) });
                    log.Add(new object[] { "mainReroll", Blacksmith.RerollMainSkill(p, it, r) });
                }
                var rwIt = items.FirstOrDefault(x => !string.IsNullOrEmpty(x.Runeword));
                if (rwIt != null)
                {
                    var rr = Blacksmith.Reroll(p, rwIt, r);
                    log.Add(new object[] { "reroll", rr, rwIt.RwRolls });
                    var dm = Blacksmith.Dismantle(p, rwIt, r);
                    log.Add(new object[] { "dismantle", dm, Ser(rwIt) });
                }
                log.Add(new object[] { "expand", Blacksmith.ExpandStash(p), Blacksmith.StashExpandCost(p) });
                var bt = Salvage.BulkTargets(p, new BulkFilter { MaxRarity = "rare", MaxQuality = "any", UnrelatedOnly = i % 2 == 0, NoSocketsOnly = i % 3 == 0 });
                log.Add(new object[] { "bulk", SerAll(bt.Targets), bt.Excluded });
                var toSalvage = bt.Targets.Take(3).ToList();
                log.Add(new object[] { "bulkApply", Salvage.BulkApply(p, toSalvage, i % 2 != 0 ? "sell" : "salvage", r) });
                for (int k = 0; k < p.Collector.Count; k++)
                {
                    var match = p.Stash.AllItems().OfType<EquipItem>().FirstOrDefault(x => Hideout.RequestMatches(p.Collector[0], x));
                    log.Add(new object[] { "fulfill", J(Hideout.FulfillRequest(p, 0, r, match)).DeepClone() });
                }
                p.Stats.Extracts = 3; log.Add(new object[] { "junk", Salvage.MaybeJunkCart(p, r) });
                var rep = new RunReport { Outcome = "extract", Via = i % 2 != 0 ? "sealed" : "boss", Depth = 1 + (i % 4), Elites = i, BowBoss = i % 3 == 0, RunewordWorn = true, Value = 5000 + i * 300, Breakables = i, RareOpened = i % 2, Digs = i % 4 };
                var ev = Hideout.EvaluateQuests(p, rep); var ur = Hideout.UpdateRecords(p, rep);
                log.Add(new object[] { "eval", ev, ur });
                for (int k = 0; k < p.Quests.Count; k++) if (p.Quests[k].Done) log.Add(new object[] { "claim", J(Hideout.ClaimQuest(p, k, r)).DeepClone() });
                var rq = Hideout.RerollQuest(p, 0, r);
                log.Add(new object[] { "rerollQuest", rq });
                log.Add(new object[] { "buy", J(Hideout.BuyStock(p, 0)).DeepClone() });
                var u1 = Hideout.UpgradeFacility(p, "blacksmith"); var u2 = Hideout.UpgradeFacility(p, "altar");
                log.Add(new object[] { "upgrade", u1, u2 });
                var sy = Save.Synthesize(p, GameData.RUNES[i % 6].Id, r); log.Add(new object[] { "synth", sy, Save.SynthCost(p) });
                var f1 = Save.AddFragment(p); var f2 = Save.AddFragment(p); log.Add(new object[] { "fragment", f1, f2 });
                var pp = Save.PutInPouch(p, GameData.RUNES[0].Id); log.Add(new object[] { "pouch", pp, Save.PouchSize(p) });
                log.Add(new object[] { "exhibit", Hideout.Exhibit(p, items[items.Count - 1]) });
                var dep = Extraction.DepartLoadout(p);
                var bag = new Inventory(10, 6); bag.Add(Items.GenerateItem(r, new GenOptions { Rarity = "rare" })); bag.Add(Items.CreateRune(GameData.RUNES[3].Id));
                var safe = new Inventory(2, 2); safe.Add(Items.CreateConsumable("identify_scroll"));
                var haul = new RunHaul { Equipment = dep.Equipment, Bag = bag, Safe = safe, Gold = 321, Crystals = 2 };
                var sum = Extraction.SummarizeHaul(haul);
                var settle = i % 2 != 0 ? Extraction.SettleExtract(p, haul) : Extraction.SettleDeath(p, haul);
                log.Add(new object[] { "depart", dep.AutoKit, dep.Returned.Count });
                log.Add(new object[] { "haul", sum });
                log.Add(new object[] { "settle", new JObject { ["kept"] = settle.Kept.Count, ["lost"] = settle.Lost.Count, ["overflow"] = settle.Overflow.Count, ["ret"] = settle.ReturnedSupply.Count, ["gk"] = settle.GoldKept, ["gl"] = settle.GoldLost, ["ck"] = settle.CrystalsKept, ["cl"] = settle.CrystalsLost } });
                log.Add(new object[] { "kit", Extraction.GrantBasicKit(Save.DefaultProfile()) });
                o[$"econ_{i}"] = new JObject { ["log"] = new JArray(log.Select(e => new JArray(e.Select(J)))), ["profile"] = ProfileOut(p) };
            }
            return o;
        }

        class NoiseMon { public int Id; public double X, Y; public bool Dead, Breakable; }
        static Dictionary<string, JToken> DigS()
        {
            var o = new Dictionary<string, JToken>();
            {
                var r = new Rng(2300); var zones = new JArray();
                for (int i = 0; i < 60; i++) zones.Add(J(Dig.NeedleZoneFor(r, i % 4, i % 2 == 0, i % 3 == 0, (i % 5) * 10)));
                o["zones"] = zones;
            }
            {
                var ang = new JArray(); var z = new NeedleZone { Start = 120, Width = 60 };
                for (double t = -0.1; t <= 1.7; t += 0.05) { var a = Dig.NeedleAngle(t); ang.Add(A(a.HasValue ? (object)a.Value : null, Dig.NeedleHit(a, z))); }
                o["angles"] = ang;
            }
            for (int i = 0; i < 80; i++)
            {
                int seed = 2400 + i; var rr = new Rng(seed); int s = i % 4; int depth = 1 + (i % 4);
                var outcome = Dig.RollDigOutcome(rr, s, depth);
                var drops = Dig.DigDrops(rr, s, outcome, depth, 20, (i % 3) * 30);
                o[$"dig_{i}"] = new JObject { ["outcome"] = outcome, ["drops"] = new JArray(drops.Select(DropPlain)) };
            }
            var tiers = new[] { "common", "uncommon", "rare" };
            for (int i = 0; i < 90; i++)
            {
                int seed = 2500 + i; var rr = new Rng(seed); var tier = tiers[i % 3]; int depth = 1 + (i % 4);
                var roll = Breakables.RollBreakable(rr, depth);
                var res = Breakables.RollBreakableDrops(rr, tier, depth, 10, 20);
                o[$"brk_{i}"] = new JObject { ["roll"] = new JObject { ["type"] = roll.Type.Id, ["hazard"] = roll.Hazard }, ["outcome"] = res.Outcome, ["drops"] = new JArray(res.Drops.Select(DropPlain)) };
            }
            var mons = new List<NoiseMon> { new NoiseMon { Id = 1, X = 7, Y = 0 }, new NoiseMon { Id = 2, X = 7.01, Y = 0 }, new NoiseMon { Id = 3, X = 1, Y = 1, Dead = true }, new NoiseMon { Id = 4, X = 2, Y = 0, Breakable = true }, new NoiseMon { Id = 5, X = -3, Y = 4 } };
            o["noise"] = J(Dig.DigNoiseTargets(mons, new Vec(0, 0), m => (m.X, m.Y, m.Dead, m.Breakable)).Select(m => m.Id).ToList());
            return o;
        }
    }
}
