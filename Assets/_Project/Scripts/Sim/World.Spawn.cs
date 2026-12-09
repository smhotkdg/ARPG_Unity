// 생성(맵·몬스터 배치) — World 일부 (u0.12.0에서 동작 그대로 나눔)
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    public partial class World
    {
        // ---------------- 생성 ----------------
        /// <summary>플레이어 몸체 높이(px): 손 분리형 칩 발 y=44 × 배율</summary>
        public double PlayerHeight => 44 * (Settings.PixelCrisp ? 4.0 / 3 : 1.5);

        public Player SpawnPlayer(Vec at)
        {
            var p = new Player();
            Player = p;
            p.View.Height = PlayerHeight;
            PlayerDamaged += _ => { if (p.Swing == null) Fx.RigPlay("hit"); };
            p.X = at.X; p.Y = at.Y; p.Radius = 0.28;
            RefreshStats();
            p.Hp = Run.Hp < 0 ? p.MaxHp : Math.Min(Run.Hp, p.MaxHp);
            p.Mana = Run.Mana < 0 ? p.Stats.MaxMana : Math.Min(Run.Mana, p.Stats.MaxMana);
            return p;
        }
        void OnSkillCastRig(string id)
        {
            if (id == "__dash") return;
            var anim = GameData.GetSkill(id).Anim ?? "cast";
            Fx.RigPlay(anim, anim == "cast" ? (double?)null : 0.32);
        }

        public static double J(JObject o, string k) => (double)o[k];

        public Monster SpawnMonster(string id, Vec at, ElitePrefixDef elite = null, int? mapIndex = null)
        {
            var def = GameData.GetMonster(id);
            var mi = mapIndex ?? Run.MapIndex;
            var tierMul = GameData.GetDepth(Run.Depth).MonsterMul;
            var hpMul = (1 + J(GameData.SCALING, "perMapHpMul") * mi) * tierMul;
            var dmgMul = (1 + J(GameData.SCALING, "perMapDamageMul") * mi) * tierMul;
            if (elite != null) { hpMul *= J(GameData.ELITE, "hpMul"); dmgMul *= J(GameData.ELITE, "damageMul"); }
            var isBoss = def.Behavior == "boss";
            var m = new Monster(def, elite, hpMul, dmgMul);
            m.View.Height = isBoss ? 162 : 90 * (elite != null ? J(GameData.ELITE, "scale") : 1);
            m.X = at.X; m.Y = at.Y; m.SpawnTime = Time;
            if (elite != null)
            {
                m.Xp *= J(GameData.ELITE, "xpMul");
                m.Radius *= 1.15;
                var e = elite.Effects;
                if (e.SpeedMul is double sm && sm != 0) m.Speed *= sm;
                if (e.AttackCooldownMul is double am && am != 0) m.AttackCooldown *= am;
                if (e.DamageTakenMul is double dm && dm != 0) m.DamageTakenMul = dm;
                if (e.FireDamage != null) m.FireDamage = e.FireDamage;
            }
            m.Xp = JsMath.Round(m.Xp * (1 + 0.15 * mi) * tierMul * (GameData.GetDepth(Run.Depth).XpMul ?? 1));
            if (elite != null || isBoss) m.Stagger = Combat.NewStagger(m.MaxHp, isBoss ? "boss" : "elite");
            Monsters.Add(m);
            return m;
        }

        public ElitePrefixDef RandomElitePrefix() => rng.Pick(GameData.ELITE_PREFIXES);

        public Monster SpawnBreakable(BreakableSpawn sp)
        {
            var t = Breakables.GetBreakableType(sp.Type);
            var radius = (double)Breakables.BREAKABLES["radius"];
            var def = new MonsterDef { Id = "brk_" + t.Id, Name = t.Name, Hp = t.Hits, Damage = new double[] { 0, 0 }, Speed = 0, AttackRange = 0, AttackCooldown = 99, Behavior = "breakable", AggroRange = 0, Xp = 0, Drop = "normal", Radius = radius, Color = t.Color };
            var m = new Monster(def, null, 1, 0);
            m.MaxHp = m.Hp = t.Hits;
            m.X = sp.X; m.Y = sp.Y; m.Radius = radius;
            m.View.Height = 54;
            m.Breakable = new BreakableInfo { Type = t.Id, Tier = sp.Tier, Hazard = sp.Hazard };
            Monsters.Add(m);
            return m;
        }

        // ---------------- 스탯 ----------------
        public void MarkStatsDirty() { statsDirty = true; }
        public void RefreshStats()
        {
            var p = Player;
            var buffs = p.Buffs.SelectMany(b => b.Effects).Concat(Run.PassiveEffects()).Concat(p.BannerEffects).ToList();
            var oldMax = p.MaxHp;
            p.Stats = StatCalc.ComputeStats(new StatInput { Level = Run.Level, Equipment = Run.Equipment, Buffs = buffs });
            p.MaxHp = p.Stats.MaxHp;
            if (oldMax > 1 && p.MaxHp > oldMax) p.Hp += p.MaxHp - oldMax;
            p.Hp = Math.Min(p.Hp, p.MaxHp);
            p.Mana = Math.Min(p.Mana, p.Stats.MaxMana);
            statsDirty = false;
            Cascade.RefreshItems();
        }
    }
}
