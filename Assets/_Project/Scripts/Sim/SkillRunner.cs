// game/SkillRunner.ts — 스킬 실행: 주력 스킬(모양 엔진) + 액티브 + 변형 카드(mod) 공통 처리.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using Prm = Game.Core.JsDict<double>;

namespace Game.Sim
{
    public partial class SkillRunner
    {
        const double DEG = Math.PI / 180;
        static Rng rng => GlobalRng.Instance;
        static JObject COMBAT = Combat.COMBAT_CFG;
        readonly World w; readonly PlayerController ctrl;
        Player p => w.Player;
        RunState run => w.Run;

        /// <summary>q[k] (없으면 NaN = undefined)</summary>
        static double R(Prm q, string k) => q.Get(k, double.NaN);
        /// <summary>q[k] ?? d</summary>
        static double O(Prm q, string k, double d) => q != null && q.TryGetValue(k, out var v) ? v : d;
        /// <summary>JS 참거짓 (0·NaN·undefined = 거짓)</summary>
        static bool T(Prm q, string k) { if (q == null || !q.TryGetValue(k, out var v)) return false; return v != 0 && !double.IsNaN(v); }
        static uint Col(string css) => World.Hex(css ?? "#ffffff");

        public SkillRunner(World w, PlayerController ctrl)
        {
            this.w = w; this.ctrl = ctrl;
            w.Interact.Runner = this;
            w.Blocked += OnBlocked;
            w.ArrowBlocked += OnArrowBlocked;
        }

        public Prm Params(string id) => Skills.SkillParams(id, run.Cards, p.EquipCards);
        public Prm Mod(string id, string m) { var c = new JsDict<double>(run.Cards); foreach (var kv in p.EquipCards) c[kv.Key] = kv.Value; return Skills.GetMod(id, c, m); }
        public string MainId() => Weapons.MainSkillOf(run.Equipment);

        // ================= 비용 · 충전 =================
        public double MaxCharges(string id) => O(Mod(id, "charges"), "charges", 1);
        public double Charges(string id)
        {
            var max = MaxCharges(id);
            if (!p.Charges.ContainsKey(id)) p.Charges[id] = max;
            while (p.Charges[id] < max && w.Time >= p.SkillCd.Get(id, 0))
            {
                p.Charges[id]++;
                if (p.Charges[id] < max) p.SkillCd[id] = w.Time + Cooldown(id);
            }
            return p.Charges[id];
        }
        public double Cooldown(string id) => (GameData.GetSkill(id).Cooldown ?? 0) * (1 - p.Stats.CooldownReduction / 100) * w.Interact.CooldownMul(id);
        public string CanCast(string id)
        {
            if (Charges(id) <= 0) return "cd";
            if ((GameData.GetSkill(id).Mana ?? 0) > p.Mana) return "mana";
            return "ok";
        }
        public void Pay(string id)
        {
            var def = GameData.GetSkill(id);
            var cost = def.Mana ?? 0;
            p.Mana -= cost;
            var full = Charges(id) >= MaxCharges(id);
            p.Charges[id]--;
            if ((def.Cooldown ?? 0) != 0 && (full || w.Time >= p.SkillCd.Get(id, 0))) p.SkillCd[id] = w.Time + Cooldown(id);
            if (run.PassiveOn("mana_flow"))
            {
                p.Mana = Math.Min(p.Stats.MaxMana, p.Mana + cost * run.PassiveParams("mana_flow")["refundPct"] / 100);
                var fc = run.PassiveMod("mana_flow", "flowCdr");
                if (fc != null) foreach (var k in p.SkillCd.Keys.ToList()) if (k != id) p.SkillCd[k] -= fc["seconds"];
            }
        }

        // ================= 공통 타격 + 변형 카드 =================
        public bool Hit(Monster m, string id, double pct, HitOptions o = null)
        {
            o = o ?? new HitOptions();
            if (m.Dead) return false;
            var def = GameData.GetSkill(id);
            var main = def.Kind == "main";
            var bonus = o.BonusPct ?? 0; var critBonus = o.CritBonus ?? 0; var knockback = o.Knockback;
            var lh = Mod(id, "lowHpBonus");
            if (lh != null && m.Hp / m.MaxHp * 100 <= lh["threshold"]) bonus += lh["bonus"];
            critBonus += O(Mod(id, "critBonus"), "crit", 0);
            var pb = Mod(id, "pointBlank");
            if (pb != null && Iso.Dist(p.Pos, m.Pos) <= pb["range"]) { bonus += pb["bonus"]; knockback = Math.Max(knockback ?? 0, pb["knockback"]); }
            var hadBleed = m.Bleeds.Count > 0;
            var opts = new HitOptions
            {
                Knockback = knockback, Hitstop = o.Hitstop, Fixed = o.Fixed, CritBonus = critBonus, CritDamageBonus = o.CritDamageBonus, StaggerMul = o.StaggerMul,
                BonusPct = bonus, Elemental = o.Elemental, Procs = o.Procs, Color = o.Color, SkillId = id, Strong = o.Strong, Skill = !main, Main = main,
                Ranged = o.Ranged || def.Tag == "ranged", FromProc = o.FromProc,
            };
            var killed = w.PlayerHit(m, pct / 100, opts);
            ApplyMods(id, m, killed, hadBleed);
            return killed;
        }
        void ApplyMods(string id, Monster m, bool killed, bool hadBleed)
        {
            foreach (var e in Skills.SkillMods(id, run.Cards))
            {
                var mod = e.Mod; var q = e.Params;
                if (mod == "explodeOnKill")
                {
                    if (killed && (!T(q, "needBleed") || hadBleed)) { double x = m.X, y = m.Y; w.Schedule(0.05, () => Explosion(x, y, R(q, "radius"), id, R(q, "damage"), 0xff4040)); }
                    continue;
                }
                if (killed || m.Dead) continue;
                if (mod == "pull" && !m.IsBoss)
                {
                    double dx = p.X - m.X, dy = p.Y - m.Y; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
                    var k = Math.Max(0, d - 1.0) * O(q, "pull", 0.6) * 9;
                    m.KnockVx = (dx / d) * k; m.KnockVy = (dy / d) * k; m.KnockT = 0.14;
                }
                else if (mod == "bleed") w.ApplyBleed(m, w.RollPlayerDamage(O(q, "bleed", 30) / 100), O(q, "duration", 3));
                else if (mod == "burn") { m.Bleeds.Add(new Bleed { Dps = w.RollPlayerDamage(O(q, "burn", 30) / 100), Until = w.Time + O(q, "duration", 3), Color = "#ff9040" }); w.ApplyBurn(m, O(q, "duration", 3)); }
                else if (mod == "poison") { m.Bleeds.Add(new Bleed { Dps = w.RollPlayerDamage(O(q, "poison", 25) / 100), Until = w.Time + O(q, "duration", 4), Color = "#b8e060" }); w.ApplyPoison(m, O(q, "duration", 4)); }
                else if (mod == "stun") { Stun(m, O(q, "stun", 0.5)); if (T(q, "knockup")) Knockup(m); }
                else if (mod == "slow") m.SlowUntil = Math.Max(m.SlowUntil, w.Time + O(q, "duration", 2));
                else if (mod == "vuln") Vuln(m, O(q, "vuln", 15), O(q, "duration", 3));
            }
        }
        public void Stun(Monster m, double t)
        {
            w.StaggerFromStun(m, t);
            var dur = m.IsBoss ? t * 0.25 : t;
            if (m.StunUntil < w.Time + dur)
            {
                if (m.StunUntil < w.Time) w.Fx.FloatingText(m.X, m.Y, m.View.Height + 6, "기절", "#ffe070", 12);
                m.StunUntil = w.Time + dur;
            }
            if (!m.IsBoss) m.Windup = 0;
        }
        public void Vuln(Monster m, double pct, double t)
        {
            m.VulnPct = m.VulnUntil > w.Time ? Math.Max(m.VulnPct, pct) : pct;
            m.VulnUntil = Math.Max(m.VulnUntil, w.Time + t);
        }
        public void Knockup(Monster m) { w.Fx.ViewAnim(m, "knockup", 320); }
        public void Explosion(double x, double y, double r, string id, double pct, uint color = 0xff8a30)
        {
            w.Fx.Ring(x, y, r, color, 340, true);
            w.Fx.Ring(x, y, r * 1.2, 0xfff0c0, 300);
            w.Fx.Sparks(x, y, 20, color, 14, 1.3);
            w.Fx.Shake(0.005, 120);
            foreach (var m in w.MonstersInRadius(x, y, r)) Hit(m, id, pct, new HitOptions { Knockback = 0.6, Hitstop = 40, Color = "#ffb060" });
            w.Interact.Touch(x, y, r, 0, "explosion", "fire");   // u0.18.0 폭발물·기름에 닿음
        }

        // ================= 도형 판정 =================
        public bool InCone(Monster m, double cx, double cy, Vec dir, double r, double halfAng)
        {
            double dx = m.X - cx, dy = m.Y - cy; var d = JsMath.Hypot(dx, dy);
            if (d > r + m.Radius) return false;
            if (d < 0.35) return true;
            return Math.Acos(Math.Max(-1, Math.Min(1, (dx * dir.X + dy * dir.Y) / d))) <= halfAng;
        }
        public bool InLine(Monster m, double x0, double y0, Vec dir, double len, double width)
        {
            double rx = m.X - x0, ry = m.Y - y0; var along = rx * dir.X + ry * dir.Y;
            if (along < -0.3 || along > len + m.Radius) return false;
            return Math.Abs(rx * dir.Y - ry * dir.X) <= width + m.Radius;
        }
        public static Vec Rotate(Vec d, double deg) { var a = deg * DEG; return new Vec(d.X * Math.Cos(a) - d.Y * Math.Sin(a), d.X * Math.Sin(a) + d.Y * Math.Cos(a)); }
        public static double ScreenAng(Vec d) { var s = Iso.TileToScreen(d.X, d.Y); return Math.Atan2(s.Y, s.X); }
    }
}
