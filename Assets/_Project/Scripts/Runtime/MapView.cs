// World.renderMap · fadeWalls 이식: 바닥 = Isometric Tilemap(칸 1×0.5), 벽·장식 = 칸마다 SpriteRenderer(깊이 정렬·반투명이 필요).
// u0.14.0 카툰: 바닥은 종이 — 경계선 없는 종이 칸 + 그 위에 이음새 없는 종이 결(반복 텍스처) + 연필 균열·얼룩 장식.
//   바이옴 차이는 종이 색조(아주 약하게)와 장식으로만. 장식 위치는 칸 좌표 해시(게임 rng를 쓰지 않는다).
// u0.19.0 (docs/art/style-guide.md): 낮은 벽(이웃 벽 쪽 테 없음 → 한 덩어리, 이음새 4칸에 1번, 가림 = 선만), 맵 바깥 = 진한 종이 + 연필 빗금,
//   바닥 가장자리 번짐, 균열 화면당 3~5개, 장식 소품은 띄엄띄엄(방당 3 정도) + 회색 톤. 값은 InkStyle.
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
        readonly Dictionary<SpriteRenderer, int> wallKind = new Dictionary<SpriteRenderer, int>();   // u0.19.0 잉크 벽: mask | seam<<4 (가림 때 선만 그림으로 바꾼다)
        bool inkWalls; int biome;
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
            biome = bi;
            if (cartoon) { PaperLayer(parts.Decor, bi); OutsideLayer(parts.Decor); }
            inkWalls = cartoon && (set == null || set.CartoonWall == null) && !ArtLib.HasOverride($"wall_b{bi}");
            var wallSp = cartoon ? (set != null && set.CartoonWall != null ? set.CartoonWall : ArtLib.Code($"wall_b{bi}")) : set != null && set.Wall != null ? set.Wall : ArtLib.Code($"wall_b{bi}");
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    if (!w.ViewWall(x, y)) continue;
                    var sp = wallSp; int kind = 0;
                    if (inkWalls)
                    {
                        int mask = (w.ViewWall(x - 1, y) ? 1 : 0) | (w.ViewWall(x, y - 1) ? 2 : 0) | (w.ViewWall(x + 1, y) ? 4 : 0) | (w.ViewWall(x, y + 1) ? 8 : 0);
                        bool seam = (x + y) % InkStyle.WallSeamEvery == 0;
                        kind = mask | (seam ? 16 : 0);
                        sp = ArtLib.InkWall(bi, mask, seam, false);
                    }
                    var sr = Make(prefabs, "Wall", parts.Walls, $"w{x}_{y}", sp, Coords.Tile(x, y), Coords.OrderAt(x, y, 0.4));
                    if (cartoon) sr.color = InkStyle.WallTint;   // u0.20.0 벽은 회색으로 가라앉힌다
                    walls[y * map.Width + x] = sr; if (inkWalls) wallKind[sr] = kind;
                }
            WallCount = walls.Count;
            // 장식 (u0.19.0 카툰: 서로 InkStyle.DecorSpacing칸 안에는 하나만 + 회색 톤)
            var kept = new List<Decoration>();
            foreach (var d in w.Decorations)
            {
                if (cartoon)
                {
                    bool near = false; foreach (var k in kept) if (System.Math.Max(System.Math.Abs(k.X - d.X), System.Math.Abs(k.Y - d.Y)) < InkStyle.DecorSpacing) { near = true; break; }
                    if (near) continue;
                }
                kept.Add(d);
                var dr = Make(prefabs, "Decor", parts.Decor, d.Id, ArtLib.Code($"decor_{d.Id}"), Coords.Tile(d.X, d.Y), Coords.OrderAt(d.X, d.Y, 0.3));
                if (cartoon) dr.color = InkStyle.DecorTint;
            }
            DecorCount = kept.Count;
        }
        public int DecorCount, EdgeCount;

        /// <summary>u0.19.0 맵 바깥: 진한 종이(카메라 바탕) 위 연필 빗금 한 장 + 바닥 가장자리 번짐(바닥·벽 칸의 바깥 테두리에 부드러운 종이 원판)</summary>
        void OutsideLayer(Transform parent)
        {
            var map = w.Map;
            var go = new GameObject("OutsideHatch"); go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = ArtLib.OutsideHatch(); sr.drawMode = SpriteDrawMode.Tiled;
            var c = (Coords.Tile(0, 0) + Coords.Tile(map.Width, map.Height)) / 2;
            go.transform.position = new Vector3(c.x, c.y, 0);
            var span = (map.Width + map.Height) * 0.75f + 40;
            sr.size = new Vector2(span, span); sr.sortingOrder = InkStyle.Outside; sr.color = new Color(1, 1, 1, 0.55f);
            // 가장자리 번짐: 바닥/벽 칸 중 이웃에 빈 칸이 있는 칸
            var disc = ArtLib.SoftDisc(); var paper = InkStyle.C(ArtLib.PaperTint($"floor_b{biome}_0"));
            bool In(int x, int y) => w.ViewFloor(x, y) || w.ViewWall(x, y);
            EdgeCount = 0;
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    if (!In(x, y)) continue;
                    if (In(x - 1, y) && In(x + 1, y) && In(x, y - 1) && In(x, y + 1)) continue;
                    var e = new GameObject("edge"); e.transform.SetParent(parent, false);
                    var es = e.AddComponent<SpriteRenderer>(); es.sprite = disc; es.color = paper; es.sortingOrder = InkStyle.FloorEdge;
                    e.transform.position = Coords.Tile(x, y); e.transform.localScale = new Vector3(2.6f, 1.3f, 1);
                    EdgeCount++;
                }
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
                    if (r >= InkStyle.FloorMarksPerMille) continue;   // u0.19.0 화면당 3~5개
                    var kind = r < InkStyle.FloorCracksPerMille ? "crack" : "stain";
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
            for (int i = 0; i < src.Length; i++) { var v = src[i].g; var a = Mathf.Clamp((236 - v) * 3, 0, 50); o[i] = new Color32(90, 86, 80, (byte)a); }   // u0.19.0 더 옅게 (종이 흰색이 주인공)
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
            var baseC = ArtLib.IsCartoon ? InkStyle.WallTint : Color.white;
            foreach (var sr in faded) if (sr) { sr.color = baseC; Ghost(sr, false); }
            faded.Clear();
            for (int dy = -1; dy <= 4; dy++)
                for (int dx = -1; dx <= 4; dx++)
                {
                    if (dx + dy < 1) continue;
                    if (walls.TryGetValue((py + dy) * w.Map.Width + (px + dx), out var sr))
                    {
                        // u0.19.0 잉크 벽: 면은 비우고 선만 (반투명) — 플레이어가 가려지지 않게
                        var a = Ghost(sr, true) ? 0.6f : 0.35f; sr.color = new Color(baseC.r, baseC.g, baseC.b, baseC.a * a);
                        faded.Add(sr);
                    }
                }
        }

        bool Ghost(SpriteRenderer sr, bool ghost)
        {
            if (!inkWalls || !wallKind.TryGetValue(sr, out var k)) return false;
            sr.sprite = ArtLib.InkWall(biome, k & 15, (k & 16) != 0, ghost); return true;
        }

        public void Destroy() { Object.Destroy(Root); }
    }
}
