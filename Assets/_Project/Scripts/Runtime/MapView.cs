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

        /// <summary>지도 프리팹(Map: Grid + 바닥 Tilemap + 벽·장식 부모)을 만들고 칸을 채운다. 타일은 TileSet.asset, 비어 있으면 코드 그림</summary>
        public MapView(World world, Transform parent)
        {
            w = world;
            var prefabs = WorldConfig.I.Prefabs;
            var parts = prefabs.Spawn("Map", parent, "Map").GetComponent<MapParts>();
            Root = parts.gameObject;
            ArtLib.EnsureBiome(w.Run.Depth);
            var bi = w.BiomeIndex; var map = w.Map;
            var set = WorldConfig.I.Tiles != null ? WorldConfig.I.Tiles.Get(bi) : null;
            // 바닥 타일맵
            var tm = parts.Floor;
            var tr = tm.GetComponent<TilemapRenderer>(); tr.sortingOrder = Coords.FLOOR_ORDER;
            TileBase[] tiles;
            if (set != null && set.Floors.Count > 0 && set.Floors.TrueForAll(t => t != null)) tiles = set.Floors.ToArray();
            else
            {
                tiles = new TileBase[4];
                for (int i = 0; i < 4; i++) { var t = ScriptableObject.CreateInstance<Tile>(); t.sprite = ArtLib.Code($"floor_b{bi}_{i}"); t.colliderType = Tile.ColliderType.None; tiles[i] = t; }
            }
            // 웹 칸 (x,y) 화면 = ((x−y)·32, (x+y)·16) px → 등각 칸 (−y, −x). 남는 오프셋은 칸 (0,0) 중심으로 한 번 맞춘다
            var cells = new List<Vector3Int>(); var tl = new List<TileBase>();
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                    if (w.ViewFloor(x, y)) { cells.Add(new Vector3Int(-y, -x, 0)); tl.Add(tiles[(x * 7 + y * 13 + ((x * y) % 5)) % tiles.Length]); }
            tm.SetTiles(cells.ToArray(), tl.ToArray());
            FloorCount = cells.Count;
            var want = Coords.Tile(0, 0); var got = tm.GetCellCenterWorld(new Vector3Int(0, 0, 0));
            tm.transform.position += want - got;
            // 벽 (칸마다 프리팹 — 앞 벽 반투명·깊이 정렬)
            var wallSp = set != null && set.Wall != null ? set.Wall : ArtLib.Code($"wall_b{bi}");
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    if (!w.ViewWall(x, y)) continue;
                    var sr = Make(prefabs, "Wall", parts.Walls, $"w{x}_{y}", wallSp, Coords.Tile(x, y), Coords.OrderAt(x, y, 0.4));
                    walls[y * map.Width + x] = sr;
                }
            WallCount = walls.Count;
            // 장식
            foreach (var d in w.Decorations) Make(prefabs, "Decor", parts.Decor, d.Id, ArtLib.Code($"decor_{d.Id}"), Coords.Tile(d.X, d.Y), Coords.OrderAt(d.X, d.Y, 0.3));
        }

        static SpriteRenderer Make(WorldPrefabs prefabs, string kind, Transform parent, string name, Sprite sp, Vector3 pos, int order)
        {
            var go = prefabs.Spawn(kind, parent, name); go.transform.position = pos;
            var sr = go.GetComponent<SpriteRenderer>(); sr.sprite = sp; sr.sortingOrder = order;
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
