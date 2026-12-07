// relic.ts — 진품 감정 (v0.8.0): 미확인 유물 · 단계별 감정 · 암시장 매입가 · 박물관 기증
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class RelicProps { public string Civ, Grade; public bool Authentic, Jackpot; }
    public class RelicRevealed
    {
        public int Stage; public string Civ, Grade;
        public JsDict<double> GradeOdds;
        public double? AuthenticChance;
        public bool? Authentic, Jackpot;
    }
    public class RelicResult { public bool Ok; public string Text, Reason; public bool? Jackpot; public Item RewardItem; public string RewardRune; }
    public class DonateResult { public double Fame; public bool TierUp; }

    public class RelicCfg
    {
        public JsDict<double> DropChance; public double DepthBonus, BigChance;
        public JsDict<string> CivNames, GradeNames;
        public List<JsDict<double>> CivByDepth;
        public JsDict<JsDict<double>> GradeByCiv;
        public JsDict<double> AuthenticByGrade, JackpotIfAuthentic;
        public JsDict<JsDict<double>> Value;
        public double JackpotValue, FakeValue;
        public List<double> StageCost, BlackMarketPct;
        public class JackpotReward { public string Id; public double Weight; }
        public List<JackpotReward> JackpotRewards;
        public class PityCfg { public double Start, Step, MaxBonus; }
        public PityCfg Pity;
    }

    public static class Relic
    {
        public static readonly RelicCfg RELIC = Json.To<RelicCfg>(Items.GAMBLE["relic"]);
        static readonly string[] GRADES = { "common", "fine", "masterwork" };
        static readonly string[] CIVS = { "sand", "temple", "abyss" };
        static JsDict<double> Norm(JsDict<double> w)
        {
            var t = w.Values.Aggregate(0.0, (a, b) => a + b);
            var o = new JsDict<double>();
            foreach (var k in w.KeysInOrder()) o[k] = w[k] / t;
            return o;
        }
        public static JsDict<double> CivWeights(double depth) => RELIC.CivByDepth[(int)Math.Min(depth, RELIC.CivByDepth.Count) - 1];

        /// <summary>유물 속성 굴림 (드랍 때 시드로 결정)</summary>
        public static RelicProps RollRelicProps(Rng r, double depth)
        {
            var civ = r.Weighted(CivWeights(depth));
            var grade = r.Weighted(RELIC.GradeByCiv[civ]);
            var authentic = r.Chance(RELIC.AuthenticByGrade[grade]);
            var jackpot = authentic && r.Chance(RELIC.JackpotIfAuthentic[grade]);
            return new RelicProps { Civ = civ, Grade = grade, Authentic = authentic, Jackpot = jackpot };
        }
        public static RelicProps RelicPropsOf(ConsumableItem it) => RollRelicProps(new Rng(it.Relic.Seed), it.Relic.Depth);

        public static ConsumableItem CreateRelic(Rng r, double depth)
        {
            var it = Items.CreateConsumable("relic");
            var seed = r.Int(1, Math.Pow(2, 31) - 2);
            it.Relic = new RelicInfo { Seed = seed, Depth = depth, Stage = 0, Size = r.Chance(RELIC.BigChance) ? 2 : 1 };
            return it;
        }
        /// <summary>드랍 확률: 카테고리 확률 × (1 + depthBonus × (층−1))</summary>
        public static double RelicDropChance(string cat, double depth) => Math.Min(1, RELIC.DropChance.Get(cat, 0) * (1 + RELIC.DepthBonus * (depth - 1)));

        // ---------- 공개된 정보 · 기대 가치 ----------
        static double AuthValue(string civ, string grade, double jackpotP) => (1 - jackpotP) * RELIC.Value[civ][grade] + jackpotP * RELIC.JackpotValue;
        static double EvGivenGrade(string civ, string grade)
        {
            var pa = RELIC.AuthenticByGrade[grade];
            return pa * AuthValue(civ, grade, RELIC.JackpotIfAuthentic[grade]) + (1 - pa) * RELIC.FakeValue;
        }
        static double EvGivenCiv(string civ)
        {
            var gw = Norm(RELIC.GradeByCiv[civ]);
            return GRADES.Aggregate(0.0, (s, g) => s + gw[g] * EvGivenGrade(civ, g));
        }
        /// <summary>단계별로 드러난 정보 (화면 표시용)</summary>
        public static RelicRevealed Revealed(ConsumableItem it)
        {
            var st = it.Relic.Stage; var p = RelicPropsOf(it);
            return new RelicRevealed
            {
                Stage = st,
                Civ = st >= 1 ? p.Civ : null,
                GradeOdds = st >= 1 ? Norm(RELIC.GradeByCiv[p.Civ]) : null,
                Grade = st >= 2 ? p.Grade : null,
                AuthenticChance = st >= 2 ? RELIC.AuthenticByGrade[p.Grade] : (double?)null,
                Authentic = st >= 3 ? p.Authentic : (bool?)null,
                Jackpot = st >= 3 ? p.Jackpot : (bool?)null,
            };
        }
        /// <summary>지금까지 드러난 정보로 계산한 기대 가치</summary>
        public static double ExpectedValue(ConsumableItem it)
        {
            var r = Revealed(it); var p = RelicPropsOf(it);
            if (r.Stage >= 3) return p.Authentic ? (p.Jackpot ? RELIC.JackpotValue : RELIC.Value[p.Civ][p.Grade]) : RELIC.FakeValue;
            if (r.Stage == 2) return EvGivenGrade(p.Civ, p.Grade);
            if (r.Stage == 1) return EvGivenCiv(p.Civ);
            var cw = Norm(CivWeights(it.Relic.Depth));
            return CIVS.Aggregate(0.0, (s, c) => s + cw[c] * EvGivenCiv(c));
        }
        public static double BlackMarketPrice(ConsumableItem it) => Math.Max(1, JsMath.Round(ExpectedValue(it) * JsList.At(RELIC.BlackMarketPct, it.Relic.Stage, double.NaN)));
        public static double? NextStageCost(ConsumableItem it) => it.Relic.Stage >= 0 && it.Relic.Stage < RELIC.StageCost.Count ? RELIC.StageCost[it.Relic.Stage] : (double?)null;

        public static string RelicName(ConsumableItem it)
        {
            var r = Revealed(it);
            if (r.Stage >= 3) return r.Jackpot == true ? "전설 유물" : r.Authentic == true ? $"진품 {RELIC.CivNames[r.Civ]} 유물 ({RELIC.GradeNames[RelicPropsOf(it).Grade]})" : "가품 유물";
            if (r.Stage >= 2) return $"미확인 유물 — {RELIC.CivNames[r.Civ]} · {RELIC.GradeNames[r.Grade]}";
            if (r.Stage >= 1) return $"미확인 유물 — {RELIC.CivNames[r.Civ]}";
            return "미확인 유물";
        }

        // ---------- 감정 · 판매 · 기증 ----------
        /// <summary>다음 단계 감정 (골드). 최종 감정에서 천장</summary>
        public static RelicResult AppraiseRelic(Profile p, ConsumableItem it, Rng r)
        {
            var cost = NextStageCost(it);
            if (cost == null) return new RelicResult { Ok = false, Reason = "이미 최종 감정을 마쳤습니다" };
            if (p.Gold < cost) return new RelicResult { Ok = false, Reason = $"골드가 부족합니다 ({JsFmt.Num(cost.Value)})" };
            p.Gold -= cost.Value;
            it.Relic.Stage++;
            var rv = Revealed(it);
            if (rv.Stage == 1) return new RelicResult { Ok = true, Text = $"연대 측정: {RELIC.CivNames[rv.Civ]}" };
            if (rv.Stage == 2) return new RelicResult { Ok = true, Text = $"세부 감정: {RELIC.GradeNames[rv.Grade]} · 진품일 확률 {JsFmt.Num(JsMath.Round(rv.AuthenticChance.Value * 100))}%" };
            var props = RelicPropsOf(it);
            var jackpot = props.Jackpot;
            var misses = p.Pity.Get("relic", 0);
            if (props.Authentic && !jackpot && misses >= RELIC.Pity.Start) jackpot = r.Chance(Math.Min(RELIC.Pity.MaxBonus, (misses - RELIC.Pity.Start + 1) * RELIC.Pity.Step));
            if (jackpot) it.Relic.ForcedJackpot = !props.Jackpot;
            p.Pity["relic"] = jackpot ? 0 : misses + 1;
            if (!props.Authentic) return new RelicResult { Ok = true, Text = "최종 감정: 가품 — 헐값이다" };
            if (!jackpot) return new RelicResult { Ok = true, Text = $"최종 감정: 진품! {RELIC.CivNames[props.Civ]} {RELIC.GradeNames[props.Grade]}" };
            var w = new JsDict<double>();
            foreach (var x in RELIC.JackpotRewards) w[x.Id] = x.Weight;
            var pick = r.Weighted(w);
            var res = new RelicResult { Ok = true, Text = "최종 감정: 전설 유물!", Jackpot = true };
            string rewardName;
            if (pick == "greater_tablet")
            {
                var t = r.Pick(GameData.RUNES.Where(x => x.Tier == "greater").ToList()).Id;
                Save.AddRunes(p, new[] { t }); res.RewardRune = t;
                rewardName = $"{GameData.RUNES.First(x => x.Id == t).Name} 석판";
            }
            else
            {
                var u = Items.GenerateItem(r, new GenOptions { Rarity = "unique", Depth = 4 });
                p.Stash.Add(u); res.RewardItem = u; rewardName = u.Name;
            }
            p.Records.Jackpots.Insert(0, new JackpotRecord { Kind = "relic", Text = $"전설 유물 — {rewardName}", At = JsClock.Now() });
            p.Records.Jackpots = JsList.Slice(p.Records.Jackpots, 0, 10);
            return res;
        }
        /// <summary>최종 판정 (천장으로 잭팟이 된 경우 포함)</summary>
        public static bool FinalAuthentic(ConsumableItem it) => it.Relic.Stage >= 3 && RelicPropsOf(it).Authentic;
        public static bool FinalJackpot(ConsumableItem it) => FinalAuthentic(it) && (RelicPropsOf(it).Jackpot || it.Relic.ForcedJackpot == true);

        /// <summary>암시장에 팔기 (호출 측에서 창고에서 빼 둔다)</summary>
        public static double SellRelic(Profile p, ConsumableItem it)
        {
            var g = FinalJackpot(it) ? RELIC.JackpotValue : BlackMarketPrice(it);
            p.Gold += g;
            return g;
        }

        // ---------- 박물관 ----------
        public static HideoutCfg.MuseumCfg MUSEUM => GameData.HIDEOUT.Museum;
        public static int MuseumTier(Profile p)
        {
            int t = 0;
            for (int i = 1; i < MUSEUM.Tiers.Count; i++) if (p.Museum.Fame >= MUSEUM.Tiers[i]) t = i;
            return t;
        }
        public static double MuseumEffect(Profile p, string key)
        {
            var l = key == "questRewardMul" ? MUSEUM.QuestRewardMul : key == "vendorDepthBonus" ? MUSEUM.VendorDepthBonus : MUSEUM.DisplaySlots;
            return JsList.At(l, MuseumTier(p), double.NaN);
        }
        /// <summary>기증 가능: 진품 유물(최종 감정) 또는 장비. 불가면 이유</summary>
        public static string CanDonate(Item it)
        {
            if (it is ConsumableItem c) return c.Cid == "relic" && FinalAuthentic(c) ? null : "최종 감정에서 진품으로 확인된 유물만 기증할 수 있습니다";
            if (it is EquipItem e) return e.Supply == true ? "보급품은 기증할 수 없습니다" : e.Unid == true ? "먼저 감정해야 합니다" : null;
            return "석판은 기증할 수 없습니다";
        }
        public static double DonationFame(Item it)
        {
            var v = it is ConsumableItem c && c.Cid == "relic" ? (FinalJackpot(c) ? RELIC.JackpotValue : ExpectedValue(c)) : Items.ItemValue(it);
            return Math.Max(1, JsMath.Round((v * MUSEUM.FamePct) / 100));
        }
        /// <summary>기증 (돌려받을 수 없다). 호출 측에서 창고에서 빼 둔다</summary>
        public static DonateResult Donate(Profile p, Item it, string name)
        {
            var fame = DonationFame(it);
            var before = MuseumTier(p);
            p.Museum.Fame += fame;
            p.Museum.Donations.Insert(0, new Donation { Name = name, Fame = fame, At = JsClock.Now() });
            return new DonateResult { Fame = fame, TierUp = MuseumTier(p) > before };
        }
    }
}
