// Art/ 아래 PNG 임포트 규칙: Point 필터 · 압축 없음 · Mip 없음 · PPU 통일(Settings/PixelArtImport.json).
// 아틀라스 JSON이 있으면 그 좌표로 자동 슬라이스한다.
//   1) TexturePacker 해시 형식 (<이름>.json 의 frames + meta.image) — chibi.json, player.json, hands.json
//   2) 회전본 띠 형식 (weapons32.json: { 무기: { cell, dirs } } → <무기>_rot32.png)
//   3) JSON이 없는 *_rot.png / *_rotNN.png 는 높이 = 칸 크기인 정사각형 띠로 자른다
// Art/는 웹 저장소 동기화본이므로 슬라이스는 임포트할 때마다 다시 정한다(손으로 고친 슬라이스는 남지 않는다).
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Game.EditorTools
{
    public class PixelArtImporter : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/_Project/Art/";
        public const string SettingsPath = "Assets/_Project/Settings/PixelArtImport.json";
        // 설정이 바뀌면 다시 임포트되도록 버전 번호를 올린다
        public override uint GetVersion() => 4;

        public class Settings
        {
            public float pixelsPerUnit = 64;
            public string filterMode = "Point";
            public string compression = "None";
            public bool mipmaps;
            public int maxTextureSize = 4096;
        }

        public static Settings LoadSettings()
        {
            try { return JObject.Parse(File.ReadAllText(SettingsPath)).ToObject<Settings>() ?? new Settings(); }
            catch { return new Settings(); }
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(ArtRoot, StringComparison.Ordinal)) return;
            if (assetPath.Replace('\\', '/').StartsWith(ArtRoot + "Cartoon/", StringComparison.Ordinal)) return;   // u0.14.0 ArtImporter가 맡는다
            var s = LoadSettings();
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.filterMode = Enum.TryParse(s.filterMode, out FilterMode fm) ? fm : FilterMode.Point;
            ti.textureCompression = s.compression == "None" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            ti.mipmapEnabled = s.mipmaps;
            ti.spritePixelsPerUnit = s.pixelsPerUnit;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = s.maxTextureSize;
            ti.isReadable = false;

            var rects = SliceFor(assetPath);
            if (rects == null || rects.Count == 0)
            {
                ti.spriteImportMode = SpriteImportMode.Single;
                ApplyPivotJson(ti);
                return;
            }
            ti.spriteImportMode = SpriteImportMode.Multiple;
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();
            dp.SetSpriteRects(rects.ToArray());
            var ids = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (ids != null)
            {
                var pairs = new List<SpriteNameFileIdPair>();
                foreach (var r in rects) pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
                ids.SetNameFileIdPairs(pairs);
            }
            dp.Apply();
        }

        /// <summary>u0.12.0 Art/Placeholders·Overrides: 같은 이름 .json(없으면 Placeholders/<키>.json)의 pivot [x, y](왼쪽 위 기준 비율)를 쓴다. 메시는 FullRect</summary>
        void ApplyPivotJson(TextureImporter ti)
        {
            var p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(ArtRoot + "Placeholders/") && !p.StartsWith(ArtRoot + "Overrides/")) return;
            var key = Path.GetFileNameWithoutExtension(p);
            foreach (var jp in new[] { Path.ChangeExtension(p, ".json"), ArtRoot + "Placeholders/" + key + ".json" })
            {
                if (!File.Exists(jp)) continue;
                try
                {
                    if (!(JObject.Parse(File.ReadAllText(jp))["pivot"] is JArray pv)) continue;
                    var st = new TextureImporterSettings(); ti.ReadTextureSettings(st);
                    st.spriteAlignment = (int)SpriteAlignment.Custom; st.spritePivot = new Vector2((float)pv[0], 1f - (float)pv[1]);
                    st.spriteMeshType = SpriteMeshType.FullRect;
                    ti.SetTextureSettings(st);
                    return;
                }
                catch (Exception e) { Debug.LogWarning($"[Art] {jp}: {e.Message}"); }
            }
        }

        /// <summary>이 PNG의 슬라이스 (없으면 null = 단일 스프라이트)</summary>
        public static List<SpriteRect> SliceFor(string pngPath)
        {
            var full = Path.GetFullPath(pngPath);
            var dir = Path.GetDirectoryName(full);
            var name = Path.GetFileNameWithoutExtension(full);
            var (w, h) = PngSize(full);
            if (w <= 0 || h <= 0) return null;

            // 1) 해시 형식 아틀라스
            var atlasJson = Path.Combine(dir, name + ".json");
            if (File.Exists(atlasJson))
            {
                var j = JObject.Parse(File.ReadAllText(atlasJson));
                var image = (string)j["meta"]?["image"];
                if (j["frames"] is JObject frames && (image == null || image == name + ".png"))
                    return FromHash(frames, j["meta"] as JObject, h);
            }
            // 2) 회전본 띠 (weapons32.json 등): 같은 폴더 JSON에서 { <무기>: { cell, dirs } }
            var bare = System.Text.RegularExpressions.Regex.Replace(name, "_rot\\d*$", "");
            if (bare != name)
            {
                foreach (var jf in Directory.GetFiles(dir, "*.json"))
                {
                    JObject j;
                    try { j = JObject.Parse(File.ReadAllText(jf)); } catch { continue; }
                    if (j[bare] is JObject e && e["cell"] != null && e["dirs"] != null)
                    {
                        int cell = (int)e["cell"], dirs = (int)e["dirs"];
                        if (cell * dirs == w && cell == h) return Strip(bare, cell, dirs, h);
                    }
                }
                // 3) JSON 없는 정사각형 띠
                if (h > 0 && w % h == 0 && w / h > 1) return Strip(bare, h, w / h, h);
            }
            return null;
        }

        static List<SpriteRect> FromHash(JObject frames, JObject meta, int texH)
        {
            var out_ = new List<SpriteRect>();
            foreach (var p in frames.Properties())
            {
                var f = p.Value["frame"];
                int x = (int)f["x"], y = (int)f["y"], fw = (int)f["w"], fh = (int)f["h"];
                var pivot = new Vector2(0.5f, 0.5f);
                // 발 위치(foot): meta.foot 또는 meta.anims[동작].foot (동작 = 프레임 이름의 첫 토막)
                JToken foot = meta?["foot"];
                var anim = p.Name.Split('_')[0];
                if (meta?["anims"]?[anim] is JObject a && a["foot"] != null) foot = a["foot"];
                if (foot is JArray fa && fa.Count == 2) pivot = new Vector2((float)fa[0] / fw, 1f - (float)fa[1] / fh);
                out_.Add(MakeRect(p.Name, new Rect(x, texH - y - fh, fw, fh), pivot));
            }
            return out_;
        }

        static List<SpriteRect> Strip(string bare, int cell, int n, int texH)
        {
            var out_ = new List<SpriteRect>();
            for (int i = 0; i < n; i++) out_.Add(MakeRect($"{bare}_{i}", new Rect(i * cell, texH - cell, cell, cell), new Vector2(0.5f, 0.5f)));
            return out_;
        }

        static SpriteRect MakeRect(string name, Rect r, Vector2 pivot) => new SpriteRect
        {
            name = name,
            rect = r,
            alignment = SpriteAlignment.Custom,
            pivot = pivot,
            border = Vector4.zero,
            spriteID = StableGuid(name),
        };

        /// <summary>이름에서 만든 고정 GUID — 다시 임포트해도 스프라이트 참조가 끊기지 않게</summary>
        static GUID StableGuid(string name)
        {
            using var md5 = MD5.Create();
            var b = md5.ComputeHash(Encoding.UTF8.GetBytes("art:" + name));
            var sb = new StringBuilder();
            foreach (var x in b) sb.Append(x.ToString("x2"));
            return new GUID(sb.ToString());
        }

        /// <summary>PNG 헤더에서 크기 읽기 (임포트 전이라 텍스처가 없다)</summary>
        public static (int w, int h) PngSize(string path)
        {
            try
            {
                using var fs = File.OpenRead(path);
                var b = new byte[24];
                if (fs.Read(b, 0, 24) < 24) return (0, 0);
                int w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
                int h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
                return (w, h);
            }
            catch { return (0, 0); }
        }
    }
}
