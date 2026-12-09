// 주문 공명 — World 일부 (u0.12.0에서 동작 그대로 나눔)
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    public partial class World
    {
        // ---------------- 주문 공명 ----------------
        public bool HasRes(string id) => Player.Stats?.Resonances?.Contains(id) ?? false;
        public double ResParam(string id, string key) => Resonance.GetResonance(id).Params?.Get(key, 0) ?? 0;
        public double FreezeTime(double t) => HasRes("endless_night") ? t * ResParam("endless_night", "freezeMul") : t;
        public void Freeze(Monster m, double t)
        {
            if (m.IsBoss) return;
            m.FrozenUntil = Math.Max(m.FrozenUntil, Time + FreezeTime(t)); m.Windup = 0;
            MarkElement(m, "cold");
        }
        public void MarkElement(Monster m, string el)
        {
            if (!HasRes("sun_moon_clash") || m.Dead) return;
            var win = ResParam("sun_moon_clash", "window");
            if (el == "fire") m.FireMarkUntil = Time + win; else m.ColdMarkUntil = Time + win;
            if (m.FireMarkUntil > Time && m.ColdMarkUntil > Time && m.SteamCd <= Time)
            {
                m.FireMarkUntil = m.ColdMarkUntil = 0;
                m.SteamCd = Time + ResParam("sun_moon_clash", "cooldown");
                double x = m.X, y = m.Y; var r = ResParam("sun_moon_clash", "radius");
                Schedule(0.05, () =>
                {
                    Fx.Ring(x, y, r, 0xf0f0ff, 380, true);
                    Fx.Ring(x, y, r * 0.7, 0xff9a60, 300);
                    Fx.Callout(x, y, 50, "증기 폭발!", "#e8f0ff");
                    foreach (var o in MonstersInRadius(x, y, r)) DamageMonster(o, RollPlayerDamage(ResParam("sun_moon_clash", "damagePct") / 100), new DamageOpts { Color = "#e8f0ff", Knockback = 0.5, From = new Vec(x, y), Strong = true });
                });
            }
        }

        public void ApplyBleed(Monster m, double dps, double duration, string color = null) { m.Bleeds.Add(new Bleed { Dps = dps, Until = Time + duration, Color = color }); }

        public void FireExplosion(double x, double y)
        {
            Fx.Ring(x, y, 1.8, 0xff7a20, 320, true);
            Fx.Ring(x, y, 1.8, 0xffc060, 300);
            foreach (var o in MonstersInRadius(x, y, 1.8))
            {
                var dmg = RollPlayerDamage(0.6) + Player.Stats.FireDamage * 2;
                if (!DamageMonster(o, dmg, new DamageOpts { Color = "#ff9a40", Knockback = 0.2, From = new Vec(x, y) })) { MarkElement(o, "fire"); ApplyBurn(o, 3); }
            }
        }

        static double CC(params string[] path) { JToken t = Combat.COMBAT_CFG; foreach (var p in path) t = t[p]; return (double)t; }

        public bool DamageMonster(Monster m, double amount, DamageOpts o = null)
        {
            o = o ?? new DamageOpts();
            if (m.Dead) return false;
            if (m.Breakable != null)
            {
                if (Time - m.PatternData.Get("lastHit", -1) < 0.08) return false;
                m.PatternData["lastHit"] = Time;
                m.Hp -= 1;
                Fx.Flash(m); Fx.HitReact(m, o.From != null ? m.X - o.From.X : 0, true);
                Fx.Dust(m.X, m.Y, 3, 0.5);
                Fx.Sfx("break");
                if (m.Hp <= 0) { KillMonster(m); return true; }
                return false;
            }
            var vuln = m.VulnUntil > Time ? 1 + m.VulnPct / 100 : 1;
            if (m.Def.Cursed == true && m.LitUntil > Time) vuln *= 1 + (double)RightClick.RC["light"]["cursedVulnPct"] / 100;
            if (m.Def.FrontBlock is double fb && fb != 0 && o.From != null && o.Kind != "dot" && m.PatternData.Has("face") && m.Windup <= 0 && Time >= m.StunUntil)
            {
                var a = Math.Atan2(o.From.Y - m.Y, o.From.X - m.X);
                var diff = a - m.PatternData["face"]; while (diff > Math.PI) diff -= Math.PI * 2; while (diff < -Math.PI) diff += Math.PI * 2;
                if (Math.Abs(diff) <= (m.Def.FrontArc ?? 120) * Math.PI / 360)
                {
                    vuln *= 1 - fb;
                    if (Time - m.PatternData.Get("blockFx", -9) > 0.35)
                    {
                        m.PatternData["blockFx"] = Time;
                        Fx.Sparks(m.X, m.Y, m.View.Height * 0.55, 0x9fc8ff, 8, 1); Fx.FloatingText(m.X, m.Y, m.View.Height + 4, "막음", "#9fc8ff", 12);
                        Fx.Sfx("socket", 1, 1.4);
                        CombatStats.Blocked++;
                    }
                }
                else if (Time - m.PatternData.Get("backFx", -9) > 0.5) { m.PatternData["backFx"] = Time; Fx.FloatingText(m.X, m.Y, m.View.Height + 4, "빈틈!", "#ffe080", 12); }
            }
            if (m.ShockedUntil > Time) vuln *= 1 + CascadeData.Status("shocked", "damageTakenPct", 10) / 100;   // u0.16.0 감전
            var stg = Combat.IsStaggered(m.Stagger, Time) ? 1 + CC("stagger", "damageTakenPct") / 100 : 1;
            var dmg = Math.Max(1, JsMath.Round(amount * m.DamageTakenMul * vuln * stg));
            var hpBefore = m.Hp;
            m.Hp -= dmg;
            m.Aggro = true;
            if (m.AggroTime < 0) m.AggroTime = Time;
            Fx.Flash(m);
            var tier = o.Kind == "dot" ? "none" : Combat.HitTier(dmg, m.MaxHp, o.Strong, !m.IsElite && !m.IsBoss);
            Fx.HitReact(m, o.From != null ? m.X - o.From.X : 0, o.Strong || tier == "push" || tier == "knockdown");
            Fx.HitSpark(m.X, m.Y, m.View.Height, o.Crit ? 0xffe14au : 0xffffffu);
            ShowDamage(m, dmg, o.Crit, o.Color, o.Kind);
            var kbBase = o.Knockback ?? 0;
            if (tier == "push") kbBase = Math.Max(kbBase, CC("reactions", "pushKnockback"));
            if (kbBase != 0 && o.From != null && !m.IsBoss)
            {
                double dx = m.X - o.From.X, dy = m.Y - o.From.Y; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1;
                var kb = kbBase * (m.IsElite ? 0.5 : 1);
                m.KnockVx = (dx / d) * kb * 10; m.KnockVy = (dy / d) * kb * 10; m.KnockT = 0.14;
                if (m.Windup > 0 && kb > 0.5) m.Windup = 0;
            }
            m.PatternData["lastDmg"] = dmg; m.PatternData["lastHpBefore"] = hpBefore;
            m.PatternData["lastFromX"] = o.From?.X ?? m.X - 0.01; m.PatternData["lastFromY"] = o.From?.Y ?? m.Y;
            if (m.Hp <= 0) { KillMonster(m); return true; }
            if (tier == "knockdown") Knockdown(m, CC("reactions", "knockdownTime"));
            if (o.Trap && Time < m.KnockdownUntil)
            {
                var st = StatusOf(m); st.Knockdown = true;
                var r = Combat.ReactionsFor(st, new HitFlags { Trap = true }).FirstOrDefault(x => x.Id == "trap_fall");
                if (r != null) TriggerReaction(m, r, null);
            }
            if (m.Stagger != null && o.Stagger != null && o.FromPlayer)
                if (Combat.AddStagger(m.Stagger, dmg * o.Stagger.Value / 100, Time, m.IsBoss ? "boss" : "elite")) OnStaggered(m);
            if (m.Def.HitStagger is double hs && hs != 0)
            {
                m.StaggerUntil = Time + hs;
                if (m.Windup > 0) { m.Windup = 0; m.AttackCd = Math.Max(m.AttackCd, 0.2); }
            }
            return false;
        }

        public static uint Hex(string h) => Convert.ToUInt32(h.TrimStart('#'), 16);

        public void KillMonster(Monster m)
        {
            if (m.Dead) return;
            m.Dead = true; m.Hp = 0;
            if (m.Breakable != null)
            {
                Fx.DeathBurst(m.X, m.Y, 20, Hex(m.Def.Color), 10);
                Fx.Dust(m.X, m.Y, 8, 1.1);
                Fx.Sfx("break");
                m.View.Destroyed = true;
                Fx.Rubble(m);
                BreakableBroken?.Invoke(m);
                return;
            }
            var color = Hex(m.Def.Color);
            var over = !m.IsBoss && Combat.IsOverkill(m.PatternData.Get("lastDmg", 0), m.PatternData.Get("lastHpBefore", 1));
            Fx.Sfx(over ? "overkill" : "kill", m.IsElite || m.IsBoss ? 1.3 : 1);
            Corpse(m, over);
            Fx.DeathBurst(m.X, m.Y, m.View.Height, color, m.IsBoss ? 40 : m.IsElite ? 22 : over ? 18 : 12);
            m.View.Destroyed = true;
            Run.Kills++;
            var bonus = Massacre.Kill(Time);
            if (Massacre.Count >= CC("massacre", "minShow"))
            {
                var p0 = Player;
                Fx.Callout(p0.X, p0.Y, p0.View.Height + 12, $"학살 ×{JsFmt.Num(Massacre.Count)}", Massacre.Count >= 5 ? "#ff8040" : "#ffc060");
                Fx.Sfx("massacre", 1, 1 + Math.Min(0.6, Massacre.Count * 0.06));
            }
            if (bonus > 0) { var extra = m.Xp * bonus / 100; m.Xp += extra; massacreXp += extra; }
            var p = Player; var ps = p.Stats;
            if (ps.LifeOnKill > 0) HealPlayer(ps.LifeOnKill);
            if (p.Buffs.Any(b => b.Id == "blood_frenzy")) { var fh = Game.Core.Skills.GetMod("blood_frenzy", Run.Cards, "frenzyHeal"); if (fh != null) HealPlayer(p.MaxHp * fh["healPct"] / 100); }
            if (ps.ManaOnKill > 0) p.Mana = Math.Min(ps.MaxMana, p.Mana + ps.ManaOnKill);
            if (ps.HailstormOnKill > 0 && rng.Chance(ps.HailstormOnKill / 100)) { double x = m.X, y = m.Y; Schedule(0.05, () => FrostBurst(x, y, true)); }
            else if (ps.FrostShardOnKill > 0 && rng.Chance(ps.FrostShardOnKill / 100)) { double x = m.X, y = m.Y; Schedule(0.05, () => FrostBurst(x, y, false)); }
            if (m.Elite?.Effects.DeathExplosion is double de && de != 0)
            {
                double x = m.X, y = m.Y;
                Fx.TelegraphCircle(x, y, 1.6, 600, 0xff6020);
                Schedule(0.6, () =>
                {
                    Fx.Ring(x, y, 1.6, 0xff7a20, 300, true);
                    if (JsMath.Hypot(p.X - x, p.Y - y) < 1.6) DamagePlayer(m.Damage[1] * 1.2, "fire", null);
                });
            }
            MonsterKilled?.Invoke(m);
        }
    }
}
