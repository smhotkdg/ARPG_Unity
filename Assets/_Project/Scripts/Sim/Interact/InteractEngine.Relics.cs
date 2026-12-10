// u0.18.0 새 유물 14종(uniques.json mechanics.special)·지속 효과 4종·재앙 추적.
// 유물 동작 추가: uniques.json에 mechanics.special을 쓰고 → 여기 훅(주력 적중·처치·구르기·구급 상자·매 프레임) 하나.
using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Sim
{
    public partial class InteractEngine
    {
        // ---------------------------------------------------------------- 장비 조회
        public bool HasItem(string id) => w.Cascade.HasItem(id);
        public bool HasSpecial(string special)
        {
            foreach (var it in w.Cascade.Items) if (it.Special == special) return true;
            return false;
        }
        public double SpecialP(string special, string key, double d)
        {
            foreach (var it in w.Cascade.Items) if (it.Special == special) return (double?)it.Raw?[key] ?? d;
            return 0;
        }
        bool AnySpecial()
        {
            foreach (var it in w.Cascade.Items) if (it.Special != null && it.Raw != null) return true;
            return false;
        }
        /// <summary>프리즘 장갑: 투사체·광선 갈래 +n</summary>
        public int ForkBonus() => (int)SpecialP("extra_fork", "n", 0);

        // ---------------------------------------------------------------- 재앙
        readonly Dictionary<string, double> plagueUntil = new Dictionary<string, double>();
        double lastPlague = -99; string lastPlagueId;
        public static bool IsPlague(string skillId)
        {
            if (skillId == null) return false;
            try { return GameData.GetSkill(skillId).Params.Get("plague", 0) > 0; } catch (ArgumentException) { return false; }
        }
        /// <summary>지금 살아 있는 재앙 스킬 종류 수</summary>
        public int PlagueKinds()
        {
            int n = 0;
            foreach (var kv in plagueUntil) if (kv.Value > w.Time) n++;
            return n;
        }
        /// <summary>재앙 스킬을 쓸 때: 이어 쓰기 보너스(재앙의 예언자) 배율을 돌려주고, 셋이 동시에 있으면 열 가지 재앙</summary>
        public double PlagueCast(string id, double activeFor)
        {
            var mul = 1.0;
            var prophet = w.Run.PassiveOn("plague_prophet");
            if (prophet)
            {
                var pp = w.Run.PassiveParams("plague_prophet");
                if (lastPlagueId != null && lastPlagueId != id && w.Time - lastPlague <= pp.Get("window", 6)) mul += pp.Get("bonusPct", 25) / 100;
            }
            lastPlague = w.Time; lastPlagueId = id;
            plagueUntil[id] = Math.Max(plagueUntil.TryGetValue(id, out var u) ? u : 0, w.Time + activeFor);
            if (prophet && PlagueKinds() >= 3 && w.Time >= tenUntil) TenPlagues();
            return mul;
        }
        double tenUntil;
        void TenPlagues()
        {
            var pp = w.Run.PassiveParams("plague_prophet");
            var dur = pp.Get("tenDuration", 6);
            tenUntil = w.Time + dur;
            var p = w.Player;
            p.Buffs.RemoveAll(b => b.Id == "ten_plagues");
            p.Buffs.Add(new Buff { Id = "ten_plagues", Until = w.Time + dur, Effects = new List<Effect> { new Effect("damagePct", pp.Get("tenPct", 30)) } });
            w.MarkStatsDirty();
            w.Fx.ScreenFlash(0x1a0c08, 0.55, dur * 1000);
            w.Fx.Shake(0.008, 300);
            Note("ten_plagues", p.X, p.Y);
        }
        /// <summary>재앙의 두루마리: 재앙 스킬 쿨타임 배율</summary>
        public double CooldownMul(string id) => IsPlague(id) && HasSpecial("plague_scroll") ? 1 - SpecialP("plague_scroll", "cdr", 20) / 100 : 1;

        // ---------------------------------------------------------------- 훅
        double whirlCd, prismCd, lanternT;
        /// <summary>주력 적중 (World.PlayerHit)</summary>
        public void OnMainHit(Monster m)
        {
            if (!AnySpecial() || m == null) return;
            var p = w.Player;
            if (HasSpecial("whirl_on_hit") && w.Time >= whirlCd)
            {
                whirlCd = w.Time + SpecialP("whirl_on_hit", "cd", 0.6);
                double dx = m.X - p.X, dy = m.Y - p.Y; var d = Math.Max(1e-6, JsMath.Hypot(dx, dy));
                var t = SpawnTornado("tornado", m.X, m.Y, new Vec(dx / d, dy / d), SpecialP("whirl_on_hit", "pct", 20), SpecialP("whirl_on_hit", "radius", 0.8), 1.2, SpecialP("whirl_on_hit", "duration", 2), 0.3, 1);
                t.Source = "shu_whirl_harpoon"; t.Scale *= 0.7;
                // 찌른 적의 원소를 흡수
                var st = w.Cascade.StatusSet(m);
                string el = st.Contains("burn") ? "fire" : st.Contains("shocked") ? "lightning" : st.Contains("chill") ? "cold" : st.Contains("poison") ? "poison" : st.Contains("bleed") ? "bleed" : null;
                if (el != null) Touch(t.X, t.Y, 0.1, 0, el);
            }
            if (HasSpecial("storm_slam") && rng.Chance(SpecialP("storm_slam", "chance", 30) / 100))
            {
                var n = (int)SpecialP("storm_slam", "strikes", 2);
                for (int i = 0; i < n; i++) { double x = m.X, y = m.Y; var k = i; w.Schedule(0.1 + i * 0.18, () => Strike(x + (k == 0 ? 0 : rng.Range(-0.8, 0.8)), y + (k == 0 ? 0 : rng.Range(-0.8, 0.8)), 0.9, SpecialP("storm_slam", "pct", 60), "thunderbolt", 0)); }
                var c = SpawnCloud("thundercloud", 40, SpecialP("storm_slam", "cloud", 4), 0.9, 4); c.Source = "set_storm_pick";
            }
            if (HasSpecial("prism_shot") && w.Time >= prismCd)
            {
                prismCd = w.Time + SpecialP("prism_shot", "cd", 0.3);
                var nearPrism = NearAny(p.X, p.Y, 4, "prism");
                var rays = (int)(nearPrism ? SpecialP("prism_shot", "prismRays", 5) : SpecialP("prism_shot", "rays", 3)) + ForkBonus();
                Rays(p.X, p.Y, Math.Atan2(m.Y - p.Y, m.X - p.X), 30, rays, SpecialP("prism_shot", "length", 4), SpecialP("prism_shot", "pct", 30), "sun_beam", "light", 0xfff0a0, 0, false);
            }
            if (HasSpecial("hail_shot") && !m.Dead)
            {
                var chilled = m.ChillUntil > w.Time || m.FrozenUntil > w.Time;
                w.Cascade.ApplyElement(m, "cold");
                if (chilled) w.Cascade.Start(m, "hail_shotgun", "cold", new List<ChainMod> { new ChainMod { Mod = "bounce", N = SpecialP("hail_shot", "bounce", 1) } }, SpecialP("hail_shot", "pct", 30), 0);
            }
            if (HasSpecial("blood_wave") && rng.Chance(SpecialP("blood_wave", "chance", 35) / 100))
            {
                double dx = m.X - p.X, dy = m.Y - p.Y; var d = Math.Max(1e-6, JsMath.Hypot(dx, dy));
                var wv = SpawnWave("blood_river", p.X, p.Y, new Vec(dx / d, dy / d), SpecialP("blood_wave", "pct", 50), 0.9, SpecialP("blood_wave", "length", 3), 6);
                wv.Source = "blood_river_trident";
            }
        }
        /// <summary>처치 (World.MonsterKilled)</summary>
        public void OnKill(Monster m)
        {
            if (!HasSpecial("locust_on_kill") || m == null) return;
            var size = (int)SpecialP("locust_on_kill", "count", 3);
            int total = 0; foreach (var o in Objects) if (!o.Dead && o.Kind == "swarm") total += o.Size;
            if (total + size > SpecialP("locust_on_kill", "max", 12)) return;
            var s = SpawnSwarm("locust_swarm", m.X, m.Y, SpecialP("locust_on_kill", "pct", 15), 5, 4.5, 0.8, size);
            s.Source = "locust_khopesh";
        }
        /// <summary>구르기 (World.SkillCast "__dash")</summary>
        public void OnDash()
        {
            if (!HasSpecial("dash_strikes")) return;
            var n = (int)SpecialP("dash_strikes", "count", 3); var pct = SpecialP("dash_strikes", "pct", 40);
            for (int i = 0; i < n; i++)
                w.Schedule(0.05 + i * 0.07, () =>
                {
                    var t = NearestMonster(w.Player.X, w.Player.Y, 1.8);
                    Strike(t?.X ?? w.Player.X, t?.Y ?? w.Player.Y, 0.8, pct, "thunderbolt", 0, false);
                });
        }
        /// <summary>구급 상자 (GameSession.UsePotion)</summary>
        public void OnPotion()
        {
            if (!HasSpecial("potion_oil")) return;
            var o = SpawnPuddle("puddle_oil", "oil_flask", w.Player.X, w.Player.Y, SpecialP("potion_oil", "radius", 1.8), SpecialP("potion_oil", "time", 6));
            o.Source = "oil_belt";
        }
        /// <summary>매 프레임: 공허 랜턴 (랜턴 빛 안의 적을 천천히 당긴다)</summary>
        void RelicTick(double dt)
        {
            if (w.Time < lanternT || !HasSpecial("void_lantern")) return;
            lanternT = w.Time + 0.25;
            var p = w.Player; var r = Math.Max(2.5, p.Stats?.LanternSlow ?? 0);
            var pull = SpecialP("void_lantern", "pull", 0.3);
            foreach (var m in w.MonstersInRadius(p.X, p.Y, r)) if (JsMath.Hypot(m.X - p.X, m.Y - p.Y) > 1.2) PullTo(m, p.X, p.Y, pull);
        }
    }
}
