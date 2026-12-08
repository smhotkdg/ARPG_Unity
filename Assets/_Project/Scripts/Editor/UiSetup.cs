// UI 준비 도구 (한 번 쓰는 도구 — 프리팹이 굳은 뒤에도 남겨 둔다):
//  1) TMP Essentials 가져오기  2) TMP 글꼴 자산 (Noto Sans KR · Galmuri, Dynamic SDF, 대체 글꼴 연결)  3) UI 기본 스프라이트 PNG
// 메뉴: Tools/UI/Setup/…  · 이미 있는 자산은 덮어쓰지 않는다 (사용자가 고친 글꼴 설정 보존).
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.EditorTools
{
    public static class UiSetup
    {
        public const string FONT_DIR = "Assets/_Project/Fonts/TMP";
        public const string SPRITE_DIR = "Assets/_Project/Generated/UI";
        public const string NOTO = FONT_DIR + "/NotoSansKR SDF.asset";
        public const string GALMURI = FONT_DIR + "/Galmuri11 SDF.asset";
        public const string NOTO_SHADOW = FONT_DIR + "/NotoSansKR SDF - Shadow.mat";

        [MenuItem("Tools/UI/Setup/1. Import TMP Essentials")]
        public static void ImportEssentials()
        {
            if (TMP_Settings.instance != null) { Debug.Log("[UiSetup] TMP Essentials 이미 있음"); return; }
            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        [MenuItem("Tools/UI/Setup/2. Font Assets")]
        public static void Fonts()
        {
            Directory.CreateDirectory(FONT_DIR);
            var noto = Make(NOTO, "Assets/_Project/Fonts/NotoSansKR-VF.ttf", 64, 6, false);
            var gal = Make(GALMURI, "Assets/_Project/Fonts/Galmuri11.ttf", 48, 5, true);
            var os = new List<TMP_FontAsset>();
            foreach (var fam in new[] { "Segoe UI Symbol", "Segoe UI Historic", "Segoe UI Emoji", "Malgun Gothic" })
            {
                var path = $"{FONT_DIR}/{fam} (OS).asset";
                var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (fa == null)
                {
                    fa = TMP_FontAsset.CreateFontAsset(fam, "Regular", 64);
                    if (fa == null) { Debug.LogWarning($"[UiSetup] OS 글꼴 '{fam}' 없음 — 대체 글꼴에서 뺀다"); continue; }
                    Save(fa, path);
                }
                os.Add(fa);
            }
            if (noto != null)
            {
                noto.fallbackFontAssetTable = new List<TMP_FontAsset> { gal };
                noto.fallbackFontAssetTable.AddRange(os);
                EditorUtility.SetDirty(noto);
                if (AssetDatabase.LoadAssetAtPath<Material>(NOTO_SHADOW) == null)
                {
                    var m = new Material(noto.material) { name = "NotoSansKR SDF - Shadow" };
                    m.EnableKeyword("UNDERLAY_ON");
                    m.SetColor("_UnderlayColor", new Color(0, 0, 0, 0.85f));
                    m.SetFloat("_UnderlayDilate", 0.35f); m.SetFloat("_UnderlaySoftness", 0.45f);
                    AssetDatabase.CreateAsset(m, NOTO_SHADOW);
                }
            }
            if (gal != null)
            {
                gal.fallbackFontAssetTable = new List<TMP_FontAsset> { noto };
                gal.fallbackFontAssetTable.AddRange(os);
                EditorUtility.SetDirty(gal);
            }
            if (TMP_Settings.instance != null && noto != null)
            {
                TMP_Settings.defaultFontAsset = noto;
                TMP_Settings.fallbackFontAssets = new List<TMP_FontAsset>(os);
                EditorUtility.SetDirty(TMP_Settings.instance);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[UiSetup] 글꼴 자산 준비 완료");
        }

        static TMP_FontAsset Make(string path, string ttf, int sampling, int padding, bool point)
        {
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (fa != null) return fa;
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
            if (font == null) { Debug.LogWarning($"[UiSetup] 글꼴 파일 없음: {ttf}"); return null; }
            fa = TMP_FontAsset.CreateFontAsset(font, sampling, padding, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            Save(fa, path);
            if (point) foreach (var t in fa.atlasTextures) if (t) t.filterMode = FilterMode.Point;
            return fa;
        }

        static void Save(TMP_FontAsset fa, string path)
        {
            fa.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(fa, path);
            for (int i = 0; i < fa.atlasTextures.Length; i++)
                if (fa.atlasTextures[i]) { fa.atlasTextures[i].name = fa.name + " Atlas" + (i > 0 ? " " + i : ""); AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa); }
            if (fa.material) { fa.material.name = fa.name + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
            EditorUtility.SetDirty(fa);
        }

        // ---------------- 스프라이트 ----------------
        [MenuItem("Tools/UI/Setup/3. Sprites")]
        public static void Sprites()
        {
            Directory.CreateDirectory(SPRITE_DIR);
            Png("white", 8, 8, (x, y) => Color.white);
            Png("circle", 128, 128, (x, y) => Disc(x, y, 64, 64, 63.5f));
            Png("ring", 64, 64, (x, y) => { var a = Disc(x, y, 32, 32, 31.5f).a * (1 - Disc(x, y, 32, 32, 25.5f).a); return new Color(1, 1, 1, a); });
            // 지도 아이콘: 흰 채움 + 검은 1px 테두리 (Image 색을 곱하면 테두리는 검정으로 남는다)
            Shape("dot", (x, y) => Mathf.Sqrt((x - 16) * (x - 16) + (y - 16) * (y - 16)) - 13);
            Shape("square", (x, y) => Mathf.Max(Mathf.Abs(x - 16), Mathf.Abs(y - 16)) - 13);
            Shape("diamond", (x, y) => (Mathf.Abs(x - 16) / 12f + Mathf.Abs(y - 16) / 15.5f - 1) * 11);
            Shape("up", (x, y) => Tri(x, 32 - y));
            Shape("tri", (x, y) => Tri(x, y));
            // 진행 방향 촉 (오른쪽을 가리키는 삼각형, 왼쪽 가운데가 원점)
            Png("arrow", 48, 36, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f; var half = 17f * (1 - px / 47f);
                var d = Mathf.Abs(py - 18) - half;
                if (px > 46.5f) d = 1;
                var inside = Mathf.Clamp01(0.5f - d); var edge = Mathf.Clamp01(1.5f - Mathf.Abs(d + 1.2f));
                return Color.Lerp(new Color(1, 1, 1, inside), new Color(0, 0, 0, Mathf.Max(inside, edge)), edge > 0 && d > -2.2f ? 1 : 0);
            });
            // 아이템 격자 칸 선 (칸 34px × 1.5 = 51, 위·왼쪽 1px)
            Png("gridcell", 51, 51, (x, y) => (x == 0 || y == 50) ? new Color(1, 1, 1, 0.05f) : new Color(1, 1, 1, 0));
            AssetDatabase.Refresh();
            foreach (var n in new[] { "white", "circle", "ring", "dot", "square", "diamond", "up", "tri", "arrow", "gridcell" })
            {
                var path = $"{SPRITE_DIR}/{n}.png";
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true; ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.filterMode = n == "gridcell" ? FilterMode.Point : FilterMode.Bilinear; ti.wrapMode = n == "gridcell" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                ti.spritePixelsPerUnit = 100;
                ti.SaveAndReimport();
            }
            Debug.Log("[UiSetup] 스프라이트 준비 완료");
        }
        public static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITE_DIR}/{name}.png");

        static float Tri(float x, float y)
        {
            // 아래를 가리키는 삼각형 (위 변 y=7, 꼭짓점 (16, 29))
            var top = 7 - y;
            var side = (Mathf.Abs(x - 16) - 13 * (29 - y) / 22f) * 0.86f;
            return Mathf.Max(top, side, y - 29);
        }
        static Color Disc(int x, int y, float cx, float cy, float r)
        {
            var d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
            return new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f));
        }
        /// <summary>부호 거리 함수(음수 = 안) → 흰 채움 + 검은 테두리 1.5px</summary>
        static void Shape(string name, System.Func<float, float, float> sdf)
        {
            Png(name, 32, 32, (x, y) =>
            {
                var d = sdf(x + 0.5f, y + 0.5f);
                var outer = Mathf.Clamp01(0.5f - (d - 1.5f));
                var inner = Mathf.Clamp01(0.5f - d);
                var c = Color.Lerp(Color.black, Color.white, inner); c.a = outer;
                return c;
            });
        }
        static void Png(string name, int w, int h, System.Func<int, int, Color> f)
        {
            var path = $"{SPRITE_DIR}/{name}.png";
            if (File.Exists(path)) return;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, f(x, y));
            t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }
    }
}
