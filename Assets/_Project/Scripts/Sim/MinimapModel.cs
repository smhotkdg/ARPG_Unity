// web ui/Minimap.ts의 로직 부분 (밝히기·아이콘) + GameScene.minimapIcons/updateMinimap. 그리기는 Runtime/UI/MinimapView.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Sim
{
    public class MinimapIcon { public string Kind; public double X, Y; }

    public class MinimapModel
    {
        public static JObject CFG = Db.Raw("minimap");
        public static double RevealRadius => (double)CFG["revealRadius"];
        readonly GameSession s;
        double mmT;
        Vec lastPos;
        public Vec Facing = new Vec(1, 0);
        /// <summary>새로 밝혀진 칸 (그리는 쪽이 꺼내 간다)</summary>
        public readonly List<int> NewTiles = new List<int>();
        /// <summary>refreshMs마다 true (그 프레임에 다시 그린다)</summary>
        public bool Tick { get; private set; }

        public MinimapModel(GameSession s)
        {
            this.s = s; var p = s.World.Player; lastPos = new Vec(p.X, p.Y);
            var rv = s.Run.Revealed; for (int i = 0; i < rv.Length; i++) if (rv[i] != 0) NewTiles.Add(i);   // 같은 층 재진입
        }

        public void Update(double dt)
        {
            var p = s.World.Player;
            double dx = p.X - lastPos.X, dy = p.Y - lastPos.Y;
            if (JsMath.Hypot(dx, dy) > 0.02) { var l = JsMath.Hypot(dx, dy); Facing = new Vec(dx / l, dy / l); }
            lastPos = new Vec(p.X, p.Y);
            Tick = false;
            mmT -= dt * 1000;
            if (mmT > 0) return;
            mmT = (double)CFG["refreshMs"];
            Reveal(p.Pos);
            Tick = true;
        }

        /// <summary>플레이어 주변 revealRadius 안을 밝힌다 (벽은 바닥에 닿은 것만)</summary>
        public void Reveal(Vec p)
        {
            var R = (int)RevealRadius; var m = s.World.Map; var rv = s.Run.Revealed;
            var cx = (int)JsMath.Round(p.X); var cy = (int)JsMath.Round(p.Y);
            for (int y = cy - R; y <= cy + R; y++) for (int x = cx - R; x <= cx + R; x++)
                {
                    if (!m.InBounds(x, y) || (x - p.X) * (x - p.X) + (y - p.Y) * (y - p.Y) > R * R) continue;
                    var i = y * m.Width + x;
                    if (rv[i] != 0) continue;
                    if (!m.IsFloor(x, y))
                    {
                        bool touches = false;
                        for (int ddy = -1; ddy <= 1 && !touches; ddy++) for (int ddx = -1; ddx <= 1; ddx++) if (m.IsFloor(x + ddx, y + ddy)) { touches = true; break; }
                        if (!touches) continue;
                    }
                    rv[i] = 1; NewTiles.Add(i);
                }
        }
        public bool IsRevealed(double x, double y)
        {
            var m = s.World.Map; var rx = (int)JsMath.Round(x); var ry = (int)JsMath.Round(y);
            return m.InBounds(rx, ry) && s.Run.Revealed[ry * m.Width + rx] == 1;
        }

        /// <summary>밝혀진 곳의 출구·갱·희귀 이상 바닥 아이템·드문 오브젝트, 시야 안의 정예·보스</summary>
        public List<MinimapIcon> Icons()
        {
            var p = s.World.Player; var o = new List<MinimapIcon>();
            var ex = s.Exit;
            if (ex != null && ex.Open && IsRevealed(ex.X, ex.Y)) o.Add(new MinimapIcon { Kind = s.Run.MapIndex + 1 == GameSession.BOSS_MAP ? "bossDoor" : "exit", X = ex.X, Y = ex.Y });
            foreach (var po in s.Portals) o.Add(new MinimapIcon { Kind = po.Kind, X = po.X, Y = po.Y });
            if (s.Sealed != null && IsRevealed(s.Sealed.X, s.Sealed.Y)) o.Add(new MinimapIcon { Kind = "sealed", X = s.Sealed.X, Y = s.Sealed.Y });
            foreach (var gi in s.Loot.Items)
            {
                var rank = s.Loot.Candidate(gi).Rank;
                if (rank >= 6 && IsRevealed(gi.X, gi.Y)) o.Add(new MinimapIcon { Kind = rank >= 8 ? "unique" : gi.Drop.Type == "rune" ? "rune" : "item", X = gi.X, Y = gi.Y });   // u0.21.0 석판 따로
            }
            if (s.Breakables != null) foreach (var m in s.Breakables.RareLeft()) if (IsRevealed(m.X, m.Y)) o.Add(new MinimapIcon { Kind = "rare", X = m.X, Y = m.Y });
            foreach (var d in s.Dig.MinimapSites()) o.Add(new MinimapIcon { Kind = "dig", X = d.X, Y = d.Y });
            var R = RevealRadius;
            foreach (var m in s.World.Monsters)
            {
                if (m.Dead || m.Breakable != null || !(m.IsElite || m.IsBoss)) continue;
                if (JsMath.Hypot(m.X - p.X, m.Y - p.Y) <= R) o.Add(new MinimapIcon { Kind = m.IsBoss ? "boss" : "elite", X = m.X, Y = m.Y });
            }
            return o;
        }
    }

    /// <summary>v0.17.0 포탈·출구 확인창 정보 (web GateInfo)</summary>
    public class GateInfo
    {
        public string Mode; public double Depth;
        public HaulSummary Summary;
        public double NextDepth, NextMonsterMul; public string NextUnlockText;
        public int LeftN, LeftRare;
        public bool HasZone; public int ZoneRareObjects, ZoneElites; public double ZoneExplored; public string ZoneNextName; public bool ZoneBoss;
        public bool OnlyRare;
    }
}
