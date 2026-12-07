// rightClick.ts — v0.18.0 우클릭 행동: 행동 고르기 · 패링 시간창 · 차지 단계 · 정조준 안정화 · 정면 방어 판정. 수치는 data/rightClick.json
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class RcContext { public bool DigInReach; public string WeaponType; public bool TwoHanded; public string Offhand; }
    public class ChargeStrikeInfo { public double DamagePct, Radius, StaggerMul; public bool Knockdown; }
    public class AimBonusInfo { public double RangeMul, CritBonus, SpreadMul, CritDamagePct; public bool Settled; }
    public class RcLink { public string Action, Stat; public double Value; }
    public class PullPlanInfo { public string Who; public double Dist; }

    public static class RightClick
    {
        public static readonly JObject RC = Db.Raw("rightClick");
        static double R(string a, string b) => (double)RC[a][b];
        static List<double> L(string a, string b) => ((JArray)RC[a][b]).Select(x => (double)x).ToList();

        public static readonly JsDict<string> RC_NAMES = new JsDict<string> { ["dig"] = "발굴", ["block"] = "막기", ["light"] = "비추기", ["charge"] = "차지 강타", ["pull"] = "끌어당기기", ["aim"] = "정조준", ["kick"] = "밀쳐내기" };
        public static readonly JsDict<string> RC_GLYPH = new JsDict<string> { ["dig"] = "⛏", ["block"] = "⛨", ["light"] = "☀", ["charge"] = "⚒", ["pull"] = "⚓", ["aim"] = "⌖", ["kick"] = "➹" };
        /// <summary>hold: 누르고 있는 동안 / press: 누르는 순간 / release: 떼면 발동</summary>
        public static readonly JsDict<string> RC_STYLE = new JsDict<string> { ["dig"] = "hold", ["block"] = "hold", ["light"] = "hold", ["charge"] = "release", ["pull"] = "press", ["aim"] = "hold", ["kick"] = "press" };

        /// <summary>보조구 종류: lantern | shield | null</summary>
        public static string OffhandKind(EquipItem it)
        {
            if (it == null) return null;
            var b = GameData.GetBase(it.BaseId);
            if (b.Slot != "shield") return null;
            return b.Stats.Any(s => s.Stat == "lanternSlow") || (b.Icon != null && b.Icon.StartsWith("lantern", StringComparison.Ordinal)) ? "lantern" : "shield";
        }
        /// <summary>우선순위: 발굴 → 보조구 행동 → 무기 특수 → 밀쳐내기</summary>
        public static string ResolveRightClick(RcContext c)
        {
            if (c.DigInReach) return "dig";
            if (!c.TwoHanded && c.Offhand != null) return c.Offhand == "shield" ? "block" : "light";
            if (c.WeaponType == "firearm") return "aim";
            if (c.WeaponType == "harpoon") return "pull";
            if (c.TwoHanded && (c.WeaponType == "cleaver" || c.WeaponType == "pickaxe")) return "charge";
            return "kick";
        }
        public static string RcActionFor(Equipment eq, string weaponType, bool twoHanded, bool digInReach = false) =>
            ResolveRightClick(new RcContext { DigInReach = digInReach, WeaponType = weaponType, TwoHanded = twoHanded, Offhand = twoHanded ? null : OffhandKind(eq.Get("shield")) });

        // ---------- 막기 · 패링 ----------
        public static bool IsParry(double pressedAt, double hitAt, double? window = null)
        {
            var w = window ?? R("block", "parryWindow");
            var d = hitAt - pressedAt;
            return d >= 0 && d <= w + 1e-9;
        }
        public static bool InFrontArc(double faceRad, double fromRad, double? arcDeg = null)
        {
            var arc = arcDeg ?? R("block", "arcDeg");
            var d = fromRad - faceRad;
            while (d > Math.PI) d -= Math.PI * 2;
            while (d < -Math.PI) d += Math.PI * 2;
            return Math.Abs(d) <= (arc / 2) * Math.PI / 180 + 1e-9;
        }
        public static double BlockedDamage(double amount, double bonusPct = 0)
        {
            var pct = Math.Min(90, R("block", "reducePct") + bonusPct);
            return amount * (1 - pct / 100);
        }

        // ---------- 차지 ----------
        public static int ChargeStage(double heldSec, double speedPct = 0, IList<double> stages = null)
        {
            stages ??= L("charge", "stages");
            var t = heldSec * (1 + speedPct / 100);
            int s = 0;
            foreach (var b in stages) if (t + 1e-9 >= b) s++;
            return s;
        }
        public static ChargeStrikeInfo ChargeStrike(int stage)
        {
            var dp = L("charge", "damagePct");
            var i = Math.Max(0, Math.Min(dp.Count - 1, stage));
            return new ChargeStrikeInfo { DamagePct = dp[i], Radius = L("charge", "radius")[i], StaggerMul = L("charge", "staggerMul")[i], Knockdown = i >= L("charge", "stages").Count };
        }

        // ---------- 정조준 ----------
        public static double AimSwayAmp(double sinceAim)
        {
            if (sinceAim >= R("aim", "settleSec")) return 0;
            return R("aim", "swayDeg") * (1 - Math.Max(0, sinceAim) / R("aim", "settleSec"));
        }
        public static double AimSway(double sinceAim) => AimSwayAmp(sinceAim) * Math.Sin(sinceAim * R("aim", "swayHz") * Math.PI * 2);
        public static AimBonusInfo AimBonus(double sinceAim, double critDamagePct = 0)
        {
            var sway = R("aim", "swayDeg");
            var k = AimSwayAmp(sinceAim) / (sway != 0 && !double.IsNaN(sway) ? sway : 1);
            var sm = R("aim", "spreadMul");
            return new AimBonusInfo { RangeMul = 1 + R("aim", "rangePct") / 100, CritBonus = R("aim", "critBonus"), SpreadMul = sm + (1 - sm) * k, CritDamagePct = critDamagePct, Settled = k == 0 };
        }

        // ---------- 장비 옵션 (우클릭 연결) ----------
        public static readonly JsDict<string> RC_STAT_ACTION = new JsDict<string>
        {
            ["parryHealPct"] = "block", ["blockDrPct"] = "block", ["lightDamagePct"] = "light", ["oilEfficiencyPct"] = "light",
            ["chargeStaggerPct"] = "charge", ["chargeSpeedPct"] = "charge", ["pullStunSec"] = "pull", ["pullCdPct"] = "pull",
            ["aimCritDamagePct"] = "aim", ["kickPushPct"] = "kick", ["digLuckPct"] = "dig",
        };
        /// <summary>아이템이 강화하는 우클릭 행동 (옵션 줄 기준)</summary>
        public static List<RcLink> RcLinks(Item it0)
        {
            if (!(it0 is EquipItem it) || it.Unid == true) return new List<RcLink>();
            var o = new List<RcLink>();
            foreach (var a in it.Affixes ?? new List<AffixRoll>()) { var act = RC_STAT_ACTION.Get(a.Stat); if (act != null) o.Add(new RcLink { Action = act, Stat = a.Stat, Value = a.Value }); }
            return o;
        }

        // ---------- 밀쳐내기 · 끌어당기기 ----------
        /// <summary>kind: normal | elite | boss</summary>
        public static PullPlanInfo PullPlan(double d, string kind)
        {
            var full = Math.Max(0, d - R("pull", "stopDist"));
            if (kind == "boss") return new PullPlanInfo { Who = "player", Dist = full };
            if (kind == "elite") return new PullPlanInfo { Who = "target", Dist = full * R("pull", "eliteFrac") };
            if (kind == "normal") return new PullPlanInfo { Who = "target", Dist = full };
            // u0.9.0 (U4b 수정 5): TS는 모르는 kind(오타·null·새 종류)를 일반으로 보고 끝까지 끌어왔다.
            // Unity는 아무도 움직이지 않는다 (피해만 들어간다) — 새 몬스터 등급이 생기면 여기에 명시해야 한다.
            return new PullPlanInfo { Who = "target", Dist = 0 };
        }
    }
}
