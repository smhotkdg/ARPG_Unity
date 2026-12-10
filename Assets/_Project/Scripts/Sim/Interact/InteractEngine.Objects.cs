// u0.18.0 스킬 오브젝트 동작 (종류별 Tick) · 만들기(Spawn…) · 피해 도우미.
// 새 오브젝트: Spawn 함수 하나 + Tick의 case 하나 + (그림) Runtime SkillObjectView의 종류 칸.
using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Sim
{
    public partial class InteractEngine
    {
        // ---------------------------------------------------------------- 피해
        /// <summary>오브젝트 피해 (FromProc: 기력·장비 발동 없음, 히트스톱 없음). 원소는 상태만 묻힌다</summary>
        public bool HitObj(SkillObject o, Monster m, double pct, double kb = 0.15)
        {
            var killed = HitPlain(o.SkillId, m, pct * o.DmgMul, o.Element, kb, ExtraBonus(o));
            if (killed) OnObjectKill(o, m);
            return killed;
        }
        public bool HitPlain(string skillId, Monster m, double pct, string element, double kb = 0.15, double bonus = 0)
        {
            if (m.Dead || Runner == null) return false;
            var sid = skillId ?? "tornado";
            var killed = Runner.Hit(m, sid, pct, new HitOptions { Knockback = kb, Hitstop = 0, FromProc = true, BonusPct = bonus, Color = element != null ? CascadeEngine.ElementCss(element) : null });
            if (!killed && !m.Dead && element != null && element != "physical" && element != "light" && element != "earth") w.Cascade.ApplyElement(m, element);
            return killed;
        }
        double ExtraBonus(SkillObject o)
        {
            double b = 0;
            if (o.Kind == "tornado") b += SpecialP("storm_ring", "tornadoPct", 0);
            if (IsPlague(o.SkillId) && PlagueKinds() >= 2) b += SpecialP("plague_scroll", "twoPct", 0);
            return b;
        }
        void OnObjectKill(SkillObject o, Monster m)
        {
            // 메뚜기 떼: 처치하면 떼가 늘어난다 (스킬 grow 무리까지, 떼 상한 4)
            if (o.Kind == "swarm" && o.Data.Get("grow", 0) > 0)
            {
                var gen = o.Data.Get("growLeft", 0);
                if (gen > 0) { o.Data["growLeft"] = gen - 1; var s = SpawnSwarm(o.SkillId, m.X, m.Y, o.Pct, Math.Max(2, o.Until - w.Time), o.Data.Get("speed", 4), o.R, 1); s.Data["grow"] = 0; s.DmgMul = o.DmgMul; s.Variants.AddRange(o.Variants); if (o.Has("fire")) { s.Tags.Add("fire"); s.Element = o.Element; } }
            }
        }

        // ---------------------------------------------------------------- 만들기
        SkillObject Make(string kind, string skillId, double x, double y, double r, double life, params string[] tags)
        {
            var o = new SkillObject { Kind = kind, SkillId = skillId, X = x, Y = y, R = r, Until = w.Time + life };
            foreach (var t in tags) o.Tags.Add(t);
            return o;
        }
        public SkillObject SpawnTornado(string skillId, double x, double y, Vec dir, double pct, double r, double speed, double life, double pull, int absorb, bool follow = false)
        {
            var eye = w.Run.PassiveOn("eye_of_storm");
            if (eye) r *= 1 + w.Run.PassiveParams("eye_of_storm").Get("sizePct", 30) / 100;
            if (eye) absorb = Math.Max(absorb, (int)w.Run.PassiveParams("eye_of_storm").Get("absorb", 2));
            absorb += (int)SpecialP("storm_eye", "absorb", 0); life += SpecialP("storm_eye", "time", 0);
            var o = Make("tornado", skillId, x, y, r, life, "tornado");
            o.Vx = dir.X * speed; o.Vy = dir.Y * speed; o.Pct = pct; o.Pull = pull; o.Follow = follow; o.Color = 0xd8f0e0;
            o.Data["absorb"] = absorb; o.Scale = eye ? 1.3 : 1;
            if (follow) { o.Data["reflect"] = 1; o.Angle = 0; }
            return Add(o);
        }
        public SkillObject SpawnCloud(string skillId, double pct, double life, double interval, double range, SkillObject host = null)
        {
            var o = Make("cloud", skillId, w.Player.X, w.Player.Y, 1.2, life, "cloud", "lightning");
            o.Pct = pct; o.TickEvery = interval; o.Data["range"] = range; o.Host = host; o.Element = "lightning"; o.Color = 0xffe14a;
            return Add(o);
        }
        public void SpawnOrbs(string skillId, int count, double pct, double orbitR, double life, double spin)
        {
            for (int i = 0; i < count; i++)
            {
                var o = Make("orb", skillId, w.Player.X, w.Player.Y, 0.4, life, "orb", "lightning");
                o.Pct = pct; o.OrbitR = orbitR; o.Spin = spin; o.Angle = i * Math.PI * 2 / count; o.Element = "lightning"; o.Color = 0xffe14a;
                Add(o);
            }
        }
        public SkillObject SpawnPuddle(string kind, string skillId, double x, double y, double r, double life, double pct = 0)
        {
            var tags = kind == "puddle_oil" ? new[] { "puddle_oil" } : kind == "puddle_water" ? new[] { "puddle_water" } : new[] { "puddle_poison", "poison" };
            var o = Make(kind, skillId, x, y, r, life, tags);
            o.Pct = pct; o.Color = kind == "puddle_oil" ? 0x5a4a2au : kind == "puddle_water" ? 0x6ab0e8u : 0x8fdc1eu;
            if (kind == "puddle_poison") o.Element = "poison";
            return Add(o);
        }
        public SkillObject SpawnSwarm(string skillId, double x, double y, double pct, double life, double speed, double r, int size)
        {
            var o = Make("swarm", skillId, x, y, r, life, "swarm", "poison");
            o.Pct = pct; o.Size = size; o.TickEvery = 0.4; o.Data["speed"] = speed; o.Element = "poison"; o.Color = 0xa8e040;
            return Add(o);
        }
        public SkillObject SpawnWave(string skillId, double x, double y, Vec dir, double pct, double halfWidth, double len, double speed)
        {
            var o = Make("wave", skillId, x, y, 0.6, len / Math.Max(0.5, speed) + 0.2, "wave", "bleed");
            o.Dir = dir; o.Pct = pct; o.Width = halfWidth; o.Len = len; o.Data["speed"] = speed; o.Data["x0"] = x; o.Data["y0"] = y; o.Element = "bleed"; o.Color = 0xd8202a;
            return Add(o);
        }
        public SkillObject SpawnBeam(string skillId, Vec dir, double pct, double len, double life, double sweepDeg, double width, double tick)
        {
            var o = Make("beam", skillId, w.Player.X, w.Player.Y, 0, life, "beam", "light");
            o.Dir = dir; o.A0 = Math.Atan2(dir.Y, dir.X); o.Sweep = sweepDeg * Math.PI / 180; o.Len = len; o.Width = width; o.Pct = pct; o.TickEvery = tick; o.Element = "light"; o.Color = 0xfff0a0; o.Follow = true;
            return Add(o);
        }
        public SkillObject SpawnPrism(string skillId, double x, double y, double life, double r, double pct, double pulseR)
        {
            var o = Make("prism", skillId, x, y, r, life, "prism");
            o.Pct = pct; o.TickEvery = 1; o.Data["pulseR"] = pulseR; o.Color = 0xfff8d0;
            return Add(o);
        }
        public SkillObject SpawnVoid(string skillId, Vec from, Vec to, double speed, double absorbTime, double pullR, double r, double pct, double perAbsorb, double maxAbsorb)
        {
            var o = Make("void", skillId, from.X, from.Y, r * 0.45, 99, "void", "curse");
            double dx = to.X - from.X, dy = to.Y - from.Y; var d = Math.Max(1e-6, JsMath.Hypot(dx, dy));
            o.Vx = dx / d * speed; o.Vy = dy / d * speed; o.Data["travel"] = d / speed; o.Data["absorbTime"] = absorbTime; o.Data["pullR"] = pullR;
            o.Data["boomR"] = r; o.Data["perAbsorb"] = perAbsorb; o.Data["maxAbsorb"] = maxAbsorb * (1 + SpecialP("void_lantern", "absorbPct", 0) / 100);
            o.Pct = pct; o.Element = "curse"; o.Color = 0x9a3cff; o.Fuse = w.Time + d / speed + absorbTime; o.Until = o.Fuse + 0.2;
            return Add(o);
        }
        public SkillObject SpawnExplosive(string skillId, double x, double y, double fuse, double r, double pct)
        {
            var o = Make("explosive", skillId, x, y, 0.45, fuse + 0.3, "explosive");
            o.Fuse = w.Time + fuse; o.Pct = pct; o.Data["boomR"] = r; o.Color = 0xff9a2a;
            o.R = 0.45; o.Data["r"] = r;
            return Add(o);
        }
        public SkillObject SpawnGust(double x, double y, double life) { var o = Make("gust", "gust_shot", x, y, 0.6, life, "gust"); o.Color = 0xe0f4ec; return Add(o); }
        /// <summary>잠깐 있는 표시 오브젝트 (불기둥·유성·얼음) — 태그만 실어 나른다</summary>
        public SkillObject SpawnMarker(string kind, string skillId, double x, double y, double r, double life, params string[] tags)
        {
            var o = Make(kind, skillId, x, y, r, life, tags);
            o.Color = kind == "pillar" || kind == "meteor" ? 0xff7a30u : kind == "ice" ? 0xbfe8ffu : 0xffffffu;
            if (kind == "ice") o.Element = "cold";
            return Add(o);
        }

        /// <summary>낙뢰: 반경 피해(번개) + 순간 접촉. 피뢰침 몸·피뢰침 외투면 한 번 더</summary>
        public void Strike(double x, double y, double r, double pct, string skillId, int depth, bool again = true, double bonus = 0)
        {
            Stats.Strikes++;
            w.Fx.LightBeam(x, y, 0xffe14a); w.Fx.Ring(x, y, r, 0xffe14a, 220, true); w.Fx.Sparks(x, y, 4, 0xfff4a0, 10, 1.2);
            w.Fx.Sfx("zap_hop", 0.6, 1.1);
            foreach (var m in w.MonstersInRadius(x, y, r)) pending2.Add(m);
            foreach (var m in pending2) HitPlain(skillId, m, pct, "lightning", 0.2, bonus);
            pending2.Clear();
            Touch(x, y, r, depth, "lightning");
            if (!again) return;
            var more = false;
            if (w.Run.PassiveOn("rod_body") && NearAny(x, y, r, "tornado", "cloud", "puddle_water")) more = true;
            if (!more && HasSpecial("rod_coat") && rng.Chance(SpecialP("rod_coat", "chance", 30) / 100)) more = true;
            if (more) w.Schedule(0.14, () => Strike(x, y, r, pct, skillId, depth, false, bonus));
        }
        readonly List<Monster> pending2 = new List<Monster>();
        bool NearAny(double x, double y, double r, params string[] tags)
        {
            foreach (var o in Objects) { if (o.Dead || Dist(o, x, y) > o.R + r) continue; foreach (var t in tags) if (o.Has(t)) return true; }
            return false;
        }

        // ---------------------------------------------------------------- 사라짐
        void Expire(SkillObject o, bool evicted)
        {
            if (o.Dead) return;
            if (!evicted && o.Kind == "void") { VoidBurst(o); return; }
            if (!evicted && o.Kind == "explosive") { Explode(o, false); return; }
            o.Dead = true;
        }

        // ---------------------------------------------------------------- 매 프레임 동작
        void Tick(SkillObject o, double dt)
        {
            var p = w.Player;
            switch (o.Kind)
            {
                case "tornado":
                    {
                        if (o.Follow) { o.Angle += dt * 4; o.X = p.X; o.Y = p.Y; }
                        else MoveObj(o, dt);
                        // 태풍 돌기: 적 투사체를 튕겨 낸다 (매 프레임)
                        if (o.Data.Get("reflect", 0) > 0)
                            foreach (var pr in w.Projectiles)
                                if (pr.Ttl > 0 && pr.Damage > 0 && JsMath.Hypot(pr.X - o.X, pr.Y - o.Y) <= o.R + 0.3) { pr.Vx = -pr.Vx; pr.Vy = -pr.Vy; pr.Ttl = Math.Min(pr.Ttl, 0.25); pr.Damage = 0; w.Fx.Sparks(pr.X, pr.Y, 20, 0xe0f4ec, 5, 0.8); }
                        if (w.Time < o.NextTick) { TornadoZap(o); break; }
                        o.NextTick = w.Time + o.TickEvery; o.Ticks++;
                        var blood = o.Variants.Contains("blood_whirl");
                        var pullR = blood ? o.R * InteractData.Get("blood_whirl")?.P("pullMul", 2.2) ?? 2.2 : o.R * 1.6;
                        foreach (var m in w.MonstersInRadius(o.X, o.Y, pullR))
                        {
                            if (m.Breakable != null) continue;
                            if (blood && JsMath.Hypot(m.X - o.X, m.Y - o.Y) > o.R * 1.6 && !(w.BleedRemaining(m) > 0)) continue;
                            PullTo(m, o.X, o.Y, o.Pull);
                        }
                        foreach (var m in w.MonstersInRadius(o.X, o.Y, o.R)) pending2.Add(m);
                        foreach (var m in pending2)
                        {
                            if (m.Dead) continue;
                            HitObj(o, m, o.Pct, 0.05);
                            if (m.Dead || m.Breakable != null) continue;
                            if (o.Variants.Contains("fire_tornado")) w.ApplyBurn(m, 3);
                            if (o.Variants.Contains("blizzard") && o.Ticks % (int)(InteractData.Get("blizzard")?.P("freezeEvery", 3) ?? 3) == 0) w.Freeze(m, InteractData.Get("blizzard")?.P("freeze", 0.7) ?? 0.7);
                            if (o.Variants.Contains("plague_cyclone")) { w.Cascade.ApplyElement(m, "poison"); if (o.Data.Get("swarm", 0) > 0) HitPlain("locust_swarm", m, InteractData.Get("plague_cyclone")?.P("swarmPct", 20) ?? 20, "poison"); }
                            if (o.Variants.Contains("sand_storm")) { m.WeakenUntil = Math.Max(m.WeakenUntil, w.Time + 1.5); m.WeakenPct = Math.Max(m.WeakenPct, InteractData.Get("sand_storm")?.P("weaken", 25) ?? 25); w.ApplyBleed(m, w.RollPlayerDamage((InteractData.Get("sand_storm")?.P("bleedPct", 15) ?? 15) / 100), 2); }
                            if (o.Variants.Contains("blood_whirl")) w.ApplyBleed(m, w.RollPlayerDamage((InteractData.Get("blood_whirl")?.P("bleedPct", 20) ?? 20) / 100), 2, "#d8202a");
                        }
                        pending2.Clear();
                        // 화염 회오리: 지나간 자리에 불길
                        if (o.Variants.Contains("fire_tornado") && w.Time >= o.Data.Get("trail", 0))
                        {
                            var fr = InteractData.Get("fire_tornado");
                            o.Data["trail"] = w.Time + (fr?.P("trailEvery", 0.5) ?? 0.5);
                            w.AddField(new GroundField { Pts = new List<Vec> { new Vec(o.X, o.Y) }, R = fr?.P("trailRadius", 0.9) ?? 0.9, DpsMul = fr?.P("trailDps", 0.35) ?? 0.35, Until = w.Time + (fr?.P("trailTime", 2.5) ?? 2.5), Tick = 0.5, Color = 0xff8a3a, Status = "burn" });
                        }
                        // 폭풍 반지: 근처 구름을 끌어온다
                        if (HasSpecial("storm_ring"))
                            foreach (var c in Objects)
                                if (!c.Dead && c.Kind == "cloud" && c.Host == null && JsMath.Hypot(c.X - o.X, c.Y - o.Y) <= SpecialP("storm_ring", "attract", 4)) { c.X += (o.X - c.X) * 0.5; c.Y += (o.Y - c.Y) * 0.5; }
                        break;
                    }
                case "cloud":
                    {
                        var h = o.Host != null && !o.Host.Dead ? (o.Host.X, o.Host.Y) : (p.X, p.Y);
                        if (o.Host != null && o.Host.Dead) o.Host = null;
                        o.X += (h.Item1 - o.X) * Math.Min(1, dt * 6); o.Y += (h.Item2 - o.Y) * Math.Min(1, dt * 6);
                        if (w.Time < o.NextTick) break;
                        o.NextTick = w.Time + o.TickEvery / Math.Max(0.1, o.RateMul);
                        var t = RandomMonster(o.X, o.Y, o.Data.Get("range", 4));
                        if (t != null) Strike(t.X, t.Y, 0.8, o.Pct * o.DmgMul, o.SkillId, o.Depth, true, ExtraBonus(o));
                        break;
                    }
                case "orb":
                    {
                        var host = o.Host != null && !o.Host.Dead ? o.Host : null;
                        if (o.Host != null && host == null) { o.Host = null; o.OrbitR = Math.Max(1.3, o.OrbitR); }
                        o.Angle += o.Spin * dt;
                        double cx = host?.X ?? p.X, cy = host?.Y ?? p.Y;
                        o.X = cx + Math.Cos(o.Angle) * o.OrbitR; o.Y = cy + Math.Sin(o.Angle) * o.OrbitR;
                        foreach (var m in w.MonstersInRadius(o.X, o.Y, o.R))
                        {
                            if (o.HitCd.TryGetValue(m.Id, out var u) && u > w.Time) continue;
                            o.HitCd[m.Id] = w.Time + 0.5;
                            pending2.Add(m);
                        }
                        foreach (var m in pending2)
                        {
                            if (m.Dead) continue;
                            var killed = HitObj(o, m, o.Pct, 0.1);
                            if (!killed && !m.Dead)
                            {
                                var n = o.Data.Get("chain", 0) > 0 ? o.Data.Get("chain", 0) : 1;
                                w.Cascade.Start(m, o.SkillId, "lightning", new List<ChainMod> { new ChainMod { Mod = "chain", N = n } }, o.Pct, 0);
                            }
                        }
                        pending2.Clear();
                        break;
                    }
                case "puddle_oil":
                case "puddle_water":
                case "puddle_poison":
                case "ice":
                    {
                        if (w.Time < o.NextTick) break;
                        o.NextTick = w.Time + 0.5;
                        foreach (var m in w.MonstersInRadius(o.X, o.Y, o.R))
                        {
                            if (m.Breakable != null) continue;
                            if (o.Kind == "puddle_oil") m.SlowUntil = Math.Max(m.SlowUntil, w.Time + 0.7);
                            else if (o.Kind == "puddle_water") w.Cascade.ApplyElement(m, "water");
                            else if (o.Kind == "puddle_poison") pending2.Add(m);
                            else if (o.Data.Get("slip", 0) > 0)
                            {
                                m.SlowUntil = Math.Max(m.SlowUntil, w.Time + 0.7);
                                if (rng.Chance(o.Data.Get("knock", 25) / 100)) { w.Knockdown(m, 0.6); Runner?.Vuln(m, o.Data.Get("vuln", 20), 2); }
                            }
                        }
                        foreach (var m in pending2) if (!m.Dead) HitObj(o, m, o.Pct, 0);
                        pending2.Clear();
                        break;
                    }
                case "swarm":
                    {
                        if (o.Target == null || o.Target.Dead || JsMath.Hypot(o.Target.X - o.X, o.Target.Y - o.Y) > 9) o.Target = NearestMonster(o.X, o.Y, 8);
                        if (o.Target != null)
                        {
                            double dx = o.Target.X - o.X, dy = o.Target.Y - o.Y; var d = JsMath.Hypot(dx, dy);
                            var step = Math.Min(d, o.Data.Get("speed", 4) * dt);
                            if (d > 0.05) { o.X += dx / d * step; o.Y += dy / d * step; }
                        }
                        else { o.X += (p.X - o.X) * Math.Min(1, dt * 2); o.Y += (p.Y - o.Y) * Math.Min(1, dt * 2); }
                        if (w.Time < o.NextTick) break;
                        o.NextTick = w.Time + o.TickEvery;
                        foreach (var m in w.MonstersInRadius(o.X, o.Y, o.R)) pending2.Add(m);
                        var size = Math.Max(1, o.Size);
                        foreach (var m in pending2)
                        {
                            if (m.Dead) continue;
                            HitObj(o, m, o.Pct * (1 + (size - 1) * 0.35), 0);
                            if (!m.Dead && o.Variants.Contains("burning_swarm")) w.ApplyBurn(m, 3);
                        }
                        pending2.Clear();
                        break;
                    }
                case "wave":
                    {
                        var sp = o.Data.Get("speed", 5);
                        var step = Math.Min(sp * dt, o.Len - o.Traveled);
                        if (step <= 0) { o.Dead = true; break; }
                        var nx = o.X + o.Dir.X * step; var ny = o.Y + o.Dir.Y * step;
                        if (!w.Map.Walkable(nx, ny)) { o.Dead = true; break; }
                        o.X = nx; o.Y = ny; o.Traveled += step;
                        double px = -o.Dir.Y, py = o.Dir.X;
                        foreach (var m in w.Monsters)
                        {
                            if (m.Dead) continue;
                            double rx = m.X - o.X, ry = m.Y - o.Y; var along = rx * o.Dir.X + ry * o.Dir.Y; var perp = rx * px + ry * py;
                            if (Math.Abs(perp) > o.Width + m.Radius || along > 0.5 + m.Radius || along < -0.9) continue;
                            if (!o.HitCd.ContainsKey(m.Id)) { o.HitCd[m.Id] = w.Time; pending2.Add(m); }
                            else if (!m.IsBoss && m.Breakable == null && w.BleedRemaining(m) > 0) w.MoveActor(m, o.Dir.X * step, o.Dir.Y * step);   // 출혈 적을 끌고 간다
                        }
                        foreach (var m in pending2)
                        {
                            if (m.Dead) continue;
                            var killed = HitObj(o, m, o.Pct, 0.4);
                            if (!killed && !m.Dead) Runner?.ApplyStatus(m, Runner.Params(o.SkillId ?? "blood_river"));
                        }
                        pending2.Clear();
                        break;
                    }
                case "beam":
                    {
                        if (o.Data.Get("ray", 0) > 0) break;
                        if (o.Follow) { o.X = p.X; o.Y = p.Y; }
                        var k = Math.Max(0, Math.Min(1, (w.Time - o.Born) / Math.Max(0.01, o.Until - o.Born)));
                        var a = o.A0 + o.Sweep * (k - 0.5);
                        o.Dir = new Vec(Math.Cos(a), Math.Sin(a));
                        if (w.Time < o.NextTick) break;
                        o.NextTick = w.Time + o.TickEvery;
                        w.Fx.Beam(o.X, o.Y, o.X + o.Dir.X * o.Len, o.Y + o.Dir.Y * o.Len, 0xfff0a0, 7, o.TickEvery * 1000 + 40, 30);
                        foreach (var m in w.Monsters)
                        {
                            if (m.Dead) continue;
                            double rx = m.X - o.X, ry = m.Y - o.Y; var along = rx * o.Dir.X + ry * o.Dir.Y;
                            if (along < 0 || along > o.Len + m.Radius) continue;
                            if (Math.Abs(rx * o.Dir.Y - ry * o.Dir.X) > o.Width + m.Radius) continue;
                            pending2.Add(m);
                        }
                        foreach (var m in pending2) if (!m.Dead) HitObj(o, m, o.Pct, 0.05);
                        pending2.Clear();
                        break;
                    }
                case "prism":
                    {
                        if (w.Time < o.NextTick) break;
                        o.NextTick = w.Time + o.TickEvery;
                        var pr = o.Data.Get("pulseR", 1.5);
                        w.Fx.Ring(o.X, o.Y, pr, 0xfff0a0, 260);
                        foreach (var m in w.MonstersInRadius(o.X, o.Y, pr)) pending2.Add(m);
                        foreach (var m in pending2) if (!m.Dead) HitObj(o, m, o.Pct, 0.05);
                        pending2.Clear();
                        break;
                    }
                case "void":
                    {
                        var travel = o.Data.Get("travel", 0);
                        if (w.Time - o.Born < travel)
                        {
                            var nx = o.X + o.Vx * dt; var ny = o.Y + o.Vy * dt;
                            if (w.Map.Walkable(nx, ny)) { o.X = nx; o.Y = ny; }
                            else { o.Data["travel"] = w.Time - o.Born; o.Fuse = w.Time + o.Data.Get("absorbTime", 2); o.Until = o.Fuse + 0.2; }
                            break;
                        }
                        // 흡수: 주변 적을 당기고 적 투사체를 먹는다
                        var pullR = o.Data.Get("pullR", 3);
                        foreach (var m in w.MonstersInRadius(o.X, o.Y, pullR))
                        {
                            if (m.Breakable != null) continue;
                            PullTo(m, o.X, o.Y, 0.9);
                            if (!o.HitCd.ContainsKey(m.Id)) { o.HitCd[m.Id] = w.Time; o.Data["absorbed"] = o.Data.Get("absorbed", 0) + 1; }
                        }
                        foreach (var pr in w.Projectiles)
                            if (pr.Ttl > 0 && JsMath.Hypot(pr.X - o.X, pr.Y - o.Y) <= pullR) { pr.Ttl = 0; pr.Damage = 0; o.Data["absorbed"] = o.Data.Get("absorbed", 0) + 1; w.Fx.Sparks(pr.X, pr.Y, 10, 0x9a3cff, 4, 0.6); }
                        if (w.Time >= o.Fuse) VoidBurst(o);
                        break;
                    }
                case "explosive":
                    if (w.Time >= o.Fuse) Explode(o, false);
                    break;
                case "gust":
                case "pillar":
                case "meteor":
                    break;
            }
        }

        void TornadoZap(SkillObject o)
        {
            // 뇌운 회오리: 안의 적 사이로 0.3초마다 번개
            if (!o.Variants.Contains("storm_tornado") || w.Time < o.Data.Get("zap", 0)) return;
            var r = InteractData.Get("storm_tornado");
            o.Data["zap"] = w.Time + (r?.P("interval", 0.3) ?? 0.3);
            Monster prev = null; int n = 0, max = (int)(r?.P("targets", 3) ?? 3);
            foreach (var m in w.MonstersInRadius(o.X, o.Y, o.R * 1.2)) { if (n >= max) break; pending.Add(m); n++; }
            foreach (var m in pending)
            {
                if (m.Dead) continue;
                w.Fx.CascadeHop(prev?.X ?? o.X, prev?.Y ?? o.Y, m.X, m.Y, m.View.Height * 0.5, 1, "lightning", "chain");
                HitObj(o, m, r?.P("pct", 22) ?? 22, 0.02);
                if (!m.Dead) w.Cascade.ApplyElement(m, "lightning");
                prev = m;
            }
            pending.Clear();
        }

        void VoidBurst(SkillObject o)
        {
            if (o.Dead) return;
            o.Dead = true;
            var absorbed = Math.Min(o.Data.Get("absorbed", 0), o.Data.Get("maxAbsorb", 10));
            var pct = (o.Data.Get("vortexPct", 0) > 0 ? o.Data.Get("vortexPct", 0) : o.Pct) + absorbed * o.Data.Get("perAbsorb", 10);
            var r = o.Data.Get("boomR", 2.2) * (o.Variants.Contains("void_vortex") ? InteractData.Get("void_vortex")?.P("radiusMul", 1.6) ?? 1.6 : 1);
            w.Fx.Ring(o.X, o.Y, r, 0x9a3cff, 420, true); w.Fx.Ring(o.X, o.Y, r * 1.25, 0xe0c0ff, 360); w.Fx.Shake(0.008, 160); w.Fx.Sfx("skill_explode", 0.9, 0.8);
            foreach (var m in w.MonstersInRadius(o.X, o.Y, r)) pending2.Add(m);
            foreach (var m in pending2)
            {
                if (m.Dead) continue;
                HitPlain(o.SkillId ?? "void_orb", m, pct * o.DmgMul, "curse", 0.7);
                foreach (var e in o.Absorbed) if (!m.Dead) w.Cascade.ApplyElement(m, e);
            }
            pending2.Clear();
            Touch(o.X, o.Y, r, o.Depth, "explosion");
        }

        // ---------------------------------------------------------------- 이동 · 찾기
        void MoveObj(SkillObject o, double dt)
        {
            var nx = o.X + o.Vx * dt; var ny = o.Y + o.Vy * dt;
            if (w.Map.Walkable(nx, ny)) { o.X = nx; o.Y = ny; return; }
            // 벽: 미끄러지듯 한 축만, 둘 다 막히면 멈춘다
            if (w.Map.Walkable(nx, o.Y)) { o.X = nx; o.Vy = -o.Vy * 0.5; return; }
            if (w.Map.Walkable(o.X, ny)) { o.Y = ny; o.Vx = -o.Vx * 0.5; return; }
            o.Vx = o.Vy = 0;
        }
        void PullTo(Monster m, double cx, double cy, double strength)
        {
            if (m.IsBoss || m.Breakable != null || strength <= 0) return;
            double dx = cx - m.X, dy = cy - m.Y; var d = JsMath.Hypot(dx, dy); if (d < 0.25) return;
            m.KnockVx = dx / d * strength * 6; m.KnockVy = dy / d * strength * 6; m.KnockT = 0.12;
        }
        Monster NearestMonster(double x, double y, double r)
        {
            Monster best = null; var bd = double.MaxValue;
            foreach (var m in w.Monsters) { if (m.Dead || m.Breakable != null) continue; var d = JsMath.Hypot(m.X - x, m.Y - y); if (d <= r && d < bd) { bd = d; best = m; } }
            return best;
        }
        Monster RandomMonster(double x, double y, double r)
        {
            pending.Clear();
            foreach (var m in w.Monsters) if (!m.Dead && m.Breakable == null && JsMath.Hypot(m.X - x, m.Y - y) <= r) pending.Add(m);
            var t = pending.Count > 0 ? rng.Pick(pending) : null;
            pending.Clear();
            return t;
        }
    }
}
