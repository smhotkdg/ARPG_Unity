// scripts/bot-combat.mjs 의 로직 단계 봇 (web과 같은 판단 규칙). U4 패리티 비교·헤드리스 검사용.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Sim
{
    public class CombatBot
    {
        public static readonly Dictionary<string, string> BASES = new Dictionary<string, string>
        {
            ["machete"] = "rusty_machete", ["cleaver"] = "rusty_cleaver", ["pickaxe"] = "hand_pick", ["harpoon"] = "crowbar", ["firearm"] = "six_shooter", ["kit"] = null,
        };
        readonly HashSet<int> black = new HashSet<int>();
        double lx, ly, lt; int? target; World world;
        public double MinHp = 1; bool below; public int Below50;
        public double? BossStart, BossTime;
        static Rng mr => World.MathRandom;

        /// <summary>로직 단계마다 (World.Update 전에)</summary>
        public void Step(GameSession s)
        {
            var w = s.World; var p = w.Player; var c = s.Ctrl;
            if (p == null || p.Dead || s.Leaving) return;
            if (world != w) { world = w; black.Clear(); lt = w.Time; lx = p.X; ly = p.Y; target = null; }
            c.UpdatePointerHook = () => { };
            var r = p.Hp / p.MaxHp; MinHp = Math.Min(MinHp, r);
            if (r < 0.5 && !below) { Below50++; below = true; } else if (r >= 0.55) below = false;
            if (JsMath.Hypot(p.X - lx, p.Y - ly) > 0.4) { lx = p.X; ly = p.Y; lt = w.Time; }
            else if (w.Time - lt > 3 && p.Swing == null && target != null) { black.Add(target.Value); lt = w.Time; }
            var boss = w.Monsters.FirstOrDefault(x => x.IsBoss && !x.Dead);
            if (boss != null && boss.Aggro && BossStart == null) BossStart = w.Time;
            if (BossStart != null && BossTime == null && !w.Monsters.Any(x => x.IsBoss && !x.Dead)) BossTime = w.Time - BossStart;
            var rush = !s.IsBossMap && w.Time > 170;
            var reach = c.Runner.MainReach() + 0.4;
            var danger = w.Monsters.FirstOrDefault(x => !x.Dead && ((x.IsBoss && (x.Pattern == "slam" || x.Pattern == "charge-wind") && JsMath.Hypot(x.X - p.X, x.Y - p.Y) < 4) || (x.PatternData.Get("fuse", 0) > 0 && JsMath.Hypot(x.X - p.X, x.Y - p.Y) < 2)));
            if (danger != null && w.Time >= p.DashCd && p.Motion == null)
            {
                double dx = p.X - danger.X, dy = p.Y - danger.Y; var l = JsMath.Hypot(dx, dy); if (l == 0) l = 1;
                c.PointerTile = new Vec(p.X + (dx / l) * 3 + (dy / l) * 1.5, p.Y + (dy / l) * 3 - (dx / l) * 1.5);
                c.Dash(); return;
            }
            var ms = rush ? new List<Monster>() : w.Monsters.Where(m => !m.Dead && m.Breakable == null && !black.Contains(m.Id) && m.Def.Id != "tomb_robber" && JsMath.Hypot(m.X - p.X, m.Y - p.Y) < 14).ToList();
            var tgt = JsSort.Sort(ms, (a, b) => JsMath.Hypot(a.X - p.X, a.Y - p.Y) - JsMath.Hypot(b.X - p.X, b.Y - p.Y)).FirstOrDefault();
            var g = s.Loot.Items.FirstOrDefault(gi => gi.Drop.Type == "globe" && JsMath.Hypot(gi.X - p.X, gi.Y - p.Y) < 6);
            if (g != null && r < 0.5) { c.PointerDown = false; if (p.Path.Count == 0) c.MoveTo(new Vec(g.X, g.Y)); return; }
            if (tgt != null)
            {
                var d = JsMath.Hypot(tgt.X - p.X, tgt.Y - p.Y);
                target = tgt.Id;
                c.PointerTile = new Vec(tgt.X, tgt.Y); c.Hovered = tgt;
                if (d < 5) for (int i = 0; i < 4; i++) { var id = s.Run.Slots[i]; if (id != null && c.Runner.CanCast(id) == "ok" && !c.SlotLocked(i)) { c.CastSlot(i); break; } }
                if (d < reach) { c.PointerDown = true; c.PressKind = "attack"; p.Path.Clear(); }
                else { c.PointerDown = false; if (p.Path.Count == 0 || mr.Next() < 0.05) c.MoveTo(new Vec(tgt.X, tgt.Y)); }
            }
            else
            {
                c.PointerDown = false; c.Hovered = null;
                var far = rush ? null : w.Monsters.FirstOrDefault(x => !x.Dead && x.Breakable == null && !black.Contains(x.Id) && x.Def.Id != "tomb_robber");
                target = far?.Id;
                Vec goal = far != null ? far.Pos : s.IsBossMap ? (s.Portals.Count > 0 ? new Vec(s.Portals[0].X, s.Portals[0].Y) : w.Map.Exit) : w.Map.Exit;
                if (p.Path.Count == 0) c.MoveTo(goal);
                if (far == null && JsMath.Hypot(goal.X - p.X, goal.Y - p.Y) < 1.4) s.TryInteract();
            }
        }
    }
}
