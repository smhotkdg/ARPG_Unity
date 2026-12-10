// web src/game/Dig.ts — 발굴 흔적 배치·드러내기, 바늘 게이지 3회, 소음, 보상·무너짐. 게이지·흙더미 그림은 Runtime/HazardView.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    public class DigSystem
    {
        static Rng rng => GlobalRng.Instance;
        static double D(string k) => (double)Dig.DIG[k];
        public static double Reach => (double)RightClick.RC["digReach"];

        public class Site
        {
            public int Id; public double X, Y; public bool Hidden, Revealed, Done;
            public int Round, Successes; public List<bool> Results = new List<bool>();
            public double RevealedAt = -9, DoneAt = -9;
        }
        public class DigRun { public Site Site; public string Phase; public double T; public NeedleZone Zone; public bool? FlashOk; public double FlashAt; public bool Queued; }
        public class DigOpts { public bool Assist, Pickaxe; public double LuckPct, MagicFind, GoldFind, Depth = 1; }
        public class DigLog { public int Started, Rounds, Hits, Interrupted, Revealed, Noise; public List<(double successes, string outcome)> Finished = new List<(double, string)>(); }

        [ResetOnPlay(1)] static int siteId = 1;
        public readonly List<Site> Sites = new List<Site>();
        DigRun run;
        public readonly DigLog Log = new DigLog();
        public Action<Vec, List<Drop>> OnReward;
        public Action OnFirstSeen;
        public Action<double, string> OnFinished;
        public Func<DigOpts> Opts = () => new DigOpts();
        readonly World w;

        public DigSystem(World w, int count)
        {
            this.w = w;
            foreach (var s in Dig.PlaceDigSites(w.Map, rng, count)) Add(s.X, s.Y, s.Hidden);
            w.PlayerDamaged += _ => Interrupt("피격 — 발굴 중단");
        }

        public Site Add(double x, double y, bool hidden)
        {
            var s = new Site { Id = siteId++, X = x, Y = y, Hidden = hidden, Revealed = !hidden };
            Sites.Add(s);
            return s;
        }

        void Reveal(Site s, string how)
        {
            if (s.Revealed || s.Done) return;
            s.Revealed = true; s.RevealedAt = w.Time; Log.Revealed++;
            w.Fx.Sparks(s.X, s.Y, 10, 0xffe8a0, 10, 1.1);
            w.Fx.FloatingText(s.X, s.Y, 26, how == "light" ? "숨은 흔적!" : "흔적 발견", "#ffd890", 13);
            w.Fx.Sfx("lantern_reveal");
        }
        public void RevealInCone(Vec from, Vec dir, double range, double halfRad)
        {
            foreach (var s in Sites)
            {
                if (s.Revealed || s.Done) continue;
                double dx = s.X - from.X, dy = s.Y - from.Y; var d = JsMath.Hypot(dx, dy);
                if (d > range) continue;
                if (d > 0.4 && Math.Acos(Math.Max(-1, Math.Min(1, (dx * dir.X + dy * dir.Y) / d))) > halfRad) continue;
                Reveal(s, "light");
            }
        }
        public Site SiteAt(Vec cursor, Actor player, double? reach = null)
        {
            var rr = reach ?? Reach;
            Site best = null; double bd = 0.9;
            foreach (var s in Sites)
            {
                if (!s.Revealed || s.Done) continue;
                var d = JsMath.Hypot(s.X - cursor.X, s.Y - cursor.Y);
                if (d <= bd && JsMath.Hypot(player.X - s.X, player.Y - s.Y) <= rr) { bd = d; best = s; }
            }
            return best;
        }
        public Site SiteUnder(Vec cursor) => Sites.FirstOrDefault(s => s.Revealed && !s.Done && JsMath.Hypot(s.X - cursor.X, s.Y - cursor.Y) <= 0.9);
        public DigRun Active => run;
        public bool Digging => run != null;

        public void Press(Site s)
        {
            if (s.Done) return;
            if (run != null && run.Site != s) Interrupt("");
            if (run == null)
            {
                run = new DigRun { Site = s, Phase = "ready", Zone = new NeedleZone() };
                Log.Started++;
                if (s.Round == 0) w.Fx.FloatingText(s.X, s.Y, 30, "발굴 시작 — 바늘이 빛나는 칸에 올 때 떼라", "#ffe0a0", 12);
            }
            var r = run;
            if (r.Phase == "pause") { r.Queued = true; return; }
            if (r.Phase != "ready") return;
            var o = Opts();
            r.Zone = Dig.NeedleZoneFor(rng, r.Site.Round, o.Assist, o.Pickaxe, o.LuckPct);
            r.Phase = "spin"; r.T = 0;
            Noise(s);
            w.Fx.Sfx("dig");
            w.Fx.Dust(s.X, s.Y, 3, 0.7);
        }
        public void Release()
        {
            var r = run; if (r != null) r.Queued = false;
            if (r == null || r.Phase != "spin") return;
            Judge(Dig.NeedleHit(Dig.NeedleAngle(r.T), r.Zone));
        }
        void Judge(bool ok)
        {
            var r = run; var s = r.Site;
            s.Round++; s.Results.Add(ok); if (ok) s.Successes++;
            Log.Rounds++; if (ok) Log.Hits++;
            r.Phase = "pause"; r.T = 0; r.FlashOk = ok; r.FlashAt = w.Time;
            w.Fx.Sfx(ok ? "dig_good" : "dig_bad");
            w.Fx.FloatingText(s.X, s.Y, 40, ok ? "좋아!" : "빗나감", ok ? "#a8ff90" : "#ff9a7a", 14);
            if (ok) w.Fx.Sparks(s.X, s.Y, 12, 0xffe8a0, 8, 1);
        }
        void Noise(Site s)
        {
            var ms = Dig.DigNoiseTargets(w.Monsters, new Vec(s.X, s.Y), m => (m.X, m.Y, m.Dead, m.Breakable != null));
            foreach (var m in ms) if (!m.Aggro) { m.Aggro = true; if (m.AggroTime < 0) m.AggroTime = w.Time; }
            Log.Noise += ms.Count;
            w.Fx.Ring(s.X, s.Y, Math.Min(D("noiseRadius"), 3), 0xc89a5a, 500);
        }
        public void Interrupt(string msg)
        {
            var r = run; if (r == null) return;
            run = null;
            Log.Interrupted++;
            if (!string.IsNullOrEmpty(msg)) w.Fx.FloatingText(r.Site.X, r.Site.Y, 34, msg, "#ff9a7a", 13);
        }

        public void Update(double dt)
        {
            var p = w.Player;
            foreach (var s in Sites)
            {
                if (s.Done) continue;
                var d = JsMath.Hypot(p.X - s.X, p.Y - s.Y);
                if (!s.Revealed && d <= D("revealRadius")) Reveal(s, "near");
                if (s.Revealed && d <= 6 && OnFirstSeen != null) { var f = OnFirstSeen; OnFirstSeen = null; f(); }
                if (s.Revealed && rng.Chance(dt * 0.25)) w.Fx.Dust(s.X, s.Y, 1, 0.3);
            }
            var r = run;
            if (r == null) return;
            var site = r.Site;
            if (p.Dead || JsMath.Hypot(p.X - site.X, p.Y - site.Y) > Reach + 0.4 || p.Motion != null) { Interrupt(p.Motion != null ? "구르기 — 발굴 중단" : "흔적에서 벗어남 — 발굴 중단"); return; }
            r.T += dt;
            if (r.Phase == "spin" && Dig.NeedleAngle(r.T) == null) Judge(false);
            else if (r.Phase == "pause")
            {
                var o = Opts();
                if (r.T >= (o.Pickaxe ? D("pickaxePause") : D("roundPause")))
                {
                    if (site.Round >= D("rounds")) Finish(site);
                    else { r.Phase = "ready"; r.T = 0; if (r.Queued) { r.Queued = false; Press(site); } }
                }
            }
        }

        void Finish(Site s)
        {
            run = null;
            s.Done = true; s.DoneAt = w.Time;
            var o = Opts(); var p = w.Player;
            var outcome = Dig.RollDigOutcome(rng, s.Successes, o.Depth);
            Log.Finished.Add((s.Successes, outcome));
            w.Fx.Dust(s.X, s.Y, 8, 1.1);
            var text = Dig.DIG_OUTCOME_TEXT.Get(outcome, outcome);
            if (s.Successes <= 0)
            {
                w.Fx.Callout(s.X, s.Y, 40, text, "#ff9a7a");
                w.Fx.Shake(0.008, 200);
                w.Fx.Sfx("wall_thud");
                if (outcome == "scarabs")
                {
                    var sc = (Newtonsoft.Json.Linq.JArray)Dig.DIG["scarabCount"];
                    var n = rng.Int((double)sc[0], (double)sc[1]);
                    for (int i = 0; i < n; i++)
                    {
                        var a = i / n * Math.PI * 2; var at = new Vec(s.X + Math.Cos(a) * 0.7, s.Y + Math.Sin(a) * 0.7);
                        if (!w.Map.WalkableR(at.X, at.Y, 0.2)) { at.X = s.X; at.Y = s.Y; }
                        var m = w.SpawnMonster((string)Dig.DIG["scarabMonster"], at); m.Aggro = true; m.AggroTime = w.Time;
                    }
                }
                else w.DamagePlayer(p.MaxHp * D("collapseDamagePct") / 100, "phys", null);
            }
            else
            {
                w.Fx.Callout(s.X, s.Y, 40, $"{text} ({s.Successes}/{JsFmt.Num(D("rounds"))})", outcome == "jackpot" ? "#ffb040" : "#ffe0a0");
                if (outcome == "jackpot") { w.Fx.ScreenFlash(0xffe0a0, 0.2, 220); w.Fx.Shake(0.006, 200); w.Fx.Sfx("jackpot"); } else w.Fx.Sfx("dropRare");
                w.Fx.Ring(s.X, s.Y, 1.2, 0xffd25a, 500, true);
                var drops = Dig.DigDrops(rng, s.Successes, outcome, o.Depth, o.MagicFind, o.GoldFind);
                OnReward?.Invoke(new Vec(s.X, s.Y), drops);
            }
            OnFinished?.Invoke(s.Successes, outcome);
        }

        public List<Site> MinimapSites() => Sites.Where(s => s.Revealed && !s.Done).ToList();
    }
}
