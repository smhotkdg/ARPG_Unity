// scenes/TownScene.ts depart() 의 로직 — 새 원정 만들기 (반입 장비·안전 주머니·주머니 석판)
using Game.Core;

namespace Game.Sim
{
    public static class Departure
    {
        /// <summary>출발 가능하면 새 RunState, 아니면 null (임시 보관함이 차 있음)</summary>
        public static RunState Depart(Profile profile, out bool autoKit)
        {
            autoKit = false;
            if (Salvage.OverflowBlocksDeparture(profile)) return null;
            profile.QuestRerollUsed = 0;
            var run = new RunState();
            var dep = Extraction.DepartLoadout(profile);
            run.Equipment = dep.Equipment;
            run.SafePouch = new Inventory(profile.SafePouch.Cols, profile.SafePouch.Rows);
            autoKit = dep.AutoKit;
            foreach (var r in profile.Pouch) run.Inventory.Add(Items.CreateRune(r));
            profile.Pouch.Clear();
            profile.Stats.MaxDepth = System.Math.Max(profile.Stats.MaxDepth, 1);
            profile.Stats.Runs++;
            return run;
        }

        /// <summary>디버그·봇: 무기 바꾸기 (web __debug.equipWeapon)</summary>
        public static void EquipWeapon(RunState run, string baseId, string main = null)
        {
            var it = Items.CreateItem(baseId, "normal");
            it.MainSkill = main;
            run.Equipment["weapon"] = it;
            if (Weapons.IsTwoHanded(it)) run.Equipment["shield"] = null;
        }
    }
}
