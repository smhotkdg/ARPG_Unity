// u0.21.0 파밍 개편: 세트 장비 · 고대의 · 유니크 수치 굴림 · 깊이별 옵션 상한 · 석판 합성 · 고대 주문 30 · 쏟아짐 순서
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using NUnit.Framework;

namespace Game.Sim.Tests
{
    public class LootU021Tests
    {
        [SetUp] public void Init() { Items.ResetUid(); Actor.ResetIds(); }

        [Test]
        public void 세트_데이터_바탕_슬롯_보너스()
        {
            Assert.That(Sets.ALL.Count, Is.GreaterThanOrEqualTo(6));
            foreach (var s in Sets.ALL)
            {
                Assert.That(s.Pieces.Count, Is.InRange(3, 4), s.Id);
                var slots = s.Pieces.Select(p => GameData.GetBase(p.Base).Slot).ToList();
                // 반지는 두 칸이라 같은 슬롯 둘까지 허용, 나머지는 슬롯마다 하나
                foreach (var g in slots.GroupBy(x => x)) Assert.That(g.Count(), Is.LessThanOrEqualTo(g.Key == "ring" ? 2 : 1), $"{s.Id} {g.Key}");
                foreach (var b in s.Bonuses) { Assert.That(int.TryParse(b.Key, out var n) && n >= 2 && n <= s.Pieces.Count, $"{s.Id} {b.Key}"); Assert.That(b.Value, Is.Not.Empty); }
                foreach (var p in s.Pieces) foreach (var e in p.Effects) { Assert.That(StatCalc.DescribeEffect(new Effect(e.Stat, e.Value[0])), Is.Not.Null.And.Not.Empty, e.Stat); Assert.That(e.Value[0], Is.LessThanOrEqualTo(e.Value[e.Value.Length - 1])); }
            }
        }

        [Test]
        public void 세트_조각_효과_굴림_범위()
        {
            var rng = new Rng(5);
            foreach (var p in Sets.ALL.SelectMany(s => s.Pieces))
            {
                var it = Sets.CreatePiece(rng, p, "normal");
                Assert.That(it.Rarity, Is.EqualTo("set")); Assert.That(Items.ItemColorKey(it), Is.EqualTo("set"));
                var fx = Sets.PieceEffects(it);
                for (int i = 0; i < fx.Count; i++) Assert.That(fx[i].Value, Is.InRange(p.Effects[i].Value[0], p.Effects[i].Value[p.Effects[i].Value.Length - 1]), p.Id);
                Assert.That(StatCalc.ItemEffects(it).Any(e => e.Stat == p.Effects[0].Stat));
            }
        }

        [Test]
        public void 세트_보너스는_입은_수만큼_열린다()
        {
            var s = Sets.ALL.First(x => x.Id == "tomb_raider");
            var rng = new Rng(1); var eq = new Equipment();
            string SlotFor(EquipItem it) { var sl = GameData.GetBase(it.BaseId).Slot; return sl == "ring" ? "ring1" : sl; }
            var pieces = s.Pieces.Select(p => Sets.CreatePiece(rng, p, "normal")).ToList();
            Assert.That(Sets.ActiveBonuses(eq), Is.Empty);
            eq[SlotFor(pieces[0])] = pieces[0];
            Assert.That(Sets.ActiveBonuses(eq), Is.Empty, "1개는 보너스 없음");
            eq[SlotFor(pieces[1])] = pieces[1];
            Assert.That(Sets.ActiveBonuses(eq).Select(e => e.Stat), Is.EquivalentTo(s.Bonuses["2"].Select(e => e.Stat)));
            foreach (var p in pieces.Skip(2)) eq[SlotFor(p)] = p;
            Assert.That(Sets.ActiveBonuses(eq).Count, Is.EqualTo(s.Bonuses.Values.Sum(v => v.Count)));
            var withSet = StatCalc.ComputeStats(new StatInput { Level = 1, Equipment = eq });
            var noBonus = StatCalc.SumEffects(pieces.SelectMany(StatCalc.ItemEffects));
            Assert.That(withSet.MagicFind, Is.GreaterThan(noBonus.Get("magicFind", 0)), "세트 보너스 마법 발견이 더해진다");
        }

        [Test]
        public void 세트가_드랍된다_깊이_제한()
        {
            var rng = new Rng(42); int sets = 0, deep = 0;
            for (int i = 0; i < 4000; i++)
            {
                var it = Items.GenerateItem(rng, new GenOptions { Depth = 1 });
                if (it.Rarity == "set") { sets++; Assert.That(Sets.SetOf(it.SetId).MinDepth, Is.LessThanOrEqualTo(1)); }
            }
            for (int i = 0; i < 4000; i++) { var it = Items.GenerateItem(rng, new GenOptions { Depth = 4 }); if (it.Rarity == "set" && Sets.SetOf(it.SetId).MinDepth >= 4) deep++; }
            Assert.That(sets, Is.InRange(15, 120), "1층 세트 약 1.2%");
            Assert.That(deep, Is.GreaterThan(0), "4층 전용 세트");
        }

        [Test]
        public void 유니크_수치_굴림과_고대의()
        {
            var rng = new Rng(9); int ancient = 0, uniques = 0; var spread = false;
            for (int i = 0; i < 6000; i++)
            {
                var it = Items.GenerateItem(rng, new GenOptions { Depth = 4, Rarity = "unique" });
                uniques++;
                Assert.That(it.URolls, Is.Not.Null);
                var defs = GameData.GetUnique(it.UniqueId).Effects; var fx = Items.UniqueEffects(it);
                Assert.That(fx.Count, Is.EqualTo(defs.Count));
                for (int k = 0; k < fx.Count; k++)
                {
                    var r = Items.UniqueRange(it, k);
                    if (r == null) { Assert.That(fx[k].Value, Is.EqualTo(defs[k].Value)); continue; }
                    Assert.That(fx[k].Value, Is.InRange(r.Value.lo, r.Value.hi));
                    if (fx[k].Value != defs[k].Value) spread = true;
                }
                if (it.Ancient == true) { ancient++; Assert.That(it.Name, Does.StartWith("고대의 ")); }
            }
            Assert.That(spread, "같은 유니크도 수치가 다르다");
            Assert.That(ancient / (double)uniques, Is.InRange(0.06, 0.14), "4층 고대의 약 10%");
        }

        [Test]
        public void 옛_유니크는_수치가_그대로()
        {
            var u = GameData.UNIQUES.First(x => x.Relic != true);
            var it = Items.CreateItem(u.Base, "unique"); it.UniqueId = u.Id;
            Assert.That(Items.UniqueEffects(it).Select(e => e.Value), Is.EqualTo(u.Effects.Select(e => e.Value)));
            var j = Items.SerializeItem(it);
            Assert.That(j["uRolls"], Is.Null); Assert.That(j["ancient"], Is.Null); Assert.That(j["setId"], Is.Null); Assert.That(j["ilvl"], Is.Null);
        }

        [Test]
        public void 깊은_층_옵션_상한()
        {
            var rng = new Rng(3); double max1 = 0, max4 = 0;
            for (int i = 0; i < 3000; i++)
            {
                var a = Items.GenerateItem(rng, new GenOptions { Depth = 1, Rarity = "magic" });
                var b = Items.GenerateItem(rng, new GenOptions { Depth = 4, Rarity = "magic" });
                max1 = Math.Max(max1, a.Affixes.Where(x => x.Stat == "damagePct").Select(x => x.Value).DefaultIfEmpty(0).Max());
                max4 = Math.Max(max4, b.Affixes.Where(x => x.Stat == "damagePct").Select(x => x.Value).DefaultIfEmpty(0).Max());
                Assert.That(a.Ilvl, Is.Null);
            }
            Assert.That(max4, Is.GreaterThan(max1), "4층 옵션은 상한이 더 높다");
        }

        [Test]
        public void 석판_합성()
        {
            var p = Save.DefaultProfile(); p.Gold = 10000; p.Crystals = 50;
            p.RuneStorage["scarab"] = 3;
            Assert.That(Blacksmith.UpgradeRune(p, "scarab").Ok);
            Assert.That(p.RuneStorage.Get("scarab", 0), Is.EqualTo(0)); Assert.That(p.RuneStorage.Get("bull", 0), Is.EqualTo(1));
            Assert.That(Blacksmith.CanUpgradeRune(p, "bull"), Is.Not.Null, "3개가 아니면 안 된다");
            p.RuneStorage["abyss_gate"] = 5;
            Assert.That(Blacksmith.RuneUpgradeCost("abyss_gate"), Is.Null, "24번은 합성 불가");
            // 하급 8번 → 중급 9번 (등급을 넘는다), 비용은 지금 석판 등급
            p.RuneStorage["ankh"] = 3; var gold = p.Gold;
            Assert.That(Blacksmith.UpgradeRune(p, "ankh").Ok); Assert.That(p.RuneStorage.Get("storm", 0), Is.EqualTo(1));
            Assert.That(gold - p.Gold, Is.EqualTo(Blacksmith.RuneUpgradeCost("ankh", p).Gold));
            p.Crystals = 0; p.RuneStorage["storm"] = 3;
            Assert.That(Blacksmith.CanUpgradeRune(p, "storm"), Does.Contain("심연 파편"));
        }

        [Test]
        public void 고대_주문_30_순서_겹침_없음()
        {
            Assert.That(GameData.RUNEWORDS.Count, Is.GreaterThanOrEqualTo(30));
            var seen = new HashSet<string>();
            foreach (var rw in GameData.RUNEWORDS)
            {
                Assert.That(seen.Add(rw.Slot + ":" + string.Join(",", rw.Runes)), rw.Id);
                Assert.That(rw.Sockets, Is.EqualTo(rw.Runes.Count), rw.Id);
                var maxS = GameData.BASES.Where(b => b.Slot == rw.Slot).Max(b => b.MaxSockets + 1);
                Assert.That(rw.Sockets, Is.LessThanOrEqualTo(maxS), $"{rw.Id}: 이 슬롯 바탕에 홈이 그만큼 없다");
                foreach (var r in rw.Runes) Assert.That(GameData.GetRune(r), Is.Not.Null);
                foreach (var e in rw.Effects) Assert.That(StatCalc.DescribeEffect(new Effect(e.Stat, e.Value[0])), Is.Not.Empty, e.Stat);
            }
            foreach (var slot in new[] { "weapon", "helm", "armor", "shield", "gloves", "boots", "ring", "amulet" })
                Assert.That(GameData.RUNEWORDS.Count(r => r.Slot == slot), Is.GreaterThanOrEqualTo(2), slot);
        }

        [Test]
        public void 새_고대_주문이_완성된다()
        {
            var rw = GameData.GetRuneword("dune_walker");
            var b = GameData.BASES.First(x => x.Slot == "boots" && x.MaxSockets >= 2);
            var it = Items.CreateItem(b.Id, "normal", 2);
            foreach (var r in rw.Runes) Runewords.SocketRune(it, r);
            Assert.That(it.Runeword, Is.EqualTo("dune_walker"));
            Assert.That(StatCalc.ItemEffects(it).Any(e => e.Stat == "goldFind"));
        }

        [Test]
        public void 줍기_순위_유물_세트()
        {
            Assert.That(Controls.PICK_RANK.Get("relic", 0), Is.GreaterThan(Controls.PICK_RANK.Get("rare", 0)));
            Assert.That(Controls.PICK_RANK.Get("set", 0), Is.EqualTo(Controls.PICK_RANK.Get("unique", 0)));
        }
    }
}
