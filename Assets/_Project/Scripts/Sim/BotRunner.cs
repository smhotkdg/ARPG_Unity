// 봇 한 판 실행기 (헤드리스·Unity 디버그 메뉴 공용). 결과는 web bot-combat.mjs 와 같은 키의 JSON.
using System;
using System.Collections.Generic;
using Game.Core;
using Newtonsoft.Json;

namespace Game.Sim
{
    public static class BotRunner
    {
        public class Result
        {
            public string weapon; public double depth, seed; public bool dead; public double minHp = 1, below50; public double? bossTime, clearTime;
            public double level = 1, kills, swings, casts; public List<double> mapTimes = new List<double>(); public double gameTime; public bool timeout; public int errors;
        }
        public const double STEP = 1.0 / 60;

        /// <summary>u0.16.0 밸런스 봇: 출발 전 장비 바꾸기(setup) + 맵마다 연쇄 통계(onStats)</summary>
        public static string Run(string weapon, double depth, double seed, double limit, Action<RunState> setup, Action<CascadeStats> onStats)
        {
            Setup = setup; OnStats = onStats;
            try { return Run(weapon, depth, seed, limit); } finally { Setup = null; OnStats = null; }
        }
        [KeepOnReload, ResetOnPlay] static Action<RunState> Setup;
        [KeepOnReload, ResetOnPlay] static Action<CascadeStats> OnStats;

        public static string Run(string weapon, double depth, double seed, double limit = 600)
        {
            var profile = Save.DefaultProfile();
            var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(seed * 7919 + depth);
            World.HitstopScale = 1;   // 화면 손맛 배율은 봇에 쓰지 않는다
            World.MathRandom = new Rng(12345);   // 연출용 무작위(web Math.random)도 판마다 같은 값에서 — 같은 프로세스에서 다시 돌려도 같은 결과
            if (CombatBot.BASES.TryGetValue(weapon, out var b) && b != null) Departure.EquipWeapon(run, b);
            run.Depth = depth;
            Setup?.Invoke(run);
            var res = new Result { weapon = weapon, depth = depth, seed = seed };
            var bot = new CombatBot();
            double acc = 0, swAcc = 0, caAcc = 0;
            var extracted = false;
            while (true)
            {
                var s = new GameSession(run, profile);
                bool next = false;
                s.NextMap += () => next = true;
                s.Finished += r => { if (r.Outcome == "extract") extracted = true; };
                s.OnEquipmentChanged();
                var t0 = s.World.Time;
                try
                {
                    while (!next && !extracted && !s.World.Player.Dead && acc + s.World.Time <= limit)
                    {
                        bot.Step(s);
                        s.Update(STEP);
                    }
                }
                catch (Exception e) { res.errors++; Console.Error.WriteLine(e); }
                var t = s.World.Time;
                OnStats?.Invoke(s.World.Cascade.Stats);
                res.swings = swAcc + s.Ctrl.SwingCount; res.casts = caAcc + s.Ctrl.CastCount;
                if (s.World.Player.Dead) { res.dead = true; acc += t; break; }
                if (extracted) { res.clearTime = Math.Round((acc + t) * 10) / 10; acc += t; break; }
                if (acc + t > limit || res.errors > 0) { res.timeout = acc + t > limit; acc += t; break; }
                res.mapTimes.Add(Math.Round(t * 10) / 10); acc += t; swAcc = res.swings; caAcc = res.casts;
            }
            res.gameTime = Math.Round(acc * 10) / 10;
            res.minHp = Math.Round(bot.MinHp * 100); res.below50 = bot.Below50;
            if (bot.BossTime != null) res.bossTime = Math.Round(bot.BossTime.Value * 10) / 10;
            res.level = run.Level; res.kills = run.Kills;
            return JsonConvert.SerializeObject(res);
        }
    }
}
