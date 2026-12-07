// mapgen.ts — 절차적 맵 생성: 방 + 통로. 타일 0=벽, 1=바닥.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public class Room
    {
        public double X, Y, W, H;
        public Room() { }
        public Room(double x, double y, double w, double h) { X = x; Y = y; W = w; H = h; }
    }
    public class Corridor { public Vec A, B; }

    public class GameMap
    {
        public readonly byte[] Tiles;
        public readonly int Width, Height;
        public List<Room> Rooms = new List<Room>();
        public Vec Start = new Vec(0, 0);
        public Vec Exit = new Vec(0, 0);
        /// <summary>무너진 갱 (필드 맵만). 가장자리 방 하나에 배치</summary>
        public Vec Extract;
        /// <summary>통로 직선 구간 (함정 배치용)</summary>
        public List<Corridor> Corridors = new List<Corridor>();
        public GameMap(int width, int height) { Width = width; Height = height; Tiles = new byte[width * height]; }

        public bool InBounds(double x, double y) => x >= 0 && y >= 0 && x < Width && y < Height;
        /// <summary>범위 밖·정수가 아닌 좌표는 0 (TS 타입 배열의 undefined와 같은 결과)</summary>
        public int Get(double x, double y)
        {
            if (!InBounds(x, y)) return 0;
            var idx = y * Width + x;
            if (idx != Math.Floor(idx)) return -1;   // undefined (=== 1 이 아님)
            return Tiles[(int)idx];
        }
        public void Set(double x, double y, int v)
        {
            if (!InBounds(x, y)) return;
            var idx = y * Width + x;
            if (idx != Math.Floor(idx)) return;
            Tiles[(int)idx] = (byte)v;
        }
        /// <summary>정수 타일 기준 이동 가능 여부</summary>
        public bool IsFloor(double x, double y) => Get(x, y) == 1;
        /// <summary>실수 좌표 기준 이동 가능 여부 (타일 중심이 정수 좌표)</summary>
        public bool Walkable(double x, double y) => IsFloor(JsMath.Round(x), JsMath.Round(y));
        /// <summary>반경을 고려한 이동 가능 여부</summary>
        public bool WalkableR(double x, double y, double r) => Walkable(x - r, y - r) && Walkable(x + r, y - r) && Walkable(x - r, y + r) && Walkable(x + r, y + r);
        public Vec RoomCenter(Room r) => new Vec(Math.Floor(r.X + r.W / 2), Math.Floor(r.Y + r.H / 2));
        public List<Vec> FloorTiles()
        {
            var o = new List<Vec>();
            for (int y = 0; y < Height; y++) for (int x = 0; x < Width; x++) if (IsFloor(x, y)) o.Add(new Vec(x, y));
            return o;
        }
    }

    public static class MapGen
    {
        static void CarveRoom(GameMap m, Room r)
        {
            for (var y = r.Y; y < r.Y + r.H; y++) for (var x = r.X; x < r.X + r.W; x++) m.Set(x, y, 1);
        }
        /// <summary>통로 폭 (타일)</summary>
        public const int CORRIDOR_WIDTH = 3;
        static void CarveCorridor(GameMap m, Vec a, Vec b, Rng rng)
        {
            const int w = CORRIDOR_WIDTH;
            double o = -Math.Floor(w / 2.0);
            var horizFirst = rng.Chance(0.5);
            void HLine(double y, double x0, double x1) { for (var x = Math.Min(x0, x1) + o; x <= Math.Max(x0, x1) - o; x++) for (int k = 0; k < w; k++) m.Set(x, y + o + k, 1); }
            void VLine(double x, double y0, double y1) { for (var y = Math.Min(y0, y1) + o; y <= Math.Max(y0, y1) - o; y++) for (int k = 0; k < w; k++) m.Set(x + o + k, y, 1); }
            if (horizFirst)
            {
                HLine(a.Y, a.X, b.X); VLine(b.X, a.Y, b.Y);
                m.Corridors.Add(new Corridor { A = a.Copy(), B = new Vec(b.X, a.Y) }); m.Corridors.Add(new Corridor { A = new Vec(b.X, a.Y), B = b.Copy() });
            }
            else
            {
                VLine(a.X, a.Y, b.Y); HLine(b.Y, a.X, b.X);
                m.Corridors.Add(new Corridor { A = a.Copy(), B = new Vec(a.X, b.Y) }); m.Corridors.Add(new Corridor { A = new Vec(a.X, b.Y), B = b.Copy() });
            }
        }
        static bool Overlaps(Room a, Room b, double pad = 3) => a.X - pad < b.X + b.W && a.X + a.W + pad > b.X && a.Y - pad < b.Y + b.H && a.Y + a.H + pad > b.Y;

        /// <summary>BFS 거리 (출구를 가장 먼 방에 두기 위해)</summary>
        public static int[] BfsDistances(GameMap m, Vec from)
        {
            var d = new int[m.Width * m.Height];
            for (int i = 0; i < d.Length; i++) d[i] = -1;
            var q = new List<int> { (int)(from.Y * m.Width + from.X) };
            d[q[0]] = 0;
            int[][] dirs = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
            for (int i = 0; i < q.Count; i++)
            {
                int idx = q[i], x = idx % m.Width, y = idx / m.Width;
                foreach (var dd in dirs)
                {
                    int nx = x + dd[0], ny = y + dd[1];
                    if (!m.IsFloor(nx, ny)) continue;
                    var ni = ny * m.Width + nx;
                    if (d[ni] != -1) continue;
                    d[ni] = d[idx] + 1; q.Add(ni);
                }
            }
            return d;
        }

        public static GameMap GenerateField(Rng rng, int width = 66, int height = 66, int roomCount = 9)
        {
            var m = new GameMap(width, height);
            var rooms = new List<Room>();
            int attempts = 0;
            while (rooms.Count < roomCount && attempts++ < 500)
            {
                double w = rng.Int(10, 15), h = rng.Int(10, 15);
                var r = new Room(rng.Int(2, width - w - 3), 0, w, h);
                r.Y = rng.Int(2, height - h - 3);
                if (rooms.Any(o => Overlaps(o, r))) continue;
                rooms.Add(r);
            }
            // 방을 가까운 순으로 이어 하나의 연결된 던전으로
            JsSort.Sort(rooms, (a, b) => (a.X + a.Y) - (b.X + b.Y));
            foreach (var r in rooms) CarveRoom(m, r);
            for (int i = 1; i < rooms.Count; i++) CarveCorridor(m, m.RoomCenter(rooms[i - 1]), m.RoomCenter(rooms[i]), rng);
            // 루프 몇 개 추가
            for (int k = 0; k < 2 && rooms.Count > 3; k++)
            {
                var a = rng.Pick(rooms); var b = rng.Pick(rooms);
                if (a != b) CarveCorridor(m, m.RoomCenter(a), m.RoomCenter(b), rng);
            }
            m.Rooms = rooms;
            m.Start = m.RoomCenter(rooms[0]);
            var d = BfsDistances(m, m.Start);
            Room best = rooms[rooms.Count - 1]; double bestD = -1;
            foreach (var r in rooms.Skip(1))
            {
                var c = m.RoomCenter(r); var v = d[(int)(c.Y * width + c.X)];
                if (v > bestD) { bestD = v; best = r; }
            }
            // 출구 방을 rooms 마지막으로 이동
            m.Rooms = rooms.Where(r => r != best).Concat(new[] { best }).ToList();
            m.Exit = m.RoomCenter(best);
            m.Extract = PickExtractSpot(m);
            return m;
        }

        /// <summary>무너진 갱 자리: 시작·출구 방을 뺀 방 중 맵 가장자리에 가장 가까운 방의 중심</summary>
        public static Vec PickExtractSpot(GameMap m)
        {
            var candidates = JsList.Slice(m.Rooms, 1, -1);
            if (candidates.Count == 0) return null;
            double Edge(Room r) => Math.Min(Math.Min(r.X, r.Y), Math.Min(m.Width - (r.X + r.W), m.Height - (r.Y + r.H)));
            var best = candidates.Aggregate((a, b) => Edge(b) < Edge(a) ? b : a);
            return m.RoomCenter(best);
        }

        public static GameMap GenerateBossArena()
        {
            var m = new GameMap(40, 40);
            var entry = new Room(4, 17, 7, 7);
            var arena = new Room(15, 10, 21, 21);
            CarveRoom(m, entry); CarveRoom(m, arena);
            for (var x = entry.X + entry.W; x <= arena.X; x++) for (int k = 0; k < 5; k++) m.Set(x, 18 + k, 1);
            foreach (var (px, py) in new[] { (19, 14), (31, 14), (19, 26), (31, 26) }) for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++) m.Set(px + dx, py + dy, 0);
            m.Rooms = new List<Room> { entry, arena };
            m.Start = m.RoomCenter(entry);
            m.Exit = m.RoomCenter(arena);
            return m;
        }

        /// <summary>장식(묘비)을 놓을 수 있는 칸: 방의 네 모서리 중 통로와 닿지 않은 곳만</summary>
        public static List<Vec> DecorationSpots(GameMap m, Room r)
        {
            var corners = new[]
            {
                (x: r.X, y: r.Y, ox: -1, oy: -1), (x: r.X + r.W - 1, y: r.Y, ox: 1, oy: -1),
                (x: r.X, y: r.Y + r.H - 1, ox: -1, oy: 1), (x: r.X + r.W - 1, y: r.Y + r.H - 1, ox: 1, oy: 1),
            };
            return corners.Where(c =>
                m.IsFloor(c.x, c.y) &&
                !m.IsFloor(c.x + c.ox, c.y) && !m.IsFloor(c.x, c.y + c.oy) &&
                !m.IsFloor(c.x + c.ox, c.y - c.oy) && !m.IsFloor(c.x - c.ox, c.y + c.oy) &&
                !m.IsFloor(c.x + c.ox, c.y - 2 * c.oy) && !m.IsFloor(c.x - 2 * c.ox, c.y + c.oy))
                .Select(c => new Vec(c.x, c.y)).ToList();
        }
    }
}
