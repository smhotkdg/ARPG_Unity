// game/RunState.ts · game/passives.ts — 한 판(런) 동안 유지되는 상태와 패시브 조회
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    public class DigPlan { public double Depth; public List<double> Zones; }

    public class RunState
    {
        public double Level = 1;
        public double Xp = 0;
        public List<string> Skills = new List<string>();
        public List<string> Slots = Enumerable.Repeat<string>(null, (int)GameData.SKILL_CONFIG.ActiveSlots).ToList();
        public JsDict<double> Cards = new CardStacks();
        public double RefreshesLeft = GameData.SKILL_CONFIG.LevelUp.Refreshes;
        public double Hp = -1;
        public double Mana = -1;
        public Equipment Equipment = Save.EmptyEquipment();
        public Inventory Inventory = new Inventory(10, 6);
        public Inventory SafePouch = new Inventory(GameData.ECONOMY.SafePouch.Cols, GameData.ECONOMY.SafePouch.Rows);
        public double Kills, Gold, Crystals, ElitesKilled;
        public bool BossKilledWithBow;
        public int MapIndex = 0;
        public double Depth = 1;
        public double StartTime = JsClock.Now();
        public List<string> RunesFound = new List<string>();
        public List<string> RunewordsCompleted = new List<string>();
        public double FragmentsFound;
        public double BreakablesBroken, RareOpened;
        public byte[] Revealed;
        public double Potions;
        public double Oil = (double)RightClick.RC["light"]["oilStart"];
        public DigPlan DigPlan;
        public double DigsDone, DigsTried;

        public BuildState BuildState() => new BuildState { Skills = Skills, Slots = Slots, Cards = Cards, MainSkill = Weapons.MainSkillOf(Equipment), Tag = Weapons.WeaponTag(Equipment), Affinity = Equipment.Get("weapon") is EquipItem wpn ? GameData.GetBase(wpn.BaseId).CardAffinity : null };
        public RunHaul RunHaul() => new RunHaul { Equipment = Equipment, Bag = Inventory, Safe = SafePouch, Gold = Gold, Crystals = Crystals };

        public bool EquipFromInventory(EquipItem item)
        {
            var slot = Slots_.EquipSlotFor(GameData.GetBase(item.BaseId).Slot, Equipment);
            var entry = Inventory.Get(item.Uid);
            if (entry == null) return false;
            var prev = Equipment.Get(slot);
            Inventory.Remove(item.Uid);
            Equipment[slot] = item;
            if (prev != null)
            {
                if (Inventory.CanPlace(prev, entry.X, entry.Y)) Inventory.Place(prev, entry.X, entry.Y);
                else if (!Inventory.Add(prev)) { Equipment[slot] = prev; Inventory.Place(item, entry.X, entry.Y); return false; }
            }
            return true;
        }

        // ---- passives.ts ----
        public bool PassiveOn(string id) => Skills.Contains(id) && Weapons.SkillUsable(id, Weapons.WeaponTag(Equipment));
        public JsDict<double> PassiveParams(string id) => Game.Core.Skills.SkillParams(id, Cards);
        public JsDict<double> PassiveMod(string id, string mod) => PassiveOn(id) ? Game.Core.Skills.GetMod(id, Cards, mod) : null;

        public List<Effect> PassiveEffects()
        {
            var o = new List<Effect>();
            if (PassiveOn("iron_skin")) { var p = PassiveParams("iron_skin"); o.Add(new Effect("damageReductionPct", p["damageReductionPct"])); o.Add(new Effect("armor", JsMath.Round(p["armor"]))); }
            if (PassiveOn("sharp_blades")) { var p = PassiveParams("sharp_blades"); o.Add(new Effect("critChance", p["critChance"])); o.Add(new Effect("critDamage", p["critDamage"])); }
            foreach (var id in Skills)
            {
                var d = GameData.GetSkill(id);
                if (d.Kind != "passive" || d.StatParams == null || !PassiveOn(id)) continue;
                var p = PassiveParams(id);
                foreach (var k in d.StatParams) o.Add(new Effect(k, JsMath.Round(p.Get(k, double.NaN) * 10) / 10));
            }
            foreach (var id in Skills)
            {
                if (!PassiveOn(id)) continue;
                foreach (var m in Game.Core.Skills.SkillMods(id, Cards)) if (m.Mod == "statBonus") foreach (var kv in m.Params) o.Add(new Effect(kv.Key, kv.Value));
            }
            return o;
        }
    }

    static class Slots_
    {
        public static string EquipSlotFor(string b, Equipment eq) => Game.Core.Slots.EquipSlotFor(b, eq);
    }
}
