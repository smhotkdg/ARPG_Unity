// 그림 불러오기: (1) 코드 그림(Game.Art.Textures — 웹 textures.ts 이식)을 Texture2D로 굽고
// (2) 동기화한 도트 그림(Assets/_Project/Art: 칩 몸체 아틀라스, 무기 32방향 회전본, 보조구)을 PNG+JSON에서 직접 잘라 Sprite로 만든다.
// 에셋 임포트 설정에 기대지 않으므로 에디터·빌드가 같은 픽셀을 쓴다 (빌드는 StreamingAssets/Art 사본).
using System.Collections.Generic;
using System.IO;
using Game.Art;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Runtime
{
    public static class ArtLib
    {
        static readonly Dictionary<string, Sprite> code = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Sprite> chibi = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Sprite[]> w32 = new Dictionary<string, Sprite[]>();
        static readonly Dictionary<string, Sprite> flat = new Dictionary<string, Sprite>();
        static Material spriteMat;
        public static JObject ChibiMeta, Weapons32, Anchors;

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

        /// <summary>기본 스프라이트 재질 (URP 2D 기본) — LineRenderer 등에 쓴다</summary>
        public static Material SpriteMat
        {
            get
            {
                if (spriteMat == null) { var go = new GameObject("tmp"); spriteMat = go.AddComponent<SpriteRenderer>().sharedMaterial; Object.Destroy(go); }
                return spriteMat;
            }
        }

        static Texture2D Tex(int w, int h, byte[] rgbaBottomUp)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.LoadRawTextureData(rgbaBottomUp); t.Apply(false, true);
            return t;
        }
        static Texture2D Png(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.LoadImage(File.ReadAllBytes(path)); t.filterMode = FilterMode.Point;
            return t;
        }

        /// <summary>코드 그림 (키 = 웹 텍스처 키). 피벗은 웹 setOrigin 값</summary>
        public static Sprite Code(string key)
        {
            if (code.TryGetValue(key, out var s)) return s;
            var d = Textures.Get(key);
            if (d == null) { code[key] = null; return null; }
            var c = Textures.Render(d);
            var t = Tex(d.W, d.H, c.ToBytes(flipY: true)); t.name = key;
            s = Sprite.Create(t, new Rect(0, 0, d.W, d.H), new Vector2((float)d.PivotX, 1 - (float)d.PivotY), Coords.PPU, 0, SpriteMeshType.FullRect);
            s.name = key; code[key] = s;
            return s;
        }

        public static void EnsureBiome(double depth)
        {
            var b = Game.Core.GameData.GetDepth(depth).Biome; var idx = (int)System.Math.Min(depth, 4) - 1;
            Textures.EnsureBiome(idx, b["floor"].ToObject<string[]>(), (string)b["wall"], (string)b["wallTop"], (string)b["accent"]);
        }

        // ---------------- 칩 몸체 ----------------
        public static void LoadChibi()
        {
            if (ChibiMeta != null) return;
            var dir = Path.Combine(ArtDir, "chibi");
            var json = JObject.Parse(File.ReadAllText(Path.Combine(dir, "chibi.json")));
            ChibiMeta = (JObject)json["meta"];
            var tex = Png(Path.Combine(dir, "chibi.png")); tex.name = "chibi";
            var foot = ChibiMeta["foot"]; double fx = (double)foot[0], fy = (double)foot[1];
            foreach (var p in ((JObject)json["frames"]).Properties())
            {
                var f = p.Value["frame"]; int x = (int)f["x"], y = (int)f["y"], w = (int)f["w"], h = (int)f["h"];
                var sp = Sprite.Create(tex, new Rect(x, tex.height - y - h, w, h), new Vector2((float)(fx / w), 1 - (float)(fy / h)), Coords.PPU, 0, SpriteMeshType.FullRect);
                sp.name = p.Name; chibi[p.Name] = sp;
            }
            Weapons32 = JObject.Parse(File.ReadAllText(Path.Combine(dir, "weapons32.json")));
            foreach (var p in Weapons32.Properties())
            {
                var path = Path.Combine(dir, p.Name + "_rot32.png"); if (!File.Exists(path)) continue;
                var t = Png(path); t.name = "wpn32_" + p.Name;
                int cell = (int)p.Value["cell"], dirs = (int)p.Value["dirs"], cols = t.width / cell;
                var arr = new Sprite[dirs];
                // 피벗 = 칸 왼쪽 위 (쥐는 점은 HandRigView가 위치로 맞춘다)
                for (int i = 0; i < dirs; i++) { int cx = i % cols, cy = i / cols; arr[i] = Sprite.Create(t, new Rect(cx * cell, t.height - (cy + 1) * cell, cell, cell), new Vector2(0, 1), Coords.PPU, 0, SpriteMeshType.FullRect); }
                w32[p.Name] = arr;
            }
            Anchors = (JObject)Game.Core.Db.Raw("weaponAnchors");
        }
        public static Sprite Chibi(string key) { LoadChibi(); return chibi.TryGetValue(key, out var s) ? s : null; }
        public static Sprite[] Weapon32(string id) { LoadChibi(); return id != null && w32.TryGetValue(id, out var s) ? s : null; }
        /// <summary>무기 평면 그림·보조구 (weapons/&lt;id&gt;.png). 피벗 = 왼쪽 위</summary>
        public static Sprite Flat(string id)
        {
            if (id == null) return null;
            if (flat.TryGetValue(id, out var s)) return s;
            var path = Path.Combine(ArtDir, "weapons", id + ".png");
            if (!File.Exists(path)) { flat[id] = null; return null; }
            var t = Png(path); t.name = id;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0, 1), Coords.PPU, 0, SpriteMeshType.FullRect);
            flat[id] = s; return s;
        }
    }
}
