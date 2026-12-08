// web TownScene.drawBackdrop: 베이스캠프 배경 — 모래 바닥 광장 + 모닥불 + 원정대원 + 천막 + 석관·항아리 + 포탈 (UI 뒤에 보인다)
// u0.12.0: 배경은 프리팹(World/Prefabs/TownBackdrop.prefab)이 원본 — 물건 위치·순서·색은 프리팹에서 옮긴다.
// 코드는 바닥 타일 채우기(마름모 광장, 가장자리 흐림)·비어 있는 그림 넣기·모닥불/포탈 깜빡임만 한다.
using System;
using Game.Core;
using Game.Runtime.UI;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Runtime
{
    public class TownBackdrop : ViewBase
    {
        public const double CX = 640, CY = 165;
        [SerializeField] Tilemap floor;
        [SerializeField] SpriteRenderer glow;
        [SerializeField] SpriteRenderer flame;
        [SerializeField] SpriteRenderer portal;
        [SerializeField] SpriteRenderer hero;
        [Optional, SerializeField] SpriteRenderer heroShadow, jar, sarcophagus;
        [Optional, SerializeField] GfxParts tent;
        [Tooltip("광장 반지름 (칸)")] [SerializeField] int radius = 7;

        public static TownBackdrop Create(Transform parent) => WorldConfig.I.Prefabs.Spawn("TownBackdrop", parent, "TownBackdrop").GetComponent<TownBackdrop>();
        static Vec T(double x, double y) { var p = Iso.TileToScreen(x, y); return new Vec(CX + p.X, CY + p.Y); }

        void Start() { Build(); }

        static void Art(SpriteRenderer sr, string key) { if (sr != null && sr.sprite == null) sr.sprite = ArtLib.Code(key); }

        void Build()
        {
            ArtLib.EnsureBiome(1);   // 사막 베이스캠프: 지하 1층 바이옴 바닥
            // 바닥: 타일 세트 바이옴 0 (없으면 코드 그림), 칸 (x,y) → 등각 칸 (−y, −x), 가장자리로 갈수록 흐리게
            var set = WorldConfig.I.Tiles != null ? WorldConfig.I.Tiles.Get(0) : null;
            TileBase[] tiles;
            if (set != null && set.Floors.Count > 0 && set.Floors.TrueForAll(t => t != null)) tiles = set.Floors.ToArray();
            else { tiles = new TileBase[4]; for (int i = 0; i < 4; i++) { var t = ScriptableObject.CreateInstance<Tile>(); t.sprite = ArtLib.Code($"floor_b0_{i}"); t.colliderType = Tile.ColliderType.None; tiles[i] = t; } }
            var R = radius;
            for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++)
            {
                if (Math.Abs(x) + Math.Abs(y) > R + 3) continue;
                var cell = new Vector3Int(-y, -x, 0);
                floor.SetTile(cell, tiles[(((x * 7 + y * 3) % 4) + 4) % 4 % tiles.Length]);
                floor.SetTileFlags(cell, TileFlags.None);
                floor.SetColor(cell, new Color(1, 1, 1, Mathf.Max(0.15f, 1 - (Math.Abs(x) + Math.Abs(y)) / (float)(R + 4))));
            }
            var want = Coords.Screen(CX, CY); var got = floor.GetCellCenterWorld(Vector3Int.zero);
            floor.transform.position += want - got;

            Art(glow, "disc"); Art(flame, "spark"); Art(portal, "portal"); Art(heroShadow, "shadow");
            if (hero != null && hero.sprite == null) hero.sprite = ArtLib.Chibi("idle_se_0") ?? ArtLib.Code("warrior");
            Art(jar, "decor_jar"); Art(sarcophagus, "decor_sarcophagus");
            if (tent != null)
            {
                // 원정대 천막 (삼각형 두 개) — 천막 위치 = 오브젝트 위치
                var tp = Coords.ToScreen(tent.transform.position);
                tent.transform.position = Vector3.zero;
                var g = new Gfx(tent, tent.Renderer.sortingOrder);
                g.FillTriangle(tp.X - 46, tp.Y, tp.X + 46, tp.Y, tp.X, tp.Y - 56, 0xb8a070, 1);
                g.FillTriangle(tp.X - 12, tp.Y, tp.X + 12, tp.Y, tp.X, tp.Y - 30, 0x8a7450, 1);
                g.Apply();
            }
        }

        void Update()
        {
            var t = Time.time;
            // 모닥불: 400ms 왕복 깜빡임, 불꽃 180ms 늘어남 · 포탈 900ms 숨쉬기 (web tweens)
            var a = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI / 0.4f);
            glow.color = Coords.Col(0xff8a2a, Mathf.Lerp(0.22f, 0.35f, a)); glow.transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 2.4f, a);
            var b = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI / 0.18f);
            flame.transform.localScale = new Vector3(2.2f, Mathf.Lerp(3, 3.6f, b), 1); flame.color = Coords.Col(0xffa040, Mathf.Lerp(1, 0.8f, b));
            FxBlend.Apply(portal);
            portal.color = new Color(1, 1, 1, Mathf.Lerp(0.7f, 1, 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI / 0.9f)));
        }

        /// <summary>카메라를 배경 가운데(웹 centerOn(640, 360))에 둔다</summary>
        public static void CenterCamera(CameraRig rig)
        {
            var p = Coords.Screen(640, 360); p.z = -10; rig.Snap(); rig.transform.position = p;
        }

        /// <summary>프리팹 만들 때 물건 위치 (웹 칸 좌표 → 화면) — 에디터 도구가 쓴다</summary>
        public static Vector3 At(double tx, double ty, double dyPx = 0) { var p = T(tx, ty); return Coords.Screen(p.X, p.Y + dyPx); }
    }
}
