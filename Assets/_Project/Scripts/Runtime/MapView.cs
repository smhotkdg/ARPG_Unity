// World.renderMap · fadeWalls 이식: 바닥 = Isometric Tilemap(칸 1×0.5), 벽·장식 = 칸마다 SpriteRenderer(깊이 정렬·반투명이 필요).
// u0.14.0 카툰: 바닥은 종이 — 경계선 없는 종이 칸 + 그 위에 이음새 없는 종이 결(반복 텍스처) + 연필 균열·얼룩 장식.
//   바이옴 차이는 종이 색조(아주 약하게)와 장식으로만. 장식 위치는 칸 좌표 해시(게임 rng를 쓰지 않는다).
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
            FxBlend.DarkBiome = bi >= 3;   // u0.15.0 심연(어두운 바이옴)만 가산 블렌드
            var set = WorldConfig.I.Tiles != null ? WorldConfig.I.Tiles.Get(bi) : null;
            // 바닥 타일맵
            var tm = parts.Floor;
            var tr = tm.GetComponent<TilemapRenderer>(); tr.sortingOrder = Coords.FLOOR_ORDER;
            TileBase[] tiles;
            var cartoon = ArtLib.IsCartoon;
            if (cartoon && set != null && set.CartoonFloors.Count > 0 && set.CartoonFloors.TrueForAll(t => t != null)) tiles = set.CartoonFloors.ToArray();
            else if (!cartoon && set != null && set.Floors.Count > 0 && set.Floors.TrueForAll(t => t != null)) tiles = set.Floors.ToArray();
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
            if (cartoon) PaperLayer(parts.Decor, bi);
            var wallSp = cartoon ? (set != null && set.CartoonWall != null ? set.CartoonWall : ArtLib.Code($"wall_b{bi}")) : set != null && set.Wall != null ? set.Wall : ArtLib.Code($"wall_b{bi}");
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

        /// <summary>종이 결 + 연필 장식 (바닥 바로 위, 개체 아래)</summary>
        void PaperLayer(Transform parent, int bi)
        {
            var map = w.Map;
            // 1) 종이 결: 밝은 종이 위에서만 보이는 옅은 반점 (빈 곳(검정) 위에서는 보이지 않게 알파만)
            var paper = ArtLib.Paper(bi);
            var grain = GrainSprite(paper);
            var go = new GameObject("PaperGrain"); go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = grain; sr.drawMode = SpriteDrawMode.Tiled;
            var c0 = Coords.Tile(0, map.Height); var c1 = Coords.Tile(map.Width, 0); var c2 = Coords.Tile(0, 0); var c3 = Coords.Tile(map.Width, map.Height);
            float minX = Mathf.Min(c0.x, c1.x, c2.x, c3.x), maxX = Mathf.Max(c0.x, c1.x, c2.x, c3.x), minY = Mathf.Min(c0.y, c1.y, c2.y, c3.y), maxY = Mathf.Max(c0.y, c1.y, c2.y, c3.y);
            go.transform.position = new Vector3((minX + maxX) / 2, (minY + maxY) / 2, 0);
            sr.size = new Vector2(maxX - minX + 2, maxY - minY + 2);
            sr.sortingOrder = Coords.FLOOR_ORDER + 1;
            PaperCount = 1;
            // 2) 연필 균열·얼룩 (칸 좌표 해시로 3%)
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    if (!w.ViewFloor(x, y)) continue;
                    var h = (uint)(x * 73856093 ^ y * 19349663 ^ (bi + 1) * 83492791); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                    var r = h % 1000;
                    if (r >= 30) continue;
                    var kind = r < 12 ? "crack" : "stain";
                    var d = new GameObject(kind); d.transform.SetParent(parent, false);
                    var ds = d.AddComponent<SpriteRenderer>(); ds.sprite = ArtLib.InkDecor(kind, (int)(h >> 8) % 4);
                    d.transform.position = Coords.Tile(x, y); ds.sortingOrder = Coords.FLOOR_ORDER + 2;
                    if (((h >> 4) & 1) == 1) ds.flipX = true;
                    PaperCount++;
                }
        }
        public int PaperCount;
        [ResetOnPlay] static Sprite grainSp; [ResetOnPlay] static Texture2D grainFor;
        static Sprite GrainSprite(Texture2D paper)
        {
            if (grainSp != null && grainFor == paper) return grainSp;
            var src = paper.GetPixels32(); var o = new Color32[src.Length];
            for (int i = 0; i < src.Length; i++) { var v = src[i].g; var a = Mathf.Clamp((236 - v) * 6, 0, 120); o[i] = new Color32(70, 70, 70, (byte)a); }
            var t = new Texture2D(paper.width, paper.height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "paperGrain" };
            t.SetPixels32(o); t.Apply(false, true);
            grainSp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), Coords.PPU * 2, 0, SpriteMeshType.FullRect);
            grainFor = paper; return grainSp;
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
