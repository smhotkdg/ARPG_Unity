// u0.17.0 무기 형태 (Data/weaponForms.json): 5계열 × 5형태 × 4단계 = 바탕 100.
//   Build = items.json bases의 무기 줄을 만든다 (Tools/Data/Build Weapon Bases). locked 바탕·기존 19개 id의 수치는 그대로.
//   수치: 계열 기준 DPS(기존 바탕을 단계 배율로 나눈 평균) × 단계 배율 × 형태 성향(피해×·속도×) — 같은 계열·단계 DPS ±10% 안.
//   규칙 도우미: 손 수(바탕 hands → 계열 twoHanded), 주력 가중치(mainsOverride → 계열 mains), 단계별 드랍(깊이·보스).
//   weaponForms.json이 없으면(골든 고정 데이터) 모든 도우미가 예전 동작 그대로.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public static class WeaponForms
    {
        /// <summary>weaponForms.json 원본 (없으면 null)</summary>
        public static JObject DATA = TryLoad();
        static JObject TryLoad() { try { return Db.Raw("weaponForms"); } catch (Exception) { return null; } }

        public static bool HasTiers => GameData.BASES.Any(b => b.Tier.HasValue);
        static double[] Arr(string k, double[] def) => DATA?[k] is JArray a ? a.Select(x => (double)x).ToArray() : def;
        public static double[] TierMul => Arr("tierMul", new[] { 1.0, 1.45, 2.0, 2.7 });
        public static double[] TierSockets => Arr("tierSockets", new double[] { 2, 3, 4, 5 });
        public static double[] TierDropWeight => Arr("tierDropWeight", new[] { 1.0, 0.55, 0.3, 0.15 });
        public static double[] TierMinDepth => Arr("tierMinDepth", new double[] { 1, 2, 3, 4 });
        public static double CardAffinityBonus => (double?)DATA?["cardAffinityBonus"] ?? 0.6;

        public static IEnumerable<JObject> Forms => (DATA?["forms"] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>();
        public static JObject Form(string id) => Forms.FirstOrDefault(f => (string)f["id"] == id);
        /// <summary>형태 이름 (없으면 id)</summary>
        public static string FormName(string id) => id == null ? null : (string)Form(id)?["name"] ?? id;
        /// <summary>바탕 한 줄 설명: "쿠크리 T2 · 한 손"</summary>
        public static string Describe(BaseItemDef b) => b?.Form == null ? null : $"{FormName(b.Form)} T{b.Tier} · {(HandsOf(b) == 2 ? "양손" : "한 손")}";

        /// <summary>바탕 id (null 칸 = &lt;형태&gt;_t&lt;단계&gt;)</summary>
        public static string BaseIdOf(JObject form, int tier) => (string)form["ids"]?[tier - 1] ?? $"{(string)form["id"]}_t{tier}";

        // ---------------------------------------------------------------- 규칙 도우미
        public static int HandsOf(BaseItemDef b)
        {
            if (b.Hands.HasValue) return b.Hands.Value;
            return !string.IsNullOrEmpty(b.WeaponType) && GameData.WEAPON_TYPES[b.WeaponType].TwoHanded ? 2 : 1;
        }
        /// <summary>주력 스킬 가중치: 바탕 mainsOverride → 계열 mains</summary>
        public static JsDict<double> MainsOf(BaseItemDef b)
        {
            if (b.MainsOverride != null && b.MainsOverride.Count > 0) return b.MainsOverride;
            return GameData.WEAPON_TYPES[b.WeaponType].Mains;
        }
        /// <summary>이 단계가 이 깊이에서 나오나 (T4 = 깊이 4+ 또는 보스)</summary>
        public static bool TierAllowed(int? tier, double depth, bool boss = false)
        {
            if (!tier.HasValue) return true;
            var t = Math.Max(1, Math.Min(4, tier.Value));
            if (boss && t == 4) return true;
            return depth >= TierMinDepth[t - 1];
        }
        /// <summary>드랍 바탕 고르기. 단계가 없으면 예전처럼 균등 (rng 한 번). 무기 전체 비중은 예전과 같게(형태 25 × 단계 가중치를 무기 바탕 수로 맞춤)</summary>
        public static BaseItemDef PickBase(Rng rng, double depth, bool boss = false, Func<BaseItemDef, bool> filter = null)
        {
            var pool = filter == null ? GameData.BASES : GameData.BASES.Where(filter).ToList();
            if (!pool.Any(b => b.Tier.HasValue)) return rng.Pick(pool);
            var forms = pool.Where(b => b.Tier.HasValue).Select(b => b.Form).Distinct().Count();
            // 예전 무기 바탕 19개 ≈ 형태 수 × 0.76 → 형태 하나의 총 가중치 = 0.76 (단계 가중치 비율로 나눔)
            var w = new JsDict<double>();
            var tw = TierDropWeight;
            foreach (var b in pool)
            {
                if (!b.Tier.HasValue) { w[b.Id] = 1; continue; }
                if (!TierAllowed(b.Tier, depth, boss)) continue;
                var allowed = Enumerable.Range(1, 4).Where(t => TierAllowed(t, depth, boss)).Sum(t => tw[t - 1]);
                w[b.Id] = WeaponShare * tw[b.Tier.Value - 1] / Math.Max(1e-9, allowed);
            }
            return GameData.GetBase(rng.Weighted(w));
        }
        /// <summary>형태 하나가 받는 드랍 가중치 (일반 바탕 하나 = 1). 바탕 55 중 무기 19 → 무기 비중 유지</summary>
        public static double WeaponShare => (double?)DATA?["weaponShare"] ?? 0.76;

        // ---------------------------------------------------------------- 생성기
        public sealed class BuildReport { public int Made, Kept, Locked; public List<string> Notes = new List<string>(); }

        static double Dps(JObject b)
        {
            double mn = 0, mx = 0, sp = 1;
            foreach (var s in (JArray)b["stats"]) { var k = (string)s["stat"]; var v = (double)s["value"]; if (k == "minDamage") mn = v; else if (k == "maxDamage") mx = v; else if (k == "attackSpeed") sp = v; }
            return (mn + mx) / 2 * sp;
        }
        public static double DpsOf(BaseItemDef b)
        {
            double mn = 0, mx = 0, sp = 1;
            foreach (var s in b.Stats) { if (s.Stat == "minDamage") mn = s.Value; else if (s.Stat == "maxDamage") mx = s.Value; else if (s.Stat == "attackSpeed") sp = s.Value; }
            return (mn + mx) / 2 * sp;
        }

        /// <summary>items.json bases(JArray)를 받아 무기 100개로 바꾼 새 배열. 무기가 아닌 줄은 그대로·같은 자리. 기존 무기 줄은 수치·크기를 두고 새 칸만 더한다</summary>
        public static JArray Build(JArray bases, JObject weaponTypes, BuildReport rep = null)
        {
            rep ??= new BuildReport();
            var byId = bases.OfType<JObject>().ToDictionary(b => (string)b["id"]);
            var mul = TierMul;
            // 계열 기준: 기존(원래 19개) 바탕의 (DPS ÷ 단계 배율) 평균, 속도 평균
            var famBase = new Dictionary<string, (double dps, double spd)>();
            foreach (var fam in Forms.Select(f => (string)f["family"]).Distinct())
            {
                var src = new List<(double dps, double spd)>();
                foreach (var f in Forms.Where(x => (string)x["family"] == fam))
                    for (int t = 1; t <= 4; t++)
                    {
                        var id = (string)f["ids"]?[t - 1]; if (id == null || !byId.TryGetValue(id, out var ob)) continue;
                        var sp = ((JArray)ob["stats"]).FirstOrDefault(s => (string)s["stat"] == "attackSpeed");
                        src.Add((Dps(ob) / mul[t - 1] / FormDpsMul(f), (sp != null ? (double)sp["value"] : 1) / (double)f["spd"]));
                    }
                if (src.Count == 0) { rep.Notes.Add($"{fam}: 기존 바탕이 없어 기준 DPS 10"); src.Add((10, 1.2)); }
                famBase[fam] = (src.Average(x => x.dps), src.Average(x => x.spd));
            }
            var made = new Dictionary<string, JObject>();
            foreach (var f in Forms)
            {
                var fam = (string)f["family"]; var fb = famBase[fam];
                int hands = (int)f["hands"]; double len = (double)f["cartoonLength"];
                for (int t = 1; t <= 4; t++)
                {
                    var id = BaseIdOf(f, t);
                    byId.TryGetValue(id, out var old);
                    var locked = (bool?)old?["locked"] == true;
                    var isOriginal = (string)f["ids"]?[t - 1] != null && old != null;
                    JObject b;
                    if (old != null && (locked || isOriginal)) { b = (JObject)old.DeepClone(); if (locked) rep.Locked++; else rep.Kept++; }
                    else
                    {
                        var spd = Math.Round(fb.spd * (double)f["spd"], 2);
                        var dps = fb.dps * mul[t - 1] * FormDpsMul(f);
                        var avg = dps / spd;
                        var mn = Math.Max(1, JsMath.Round(avg * 0.66)); var mx = Math.Max(mn + 1, JsMath.Round(avg * 1.34));
                        var bag = BagSize(hands, len);
                        b = new JObject
                        {
                            ["id"] = id, ["name"] = (string)f["names"][t - 1], ["slot"] = "weapon", ["weaponType"] = fam, ["icon"] = old?["icon"] ?? IconOf(fam, (string)f["id"]),
                            ["w"] = bag.w, ["h"] = bag.h,
                            ["maxSockets"] = Math.Max(1, (int)TierSockets[t - 1] - (hands == 1 ? 1 : 0)),
                            ["stats"] = new JArray(new JObject { ["stat"] = "minDamage", ["value"] = mn }, new JObject { ["stat"] = "maxDamage", ["value"] = mx }, new JObject { ["stat"] = "attackSpeed", ["value"] = spd }),
                        };
                        rep.Made++;
                    }
                    if (!locked)
                    {
                        // 새 칸 (기존 바탕도 채운다 — 수치·크기는 그대로)
                        b["form"] = (string)f["id"]; b["tier"] = t; b["cartoonLength"] = len; b["hold"] = (string)f["hold"]; b["hands"] = hands;
                        b["mainsOverride"] = f["mains"].DeepClone(); b["cardAffinity"] = f["cardAffinity"].DeepClone();
                        var im = (JObject)f["implicit"];
                        var imp = new JObject { ["text"] = (string)im["text"][t - 1] };
                        var stv = im["stats"] is JArray st && st[t - 1] is JArray sv ? (JArray)sv.DeepClone() : new JArray();
                        // 형태 보정 (weaponForms.json balance — Tools/Bot/Weapon Form Calibrate가 맞춘 값, 보이는 특성)
                        var bal = (double?)DATA?["balance"]?[(string)f["id"]] ?? 0;
                        if (Math.Abs(bal) >= 0.5) { stv.Add(new JObject { ["stat"] = "damagePct", ["value"] = bal }); imp["text"] = (string)imp["text"] + $" · 형태 보정 피해 {(bal > 0 ? "+" : "")}{bal}%"; }
                        if (stv.Count > 0) imp["stats"] = stv;
                        if (im["mechanic"] is JArray me && me[t - 1] is JObject mv) imp["mechanic"] = mv.DeepClone();
                        b["implicit"] = imp;
                    }
                    made[id] = b;
                }
            }
            // 결과: 무기 아닌 줄은 같은 자리, 무기는 계열 → 형태 → 단계 순서로 처음 무기 자리에
            var outA = new JArray(); bool placed = false;
            var weapons = Forms.SelectMany(f => Enumerable.Range(1, 4).Select(t => made[BaseIdOf(f, t)])).ToList();
            var extra = bases.OfType<JObject>().Where(b => (string)b["slot"] == "weapon" && !made.ContainsKey((string)b["id"])).ToList();
            foreach (var e in extra) rep.Notes.Add($"형태표에 없는 무기 바탕 {(string)e["id"]} — 그대로 둠");
            foreach (JObject b in bases)
            {
                if ((string)b["slot"] != "weapon") { outA.Add(b.DeepClone()); continue; }
                if (placed) continue;
                foreach (var wpn in weapons) outA.Add(wpn);
                foreach (var e in extra) outA.Add(e.DeepClone());
                placed = true;
            }
            if (!placed) foreach (var wpn in weapons) outA.Add(wpn);
            return outA;
        }
        /// <summary>형태 성향의 DPS 몫: 피해×속도의 절반만, ±5% 안 (같은 계열·단계 ±10% 띠를 지키려고)</summary>
        public static double FormDpsMul(JObject f) => Math.Max(0.95, Math.Min(1.05, 1 + ((double)f["dmg"] * (double)f["spd"] - 1) * 0.5));
        public static (int w, int h) BagSize(int hands, double length)
        {
            var bag = DATA?["bag"];
            if (length >= ((double?)bag?["longFrom"] ?? 1.7)) return Pair(bag?["long"], (2, 4));
            return hands == 1 ? Pair(bag?["oneHand"], (1, 3)) : Pair(bag?["twoHand"], (2, 3));
        }
        static (int, int) Pair(JToken t, (int, int) def) => t is JArray a ? ((int)a[0], (int)a[1]) : def;
        static string IconOf(string fam, string form)
        {
            switch (form) { case "sabre": return "sabre"; case "crowbar": return "crowbar"; case "revolver": case "flare_gun": case "arc_gun": return "revolver"; case "rifle": return "rifle"; case "shotgun": return "shotgun"; }
            return fam;
        }
    }
}
