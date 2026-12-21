// u0.14.0 카툰(흑백 잉크 낙서풍) 그림 처리 도구.
//   Tools/Art/Process Cartoon Sources: ArtSource/cartoon/**.png 시트 → 칸 나누기(layout.json) → 여백 자르기 → 발 피벗 → 고품질 축소
//     → Assets/_Project/Art/Cartoon/<분류>/<키>.png + <키>.json(pivot·선 굵기) → 상태 표(콘솔 + docs/art/cartoon-status.md)
//     → 분류별 Sprite Atlas, TileSet 카툰 칸(비어 있을 때만) 채우기, ArtLib 캐시 비우기.
//   시트가 없으면 건너뛴다(빠진 키는 게임이 기존 그림을 부드럽게 키워 잉크로 쓴다). 그림을 넣은 뒤 이 메뉴 하나로 다시 처리된다.
// ArtImporter: Art/Cartoon/ 아래 PNG = Bilinear · 밉맵 끔 · BC7 · PPU 256 · 피벗(옆 .json). PixelArtImporter와 분리.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Art;
using Game.Runtime;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.EditorTools
{
    public static class CartoonTools
    {
        public const string SOURCE = "ArtSource/cartoon";
        public const string LAYOUT = SOURCE + "/layout.json";
        public const string OUT = "Assets/_Project/Art/Cartoon";
        public const string STATUS = "docs/art/cartoon-status.md";

        public class Row { public string Sheet, Category, Key, State, Note; }

        [MenuItem("Tools/Art/Process Cartoon Sources")]
        public static void ProcessMenu()
        {
            var rows = Process(SOURCE, OUT, true);
            var have = rows.Count(r => r.State == "있음"); var miss = rows.Count(r => r.State.StartsWith("없음")); var odd = rows.Count(r => r.State == "크기가 이상함");
            Debug.Log($"[Cartoon] 처리 끝: 있음 {have} · 없음 {miss} · 크기가 이상함 {odd} → {STATUS}\n" + string.Join("\n", rows.Select(r => $"{r.State,-8} {r.Category}/{r.Key}  {r.Note}")));
        }

        [MenuItem("Tools/Art/Open Cartoon Source Folder")]
        public static void OpenSource() { Directory.CreateDirectory(SOURCE); EditorUtility.RevealInFinder(Path.GetFullPath(SOURCE)); }

        /// <summary>처리 본체 (테스트는 임시 폴더로 부른다). assets = AssetDatabase·아틀라스·TileSet까지</summary>
        public static List<Row> Process(string srcDir, string outDir, bool assets)
        {
            var rows = new List<Row>();
            var layoutPath = Path.Combine(srcDir, "layout.json");
            if (!File.Exists(layoutPath)) { Directory.CreateDirectory(srcDir); File.WriteAllText(layoutPath, DefaultLayout()); }
            var layout = JObject.Parse(File.ReadAllText(layoutPath));
            var cats = layout["categories"] as JObject ?? new JObject();
            // u0.16.2 몸통 클립 (animations.json + frames/): 한 벌 같은 배율·같은 발 기준선
            var clipKeys = BodyClips.Process(srcDir, outDir, layout, cats, rows);
            var bodySets = new Dictionary<string, BodyClips.SetInfo>();
            var grips = new JObject();   // u0.17.0 마젠타 쥐는 점 → weaponAnchors.json cartoon.grips
            foreach (var sh in (JArray)layout["sheets"])
            {
                var file = (string)sh["file"]; var cat = (string)sh["category"] ?? file.Split('/')[0];
                var c = (cats[cat] as JObject) ?? new JObject();
                JToken Get(string k) => sh[k] ?? c[k];
                var names = (sh["names"] as JArray)?.Select(x => (string)x).ToList() ?? new List<string>();
                var path = Path.Combine(srcDir, file + (file.EndsWith(".png") ? "" : ".png"));
                if ((bool?)sh["disabled"] == true)
                {
                    // u0.17.2 꺼 둔 항목 (예: equipment/pickaxe): 처리하지 않고 표에 "미사용"
                    foreach (var n in names) rows.Add(new Row { Sheet = file, Category = cat, Key = n, State = "미사용", Note = File.Exists(path) ? "그림 있음 · layout.json에서 disabled를 지우면 쓰인다" : "그림 없음" });
                    continue;
                }
                Img joined = null;
                if (!File.Exists(path) && File.Exists(Path.Combine(srcDir, file + "_a.png")))
                {
                    // u0.17.0 _a·_b로 나뉜 시트는 세로로 이어 읽는다
                    joined = WeaponSheets.Join(Load(Path.Combine(srcDir, file + "_a.png")), File.Exists(Path.Combine(srcDir, file + "_b.png")) ? Load(Path.Combine(srcDir, file + "_b.png")) : null);
                }
                if (!File.Exists(path) && joined == null)
                {
                    if (names.Count == 0) rows.Add(new Row { Sheet = file, Category = cat, Key = "(시트)", State = "없음", Note = (bool?)sh["skip"] == true ? "참고용" : "" });
                    foreach (var n in names) rows.Add(new Row { Sheet = file, Category = cat, Key = n, State = "없음", Note = "시트 없음 → 기존 그림 확대" });
                    continue;
                }
                var sheet = joined ?? Load(path);
                if ((bool?)sh["skip"] == true) { rows.Add(new Row { Sheet = file, Category = cat, Key = "(참고용)", State = "있음", Note = $"{sheet.W}×{sheet.H} 자르지 않음" }); continue; }
                if ((bool?)sh["skipIfClips"] == true && clipKeys.Count > 0) { rows.Add(new Row { Sheet = file, Category = cat, Key = "(클립으로 처리)", State = "있음", Note = "animations.json 프레임을 썼다" }); continue; }
                if ((string)sh["frames"] == "auto") { BodyClips.AutoSheet(sheet, file, cat, sh, c, outDir, rows, bodySets); continue; }
                string sizeNote = null;
                if (Get("sheetSize") is JArray ss)
                {
                    double ew = (double)ss[0], eh = (double)ss[1];
                    var ar = (sheet.W / (double)sheet.H) / (ew / eh);
                    if (ar < 0.85 || ar > 1.18) sizeNote = $"시트 비율이 다름 ({sheet.W}×{sheet.H}, 기대 {ew}×{eh})";
                }
                // u0.19.2 keepBackground: 종이 바닥처럼 그림 전체가 바탕인 시트는 바탕을 지우지 않는다
                if ((bool?)Get("keepBackground") != true && !CartoonSheet.HasTransparency(sheet)) CartoonSheet.KeyOutBackground(sheet, (int?)Get("bgTolerance") ?? 28);
                int cols = (int?)sh["cols"] ?? 1, rws = (int?)sh["rows"] ?? 1;
                var asg = CartoonSheet.Assign(sheet, cols, rws, names, (int?)Get("gap") ?? 6);
                if ((bool?)Get("grid") == true)
                {
                    if (cat == "icons" || cat == "fx")
                    {
                        // u0.17.2 덩어리 감지는 확인용: 시트 전체 덩어리 수와 빈 칸(불투명 픽셀 없는 칸)을 적는다. 칸 배정은 격자
                        // u0.18.1 칸별 덩어리 수도 (번개·메뚜기 떼처럼 끊긴 선이 많아도 한 칸 = 한 그림)
                        int empty = 0; int gw = sheet.W / cols, gh = sheet.H / rws; var per = new List<int>();
                        for (int i = 0; i < cols * rws; i++)
                        {
                            var cr = new IRect(i % cols * gw, i / cols * gh, gw, gh);
                            if (!CartoonSheet.OpaqueBounds(sheet, cr).HasValue) { empty++; per.Add(0); continue; }
                            per.Add(CartoonSheet.Blobs(CartoonSheet.Crop(sheet, cr), (int?)Get("gap") ?? 6).Count);
                        }
                        rows.Add(new Row { Sheet = file, Category = cat, Key = "(확인)", State = "확인", Note = $"{sheet.W}×{sheet.H} · 격자 {cols}×{rws} · 덩어리 {CartoonSheet.Blobs(sheet, (int?)Get("gap") ?? 6).Count} · 칸별 [{string.Join(" ", per)}] · 빈 칸 {empty} · 이름 {names.Count} · 위치 `{srcDir}/{file}.png`" });
                    }
                    // u0.16.2 칸 그대로 (표정처럼 한 칸에 떨어진 덩어리가 여럿): 칸 사각형 전체를 같은 배율로
                    var gf = new List<(string, IRect)>(); int cw0 = sheet.W / cols, ch0 = sheet.H / rws;
                    for (int i = 0; i < names.Count && i < cols * rws; i++) if (names[i] != null) gf.Add((names[i], new IRect(i % cols * cw0, i / cols * ch0, cw0, ch0)));
                    asg = (gf, new List<string>(), "칸 그대로(grid)");
                }
                var fit = (string)Get("fit") ?? "height"; var target = Get("target") as JArray;
                int tw = target != null ? (int)target[0] : 256, th = target != null ? (int)target[1] : 256;
                var magenta = (bool?)Get("magenta") == true;
                if (sh["cartoonLength"] != null) { var ls = (double)sh["cartoonLength"] / ((double?)Get("refLength") ?? 1.2); tw = (int)Math.Round(tw * ls); th = (int)Math.Round(th * Math.Max(1, ls)); }   // u0.17.0 길이에 맞춘 해상도
                var pivot = (string)Get("pivot") ?? "foot";
                var pivots = sh["pivots"] as JObject;   // u0.18.1 칸별 피벗 (이펙트 시트: 이어 붙이는 조각 = left, 땅에 선 것 = bottom)
                var dir = Path.Combine(outDir, cat); Directory.CreateDirectory(dir);
                var lineTarget = (double?)Get("lineTargetPx") ?? 0;       // 1920×1080에서 보일 외곽선 굵기(px), 0 = 재기만
                var screenPerOut = (double?)Get("screenPxPerOutPx") ?? 0; // 처리 결과 1px가 1080p 화면에서 몇 px인가
                // u0.19.2 "uniform": "row" — 한 줄의 칸을 그 줄 첫 칸의 배율로 (몬스터 동작 시트: 쓰러진 자세가 키에 맞춰 부풀지 않게)
                var uniformRow = (string)Get("uniform") == "row"; var rowK = new Dictionary<int, double>();
                foreach (var (name, rect) in asg.found)
                {
                    var dots = magenta ? WeaponGrip.FindAndErase(sheet, new IRect(rect.X - 8, rect.Y - 8, rect.W + 16, rect.H + 16)) : null;
                    var rowIx = names.IndexOf(name) / Math.Max(1, cols);
                    double? fk = uniformRow && rowK.TryGetValue(rowIx, out var rk) ? rk : (double?)null;
                    var cell = CartoonSheet.ProcessCell(sheet, rect, fit, tw, th, (string)pivots?[name] ?? pivot, 2, (bool?)Get("cleanHalo") ?? true, fk);
                    if (uniformRow && !cell.Empty && !rowK.ContainsKey(rowIx)) rowK[rowIx] = cell.K;
                    if (cell.Empty) { rows.Add(new Row { Sheet = file, Category = cat, Key = name, State = "없음", Note = "빈 칸" }); continue; }
                    var img = cell.Image;
                    var stroke = InkStroke.Measure(img);
                    var note = new StringBuilder($"{img.W}×{img.H} · {asg.how}");
                    if (stroke > 0) note.Append($" · 선 {stroke:0.#}px");
                    if (lineTarget > 0 && screenPerOut > 0 && stroke > 0)
                    {
                        var onScreen = stroke * screenPerOut;
                        if (onScreen < lineTarget * 0.8)
                        {
                            var add = (int)Math.Ceiling((lineTarget - onScreen) / screenPerOut / 2);
                            img = magenta ? InkStroke.ThickenOuter(img, add) : InkStroke.Thicken(img, add);
                            note.Append($" → 굵게 +{add * 2} (화면 {onScreen:0.#}→{(stroke + add * 2) * screenPerOut:0.#}px)");
                        }
                        else note.Append($" (화면 {onScreen:0.#}px)");
                    }
                    File.WriteAllBytes(Path.Combine(dir, name + ".png"), Png.Encode(img.W, img.H, img.Px));
                    if (magenta) { var gj = WeaponSheets.Anchors(name, img, cell, dots, 2); grips[name] = gj; note.Append($" · 쥐는 점 {(string)gj["auto"]}"); }
                    var j = new JObject { ["key"] = name, ["pivot"] = new JArray(Math.Round(cell.PivotX, 4), Math.Round(cell.PivotY, 4)), ["src"] = file, ["rect"] = new JArray(cell.Src.X, cell.Src.Y, cell.Src.W, cell.Src.H), ["stroke"] = Math.Round(stroke, 2) };
                    if (Get("scale") != null) j["scale"] = Get("scale");
                    if (Get("ppu") != null) j["ppu"] = Get("ppu");
                    File.WriteAllText(Path.Combine(dir, name + ".json"), j.ToString());
                    var tooSmall = fit != "exact" && Math.Max(img.W / (double)tw, img.H / (double)th) < 0.25;
                    rows.Add(new Row { Sheet = file, Category = cat, Key = name, State = sizeNote != null || tooSmall ? "크기가 이상함" : "있음", Note = (sizeNote != null ? sizeNote + " · " : "") + (tooSmall ? "너무 작음 · " : "") + note });
                }
                foreach (var m in asg.missing)
                {
                    // u0.17.0 무기 형태 시트: 같은 형태의 가까운 단계 그림 + 단계 장식
                    if (magenta && WeaponSheets.FillFromNearest(dir, m, names, grips, out var how)) { rows.Add(new Row { Sheet = file, Category = cat, Key = m, State = "대체", Note = how }); continue; }
                    rows.Add(new Row { Sheet = file, Category = cat, Key = m, State = "없음(빠짐)", Note = $"칸 {cols}×{rws}, 덩어리 {asg.found.Count}개 → 기존 그림 확대로 대체" });
                }
            }
            BodyClips.WriteIndex(outDir, layout, bodySets);
            if (grips.Count > 0) WeaponSheets.WriteGrips(grips, rows);
            if (assets) WriteStatus(rows, STATUS);   // 테스트(가짜 원본)가 진짜 상태 표를 덮지 않게
            if (assets)
            {
                AssetDatabase.Refresh();
                MakeAtlases(outDir);
                FillTileSet(outDir);
                ArtLib.ClearAll();
            }
            return rows;
        }

        public static Img Load(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(path));
            var c = t.GetPixels32(); var b = new byte[c.Length * 4];
            for (int i = 0; i < c.Length; i++) { b[i * 4] = c[i].r; b[i * 4 + 1] = c[i].g; b[i * 4 + 2] = c[i].b; b[i * 4 + 3] = c[i].a; }
            var img = Img.FromBottomUp(t.width, t.height, b); UnityEngine.Object.DestroyImmediate(t); return img;
        }

        public static void WriteStatus(List<Row> rows, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var sb = new StringBuilder();
            sb.AppendLine("# 카툰(잉크 낙서풍) 그림 상태");
            sb.AppendLine();
            sb.AppendLine($"> `Tools/Art/Process Cartoon Sources`가 만든다 ({DateTime.Now:yyyy-MM-dd HH:mm}). 원본: `{SOURCE}/` · 칸 규칙: `{LAYOUT}` · 결과: `{OUT}/<분류>/<키>.png`");
            sb.AppendLine("> 없음 = 게임이 기존 그림을 부드럽게 4배로 키우고 잉크 필터(흑·백·회색 + 펜 외곽선 + 빗금)를 건 것으로 대신 쓴다.");
            sb.AppendLine();
            sb.AppendLine($"| 합계 | 있음 {rows.Count(r => r.State == "있음")} | 없음 {rows.Count(r => r.State.StartsWith("없음"))} | 크기가 이상함 {rows.Count(r => r.State == "크기가 이상함")} |");
            sb.AppendLine("|---|---|---|---|");
            sb.AppendLine();
            sb.AppendLine("| 분류 | 키 | 상태 | 시트 | 메모 |");
            sb.AppendLine("|---|---|---|---|---|");
            foreach (var r in rows) sb.AppendLine($"| {r.Category} | `{r.Key}` | {r.State} | `{r.Sheet}` | {r.Note} |");
            File.WriteAllText(path, sb.ToString());
        }

        /// <summary>분류별 Sprite Atlas (폴더 하나 = 아틀라스 하나). 에셋으로 쓰는 곳(TileSet·프리팹) 용 — 실행 중 ArtLib는 PNG를 직접 읽는다</summary>
        static void MakeAtlases(string outDir)
        {
            if (!Directory.Exists(outDir)) return;
            foreach (var d in Directory.GetDirectories(outDir))
            {
                var cat = Path.GetFileName(d); var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(d.Replace('\\', '/'));
                if (folder == null || !Directory.GetFiles(d, "*.png").Any()) continue;
                var v2 = EditorSettings.spritePackerMode == SpritePackerMode.SpriteAtlasV2 || EditorSettings.spritePackerMode == SpritePackerMode.SpriteAtlasV2Build;
                var path = $"{outDir}/{cat}_atlas" + (v2 ? ".spriteatlasv2" : ".spriteatlas");
                if (File.Exists(path)) continue;   // 사용자 설정을 지키려고 이미 있으면 그대로
                if (v2)
                {
                    var a = new SpriteAtlasAsset(); a.Add(new UnityEngine.Object[] { folder });
                    SpriteAtlasAsset.Save(a, path);
                }
                else
                {
                    var a = new SpriteAtlas(); a.Add(new UnityEngine.Object[] { folder });
                    a.SetPackingSettings(new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 });
                    a.SetTextureSettings(new SpriteAtlasTextureSettings { filterMode = FilterMode.Bilinear, generateMipMaps = false, sRGB = true });
                    AssetDatabase.CreateAsset(a, path);
                }
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>TileSet 카툰 칸이 비어 있을 때만: wall_b&lt;n&gt; → CartoonWall, floor_b&lt;n&gt;_&lt;i&gt; → CartoonFloors (Tile 에셋을 만든다)</summary>
        static void FillTileSet(string outDir)
        {
            var set = AssetDatabase.LoadAssetAtPath<TileSet>("Assets/_Project/Art/Tiles/TileSet.asset"); if (set == null) return;
            bool dirty = false;
            foreach (var b in set.Biomes)
            {
                var wp = $"{outDir}/tiles/wall_b{b.Index}.png";
                if (b.CartoonWall == null && File.Exists(wp)) { b.CartoonWall = AssetDatabase.LoadAssetAtPath<Sprite>(wp); dirty |= b.CartoonWall != null; }
                if (b.CartoonFloors.Count == 0)
                {
                    var list = new List<UnityEngine.Tilemaps.TileBase>();
                    for (int i = 0; i < 4; i++)
                    {
                        var fp = $"{outDir}/tiles/floor_b{b.Index}_{i}.png"; var sp = AssetDatabase.LoadAssetAtPath<Sprite>(fp); if (sp == null) continue;
                        var tp = $"{outDir}/tiles/floor_b{b.Index}_{i}.asset";
                        var tile = AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>(tp);
                        if (tile == null) { tile = ScriptableObject.CreateInstance<UnityEngine.Tilemaps.Tile>(); tile.sprite = sp; tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None; AssetDatabase.CreateAsset(tile, tp); }
                        list.Add(tile);
                    }
                    if (list.Count == 4) { b.CartoonFloors = list; dirty = true; }
                }
            }
            if (dirty) { EditorUtility.SetDirty(set); AssetDatabase.SaveAssets(); }
        }

        /// <summary>처음 만드는 layout.json (사용자가 고친다). 1차 시험분: 플레이어·손·무기·몬스터 2·모래 무덤 타일·소품</summary>
        public static string DefaultLayout()
        {
            // u0.16.2 몸통 = 프레임 수 자동 (불투명 덩어리 수)
            var bodies = string.Join(",\n", new[] { "s", "se", "e", "ne", "n" }.Select(d => $"    {{ \"file\": \"player/body_{d}\", \"category\": \"player\", \"frames\": \"auto\", \"set\": \"default\", \"dir\": \"{d}\", \"state\": \"default\", \"prefix\": \"body_{d}_\" }}"));
            string Mon(string id) => $"    {{ \"file\": \"monsters/{id}\", \"category\": \"monsters\", \"cols\": 3, \"rows\": 2, \"names\": [\"{id}_se_0\", \"{id}_se_1\", \"{id}_se_2\", \"{id}_ne_0\", \"{id}_ne_1\", \"{id}_ne_2\"] }}";
            var mons = string.Join(",\n", new[] { "mummy_laborer", "sand_jackal", "cursed_marksman", "scarab_swarm", "shield_mummy", "blast_scarab", "tomb_robber", "cursed_high_priest" }.Select(Mon));
            return @"{
  ""_comment"": ""u0.14.0 카툰(흑백 잉크 낙서풍) 시트 칸 나누기 규칙. Tools/Art/Process Cartoon Sources가 읽는다. 파일 = ArtSource/cartoon/<file>.png. names = 읽는 순서(왼쪽→오른쪽, 위→아래) 칸 이름 = 그림 키. 칸 수가 다르면 불투명 덩어리 수로 자동 감지하고 빠진 키를 docs/art/cartoon-status.md에 적는다. 바탕이 불투명(흰 종이)이면 테두리 색으로 지운다(bgTolerance)."",
  ""_fit"": ""fit: height(키를 target[1]로, 폭이 target[0]을 넘으면 폭에 맞춤) · box(target 상자 안) · exact(자르지 않고 target 크기 — 타일·종이). pivot: foot(아래 불투명 줄 가운데) · center · bottom"",
  ""_line"": ""선 굵기: 결과 그림의 외곽선 굵기를 재서(stroke) screenPxPerOutPx(결과 1px가 1920×1080에서 몇 px인가)를 곱한 값이 lineTargetPx의 80%보다 가늘면 선을 굵게 한다. 크기(월드 단위)는 게임이 같은 키의 도트 그림 크기에 맞춘다 — 더 크게/작게는 scale."",
  ""bodyClips"": { ""source"": ""animations.json"", ""category"": ""player"", ""targetHeight"": 384, ""scaleFrom"": ""idle_s"", ""key"": ""body_{dir}_{state}_{i}"" },
  ""categories"": {
    ""player"":   { ""fit"": ""height"", ""target"": [320, 384], ""pivot"": ""foot"", ""sheetSize"": [1536, 1024], ""lineTargetPx"": 2.5, ""screenPxPerOutPx"": 0.3125 },
    ""hands"":    { ""fit"": ""box"", ""target"": [96, 96], ""pivot"": ""center"", ""sheetSize"": [1024, 1024], ""lineTargetPx"": 2.5, ""screenPxPerOutPx"": 0.3 },
    ""weapons"":  { ""fit"": ""box"", ""target"": [256, 112], ""pivot"": ""center"", ""sheetSize"": [1536, 1024], ""lineTargetPx"": 2.5, ""screenPxPerOutPx"": 0.375 },
    ""monsters"": { ""fit"": ""height"", ""target"": [320, 256], ""pivot"": ""foot"", ""sheetSize"": [1536, 1024], ""lineTargetPx"": 2.5, ""screenPxPerOutPx"": 0.375 },
    ""props"":    { ""fit"": ""height"", ""target"": [256, 192], ""pivot"": ""foot"", ""sheetSize"": [1024, 1024], ""lineTargetPx"": 2.5, ""screenPxPerOutPx"": 0.42 },
    ""tiles"":    { ""fit"": ""exact"", ""target"": [256, 128], ""pivot"": ""center"" },
    ""paper"":    { ""fit"": ""exact"", ""target"": [512, 512], ""pivot"": ""center"" },
    ""decor"":    { ""fit"": ""box"", ""target"": [192, 128], ""pivot"": ""center"", ""lineTargetPx"": 2.5, ""screenPxPerOutPx"": 0.5 },
    ""fx"":       { ""fit"": ""box"", ""target"": [128, 128], ""pivot"": ""center"" },
    ""faces"":    { ""fit"": ""exact"", ""target"": [192, 192], ""pivot"": ""center"", ""grid"": true },
    ""style"":    { }
  },
  ""sheets"": [
    { ""file"": ""style/style_sheet"", ""category"": ""style"", ""skip"": true },
" + bodies + @",
    { ""file"": ""player/hands"", ""category"": ""hands"", ""cols"": 2, ""rows"": 2, ""names"": [""hand_open"", ""hand_fist"", ""hand_grip"", ""hand_point""] },
    { ""file"": ""player/faces"", ""category"": ""faces"", ""cols"": 3, ""rows"": 3, ""names"": [""face_neutral"", ""face_determined"", ""face_happy"", ""face_hurt"", ""face_dizzy"", ""face_scared"", ""face_excited"", ""face_smug"", ""face_knocked_out""] },
    { ""file"": ""weapons/weapons_base"", ""category"": ""weapons"", ""cols"": 3, ""rows"": 2, ""names"": [""wpn_rusty_machete"", ""wpn_rusty_cleaver"", ""wpn_dig_pickaxe"", ""wpn_harpoon"", ""wpn_flare_pistol"", ""wpn_six_shooter""] },
    { ""file"": ""weapons/weapons_relic"", ""category"": ""weapons"", ""cols"": 4, ""rows"": 2, ""names"": [""relic_tesla_harpoon"", ""relic_twin_revolver"", ""relic_echo_pickaxe"", ""relic_blood_kukri"", ""relic_powder_cleaver"", ""relic_frost_hook"", ""relic_scarab_flare"", ""relic_chain_sabre""] },
" + mons + @",
    { ""file"": ""tiles/paper_b0"", ""category"": ""paper"", ""cols"": 1, ""rows"": 1, ""names"": [""paper_b0""] },
    { ""file"": ""tiles/walls"", ""category"": ""tiles"", ""cols"": 4, ""rows"": 1, ""names"": [""wall_b0"", ""wall_b1"", ""wall_b2"", ""wall_b3""], ""fit"": ""height"", ""target"": [256, 384], ""pivot"": ""bottom"" },
    { ""file"": ""tiles/marks"", ""category"": ""decor"", ""cols"": 4, ""rows"": 2, ""names"": [""ink_crack_0"", ""ink_crack_1"", ""ink_crack_2"", ""ink_crack_3"", ""ink_stain_0"", ""ink_stain_1"", ""ink_stain_2"", ""ink_stain_3""] },
    { ""file"": ""tiles/scribbles"", ""category"": ""decor"", ""cols"": 2, ""rows"": 2, ""names"": [""decor_vines"", ""decor_roots"", ""ink_scribble_0"", ""ink_scribble_1""], ""pivot"": ""foot"" },
    { ""file"": ""props/props_b0"", ""category"": ""props"", ""cols"": 3, ""rows"": 2, ""names"": [""brk_clay_jar"", ""brk_rubble_clay_jar"", ""brk_supply_crate"", ""brk_rubble_supply_crate"", ""brk_small_sarcophagus"", ""brk_rubble_small_sarcophagus""] },
    { ""file"": ""fx/fx_parts"", ""category"": ""fx"", ""cols"": 4, ""rows"": 4, ""names"": [""fxp_spark"", ""fxp_ring"", ""fxp_splat"", ""fxp_smoke"", ""fxp_bolt"", ""fxp_chain_link"", ""fxp_ember"", ""fxp_drop"", ""fxp_shard"", ""fxp_star"", ""fxp_slash"", ""fxp_swirl"", ""fxp_skull"", ""fxp_leaf"", ""fxp_scribble"", ""fxp_dot""] }
  ]
}
";
        }
    }

    /// <summary>선 굵기 재기·굵게 하기 (잉크 그림)</summary>
    public static class InkStroke
    {
        /// <summary>어두운(펜) 픽셀의 가로 연속 길이 중앙값 — 외곽선 굵기 추정</summary>
        public static double Measure(Img s)
        {
            var runs = new List<int>();
            for (int y = 0; y < s.H; y += Math.Max(1, s.H / 64))
            {
                int run = 0;
                for (int x = 0; x < s.W; x++)
                {
                    var i = (y * s.W + x) * 4;
                    bool dark = s.Px[i + 3] > 128 && (s.Px[i] + s.Px[i + 1] + s.Px[i + 2]) < 3 * 90;
                    if (dark) run++; else { if (run > 0) runs.Add(run); run = 0; }
                }
                if (run > 0) runs.Add(run);
            }
            if (runs.Count == 0) return 0;
            runs.Sort(); return runs[runs.Count / 2];
        }
        /// <summary>u0.17.0 바깥 외곽선만 r픽셀 굵게, 안쪽 무늬(단계 장식·글자)는 1픽셀까지만 — 세밀한 무늬가 뭉개지지 않게</summary>
        public static Img ThickenOuter(Img s, int r)
        {
            int w = s.W, h = s.H; var dist = new int[w * h]; var q = new Queue<int>();
            for (int i = 0; i < w * h; i++) { dist[i] = int.MaxValue; if (s.Px[i * 4 + 3] < 128) { dist[i] = 0; q.Enqueue(i); } }
            for (int x = 0; x < w; x++) foreach (var y in new[] { 0, h - 1 }) { var i = y * w + x; if (dist[i] > 0) { dist[i] = 1; q.Enqueue(i); } }
            while (q.Count > 0)
            {
                var c = q.Dequeue(); if (dist[c] > r + 2) continue; int cx = c % w, cy = c / w;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    var n = ny * w + nx; if (dist[n] <= dist[c] + 1) continue; dist[n] = dist[c] + 1; q.Enqueue(n);
                }
            }
            var o = s.Copy();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var i = (y * w + x) * 4;
                    if (!(s.Px[i + 3] > 128 && (s.Px[i] + s.Px[i + 1] + s.Px[i + 2]) < 3 * 90)) continue;
                    for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                    {
                        int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        var n = ny * w + nx; if (s.Px[n * 4 + 3] <= 128) continue;
                        if (dist[n] > r + 1 && (Math.Abs(dx) > 1 || Math.Abs(dy) > 1)) continue;
                        var j = n * 4; o.Px[j] = s.Px[i]; o.Px[j + 1] = s.Px[i + 1]; o.Px[j + 2] = s.Px[i + 2];
                    }
                }
            return o;
        }
        /// <summary>펜 선을 r픽셀 굵게 (어두운 픽셀 팽창, 불투명한 곳 안에서만)</summary>
        public static Img Thicken(Img s, int r)
        {
            var o = s.Copy();
            for (int y = 0; y < s.H; y++)
                for (int x = 0; x < s.W; x++)
                {
                    var i = (y * s.W + x) * 4;
                    if (!(s.Px[i + 3] > 128 && (s.Px[i] + s.Px[i + 1] + s.Px[i + 2]) < 3 * 90)) continue;
                    for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                    {
                        int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= s.W || ny >= s.H) continue;
                        var j = (ny * s.W + nx) * 4; if (s.Px[j + 3] < 32) continue;
                        o.Px[j] = s.Px[i]; o.Px[j + 1] = s.Px[i + 1]; o.Px[j + 2] = s.Px[i + 2]; o.Px[j + 3] = 255;
                    }
                }
            return o;
        }
    }

    /// <summary>Art/Cartoon/ 아래 PNG 가져오기 설정 (PixelArtImporter는 이 폴더를 건너뛴다)</summary>
    public class ArtImporter : AssetPostprocessor
    {
        public const string Root = CartoonTools.OUT + "/";
        public override uint GetVersion() => 1;
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(Root, StringComparison.Ordinal)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = assetPath.Contains("/paper") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.spritePixelsPerUnit = 256;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            var ps = ti.GetPlatformTextureSettings("Standalone");
            ps.overridden = true; ps.format = TextureImporterFormat.BC7; ps.compressionQuality = 100; ps.maxTextureSize = 4096;
            ti.SetPlatformTextureSettings(ps);
            var jp = Path.ChangeExtension(assetPath, ".json");
            var settings = new TextureImporterSettings(); ti.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            var pv = new Vector2(0.5f, 0f);
            if (File.Exists(jp))
            {
                try { var j = JObject.Parse(File.ReadAllText(jp)); if (j["pivot"] is JArray a) pv = new Vector2((float)(double)a[0], 1 - (float)(double)a[1]); }
                catch (Exception e) { Debug.LogWarning($"[Cartoon] {jp}: {e.Message}"); }
            }
            settings.spritePivot = pv; settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
        }
    }
}
