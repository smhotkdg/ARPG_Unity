// World.renderMap · fadeWalls 이식: 바닥 = Isometric Tilemap(칸 1×0.5), 벽·장식 = 칸마다 SpriteRenderer(깊이 정렬·반투명이 필요).
using System.Collections.Generic;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Runtime
{
    public class MapView
    {
        public readonly GameObject Root;
        readonly World w;
        readonly Dictionary<int, SpriteRenderer> walls = new Dictionary<int, SpriteRenderer>();
        readonly List<SpriteRenderer> faded = new List<SpriteRenderer>();
        int lastPx = int.MinValue, lastPy = int.MinValue;
        public int FloorCount, WallCount;

        /// <summary>grid: 씬의 Grid (Isometric, cellSize 1×0.5). 없으면 만든다</summary>
        public MapView(World world, Grid grid, Transform parent)
        {
            w = world;
            Root = new GameObject("Map"); Root.transform.SetParent(parent, false);
            ArtLib.EnsureBiome(w.Run.Depth);
            var bi = w.BiomeIndex; var map = w.Map;
            if (grid == null)
            {
                var g = new GameObject("Grid"); g.transform.SetParent(Root.transform, false);
                grid = g.AddComponent<Grid>(); grid.cellLayout = GridLayout.CellLayout.Isometric; grid.cellSize = new Vector3(1, 0.5f, 1);
            }
            // 바닥 타일맵
            var tmGo = new GameObject("Floor"); tmGo.transform.SetParent(grid.transform, false);
            var tm = tmGo.AddComponent<Tilemap>();
            var tr = tmGo.AddComponent<TilemapRenderer>();
            tr.sortingOrder = Coords.FLOOR_ORDER; tr.mode = TilemapRenderer.Mode.Chunk;
            tm.tileAnchor = new Vector3(0.5f, 0.5f, 0);
            var tiles = new Tile[4];
            for (int i = 0; i < 4; i++) { tiles[i] = ScriptableObject.CreateInstance<Tile>(); tiles[i].sprite = ArtLib.Code($"floor_b{bi}_{i}"); tiles[i].colliderType = Tile.ColliderType.None; }
            // 웹 칸 (x,y) 화면 = ((x−y)·32, (x+y)·16) px → 등각 칸 (−y, −x). 남는 오프셋은 칸 (0,0) 중심으로 한 번 맞춘다
            var cells = new List<Vector3Int>(); var tl = new List<TileBase>();
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                    if (w.ViewFloor(x, y)) { cells.Add(new Vector3Int(-y, -x, 0)); tl.Add(tiles[(x * 7 + y * 13 + ((x * y) % 5)) % 4]); }
            tm.SetTiles(cells.ToArray(), tl.ToArray());
            FloorCount = cells.Count;
            var want = Coords.Tile(0, 0); var got = tm.GetCellCenterWorld(new Vector3Int(0, 0, 0));
            tmGo.transform.position += want - got;
            // 벽
            var wallSp = ArtLib.Code($"wall_b{bi}");
            var wallRoot = new GameObject("Walls").transform; wallRoot.SetParent(Root.transform, false);
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    if (!w.ViewWall(x, y)) continue;
                    var sr = Make(wallRoot, $"w{x}_{y}", wallSp, Coords.Tile(x, y), Coords.OrderAt(x, y, 0.4));
                    walls[y * map.Width + x] = sr;
                }
            WallCount = walls.Count;
            // 장식
            var decRoot = new GameObject("Decor").transform; decRoot.SetParent(Root.transform, false);
            foreach (var d in w.Decorations) Make(decRoot, d.Id, ArtLib.Code($"decor_{d.Id}"), Coords.Tile(d.X, d.Y), Coords.OrderAt(d.X, d.Y, 0.3));
        }

        static SpriteRenderer Make(Transform parent, string name, Sprite sp, Vector3 pos, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sp; sr.sortingOrder = order;
            return sr;
        }

        /// <summary>fadeWalls: 플레이어 앞(화면 아래쪽) 벽을 반투명으로</summary>
        public void Update()
        {
            var p = w.Player; int px = (int)System.Math.Round(p.X), py = (int)System.Math.Round(p.Y);
            if (px == lastPx && py == lastPy) return;
            lastPx = px; lastPy = py;
            foreach (var sr in faded) if (sr) sr.color = Color.white;
            faded.Clear();
            for (int dy = -1; dy <= 4; dy++)
                for (int dx = -1; dx <= 4; dx++)
                {
                    if (dx + dy < 1) continue;
                    if (walls.TryGetValue((py + dy) * w.Map.Width + (px + dx), out var sr)) { sr.color = new Color(1, 1, 1, 0.35f); faded.Add(sr); }
                }
        }

        public void Destroy() { Object.Destroy(Root); }
    }
}
