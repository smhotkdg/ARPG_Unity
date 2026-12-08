// v0.15.0 전투 재미 — World 일부 (u0.12.0에서 동작 그대로 나눔)
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    public partial class World
    {
        // ================= v0.15.0 전투 재미 =================
        public string MaterialOf(Monster m) { var M = (JObject)Combat.COMBAT_CFG["materials"]; return (string)(M[m.Def.Id] ?? M["_default"]); }
        public StatusSet StatusOf(Monster m)
        {
            var t = Time;
            return new StatusSet
            {
                Frozen = t < m.FrozenUntil, Bleed = BleedRemaining(m) > 0,
                Burn = t < m.BurnUntil || m.Bleeds.Any(b => b.Color == BURN_COLOR && b.Until > t), Poison = t < m.PoisonUntil,
                Stun = t < m.StunUntil && t >= m.KnockdownUntil, Staggered = Combat.IsStaggered(m.Stagger, t), Knockdown = t < m.KnockdownUntil,
            };
        }
        public double BleedRemaining(Monster m)
        {
            double sum = 0;
            foreach (var b in m.Bleeds) if (b.Until > Time && b.Color != BURN_COLOR && b.Color != POISON_COLOR) sum += b.Dps * (b.Until - Time);
            return sum;
        }
        public void ApplyBurn(Monster m, double sec) { if (m.Dead || m.Breakable != null) return; m.BurnUntil = Math.Max(m.BurnUntil, Time + sec); CheckToxic(m); }
        public void ApplyPoison(Monster m, double sec) { if (m.Dead || m.Breakable != null) return; m.PoisonUntil = Math.Max(m.PoisonUntil, Time + sec); CheckToxic(m); }
        void CheckToxic(Monster m)
        {
            var r = Combat.ReactionsFor(StatusOf(m), new HitFlags()).FirstOrDefault(x => x.Id == "toxic_blast");
            if (r != null) TriggerReaction(m, r, null);
        }
        void GainMainMana(bool ranged)
        {
            var p = Player;
            if (p.GainSeq != p.SwingSeq) { p.GainSeq = p.SwingSeq; p.SwingGain = 0; p.SwingHits = 0; }
            var reload = Time < p.ReloadUntil ? Run.PassiveParams("roll_reload")["manaGenMul"] : 1;
            var g = Combat.ManaFromHit(p.SwingHits, p.SwingGain, ranged, p.Stats.ManaGenPct) * reload;
            p.SwingHits++; CombatStats.MainHits++;
            if (g <= 0) return;
            p.SwingGain += g;
            var before = p.Mana;
            p.Mana = Math.Min(p.Stats.MaxMana, p.Mana + g);
            CombatStats.ManaGained += p.Mana - before;
            if (p.Mana > before) ManaGain?.Invoke(p.Mana - before);
        }
        public void Knockdown(Monster m, double sec)
        {
            if (m.IsBoss || m.IsElite || m.Dead) return;
            var fresh = Time >= m.KnockdownUntil;
            m.KnockdownUntil = Math.Max(m.KnockdownUntil, Time + sec);
            m.StunUntil = Math.Max(m.StunUntil, m.KnockdownUntil); m.Windup = 0;
            if (fresh)
            {
                CombatStats.Knockdowns++;
                Fx.FallDown(m, sec * 1000);
                Fx.Sfx("knockdown");
                Fx.Dust(m.X, m.Y, 4, 0.8);
            }
        }
        void OnStaggered(Monster m)
        {
            var s = m.Stagger;
            CombatStats.Staggers++;
            m.StunUntil = Math.Max(m.StunUntil, s.Until); m.Windup = 0;
            Slowmo(CC("stagger", "slowmo", "duration"), CC("stagger", "slowmo", "scale"));
            Fx.Sfx("stagger_break");
            Fx.Callout(m.X, m.Y, m.View.Height + 10, "무력화!", "#ffe040");
            Fx.Ring(m.X, m.Y, 1.6, 0xffe040, 420, true);
            Fx.Shake(0.008, 160); Fx.ZoomPunch(0.035, 120);
            MonsterStaggered?.Invoke(m);
        }
        public void ParryStagger(Monster m, double pct)
        {
            if (m.Stagger == null || m.Dead) return;
            if (Combat.AddStagger(m.Stagger, m.Stagger.Max * pct / 100, Time, m.IsBoss ? "boss" : "elite")) OnStaggered(m);
        }
        public void StaggerFromStun(Monster m, double sec)
        {
            if (m.Stagger == null) return;
            if (Combat.AddStagger(m.Stagger, m.Stagger.Max * CC("stagger", "stunPerSec") / 100 * sec, Time, m.IsBoss ? "boss" : "elite")) OnStaggered(m);
        }
        public void TriggerReaction(Monster m, ReactionDef r, double? bleedLeftCtx)
        {
            if (m.Dead) return;
            if ((m.ReactCd.TryGetValue(r.Id, out var cd) ? cd : 0) > Time) return;
            m.ReactCd[r.Id] = Time + r.Cooldown;
            var boost = 1 + (r.BoostStat != null ? Player.Stats.Get(r.BoostStat) ?? 0 : 0) / 100;
            var col = Hex(r.Color);
            double x = m.X, y = m.Y;
            ReactionFx(m, r.Id);
            if (r.Id == "shatter")
            {
                m.FrozenUntil = 0;
                Fx.Ring(x, y, r.Radius.Value, col, 360, true);
                for (int i = 0; i < 8; i++) { var a = (i / 8.0) * Math.PI * 2; Fx.Sparks(x + Math.Cos(a) * 0.6, y + Math.Sin(a) * 0.6, 30, 0xd8f4ff, 4, 1.2); }
                DamageMonster(m, RollPlayerDamage(r.DamagePct.Value / 100) * boost, new DamageOpts { Color = r.Color, Kind = "reaction", From = Player.Pos, FromPlayer = true, Knockback = 0.4 });
                foreach (var o in MonstersInRadius(x, y, r.Radius.Value)) if (o != m && o.Breakable == null) DamageMonster(o, RollPlayerDamage(r.ShardPct.Value / 100) * boost, new DamageOpts { Color = r.Color, Kind = "reaction", From = new Vec(x, y), Knockback = 0.3 });
            }
            else if (r.Id == "arterial")
            {
                var left = bleedLeftCtx ?? BleedRemaining(m);
                m.Bleeds = m.Bleeds.Where(b => b.Color == BURN_COLOR || b.Color == POISON_COLOR).ToList();
                Fx.Sparks(x, y, 34, 0xff2020, 16, 1.4);
                DamageMonster(m, Math.Max(1, left * r.BurstMul.Value * boost), new DamageOpts { Color = r.Color, Kind = "reaction", From = Player.Pos, FromPlayer = true });
            }
            else if (r.Id == "toxic_blast")
            {
                m.BurnUntil = 0; m.PoisonUntil = 0;
                Fx.Ring(x, y, r.Radius.Value, col, 380, true); Fx.Ring(x, y, r.Radius.Value * 0.7, 0xff9040, 300);
                Fx.Shake(0.005, 110);
                AddField(new GroundField { Pts = new List<Vec> { new Vec(x, y) }, R = r.Radius.Value * 0.8, DpsMul = (r.FieldPct.Value / 100) * 2, Until = Time + r.FieldTime.Value, Tick = 0.5, Color = col });
                foreach (var o in MonstersInRadius(x, y, r.Radius.Value)) if (o.Breakable == null) DamageMonster(o, RollPlayerDamage(r.DamagePct.Value / 100) * boost, new DamageOpts { Color = r.Color, Kind = "reaction", From = new Vec(x, y), Knockback = 0.5 });
            }
            else if (r.Id == "trap_fall")
            {
                m.KnockdownUntil = Time + CC("reactions", "knockdownTime") * r.KnockdownMul.Value;
                m.StunUntil = Math.Max(m.StunUntil, m.KnockdownUntil);
            }
        }
        void ReactionFx(Monster m, string id)
        {
            var r = Combat.GetReaction(id);
            CombatStats.Reactions[id] = (CombatStats.Reactions.TryGetValue(id, out var n) ? n : 0) + 1;
            Fx.Callout(m.X, m.Y, m.View.Height + 16, r.Name + "!", r.Color);
            Fx.Sfx(r.Sfx);
            Reaction?.Invoke(id);
        }
        public void ShowDamage(Monster m, double dmg, bool crit = false, string color = null, string kind = null)
        {
            var mode = Settings.DamageNumbers ?? "merged";
            var k = kind == "dot" || kind == null ? "normal" : kind;
            if (!Combat.ShowDamageNumber(mode, crit, k)) return;
            var reaction = k == "reaction";
            var key = m.Id * 2 + (reaction ? 1 : 0);
            if (mode != "all")
            {
                var res = merger.Add(m.Id, dmg, Time, crit, k);
                if (res.Action == "update") { Fx.BumpNumber(key, res.Entry.Total, res.Entry.Crit); return; }
                Fx.DamageNumber(m.X, m.Y, m.View.Height, dmg, crit, color, false, reaction, key);
                return;
            }
            Fx.DamageNumber(m.X, m.Y, m.View.Height, dmg, crit, color, false, reaction, 0);
        }
        void Corpse(Monster m, bool over)
        {
            var debris = Hex((string)Combat.COMBAT_CFG["debris"][MaterialOf(m)] ?? "#a08060");
            if (!over) { Fx.Corpse(m, false, m.X, m.Y, 260, false, debris); return; }
            CombatStats.Overkills++;
            var c = Combat.COMBAT_CFG["overkill"];
            double flySpeed = (double)c["flySpeed"], flyTime = (double)c["flyTime"];
            double fx0 = m.PatternData.Get("lastFromX", m.X - 1), fy0 = m.PatternData.Get("lastFromY", m.Y);
            double dx = m.X - fx0, dy = m.Y - fy0; var d = JsMath.Hypot(dx, dy); if (d == 0) d = 1; dx /= d; dy /= d;
            var full = flySpeed * flyTime; double tx = m.X, ty = m.Y; var wall = false;
            for (double t = 0.2; t <= full; t += 0.2) { double nx = m.X + dx * t, ny = m.Y + dy * t; if (!Map.Walkable(nx, ny)) { wall = true; break; } tx = nx; ty = ny; }
            var frac = JsMath.Hypot(tx - m.X, ty - m.Y) / full;
            var ms = Math.Max(120, flyTime * 1000 * Math.Max(0.3, frac));
            Fx.Sparks(m.X, m.Y, m.View.Height * 0.5, debris, 12, 1.5);
            Fx.Corpse(m, true, tx, ty, ms, wall, debris);
            // 벽 충돌 연출(먼지·흔들림·소리)은 Runtime이 시체가 도착할 때 낸다 (web tween onComplete)
        }

        public void HealPlayer(double n) { var p = Player; p.Hp = Math.Min(p.MaxHp, p.Hp + n); }

        public void DamagePlayer(double amount, string type, Monster source, Vec from = null, Projectile proj = null)
        {
            var p = Player;
            if (p.Dead || Time < p.InvulnUntil) return;
            if (Time < p.BlockUntil) { Blocked?.Invoke(source); Fx.Sparks(p.X, p.Y, 40, 0xa0d0ff, 12, 1.2); return; }
            if (Guard != null)
            {
                var at = from ?? (source != null ? new Vec(source.X, source.Y) : null);
                var g = at != null ? Guard(amount, type, source, at, proj) : amount;
                if (g == null) return;
                amount = g.Value;
            }
            var s = p.Stats;
            var dmg = amount;
            if (source != null && source.WeakenUntil > Time) dmg *= 1 - source.WeakenPct / 100;
            if (Time < p.TauntDrUntil) dmg *= 1 - p.TauntDrPct / 100;
            if (Time < p.HasteUntil) dmg *= 1 - (Run.PassiveMod("kill_haste", "hasteDr")?.Get("dr", 0) ?? 0) / 100;
            if (type == "phys") dmg *= 1 - s.DamageReduction;
            dmg *= 1 - s.DamageReductionPct / 100;
            if (type == "fire") dmg *= 1 - s.FireRes / 100;
            if (type == "cold") dmg *= 1 - s.ColdRes / 100;
            dmg = Math.Max(1, JsMath.Round(dmg));
            p.Hp -= dmg;
            Fx.Flash(p, 70);
            Fx.Sfx("playerHurt");
            Fx.DamageNumber(p.X, p.Y, p.View.Height, dmg, false, null, true);
            if (dmg >= p.MaxHp * (double)FXCFG["playerHurtShakePct"] / 100) Fx.Shake(0.006, 90);
            if (source != null && !source.Dead && p.Buffs.Any(b => b.Id == "iron_will")) { var th = Game.Core.Skills.GetMod("iron_will", Run.Cards, "willThorns"); if (th != null) DamageMonster(source, amount * th["reflect"] / 100, new DamageOpts { Color = "#c0c8d0" }); }
            if (source != null && !source.Dead && s.ReflectPct > 0)
            {
                var refl = amount * (s.ReflectPct / 100);
                DamageMonster(source, refl, new DamageOpts { Color = "#c080ff" });
                if (HasRes("stinging_dawn")) HealPlayer(refl * ResParam("stinging_dawn", "healPct") / 100);
            }
            if (s.FreezeOnHitChance > 0 && rng.Chance(s.FreezeOnHitChance / 100))
            {
                Fx.Ring(p.X, p.Y, 2.5, 0x8fd8ff, 400, true);
                foreach (var m in MonstersInRadius(p.X, p.Y, 2.5)) Freeze(m, 1.5);
            }
            if (Run.PassiveOn("rage"))
            {
                var prm = Run.PassiveParams("rage");
                p.RageStacks = Math.Min(prm["maxStacks"], p.RageStacks + 1);
                p.RageUntil = Time + prm["duration"];
            }
            PlayerDamaged?.Invoke(dmg);
            if (p.Hp <= 0) { p.Hp = 0; p.Dead = true; PlayerDied?.Invoke(); }
        }

        public List<Monster> MonstersInRadius(double x, double y, double r) => Monsters.Where(m => !m.Dead && JsMath.Hypot(m.X - x, m.Y - y) <= r + m.Radius).ToList();

        /// <summary>화면 좌표(월드 픽셀) 아래의 몬스터 (web monsterAtScreen)</summary>
        public Monster MonsterAtScreen(double sx, double sy)
        {
            Monster best = null; var bestD = double.PositiveInfinity;
            foreach (var m in Monsters)
            {
                if (m.Dead) continue;
                Iso.TileToScreen(m.X, m.Y, out var px, out var py);
                var cy = py - m.View.Height * 0.5;
                double rx = Math.Max(16, m.Radius * 50), ry = Math.Max(22, m.View.Height * 0.55);
                double nx = (sx - px) / rx, ny = (sy - cy) / ry;
                var d = nx * nx + ny * ny;
                if (d <= 1 && d < bestD) { bestD = d; best = m; }
            }
            return best;
        }
    }
}
