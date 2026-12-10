// u0.17.0 무기 도감: 무기 바탕(form 있는 것) 100종을 처음 손에 넣으면 등록 (Profile.Weapons, 비어 있으면 저장 안 함).
//   보상(weaponForms.json codex): stashRows(창고 줄 — Resonance.ApplyMilestones에 더함) · gold(넘는 순간 한 번) · gambleDiscount(암시장 무기 값)
//   · startWeapon(기본 보급 무기를 찾은 T1 중에서 Profile.StartWeapon) · title(해독 도감 칭호가 없을 때).
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public static class WeaponCodex
    {
        public class Milestone { public int Count; public string Type, Title, Text; public double Amount, Pct; }

        public static List<Milestone> MILESTONES => (WeaponForms.DATA?["codex"] as JArray)?.OfType<JObject>().Select(j => new Milestone
        {
            Count = (int)j["count"], Type = (string)j["reward"]?["type"], Title = (string)j["reward"]?["title"], Text = (string)j["text"],
            Amount = (double?)j["reward"]?["amount"] ?? 0, Pct = (double?)j["reward"]?["pct"] ?? 0,
        }).ToList() ?? new List<Milestone>();

        public static List<BaseItemDef> All => GameData.BASES.Where(b => b.Slot == "weapon" && b.Form != null).ToList();
        public static int Total => All.Count;
        public static int Count(Profile p) => p.Weapons?.Count ?? 0;
        public static bool Found(Profile p, string baseId) => p.Weapons != null && p.Weapons.Contains(baseId);
        public static bool Unlocked(Profile p, string type) => MILESTONES.Any(m => m.Type == type && Count(p) >= m.Count);

        /// <summary>등록. 처음이면 새로 넘은 보상 목록(없으면 빈 목록), 이미 있거나 대상이 아니면 null. 골드 보상은 여기서 준다</summary>
        public static List<Milestone> Discover(Profile p, Item item)
        {
            if (!(item is EquipItem e)) return null;
            BaseItemDef b; try { b = GameData.GetBase(e.BaseId); } catch (ArgumentException) { return null; }
            if (b.Slot != "weapon" || b.Form == null) return null;
            p.Weapons ??= new List<string>();
            if (p.Weapons.Contains(b.Id)) return null;
            var before = p.Weapons.Count;
            p.Weapons.Add(b.Id);
            var got = MILESTONES.Where(m => m.Count > before && m.Count <= p.Weapons.Count).ToList();
            foreach (var m in got) if (m.Type == "gold") p.Gold += m.Amount;
            if (got.Count > 0) Resonance.ApplyMilestones(p);
            return got;
        }
        public static double StashRows(Profile p) => MILESTONES.Where(m => m.Type == "stashRows" && Count(p) >= m.Count).Sum(m => m.Amount);
        public static double GambleDiscountPct(Profile p) => MILESTONES.Where(m => m.Type == "gambleDiscount" && Count(p) >= m.Count).Sum(m => m.Pct);
        public static string Title(Profile p) => MILESTONES.LastOrDefault(m => m.Type == "title" && Count(p) >= m.Count)?.Title;
        /// <summary>시작 무기로 고를 수 있는 것: 찾은 T1</summary>
        public static List<BaseItemDef> StartChoices(Profile p) => All.Where(b => b.Tier == 1 && Found(p, b.Id)).ToList();
        /// <summary>기본 보급 무기 (고른 것이 유효할 때만)</summary>
        public static string StartWeapon(Profile p) =>
            p.StartWeapon != null && Unlocked(p, "startWeapon") && StartChoices(p).Any(b => b.Id == p.StartWeapon) ? p.StartWeapon : null;
    }
}
