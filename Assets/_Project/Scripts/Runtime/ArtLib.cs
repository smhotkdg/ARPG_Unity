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
        static Dictionary<string, Sprite> code = new Dictionary<string, Sprite>();
        static Dictionary<string, Sprite> chibi = new Dictionary<string, Sprite>();
        static Dictionary<string, Sprite[]> w32 = new Dictionary<string, Sprite[]>();
        static Dictionary<string, Sprite> flat = new Dictionary<string, Sprite>();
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

        /// <summary>기본 스프라이트 재질 (URP 2D 기본) — LineRenderer·메시 연출에 쓴다 (WorldConfig.SpriteMaterial)</summary>
        public static Material SpriteMat => WorldConfig.I.SpriteMaterial;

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

        /// <summary>그림 키 → 스프라이트. 찾는 순서 (u0.12.0):
        /// 1) Art/Overrides/&lt;키&gt;.png (사용자 그림, 피벗 = 같은 이름 .json 또는 Placeholders/&lt;키&gt;.json 또는 코드 그림 피벗)
        /// 2) Generated/Textures/&lt;키&gt;.png (구워 둔 그림)  3) 코드 그림 (Game.Art.Textures — 웹 textures.ts)</summary>
        public static Sprite Code(string key)
        {
            if (code.TryGetValue(key, out var s)) return s;
            var d = Textures.Get(key);
            s = FromFile(key, OverridePath(key), d) ?? FromFile(key, GeneratedPath(key), d);
            if (s == null && d != null)
            {
                var c = Textures.Render(d);
                var t = Tex(d.W, d.H, c.ToBytes(flipY: true)); t.name = key;
                s = Sprite.Create(t, new Rect(0, 0, d.W, d.H), new Vector2((float)d.PivotX, 1 - (float)d.PivotY), Coords.PPU, 0, SpriteMeshType.FullRect);
                s.name = key;
            }
            code[key] = s;
            return s;
        }
        /// <summary>이 키가 어디서 왔나 (갤러리·도구용): override · generated · code · none</summary>
        public static string SourceOf(string key) => File.Exists(OverridePath(key)) ? "override" : File.Exists(GeneratedPath(key)) ? "generated" : Textures.Get(key) != null ? "code" : "none";
        public static string OverrideDir => Path.Combine(ArtDir, "Overrides");
        public static string PlaceholderDir => Path.Combine(ArtDir, "Placeholders");
        static string OverridePath(string key) => Path.Combine(OverrideDir, key + ".png");
        static string GeneratedPath(string key)
        {
#if UNITY_EDITOR
            return Path.Combine(Application.dataPath, "_Project", "Generated", "Textures", key + ".png");
#else
            return Path.Combine(Application.streamingAssetsPath, "Generated", "Textures", key + ".png");
#endif
        }
        /// <summary>PNG 파일 → 스프라이트. 피벗: 옆 .json(pivot [x,y] 비율, 왼쪽 위 기준) → Placeholders .json → 코드 그림 피벗 → 가운데</summary>
        static Sprite FromFile(string key, string path, TexDef d)
        {
            if (!File.Exists(path)) return null;
            var t = Png(path); t.name = key;
            double px = d?.PivotX ?? 0.5, py = d?.PivotY ?? 0.5;
            foreach (var jp in new[] { Path.ChangeExtension(path, ".json"), Path.Combine(PlaceholderDir, key + ".json") })
            {
                if (!File.Exists(jp)) continue;
                try { var j = JObject.Parse(File.ReadAllText(jp)); if (j["pivot"] is JArray pv) { px = (double)pv[0]; py = (double)pv[1]; break; } }
                catch (System.Exception e) { Debug.LogWarning($"[Art] {jp}: {e.Message}"); }
            }
            var sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2((float)px, 1 - (float)py), Coords.PPU, 0, SpriteMeshType.FullRect);
            sp.name = key; return sp;
        }
        /// <summary>그림 캐시를 비운다 (Overrides PNG를 바꾼 뒤 — 다음에 만드는 것부터)</summary>
        public static void ClearCache() { code.Clear(); }

        public static void EnsureBiome(double depth)
        {
            var b = Game.Core.GameData.GetDepth(depth).Biome; var idx = (int)System.Math.Min(depth, 4) - 1;
            Textures.EnsureBiome(idx, b["floor"].ToObject<string[]>(), (string)b["wall"], (string)b["wallTop"], (string)b["accent"]);
        }

        // ---------------- 칩 몸체 ----------------
        /// <summary>u0.13.0 플레이를 멈추면 실행 중 만든 텍스처가 지워진다 → 에디터 창(Hand Rig Editor)이 다시 읽게</summary>
        static bool ChibiGone() { foreach (var sp in chibi.Values) return sp == null || sp.texture == null; return false; }
        public static void LoadChibi()
        {
            if (ChibiMeta != null && !ChibiGone()) return;
            chibi.Clear();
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
