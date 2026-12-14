// 그림 불러오기: (1) 코드 그림(Game.Art.Textures — 웹 textures.ts 이식)을 Texture2D로 굽고
// (2) 동기화한 도트 그림(Assets/_Project/Art: 칩 몸체 아틀라스, 무기 32방향 회전본, 보조구)을 PNG+JSON에서 직접 잘라 Sprite로 만든다.
// 에셋 임포트 설정에 기대지 않으므로 에디터·빌드가 같은 픽셀을 쓴다 (빌드는 StreamingAssets/Art 사본).
// u0.14.0 그림 스타일(WorldConfig.ArtStyle): Pixel / Cartoon(흑백 잉크 낙서풍, 기본).
//   찾는 순서: Overrides → (Cartoon) Art/Cartoon/**/<키>.png → 구운 그림 → 코드 그림.
//   Cartoon인데 카툰 그림이 없으면 기존 그림을 4배로 부드럽게 키우고(EPX×2) 월드 그림은 잉크 필터(흑·백·회색 + 펜 외곽선 + 빗금)를 건다.
//   카툰 그림 크기는 같은 키의 도트 그림 크기에 맞춘다(월드 단위 그대로). 다르게 하려면 옆 .json에 "scale".
using System;
using Game.Core;
using System.Collections.Generic;
using System.IO;
using Game.Art;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Runtime
{
    public enum ArtStyleKind { Pixel, Cartoon }

    public static class ArtLib
    {
        [ResetOnPlay] static Dictionary<string, Sprite> code = new Dictionary<string, Sprite>();
        [ResetOnPlay] static Dictionary<string, Sprite> chibi = new Dictionary<string, Sprite>();
        [ResetOnPlay] static Dictionary<string, Sprite[]> w32 = new Dictionary<string, Sprite[]>();
        [ResetOnPlay] static Dictionary<string, Sprite> flat = new Dictionary<string, Sprite>();
        [ResetOnPlay] static Dictionary<string, Sprite> cartoon = new Dictionary<string, Sprite>();
        static Dictionary<string, string> cartoonIndex;
        public static JObject ChibiMeta, Weapons32, Anchors;

        // ---------------- 스타일 ----------------
        [Game.Core.KeepOnReload, ResetOnPlay] static ArtStyleKind? style;   // 플레이 시작 = WorldConfig 기본값
        /// <summary>지금 그림 스타일 (처음엔 WorldConfig.ArtStyle)</summary>
        public static ArtStyleKind Style { get { if (style == null) style = WorldConfig.I.ArtStyle; return style.Value; } }
        public static bool IsCartoon => Style == ArtStyleKind.Cartoon;
        /// <summary>업스케일 배율: 카툰 4 (PPU 256), 도트 1 (PPU 64)</summary>
        public static int Up => IsCartoon ? 4 : 1;
        public static float PPU => Coords.PPU * Up;
        [field: ResetOnPlay] public static event Action StyleChanged;   // 구독자는 Start에서 다시 구독, OnDestroy에서 푼다
        public static void SetStyle(ArtStyleKind s) { style = s; ClearAll(); StyleChanged?.Invoke(); }
        /// <summary>모든 그림 캐시를 비운다 (스타일 전환·카툰 그림 다시 처리 뒤)</summary>
        /// <summary>u0.17.1 플레이 시작: 나머지(색인·메타)도 비운다 (필드는 PlaySession이 먼저 비움)</summary>
        [ResetOnPlay] static void ResetOnPlay() { ClearAll(); overrideTex.Clear(); }
        public static void ClearAll() { SpriteTop.Clear(); FxSheets.Clear(); Game.Runtime.CartoonBody.Clear(); CartoonOverlay.Clear(); code.Clear(); chibi.Clear(); w32.Clear(); flat.Clear(); cartoon.Clear(); cartoonIndex = null; ChibiMeta = null; cwpn.Clear(); paperTex = null; paperFor = -1; }

        public static string ArtDir
        {
            get
            {
#if UNITY_EDITOR
                return Path.Combine(Application.dataPath, "_Project", "Art");
#else
                return Path.Combine(Application.streamingAssetsPath, "Art");
#endif
            }
        }

        /// <summary>기본 스프라이트 재질 (URP 2D 기본) — LineRenderer·메시 연출에 쓴다 (WorldConfig.SpriteMaterial)</summary>
        public static Material SpriteMat => WorldConfig.I.SpriteMaterial;
        static FilterMode Filter => IsCartoon ? FilterMode.Bilinear : FilterMode.Point;

        static Texture2D Tex(int w, int h, byte[] rgbaBottomUp)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = Filter, wrapMode = TextureWrapMode.Clamp };
            t.LoadRawTextureData(rgbaBottomUp); t.Apply(false, true);
            return t;
        }
        static Texture2D Tex(Img i) => Tex(i.W, i.H, i.ToBottomUp());
        static Texture2D Png(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = Filter, wrapMode = TextureWrapMode.Clamp };
            t.LoadImage(File.ReadAllBytes(path)); t.filterMode = Filter;
            return t;
        }
        static Img ReadImg(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(path));
            var img = Img.FromBottomUp(t.width, t.height, ToRgba(t));
            if (Application.isPlaying) UnityEngine.Object.Destroy(t); else UnityEngine.Object.DestroyImmediate(t); return img;
        }
        static byte[] ToRgba(Texture2D t)
        {
            var c = t.GetPixels32(); var b = new byte[c.Length * 4];
            for (int i = 0; i < c.Length; i++) { b[i * 4] = c[i].r; b[i * 4 + 1] = c[i].g; b[i * 4 + 2] = c[i].b; b[i * 4 + 3] = c[i].a; }
            return b;
        }

        // ---------------- 키 분류 (잉크 필터를 걸 월드 그림) ----------------
        static HashSet<string> FX_KEYS = new HashSet<string> { "arrow", "beam", "bullet", "disc", "fragment", "globe", "glow", "guard_arc", "player_arrow", "portal", "px", "ring", "shard", "slash", "spark", "streak", "gold" };
        /// <summary>월드 그림(흑백 규칙)인가 — 이펙트·투사체·포탈·금화는 색을 그대로 둔다</summary>
        public static bool IsWorldKey(string key) => !FX_KEYS.Contains(key);
        static HashSet<string> SCRIBBLE_KEYS = new HashSet<string> { "decor_vines", "decor_roots" };

        /// <summary>그림 키 → 스프라이트. 찾는 순서 (u0.14.0):
        /// 1) Art/Overrides/&lt;키&gt;.png  2) (Cartoon) Art/Cartoon/**/&lt;키&gt;.png  3) Generated/Textures/&lt;키&gt;.png  4) 코드 그림.
        /// Cartoon에서 3)·4)는 부드럽게 4배 + (월드 그림이면) 잉크 필터</summary>
        public static Sprite Code(string key)
        {
            if (UnityCache.CacheGet(code, key, out var s)) return s;
            if (key.StartsWith("ifx_")) { s = InkFxSprite(key); code[key] = s; return s; }
            var d = Textures.Get(key);
            if (!IsCartoon)
            {
                s = FromFile(key, OverridePath(key), d) ?? FromFile(key, GeneratedPath(key), d);
                if (s == null && d != null)
                {
                    var c = Textures.Render(d);
                    var t = Tex(d.W, d.H, c.ToBytes(flipY: true)); t.name = key;
                    s = Sprite.Create(t, new Rect(0, 0, d.W, d.H), new Vector2((float)d.PivotX, 1 - (float)d.PivotY), Coords.PPU, 0, SpriteMeshType.FullRect);
                    s.name = key;
                }
            }
            else s = CartoonCode(key, d);
            code[key] = s;
            return s;
        }

        static Sprite CartoonCode(string key, TexDef d)
        {
            // 1) Overrides (사용자 그림) — 흑백이 아니면 월드 그림은 잉크로
            if (File.Exists(OverridePath(key)))
            {
                var img = ReadImg(OverridePath(key)); var pv = PivotOf(OverridePath(key), key, d);
                return Make(key, Inkify(key, CartoonSheet.Smooth4x(img), true), pv.x, pv.y, Coords.PPU * 4);
            }
            // 2) 카툰 그림
            var cs = CartoonSprite(key, d != null ? d.H / (double)Coords.PPU : (double?)null); if (cs != null) return cs;
            // 3)·4) 기존 그림 → 부드럽게 키우기 (특별한 키는 잉크 코드 그림)
            var ink = InkCode(key); if (ink != null) return ink;
            if (d == null && !File.Exists(GeneratedPath(key))) return null;
            int W = (d?.W ?? 32) * 4, H = (d?.H ?? 32) * 4; double px = d?.PivotX ?? 0.5, py = d?.PivotY ?? 0.5;
            Img outImg = null;
            var seed = StableHash(key);
            if (key == "shadow") outImg = InkArt.HatchEllipse(W, H, 7, 2.2);
            else if (key.StartsWith("wall")) outImg = InkArt.Wall(W, H, W / 2, seed);
            else if (key.StartsWith("floor")) outImg = PaperDiamond(W, H, key);
            else if (SCRIBBLE_KEYS.Contains(key)) outImg = InkArt.Scribble(W, H, seed);
            if (outImg == null)
            {
                Img src;
                if (File.Exists(GeneratedPath(key))) src = ReadImg(GeneratedPath(key));
                else { var c = Textures.Render(d); src = new Img(d.W, d.H, c.ToBytes()); }
                outImg = Inkify(key, CartoonSheet.Smooth4x(src), false);
            }
            return Make(key, outImg, px, py, Coords.PPU * 4);
        }
        /// <summary>u0.18.0 스킬 오브젝트 그림 (두 스타일 공통 — 흑백이라 InkTint가 원소 색으로 물들인다). Overrides가 있으면 그것</summary>
        static Sprite InkFxSprite(string key)
        {
            var g = InkFxArt.Get(key, StableHash(key));
            if (File.Exists(OverridePath(key)))
            {
                var img = ReadImg(OverridePath(key));
                return Make(key, img, g?.px ?? 0.5, g?.py ?? 0.5, Coords.PPU * 4);
            }
            return g == null ? null : Make(key, g.Value.img, g.Value.px, g.Value.py, Coords.PPU * 4);
        }
        /// <summary>u0.15.0 잉크 이펙트 전용 코드 그림 (도트 그림이 없는 키): 바닥 얼룩·적 경고 빗금 원판·사슬 고리</summary>
        static Sprite InkCode(string key)
        {
            if (key.StartsWith("ink_splat_")) return Make(key, InkArt.Splat(192, StableHash(key)), 0.5, 0.5, Coords.PPU * 4);
            if (key == "hatch_disc") return Make(key, InkArt.HatchDisc(512, 256), 0.5, 0.5, Coords.PPU * 4);
            if (key == "ink_dot") return Make(key, InkArt.InkDot(40), 0.5, 0.5, Coords.PPU * 4);
            if (key == "chain_link") return Make(key, InkArt.ChainLink(64, 40), 0.5, 0.5, Coords.PPU * 4);
            return null;
        }
        /// <summary>검은 펜 외곽선을 두르는 이펙트 그림 (흰 그림 + 원소 색 물들이기 = 진한 색 + 검은 테). 부드러운 빛·원판은 넣지 않는다</summary>
        static HashSet<string> OUTLINE_FX = new HashSet<string> { "spark", "slash", "shard", "streak", "arrow", "bullet", "fragment", "player_arrow", "guard_arc" };
        public static bool IsOutlinedFx(string key) => OUTLINE_FX.Contains(key);
        static Img Inkify(string key, Img up, bool userArt)
        {
            if (!IsWorldKey(key)) return OUTLINE_FX.Contains(key) && !userArt ? InkArt.OutlineFx(up) : up;
            if (userArt && InkArt.IsGrayscale(up)) return up;
            return InkArt.InkFilter(up);
        }
        static Sprite Make(string key, Img img, double px, double py, float ppu)
        {
            var t = Tex(img); t.name = key;
            var s = Sprite.Create(t, new Rect(0, 0, img.W, img.H), new Vector2((float)px, 1 - (float)py), ppu, 0, SpriteMeshType.FullRect);
            s.name = key; return s;
        }
        /// <summary>종이 칸 (바닥 타일 대체): 경계선 없는 단색 종이 마름모. 바이옴 색조는 아주 약하게.
        /// u0.19.0 투명 픽셀도 종이 색(알파 0)으로 채운다 — 검정이면 필터링 때 칸 테두리에 점선 마름모가 비쳤다</summary>
        public static Img PaperTile(int w, int h, string key) => PaperDiamond(w, h, key);
        static Img PaperDiamond(int w, int h, string key)
        {
            var o = new Img(w, h); var tint = PaperTint(key);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // 칸 경계에 틈·선이 보이지 않게 마름모를 넉넉히 넓게 (이웃 칸과 같은 색으로 겹친다)
                    var i = (y * w + x) * 4; o.Px[i] = (byte)(tint >> 16); o.Px[i + 1] = (byte)(tint >> 8); o.Px[i + 2] = (byte)tint;
                    o.Px[i + 3] = Math.Abs(x + 0.5 - w / 2.0) / (w / 2.0) + Math.Abs(y + 0.5 - h / 2.0) / (h / 2.0) > 1.3 ? (byte)0 : (byte)255;
                }
            return o;
        }
        /// <summary>바이옴 종이 색 (u0.19.0 스타일 규칙 종이 #F4F1EA + 아주 약한 색조): floor_b&lt;n&gt;_*</summary>
        public static uint PaperTint(string key)
        {
            int b = 0; if (key.StartsWith("floor_b") && key.Length > 7) int.TryParse(key.Substring(7, 1), out b);
            switch (b) { case 1: return 0xEEF0EC; case 2: return 0xF0F0E6; case 3: return 0xEDEAEE; default: return InkStyle.Paper; }
        }
        public static bool HasOverride(string key) => File.Exists(OverridePath(key));

        // ---------------- u0.19.0 월드 단순화 그림 ----------------
        /// <summary>낮은 벽 (InkStyle.WallHeightK), 이웃 벽 쪽 테는 안 그림. 키 inkwall_&lt;mask&gt;_&lt;seam&gt;_&lt;ghost&gt;_b&lt;바이옴&gt;</summary>
        public static Sprite InkWall(int biome, int mask, bool seam, bool ghost)
        {
            var key = $"inkwall_{mask}_{(seam ? 1 : 0)}_{(ghost ? 1 : 0)}_b{biome}";
            if (code.TryGetValue(key, out var s) && s != null) return s;
            const int W = Textures.TILE_W * 4, TH = Textures.TILE_H * 4; int fh = (int)Math.Round(Textures.WALL_H * 4 * InkStyle.WallHeightK); int H = TH + fh;
            var img = InkArt.WallInk(W, H, TH, mask, seam, ghost, 4.5, PaperTint($"floor_b{biome}_0"), 7 + mask * 31 + biome);
            s = Make(key, img, 0.5, (H - TH / 2.0) / H, Coords.PPU * 4);
            code[key] = s; return s;
        }
        /// <summary>맵 바깥 연필 빗금 (반복 타일)</summary>
        public static Sprite OutsideHatch()
        {
            const string key = "ink_outside_hatch";
            if (code.TryGetValue(key, out var s) && s != null) return s;
            s = Make(key, InkArt.OutsideHatch(256, 4242), 0.5, 0.5, Coords.PPU * 2); code[key] = s; return s;
        }
        /// <summary>부드러운 원판 (rim = 잉크 테 있는 것: 플레이어 발밑 원)</summary>
        public static Sprite SoftDisc(bool rim = false)
        {
            var key = rim ? "ink_soft_disc_rim" : "ink_soft_disc";
            if (code.TryGetValue(key, out var s) && s != null) return s;
            s = Make(key, InkArt.SoftDisc(128, rim ? 0.7 : 0.45, rim ? 1 : 0), 0.5, 0.5, Coords.PPU * 2); code[key] = s; return s;
        }
        /// <summary>u0.19.1 종이 꼬리표 (라벨 바탕): 종이 + 1px 잉크 테, 9칸 늘이기(테 4px). 피벗 = 왼쪽 가운데, 1px = 웹 1px</summary>
        public static Sprite PaperTag()
        {
            const string key = "ink_paper_tag";
            if (code.TryGetValue(key, out var s) && s != null) return s;
            const int W = 16, H = 12;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = key };
            var paper = InkStyle.C(InkStyle.Paper); var ink = InkStyle.C(InkStyle.Ink); var px = new Color[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                var edge = x == 0 || y == 0 || x == W - 1 || y == H - 1;
                var corner = (x == 0 || x == W - 1) && (y == 0 || y == H - 1);
                px[y * W + x] = corner ? new Color(ink.r, ink.g, ink.b, 0.35f) : edge ? ink : paper;
            }
            t.SetPixels(px); t.Apply(false, false);
            s = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0, 0.5f), Coords.PPU, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
            s.name = key; code[key] = s; return s;
        }
        static int StableHash(string s) { unchecked { int h = 17; foreach (var ch in s) h = h * 31 + ch; return h & 0x7fffffff; } }

        /// <summary>이 키가 어디서 왔나 (갤러리·도구용): override · cartoon · generated · code · none</summary>
        public static string SourceOf(string key) => File.Exists(OverridePath(key)) ? "override" : IsCartoon && CartoonPath(key) != null ? "cartoon" : File.Exists(GeneratedPath(key)) ? "generated" : Textures.Get(key) != null ? "code" : "none";
        public static string OverrideDir => Path.Combine(ArtDir, "Overrides");
        public static string PlaceholderDir => Path.Combine(ArtDir, "Placeholders");
        public static string CartoonDir => Path.Combine(ArtDir, "Cartoon");
        static string OverridePath(string key) => Path.Combine(OverrideDir, key + ".png");
        [ResetOnPlay] static Dictionary<string, Texture2D> overrideTex = new Dictionary<string, Texture2D>();
        /// <summary>u0.16.0 Art/Overrides/&lt;키&gt;.png 텍스처 (없으면 null) — 유물 아이콘 relic_&lt;id&gt; 등</summary>
        public static Texture2D OverrideTexture(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (UnityCache.CacheGet(overrideTex, key, out var t)) return t;
            var p = OverridePath(key);
            t = File.Exists(p) ? Png(p) : null;
            overrideTex[key] = t; return t;
        }
        static string GeneratedPath(string key)
        {
#if UNITY_EDITOR
            return Path.Combine(Application.dataPath, "_Project", "Generated", "Textures", key + ".png");
#else
            return Path.Combine(Application.streamingAssetsPath, "Generated", "Textures", key + ".png");
#endif
        }
        static (double x, double y) PivotOf(string path, string key, TexDef d)
        {
            double px = d?.PivotX ?? 0.5, py = d?.PivotY ?? 0.5;
            foreach (var jp in new[] { Path.ChangeExtension(path, ".json"), Path.Combine(PlaceholderDir, key + ".json") })
            {
                if (!File.Exists(jp)) continue;
                try { var j = JObject.Parse(File.ReadAllText(jp)); if (j["pivot"] is JArray pv) { px = (double)pv[0]; py = (double)pv[1]; break; } }
                catch (Exception e) { Debug.LogWarning($"[Art] {jp}: {e.Message}"); }
            }
            return (px, py);
        }
        /// <summary>PNG 파일 → 스프라이트. 피벗: 옆 .json(pivot [x,y] 비율, 왼쪽 위 기준) → Placeholders .json → 코드 그림 피벗 → 가운데</summary>
        static Sprite FromFile(string key, string path, TexDef d)
        {
            if (!File.Exists(path)) return null;
            var t = Png(path); t.name = key;
            var pv = PivotOf(path, key, d);
            var sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2((float)pv.x, 1 - (float)pv.y), Coords.PPU, 0, SpriteMeshType.FullRect);
            sp.name = key; return sp;
        }
        /// <summary>그림 캐시를 비운다 (Overrides PNG를 바꾼 뒤 — 다음에 만드는 것부터)</summary>
        public static void ClearCache() { Game.Runtime.CartoonBody.Clear(); CartoonOverlay.Clear(); FxSheets.Clear(); code.Clear(); cartoon.Clear(); cartoonIndex = null; overrideTex.Clear(); }

        // ---------------- 카툰 그림 (Art/Cartoon/<분류>/<키>.png + .json) ----------------
        static string CartoonPath(string key)
        {
            if (cartoonIndex == null)
            {
                cartoonIndex = new Dictionary<string, string>();
                if (Directory.Exists(CartoonDir))
                    foreach (var f in Directory.GetFiles(CartoonDir, "*.png", SearchOption.AllDirectories)) cartoonIndex[Path.GetFileNameWithoutExtension(f)] = f;
            }
            return cartoonIndex.TryGetValue(key, out var p) ? p : null;
        }
        public static bool HasCartoon(string key) => CartoonPath(key) != null;
        /// <summary>u0.17.2 카툰 그림 픽셀 (아이콘 합성용, 없으면 null)</summary>
        public static Img CartoonImage(string key) { var p = CartoonPath(key); return p == null ? null : ReadImg(p); }
        /// <summary>카툰 그림 하나. fitUnits = 맞출 높이(유닛, 도트 그림 높이) — 없으면 PPU 256 그대로. json: pivot·scale·ppu</summary>
        public static Sprite CartoonSprite(string key, double? fitUnits = null, string fitAxis = "h")
        {
            if (UnityCache.CacheGet(cartoon, key, out var s)) return s;
            var path = CartoonPath(key);
            if (path == null) { cartoon[key] = null; return null; }
            var t = Png(path); t.name = "cartoon_" + key;
            double px = 0.5, py = 1, scale = 1; double? ppu = null;
            var jp = Path.ChangeExtension(path, ".json");
            if (File.Exists(jp))
            {
                try
                {
                    var j = JObject.Parse(File.ReadAllText(jp));
                    if (j["pivot"] is JArray pv) { px = (double)pv[0]; py = (double)pv[1]; }
                    scale = (double?)j["scale"] ?? 1; ppu = (double?)j["ppu"];
                }
                catch (Exception e) { Debug.LogWarning($"[Art] {jp}: {e.Message}"); }
            }
            var size = fitAxis == "w" ? t.width : t.height;
            var P = ppu ?? (fitUnits.HasValue && fitUnits.Value > 0 ? size / fitUnits.Value : Coords.PPU * 4);
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2((float)px, 1 - (float)py), (float)(P / scale), 0, SpriteMeshType.FullRect);
            s.name = key; cartoon[key] = s; return s;
        }

        /// <summary>u0.16.2 PPU를 정해 만든 카툰 그림 (몸통 한 벌: 같은 PPU). 캐시 키에 PPU를 넣는다</summary>
        public static Sprite CartoonSpritePpu(string key, double ppu)
        {
            var ck = key + "@" + Math.Round(ppu, 3);
            if (UnityCache.CacheGet(cartoon, ck, out var s)) return s;
            var path = CartoonPath(key);
            if (path == null) { cartoon[ck] = null; return null; }
            var t = Png(path); t.name = "cartoon_" + key;
            double px = 0.5, py = 1;
            var jp = Path.ChangeExtension(path, ".json");
            if (File.Exists(jp)) { try { var j = JObject.Parse(File.ReadAllText(jp)); if (j["pivot"] is JArray pv) { px = (double)pv[0]; py = (double)pv[1]; } } catch (Exception e) { Debug.LogWarning($"[Art] {jp}: {e.Message}"); } }
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2((float)px, 1 - (float)py), (float)ppu, 0, SpriteMeshType.FullRect);
            s.name = key; cartoon[ck] = s; return s;
        }

        /// <summary>플레이어 몸통 카툰 프레임. u0.16.2: 몸통 세트(body_index.json)가 있으면 frame 0 = 대기 0번, 그 밖 = 걷기 순환. 없으면 옛 body_&lt;dir&gt;_&lt;0|1|2&gt; → null(칩 몸체)</summary>
        public static Sprite CartoonBody(string dir, int frame)
        {
            if (!IsCartoon) return null;
            var set = Game.Runtime.CartoonBody.Current;
            if (set != null)
            {
                if (frame == 0) return Game.Runtime.CartoonBody.Sprite(Game.Runtime.CartoonBody.RestKey(dir));
                var wn = set.Has("walk") ? set.Count(dir, "walk") : set.Count(dir, "default");
                var cyc = Game.Art.BodyFrames.WalkCycle(wn, set.Has("walk"));
                if (cyc.Length > 0) return Game.Runtime.CartoonBody.Sprite(set.Key(dir, set.Has("walk") ? "walk" : "default", cyc[(frame - 1) % cyc.Length]));
            }
            LoadChibi();
            var h = (double?)ChibiMeta?["height"]?[dir] ?? 40;
            return CartoonSprite($"body_{dir}_{frame}", h / Coords.PPU);
        }
        /// <summary>몬스터 카툰 프레임 (&lt;id&gt;_&lt;se|ne&gt;_&lt;0 대기|1 이동|2 공격&gt;). 크기는 도트 그림 높이에 맞춘다</summary>
        public static Sprite CartoonMonster(string id, string dir, int frame)
        {
            if (!IsCartoon) return null;
            var d = Textures.Get(id);
            return CartoonSprite($"{id}_{dir}_{frame}", d != null ? d.H / (double)Coords.PPU : (double?)null);
        }
        public static bool HasMonsterFrames(string id) => IsCartoon && HasCartoon($"{id}_se_0");
        /// <summary>손 카툰 그림 (hand_open · hand_fist · hand_grip · hand_point). 크기는 코드 주먹에 맞춘다</summary>
        public static Sprite CartoonHand(string pose)
        {
            if (!IsCartoon || pose == null) return null;
            var d = Textures.Get("hand_fist");
            return CartoonSprite("hand_" + pose, d != null ? d.H / (double)Coords.PPU * 1.3 : (double?)null);
        }

        public static void EnsureBiome(double depth)
        {
            var b = Game.Core.GameData.GetDepth(depth).Biome; var idx = (int)System.Math.Min(depth, 4) - 1;
            Textures.EnsureBiome(idx, b["floor"].ToObject<string[]>(), (string)b["wall"], (string)b["wallTop"], (string)b["accent"]);
        }

        // ---------------- 종이·장식 (Cartoon 바닥) ----------------
        [ResetOnPlay] static Texture2D paperTex; [ResetOnPlay(-1)] static int paperFor = -1;
        /// <summary>이음새 없는 종이 질감 (반복 텍스처, 바이옴별 색조). ArtSource/cartoon/tiles/paper_b&lt;n&gt;.png 가 처리돼 있으면 그것</summary>
        public static Texture2D Paper(int biome)
        {
            if (paperTex != null && paperFor == biome) return paperTex;
            var p = CartoonPath($"paper_b{biome}") ?? CartoonPath("paper");
            if (p != null) paperTex = Png(p);
            else { var img = InkArt.Paper(512, 1000 + biome, PaperTint($"floor_b{biome}_0"), 0.5); paperTex = new Texture2D(img.W, img.H, TextureFormat.RGBA32, false); paperTex.LoadRawTextureData(img.ToBottomUp()); paperTex.Apply(false, false); }
            paperTex.wrapMode = TextureWrapMode.Repeat; paperTex.filterMode = FilterMode.Bilinear; paperTex.name = "paper_b" + biome; paperFor = biome;
            return paperTex;
        }
        /// <summary>종이 위 장식: ink_crack_&lt;n&gt; · ink_stain_&lt;n&gt; · ink_scribble_&lt;n&gt; (카툰 그림이 있으면 그것)</summary>
        public static Sprite InkDecor(string kind, int n)
        {
            var key = $"ink_{kind}_{n}";
            if (UnityCache.CacheGet(code, key, out var s)) return s;
            s = CartoonSprite(key);
            if (s == null)
            {
                var seed = 7919 * n + StableHash(kind);
                var img = kind == "crack" ? InkArt.Crack(192, 96, seed) : kind == "stain" ? InkArt.Stain(160, 80, seed) : InkArt.Scribble(128, 112, seed);
                s = Make(key, img, 0.5, kind == "scribble" ? 0.85 : 0.5, Coords.PPU * 4);
            }
            code[key] = s; return s;
        }

        // ---------------- 칩 몸체 ----------------
        /// <summary>u0.13.0 플레이를 멈추면 실행 중 만든 텍스처가 지워진다 → 에디터 창(Hand Rig Editor)이 다시 읽게</summary>
        static bool ChibiGone() { foreach (var sp in chibi.Values) return !UnityCache.Alive(sp); return chibi.Count == 0; }
        /// <summary>시트 PNG 읽기: 카툰이면 부드럽게 4배 + 잉크</summary>
        static Texture2D SheetTex(string path, bool ink)
        {
            if (!IsCartoon) return Png(path);
            var up = CartoonSheet.Smooth4x(ReadImg(path));
            return Tex(ink ? InkArt.InkFilter(up) : up);
        }
        public static void LoadChibi()
        {
            if (ChibiMeta != null && !ChibiGone()) return;
            chibi.Clear(); w32.Clear(); flat.Clear();
            var dir = Path.Combine(ArtDir, "chibi");
            var json = JObject.Parse(File.ReadAllText(Path.Combine(dir, "chibi.json")));
            ChibiMeta = (JObject)json["meta"];
            var U = Up;
            var tex = SheetTex(Path.Combine(dir, "chibi.png"), true); tex.name = "chibi";
            var foot = ChibiMeta["foot"]; double fx = (double)foot[0], fy = (double)foot[1];
            int th = tex.height / U;
            foreach (var p in ((JObject)json["frames"]).Properties())
            {
                var f = p.Value["frame"]; int x = (int)f["x"], y = (int)f["y"], w = (int)f["w"], h = (int)f["h"];
                var sp = Sprite.Create(tex, new Rect(x * U, (th - y - h) * U, w * U, h * U), new Vector2((float)(fx / w), 1 - (float)(fy / h)), PPU, 0, SpriteMeshType.FullRect);
                sp.name = p.Name; chibi[p.Name] = sp;
            }
            Weapons32 = JObject.Parse(File.ReadAllText(Path.Combine(dir, "weapons32.json")));
            foreach (var p in Weapons32.Properties())
            {
                var path = Path.Combine(dir, p.Name + "_rot32.png"); if (!File.Exists(path)) continue;
                var t = SheetTex(path, true); t.name = "wpn32_" + p.Name;
                int cell = (int)p.Value["cell"], dirs = (int)p.Value["dirs"], tw = t.width / U, tH = t.height / U, cols = tw / cell;
                var arr = new Sprite[dirs];
                // 피벗 = 칸 왼쪽 위 (쥐는 점은 HandRigView가 위치로 맞춘다)
                for (int i = 0; i < dirs; i++) { int cx = i % cols, cy = i / cols; arr[i] = Sprite.Create(t, new Rect(cx * cell * U, (tH - (cy + 1) * cell) * U, cell * U, cell * U), new Vector2(0, 1), PPU, 0, SpriteMeshType.FullRect); }
                w32[p.Name] = arr;
            }
            Anchors = (JObject)Game.Core.Db.Raw("weaponAnchors");
        }
        public static Sprite Chibi(string key) { LoadChibi(); return UnityCache.CacheGet(chibi, key, out var s) ? s : null; }
        public static Sprite[] Weapon32(string id) { LoadChibi(); return id != null && UnityCache.CacheGet(w32, id, out var s) ? s : null; }
        /// <summary>무기 평면 그림·보조구 (weapons/&lt;id&gt;.png). 피벗 = 왼쪽 위</summary>
        public static Sprite Flat(string id)
        {
            if (id == null) return null;
            if (UnityCache.CacheGet(flat, id, out var s)) return s;
            var path = Path.Combine(ArtDir, "weapons", id + ".png");
            if (!File.Exists(path)) { flat[id] = null; return null; }
            var t = SheetTex(path, true); t.name = id;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0, 1), PPU, 0, SpriteMeshType.FullRect);
            flat[id] = s; return s;
        }

        // ---------------- 카툰 무기 (한 장 + 회전) ----------------
        public class CartoonWeaponArt { public Sprite Sprite; public Color Tint = Color.white; public Vector2 Grip, Tip; public Vector2? Support; public string Key; }
        [ResetOnPlay] static Dictionary<string, CartoonWeaponArt> cwpn = new Dictionary<string, CartoonWeaponArt>();
        /// <summary>카툰 무기 그림: relic_&lt;유물id&gt; → wpn_&lt;바탕id&gt; → 같은 무기 종류의 기본 그림 + 틴트(weaponAnchors.json cartoon).
        /// 그림은 손잡이가 왼쪽, 끝이 오른쪽(수평)이라고 본다. 쥐는 점·끝은 그림 비율(0~1) — 종류별 기본값, 그림별로 고칠 수 있다.
        /// 길이는 같은 무기의 도트 회전본 길이(lengthPx)에 맞춘다. 없으면 null → 도트 회전본(부드럽게 확대)</summary>
        public static CartoonWeaponArt CartoonWeapon(string baseId, string weaponType, string uniqueId, double lengthPx)
        {
            if (!IsCartoon) return null;
            var ck = $"{uniqueId}|{baseId}|{weaponType}";
            if (cwpn.TryGetValue(ck, out var a) && (a == null || UnityCache.Alive(a.Sprite))) return a;
            var C = Anchors?["cartoon"] as JObject ?? (Game.Core.Db.Raw("weaponAnchors")["cartoon"] as JObject);
            string key = null; Color tint = Color.white;
            if (uniqueId != null && HasCartoon("relic_" + uniqueId)) key = "relic_" + uniqueId;
            else if (baseId != null && HasCartoon("wpn_" + baseId)) key = "wpn_" + baseId;
            else if (weaponType != null && C?["typeKeys"]?[weaponType] is JToken tk && HasCartoon("wpn_" + (string)tk))
            {
                key = "wpn_" + (string)tk;
                if (baseId != null && C["tints"]?[baseId] is JToken tc) tint = Coords.Css((string)tc);
            }
            if (key == null) { cwpn[ck] = null; return null; }
            // 쥐는 점·끝 (비율): 그림별(grips.<키>) → 종류별(types.<무기 종류>) → 기본
            JToken g = C?["grips"]?[key] ?? C?["types"]?[weaponType] ?? C?["types"]?["default"];
            Vector2 V(JToken t, Vector2 def) => t is JArray arr ? new Vector2((float)(double)arr[0], (float)(double)arr[1]) : def;
            var grip = V(g?["grip"], new Vector2(0.15f, 0.5f)); var tip = V(g?["tip"], new Vector2(0.98f, 0.5f));
            Vector2? sup = g?["support"] is JArray ? V(g["support"], grip) : (Vector2?)null;
            var path = CartoonPath(key); var t = Png(path); t.name = "cartoon_" + key;
            // 길이 맞추기: (끝 − 쥐는 점) 폭이 도트 무기 길이(px)와 같게
            var spanPx = Math.Max(1, Math.Abs(tip.x - grip.x) * t.width);
            var ppu = (float)(spanPx / Math.Max(1, lengthPx) * Coords.PPU);
            var sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(grip.x, 1 - grip.y), ppu, 0, SpriteMeshType.FullRect);
            sp.name = key;
            a = new CartoonWeaponArt { Sprite = sp, Tint = tint, Grip = grip, Tip = tip, Support = sup, Key = key };
            cwpn[ck] = a; return a;
        }
        internal static void ClearWeapons() => cwpn.Clear();
    }
}
