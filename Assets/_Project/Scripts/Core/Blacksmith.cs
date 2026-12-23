// blacksmith.ts — 대장간: 각인 홈 파기 · 품질 올리기 · 고대 주문 해체 · 재련 · 창고 확장 · 주력 스킬 재굴림
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class SmithResult { public bool Ok; public string Msg, Reason; public bool? Success; public List<string> Runes; }
    public class QualityUpgradeInfo { public string Next; public double Cost, Chance; }
    public class RerollCostInfo { public double Gold; public string Rune; public double RuneCount; }

    public static class Blacksmith
    {
        public static JObject BLACKSMITH = Db.Raw("blacksmith");
        static JObject FX = (JObject)Db.Raw("facilities")["facilities"]["blacksmith"]["effects"];
        static double B(string a, string b) => (double)BLACKSMITH[a][b];
        static SmithResult Fail(string reason) => new SmithResult { Ok = false, Reason = reason };
        static double Fx(string key, Profile p, double def)
        {
            var a = (JArray)FX[key]; var lv = p != null ? p.Facilities.Get("blacksmith", 0) : 0;
            var v = JsList.At(a.Select(x => x.Type == JTokenType.Null ? double.NaN : (double)x).ToList(), lv, double.NaN);
            return double.IsNaN(v) ? def : v;   // ?? 1 (undefined만 기본값; 데이터에 null 없음)
        }
        static double CostMul(Profile p) => Fx("costMul", p, 1);
        static double QualityBonus(Profile p) => Fx("qualityBonus", p, 0);
        static double MainRerollMul(Profile p) => Fx("mainRerollMul", p, 1);
        static bool Pay(Profile p, double cost) { if (p.Gold < cost) return false; p.Gold -= cost; return true; }
        static string N(double v) => JsFmt.Num(v);

        // ---------- u0.21.0 석판 합성 (같은 석판 3 → 다음 순번 1) ----------
        public class RuneUpgradeInfo { public string Next; public double Count, Gold, Crystals; }
        public static RuneUpgradeInfo RuneUpgradeCost(string runeId, Profile p = null)
        {
            var cfg = BLACKSMITH["runeUpgrade"]; if (cfg == null) return null;
            var r = GameData.GetRune(runeId);
            var next = GameData.RUNES.FirstOrDefault(x => x.Order == r.Order + 1);
            if (next == null) return null;
            return new RuneUpgradeInfo { Next = next.Id, Count = (double)cfg["count"], Gold = JsMath.Round(((double?)cfg["gold"]?[r.Tier] ?? 0) * CostMul(p)), Crystals = (double?)cfg["crystals"]?[r.Tier] ?? 0 };
        }
        public static string CanUpgradeRune(Profile p, string runeId)
        {
            var c = RuneUpgradeCost(runeId, p); if (c == null) return "가장 높은 석판입니다";
            if (p.RuneStorage.Get(runeId, 0) < c.Count) return $"같은 석판 {N(c.Count)}개가 필요합니다";
            if (p.Gold < c.Gold) return $"골드가 부족합니다 ({N(c.Gold)})";
            if (p.Crystals < c.Crystals) return $"심연 파편이 부족합니다 ({N(c.Crystals)})";
            return null;
        }
        public static SmithResult UpgradeRune(Profile p, string runeId)
        {
            var why = CanUpgradeRune(p, runeId); if (why != null) return Fail(why);
            var c = RuneUpgradeCost(runeId, p);
            p.Gold -= c.Gold; p.Crystals -= c.Crystals;
            p.RuneStorage[runeId] = p.RuneStorage.Get(runeId, 0) - c.Count;
            if (p.RuneStorage[runeId] <= 0) p.RuneStorage.Remove(runeId);
            p.RuneStorage[c.Next] = p.RuneStorage.Get(c.Next, 0) + 1;
            var n = GameData.GetRune(c.Next);
            return new SmithResult { Ok = true, Msg = $"{n.Glyph} {n.Name} 석판을 만들었다", Runes = new List<string> { c.Next } };
        }

        // ---------- 각인 홈 파기 ----------
        public static double SocketPunchCost(EquipItem item, Profile p = null) => JsMath.Round(B("socketPunch", "baseCost") * Math.Pow(B("socketPunch", "growth"), item.Sockets) * CostMul(p));
        public static string CanPunch(EquipItem item)
        {
            if (item.Supply == true) return "보급품은 대장간에서 다룰 수 없습니다";
            if (item.Corrupted == true) return "저주받은 장비는 대장간에서 다룰 수 없습니다";
            if (item.Rarity != "normal") return "일반 등급 아이템만 각인 홈을 팔 수 있습니다";
            if (!string.IsNullOrEmpty(item.Runeword)) return "고대 주문 아이템은 각인 홈을 팔 수 없습니다";
            if (item.Sockets >= Items.MaxSocketsFor(item)) return $"최대 각인 홈({Items.MaxSocketsFor(item)})입니다";
            return null;
        }
        public static SmithResult PunchSocket(Profile p, EquipItem item, bool useMaterials = false)
        {
            var why = CanPunch(item); if (why != null) return Fail(why);
            var cost = SocketPunchCost(item, p);
            if (useMaterials) { var c = Salvage.AltCost("socketPunch", item); if (!Salvage.PayMaterials(p, c)) return Fail($"재료가 부족합니다 ({Salvage.FormatMaterials(c)})"); }
            else if (!Pay(p, cost)) return Fail($"골드가 부족합니다 ({N(cost)})");
            item.Sockets++;
            return new SmithResult { Ok = true, Msg = $"각인 홈 {item.Sockets}개" };
        }

        // ---------- 품질 올리기 ----------
        public static string NextQuality(string q)
        {
            var i = GameData.QUALITIES.FindIndex(x => x.Id == (q ?? "normal"));
            return JsList.At(GameData.QUALITIES, i + 1)?.Id;
        }
        public static QualityUpgradeInfo QualityUpgradeInfo(EquipItem item, Profile p = null)
        {
            var cur = item.Quality ?? "normal";
            var next = NextQuality(cur);
            if (next == null) return null;
            var qu = BLACKSMITH["qualityUpgrade"];
            return new QualityUpgradeInfo { Next = next, Cost = JsMath.Round((qu["cost"][cur]?.Value<double>() ?? 0) * CostMul(p)), Chance = Math.Min(1, (qu["chance"][cur]?.Value<double>() ?? 0) + QualityBonus(p)) };
        }
        public static SmithResult UpgradeQuality(Profile p, EquipItem item, Rng rng, bool useMaterials = false)
        {
            if (item.Corrupted == true) return Fail("저주받은 장비는 대장간에서 다룰 수 없습니다");
            var info = QualityUpgradeInfo(item, p);
            if (info == null) return Fail("이미 최고 품질입니다");
            if (useMaterials) { var c = Salvage.AltCost("qualityUpgrade", item); if (c == null || !Salvage.PayMaterials(p, c)) return Fail($"재료가 부족합니다 ({(c != null ? Salvage.FormatMaterials(c) : "-")})"); }
            else if (!Pay(p, info.Cost)) return Fail($"골드가 부족합니다 ({N(info.Cost)})");
            if (!rng.Chance(info.Chance)) return new SmithResult { Ok = true, Success = false, Msg = $"실패 — {(useMaterials ? "재료" : "골드")}만 소모되었습니다" };
            item.Quality = info.Next;
            return new SmithResult { Ok = true, Success = true, Msg = "품질 상승" };
        }

        // ---------- 고대 주문 해체 ----------
        /// <summary>회수 개수: 박힌 석판의 recoverRatio 배(내림), 최소 minRunes</summary>
        public static double DismantleRecoverCount(double n) => Math.Max(B("dismantle", "minRunes"), Math.Floor(n * B("dismantle", "recoverRatio")));
        public static double DismantleCost(Profile p = null) => JsMath.Round(B("dismantle", "cost") * CostMul(p));
        public static SmithResult Dismantle(Profile p, EquipItem item, Rng rng, bool useMaterials = false)
        {
            if (item.Corrupted == true) return Fail("저주받은 장비는 대장간에서 다룰 수 없습니다");
            if (string.IsNullOrEmpty(item.Runeword)) return Fail("고대 주문 아이템이 아닙니다");
            if (useMaterials) { var c = Salvage.AltCost("dismantle", item); if (!Salvage.PayMaterials(p, c)) return Fail($"재료가 부족합니다 ({Salvage.FormatMaterials(c)})"); }
            else if (!Pay(p, DismantleCost(p))) return Fail($"골드가 부족합니다 ({N(DismantleCost(p))})");
            var runes = JsList.Slice(rng.Shuffle(new List<string>(item.Socketed)), 0, (int)DismantleRecoverCount(item.Socketed.Count));
            Save.AddRunes(p, runes);
            item.Runeword = null; item.RwRolls = null; item.Socketed = new List<string>();
            item.Name = GameData.GetBase(item.BaseId).Name;
            return new SmithResult { Ok = true, Msg = $"석판 {runes.Count}개 회수", Runes = runes };
        }

        // ---------- 재련 ----------
        public static RerollCostInfo RerollCost(EquipItem item, Profile p = null) => new RerollCostInfo
        {
            Gold = JsMath.Round(B("reroll", "cost") * CostMul(p)),
            Rune = !string.IsNullOrEmpty(item.Runeword) ? GameData.GetRuneword(item.Runeword).Runes[0] : null,
            RuneCount = B("reroll", "runeCost"),
        };
        public static SmithResult Reroll(Profile p, EquipItem item, Rng rng)
        {
            if (item.Corrupted == true) return Fail("저주받은 장비는 대장간에서 다룰 수 없습니다");
            if (string.IsNullOrEmpty(item.Runeword)) return Fail("고대 주문 아이템이 아닙니다");
            var c = RerollCost(item, p);
            if (p.RuneStorage.Get(c.Rune, 0) < c.RuneCount) return Fail("석판 보관함에 재료 석판이 없습니다");
            if (p.Gold < c.Gold) return Fail($"골드가 부족합니다 ({N(c.Gold)})");
            p.Gold -= c.Gold;
            for (int i = 0; i < c.RuneCount; i++) Save.TakeRune(p, c.Rune);
            Runewords.RollRunewordValues(item, rng);
            return new SmithResult { Ok = true, Msg = "수치를 다시 굴렸습니다" };
        }

        // ---------- 창고 확장 ----------
        public static double? StashExpandCost(Profile p)
        {
            if (p.StashUpgrades >= B("stashExpand", "maxPurchases")) return null;
            return JsMath.Round(B("stashExpand", "baseCost") * Math.Pow(B("stashExpand", "growth"), p.StashUpgrades));
        }
        public static SmithResult ExpandStash(Profile p)
        {
            var cost = StashExpandCost(p);
            if (cost == null) return Fail("더 이상 확장할 수 없습니다");
            if (!Pay(p, cost.Value)) return Fail($"골드가 부족합니다 ({N(cost.Value)})");
            p.StashUpgrades++;
            p.Stash.Resize(p.Stash.Cols, p.Stash.Rows + (int)B("stashExpand", "rowsPerPurchase"));
            return new SmithResult { Ok = true, Msg = $"창고 {p.Stash.Cols}×{p.Stash.Rows}" };
        }

        // ---------- 주력 스킬 재굴림 ----------
        public static double MainRerollCost(EquipItem item, Profile p = null) =>
            JsMath.Round(B("mainReroll", "baseCost") * Math.Pow(B("mainReroll", "growth"), item.MainRerolls ?? 0) * CostMul(p) * MainRerollMul(p));
        public static SmithResult RerollMainSkill(Profile p, EquipItem item, Rng rng, bool useMaterials = false)
        {
            var t = Weapons.WeaponTypeOf(item);
            if (item.Corrupted == true) return Fail("저주받은 장비는 대장간에서 다룰 수 없습니다");
            if (t == null) return Fail("무기만 주력 스킬을 다시 굴릴 수 있습니다");
            var cost = MainRerollCost(item, p);
            if (useMaterials) { var c = Salvage.AltCost("mainReroll", item); if (!Salvage.PayMaterials(p, c)) return Fail($"재료가 부족합니다 ({Salvage.FormatMaterials(c)})"); }
            else if (!Pay(p, cost)) return Fail($"골드가 부족합니다 ({N(cost)})");
            item.MainSkill = Weapons.RollMainSkill(rng, t, item.MainSkill, item.BaseId);
            item.MainRerolls = (item.MainRerolls ?? 0) + 1;
            return new SmithResult { Ok = true, Msg = "주력 스킬이 바뀌었습니다" };
        }
    }
}
