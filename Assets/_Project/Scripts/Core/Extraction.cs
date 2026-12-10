// extraction.ts — 타르코프식 탈출 규칙
//  - 출발: 반입 장비를 들고 나간다. 안전 주머니는 비우고 출발.
//  - 탈출: 장비·가방·안전 주머니·석판·골드 전부 계정으로.
//  - 사망: 안전 주머니 내용물만 남고 나머지(반입 장비 포함)는 전부 잃는다.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>한 판 동안 들고 다닌 것</summary>
    public class RunHaul { public Equipment Equipment; public Inventory Bag, Safe; public double Gold; public double? Crystals; }
    public class AutoSold { public Item Item; public double Value; }
    public class Settlement
    {
        public List<Item> Kept = new List<Item>(), Lost = new List<Item>(), Overflow = new List<Item>(), ReturnedSupply = new List<Item>();
        public List<AutoSold> AutoSold = new List<AutoSold>();
        public double GoldKept, GoldLost, CrystalsKept, CrystalsLost;
    }
    public class DepartResult { public Equipment Equipment; public bool AutoKit; public List<Item> Returned; }
    public class HaulSummary { public JsDict<double> ByRarity = new JsDict<double>(); public List<string> Runes = new List<string>(); public double Gold, Value; }

    public static class Extraction
    {
        /// <summary>기본 보급: 빈 반입 슬롯에만 기본 장비를 무료로 장착 (보급품 표시). 받은 개수 반환</summary>
        public static int GrantBasicKit(Profile p)
        {
            int n = 0;
            foreach (var kitId in GameData.ECONOMY.BasicKit)
            {
                var baseId = GameData.GetBase(kitId).Slot == "weapon" ? WeaponCodex.StartWeapon(p) ?? kitId : kitId;   // u0.17.0 무기 도감 75
                var slot = Slots.EquipSlotFor(GameData.GetBase(baseId).Slot, p.Loadout);
                if (p.Loadout.Get(slot) != null) continue;
                var it = Items.CreateItem(baseId, "normal");
                it.Quality = GameData.ECONOMY.BasicKitQuality ?? it.Quality;
                it.Supply = true;
                p.Loadout[slot] = it; n++;
            }
            return n;
        }
        public static bool LooksLikeSupply(Item it) => Items.LooksLikeSupply(it);
        public static bool LoadoutEmpty(Profile p) => Slots.SLOTS.All(s => p.Loadout.Get(s) == null);

        /// <summary>출발 준비: 반입 장비를 꺼내 런 장비로. 비어 있으면 기본 보급 자동 장착. 안전 주머니에 남은 것은 창고로</summary>
        public static DepartResult DepartLoadout(Profile p)
        {
            var autoKit = false;
            if (LoadoutEmpty(p)) { GrantBasicKit(p); autoKit = true; }
            var equipment = p.Loadout;
            p.Loadout = Save.EmptyEquipment();
            var returned = p.SafePouch.Clear();
            foreach (var it in returned) if (!(it is EquipItem e && e.Supply == true) && !Save.StoreItem(p, it)) p.Gold += Items.ItemValue(it);
            return new DepartResult { Equipment = equipment, AutoKit = autoKit, Returned = returned };
        }

        /// <summary>계정으로 옮기기. 장비는 빈 반입 슬롯 → 창고 순, 창고가 가득 차면 임시 보관함. 보급품은 장착 중이던 것만 빈 슬롯으로, 나머지는 반납</summary>
        static void BankItems(Profile p, List<Item> items, Settlement s, bool equipToLoadout)
        {
            foreach (var it in items)
            {
                if (equipToLoadout && it is EquipItem eq)
                {
                    var slot = Slots.EquipSlotFor(GameData.GetBase(eq.BaseId).Slot, p.Loadout);
                    if (p.Loadout.Get(slot) == null) { p.Loadout[slot] = eq; s.Kept.Add(it); continue; }
                }
                if (it is EquipItem e2 && e2.Supply == true) { s.ReturnedSupply.Add(it); continue; }
                if (Save.StoreItem(p, it)) s.Kept.Add(it);
                else { p.Overflow.Add(it); s.Kept.Add(it); s.Overflow.Add(it); }
            }
        }
        static List<Item> EquippedItems(Equipment e) => Slots.SLOTS.Select(s => (Item)e.Get(s)).Where(x => x != null).ToList();

        /// <summary>탈출 성공: 전부 계정으로</summary>
        public static Settlement SettleExtract(Profile p, RunHaul h)
        {
            var s = new Settlement { GoldKept = h.Gold, CrystalsKept = h.Crystals ?? 0 };
            p.Crystals += h.Crystals ?? 0;
            BankItems(p, EquippedItems(h.Equipment), s, true);
            BankItems(p, h.Bag.AllItems().Concat(h.Safe.AllItems()).ToList(), s, false);
            p.Gold += h.Gold;
            p.Stats.Extracts++;
            return s;
        }
        /// <summary>사망: 안전 주머니만 남는다</summary>
        public static Settlement SettleDeath(Profile p, RunHaul h)
        {
            var s = new Settlement { Lost = EquippedItems(h.Equipment).Concat(h.Bag.AllItems()).ToList(), GoldLost = h.Gold, CrystalsLost = h.Crystals ?? 0 };
            BankItems(p, h.Safe.AllItems(), s, false);
            p.Stats.Deaths++;
            return s;
        }
        /// <summary>탈출 선택 화면용 가방 요약</summary>
        public static HaulSummary SummarizeHaul(RunHaul h)
        {
            var o = new HaulSummary { Gold = h.Gold, Value = h.Gold };
            foreach (var it in EquippedItems(h.Equipment).Concat(h.Bag.AllItems()).Concat(h.Safe.AllItems()))
            {
                o.Value += Items.ItemValue(it);
                if (it is RuneItem r) { o.Runes.Add(r.RuneId); continue; }
                if (it is ConsumableItem) { o.ByRarity["consumable"] = o.ByRarity.Get("consumable", 0) + 1; continue; }
                var e = (EquipItem)it;
                var k = !string.IsNullOrEmpty(e.Runeword) ? "runeword" : e.Rarity;
                o.ByRarity[k] = o.ByRarity.Get(k, 0) + 1;
            }
            return o;
        }
    }
}
