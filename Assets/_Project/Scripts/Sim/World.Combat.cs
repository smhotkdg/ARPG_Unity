// 전투(피해·처치) — World 일부 (u0.12.0에서 동작 그대로 나눔)
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    public partial class World
    {
        // ---------------- 전투 ----------------
        public double RollPlayerDamage(double mult) { var s = Player.Stats; return rng.Range(s.MinDamage, s.MaxDamage + 1) * mult; }
        public double MonsterHeight(Monster m) => m.View.Height;
        static double FamilyBonusOf(string fam, RunState run, Stats s) => Game.Core.Skills.FamilyBonus(fam, run.Cards, s.ToDict());

        public bool PlayerHit(Monster m, double mult, HitOptions opts = null)
        {
            opts = opts ?? new HitOptions();
            if (m.Dead) return false;
            if (m.Breakable != null) { DamageMonster(m, 1, new DamageOpts { From = Player.Pos, FromPlayer = true }); return false; }
            var s = Player.Stats;
            var dmg = opts.Fixed ?? RollPlayerDamage(mult);
            var elemental = opts.Elemental ?? true;
            if (elemental) dmg += s.FireDamage + s.ColdDamage;
            var bonus = opts.BonusPct ?? 0;
            if (opts.Skill) bonus += s.SkillDamagePct + (opts.Ranged ? s.RangedSkillDamagePct : s.MeleeSkillDamagePct);
            if (opts.Main && Player.EmpowerUntil > Time) { bonus += Player.EmpowerPct; Player.EmpowerUntil = 0; Fx.Callout(m.X, m.Y, m.View.Height, "기습!", "#ffd860"); }
            if (opts.Main) bonus += s.MainSkillDamagePct;
            var famSkill = opts.SkillId != null ? GameData.GetSkill(opts.SkillId) : null;
            if (famSkill?.Family != null) bonus += FamilyBonusOf(famSkill.Family, Run, s);
            var pl = Player;
            if (Run.PassiveOn("berserker"))
            {
                var at = Run.PassiveMod("berserker", "berserkThreshold")?.Get("at", 0) ?? 0;
                var missing = 1 - pl.Hp / pl.MaxHp;
                bonus += Run.PassiveParams("berserker")["maxBonus"] * Math.Min(1, missing / Math.Max(0.01, 1 - at / 100));
            }
            if (opts.Ranged && Run.PassiveOn("marksman"))
            {
                var mp = Run.PassiveParams("marksman"); var d = JsMath.Hypot(m.X - pl.X, m.Y - pl.Y);
                bonus += mp["maxBonus"] * Math.Max(0, Math.Min(1, (d - mp["near"]) / Math.Max(0.5, mp["far"] - mp["near"])));
            }
            var rd = Run.PassiveMod("rage", "rageDamage");
            if (rd != null) bonus += rd["perStack"] * pl.RageStacks;
            if (m.Def.Cursed == true) bonus += s.CursedDamagePct;
            if (m.LitUntil > Time) bonus += s.LightDamagePct;
            if (s.LowHpDamagePct != 0 && Player.Hp / Player.MaxHp <= 0.35) bonus += s.LowHpDamagePct;
            if (bonus != 0) dmg *= 1 + bonus / 100;
            var critChance = s.CritChance + (opts.CritBonus ?? 0);
            if (m.MarkedUntil > Time) critChance += m.PatternData.Get("markCrit", 0);
            if (opts.Ranged && JsMath.Hypot(m.X - pl.X, m.Y - pl.Y) >= 5) critChance += Run.PassiveMod("marksman", "farCrit")?.Get("crit", 0) ?? 0;
            var sureCrit = opts.SkillId != null && Combat.EXECUTE_SKILLS.Contains(opts.SkillId) && (Time < m.StunUntil || Combat.IsStaggered(m.Stagger, Time));
            var parryCrit = !opts.FromProc && pl.SureCritUntil > Time;
            if (parryCrit) { pl.SureCritUntil = 0; Fx.Callout(m.X, m.Y, m.View.Height + 4, "반격!", "#ffe080"); }
            var crit = sureCrit || parryCrit || rng.Chance(Math.Min(95, critChance) / 100);
            if (crit) dmg *= 1 + (s.CritDamage + (sureCrit ? s.ExecCritDamagePct : 0) + (opts.CritDamageBonus ?? 0)) / 100;
            var skillDef = opts.SkillId != null ? GameData.GetSkill(opts.SkillId) : null;
            var staggerVal = (skillDef?.Stagger ?? (double)Combat.COMBAT_CFG["stagger"]["defaultSkill"]) * (opts.StaggerMul ?? 1);
            var strong = opts.Strong || crit || staggerVal >= 150;
            var ws = SfxRules.WeaponSounds(Weapons.WeaponTypeOf(Run.Equipment.Weapon), Run.Equipment.Weapon?.BaseId);
            Fx.PlayHit(opts.Main ? ws.hit : opts.Ranged ? "hit_bullet" : strong ? "hit_heavy" : "hit", MaterialOf(m), crit, strong && !crit);
            if (sureCrit) ReactionFx(m, "sure_crit");
            var hpBefore = m.Hp;
            var conv = Specials != null ? ItemSkills.ConvertFor(Specials, opts.SkillId, opts.Ranged ? "ranged" : "melee") : (0.0, 0.0);
            double cf = conv.Item1, cc = conv.Item2;
            if (Run.PassiveOn("alchemist") && cf + cc > 0)
            {
                var ap = Run.PassiveParams("alchemist");
                if (cf > 0) cf = Math.Min(100, cf + ap["convertBonus"]); if (cc > 0) cc = Math.Min(100, cc + ap["convertBonus"]);
                dmg *= 1 + (ap["convertDamage"] / 100) * Math.Min(1, (cf + cc) / 100);
            }
            var convColor = cf >= cc && cf > 0 ? "#ff9a50" : cc > 0 ? "#9fd8ff" : null;
            var hadFrozen = Time < m.FrozenUntil;
            var bleedLeft = BleedRemaining(m);
            var killed = DamageMonster(m, dmg, new DamageOpts { Crit = crit, Color = opts.Color ?? convColor, Knockback = opts.Knockback ?? 0.35, From = Player.Pos, FromPlayer = true, Strong = strong, Stagger = staggerVal * (1 + s.StaggerPct / 100) });
            if (opts.Main && !opts.FromProc) GainMainMana(opts.Ranged);
            if (!killed)
            {
                var flags = new HitFlags { Strong = strong, Crit = crit };
                var st = StatusOf(m); st.Frozen = hadFrozen; st.Bleed = bleedLeft > 0;
                foreach (var r in Combat.ReactionsFor(st, flags)) if (r.Id == "shatter" || r.Id == "arterial") TriggerReaction(m, r, bleedLeft);
            }
            if (!killed && (s.FireDamage > 0 || cf > 0) && elemental) ApplyBurn(m, 2.5);
            if (Run.PassiveOn("lifesteal"))
            {
                var dealt = Math.Max(0, hpBefore - Math.Max(0, m.Hp));
                var mul = crit && Run.PassiveMod("lifesteal", "lifestealCrit") != null ? 2 : 1;
                HealPlayer(dealt * Run.PassiveParams("lifesteal")["lifestealPct"] / 100 * mul);
            }
            var cb = crit ? Run.PassiveMod("sharp_blades", "critBleed") : null;
            if (cb != null && !killed) ApplyBleed(m, RollPlayerDamage(cb["bleed"] / 100), cb["duration"]);
            var hsMul = opts.Main ? WeaponTimingHitstopMul(AttackAnim) : 1;
            Hitstop((opts.Hitstop ?? (crit ? 95 : 65)) * hsMul);
            Fx.Sparks(m.X, m.Y, m.View.Height * 0.55, crit ? 0xffe14au : 0xfff0d0u, crit ? 14 : 7, crit ? 1.3 : 1);
            if (crit) Fx.Shake(0.007, 110);
            if (crit) { Fx.ZoomPunch(0.025, 70); Fx.ScreenFlash(0xffffff, 0.08, 90); }
            if (!killed && elemental) { if (s.FireDamage > 0 || cf > 0) MarkElement(m, "fire"); if (s.ColdDamage > 0 || cc > 0) MarkElement(m, "cold"); }
            if (!killed && cc > 0) m.SlowUntil = Math.Max(m.SlowUntil, Time + 1.2);
            if (cf > 0 && !opts.FromProc && s.FireExplodeChance <= 0 && rng.Chance(cf / 100 * 0.08)) FireExplosion(m.X, m.Y);
            if (!opts.FromProc) PlayerHitMonster?.Invoke(m, killed);
            if (opts.Main && !opts.FromProc && Cascade.Items.Count > 0) { Cascade.OnItemTrigger("main", m); if (crit) Cascade.OnItemTrigger("crit", m); Interact.OnMainHit(m); }   // u0.16.0 유물 무기 · u0.17.0 무기 고정 특성 · u0.18.0 새 유물
            if (opts.Procs != false && !killed)
            {
                if (s.BleedChance > 0 && rng.Chance(s.BleedChance / 100)) ApplyBleed(m, dmg * 0.25, 3);
                if (s.SlowOnHit != 0) m.SlowUntil = Time + 2;
                if (s.ColdDamage > 0 && elemental) m.SlowUntil = Math.Max(m.SlowUntil, Time + 1);
            }
            if (opts.Procs != false && !opts.Ranged && s.FireExplodeChance > 0 && rng.Chance(s.FireExplodeChance / 100)) FireExplosion(m.X, m.Y);
            if (opts.Procs != false && opts.Main && s.LightLanceChance > 0 && rng.Chance(s.LightLanceChance / 100)) LightLance(m);
            return killed;
        }

        public static JObject FXCFG = Db.Raw("fx");
        public static double WeaponTimingHitstopMul(string anim) => (double?)FXCFG["weaponTiming"]?[anim]?["hitstopMul"] ?? 1;

        public void LightLance(Monster target)
        {
            var p = Player;
            double dx = target.X - p.X, dy = target.Y - p.Y; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
            double ux = dx / d, uy = dy / d; const double len = 6;
            Fx.Beam(p.X, p.Y, p.X + ux * len, p.Y + uy * len, 0xfff0a0);
            foreach (var m in Monsters.ToList())
            {
                if (m.Dead) continue;
                double rx = m.X - p.X, ry = m.Y - p.Y; var along = rx * ux + ry * uy;
                if (along < 0 || along > len) continue;
                if (Math.Abs(rx * uy - ry * ux) > 0.55 + m.Radius) continue;
                DamageMonster(m, RollPlayerDamage(0.8), new DamageOpts { Color = "#fff0a0", Knockback = 0.25, From = p.Pos, FromPlayer = true });
                if (HasRes("first_light")) HealPlayer(p.MaxHp * ResParam("first_light", "healPctPerHit") / 100);
            }
        }

        public void FrostBurst(double x, double y, bool big)
        {
            var r = big ? 2.6 : 1.6;
            Fx.Ring(x, y, r, 0x8fd8ff, big ? 520 : 320, true);
            if (big) for (int i = 0; i < 7; i++)
                {
                    double a = rng.Range(0, Math.PI * 2), rr = rng.Range(0.3, r);
                    Schedule(i * 0.06, () => Fx.Sparks(x + Math.Cos(a) * rr, y + Math.Sin(a) * rr, 40, 0xbfe8ff, 6, 1));
                }
            foreach (var o in MonstersInRadius(x, y, r))
            {
                var dmg = RollPlayerDamage(big ? 0.9 : 0.5) + Player.Stats.ColdDamage * 2;
                DamageMonster(o, dmg, new DamageOpts { Color = "#9fd8ff", Knockback = 0.15, From = new Vec(x, y) });
                if (!o.Dead) Freeze(o, big ? 1.2 : 0.6);
            }
        }
    }
}
