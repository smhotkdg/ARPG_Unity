// u0.16.2 몸통 프레임 처리 (Tools/Art/Process Cartoon Sources 안에서 부른다)
//   1) 클립: ArtSource/cartoon/animations.json + frames/<clip>/NN.png (발 기준점 foot_anchor가 같게 미리 맞춘 512² 프레임)
//      → body_<dir>_<state>_<i> (idle·walk·attack). frames/가 없으면 시트(player/<state>_<dir>.png)의 source_rect를 placement에 붙여 만든다.
//   2) 자동 시트: layout 시트 "frames": "auto" → 불투명 덩어리 수 = 프레임 수(읽는 순서), 이름 = prefix + i
//   두 경우 모두 한 벌(set) 안 모든 프레임에 같은 배율(기준 = s 대기 0번 프레임 키) + 같은 발 기준선. 각 키 .json에 몸 기준점(anchors).
//   결과 목록 = Art/Cartoon/player/body_index.json (게임이 읽는다: 방향·상태별 프레임 수, fps, hit, 발소리 프레임, 기준 키 높이)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Art;
using Newtonsoft.Json.Linq;

namespace Game.EditorTools
{
    public static class BodyClips
    {
        public static readonly string[] DIRS = { "s", "se", "e", "ne", "n" };
        public class SetInfo
        {
            public string Name, KeyFormat, RefKey; public double K = -1, RefVisiblePx;
            public Dictionary<string, Dictionary<string, int>> Frames = new Dictionary<string, Dictionary<string, int>>();   // state → dir → n
            public Dictionary<string, JObject> StateMeta = new Dictionary<string, JObject>();
            public bool Scarf, Face;
        }
        static readonly Dictionary<string, SetInfo> lastSets = new Dictionary<string, SetInfo>();

        static JObject AnchorsJson(BodyAnchors a) => new JObject
        {
            ["top"] = R(a.TopY), ["foot"] = new JArray(R(a.FootX), R(a.FootY)), ["chest"] = R(a.ChestY), ["sideL"] = R(a.SideL), ["sideR"] = R(a.SideR),
            ["face"] = a.Face == null ? null : new JArray(a.Face.Select(R)), ["scarfTip"] = a.ScarfTip == null ? null : new JArray(a.ScarfTip.Select(R)), ["red"] = a.RedPixels,
        };
        static double R(double v) => Math.Round(v, 1);

        static void Write(string outDir, string cat, string key, CellOut c, string src, bool face, SetInfo set, List<CartoonTools.Row> rows, string note)
        {
            var dir = Path.Combine(outDir, cat); Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, key + ".png"), Png.Encode(c.Image.W, c.Image.H, c.Image.Px));
            var an = BodyFrames.Measure(c.Image, c.PivotX, c.PivotY, face);
            if (an.ScarfTip != null) set.Scarf = true; if (an.Face != null) set.Face = true;
            var j = new JObject { ["key"] = key, ["pivot"] = new JArray(Math.Round(c.PivotX, 4), Math.Round(c.PivotY, 4)), ["src"] = src, ["set"] = set.Name, ["anchors"] = AnchorsJson(an) };
            File.WriteAllText(Path.Combine(dir, key + ".json"), j.ToString());
            rows.Add(new CartoonTools.Row { Sheet = src, Category = cat, Key = key, State = "있음", Note = $"{c.Image.W}×{c.Image.H} · {note}" + (an.Face != null ? " · 얼굴" : "") + (an.ScarfTip != null ? " · 머플러" : "") });
        }

        // ---------------- 1) 클립 ----------------
        public static List<string> Process(string srcDir, string outDir, JObject layout, JObject cats, List<CartoonTools.Row> rows)
        {
            lastSets.Clear();
            var keys = new List<string>();
            var cfg = layout["bodyClips"] as JObject; if (cfg == null) return keys;
            var animPath = Path.Combine(srcDir, (string)cfg["source"] ?? "animations.json");
            if (!File.Exists(animPath)) { rows.Add(new CartoonTools.Row { Sheet = (string)cfg["source"], Category = "player", Key = "(몸통 클립)", State = "없음", Note = "animations.json 없음 → 몸통 시트(frames auto) 사용" }); return keys; }
            var anim = JObject.Parse(File.ReadAllText(animPath));
            var cat = (string)cfg["category"] ?? "player";
            var targetH = (double?)cfg["targetHeight"] ?? 384;
            var fmt = (string)cfg["key"] ?? "body_{dir}_{state}_{i}";
            var set = new SetInfo { Name = "clips", KeyFormat = fmt };
            var clips = (anim["clips"] as JArray)?.OfType<JObject>().ToList() ?? new List<JObject>();
            // 프레임 읽기
            var loaded = new Dictionary<string, List<FrameIn>>();
            foreach (var cl in clips)
            {
                var id = (string)cl["id"]; var list = new List<FrameIn>();
                Img sheet = null; var sheetPath = Path.Combine(srcDir, (string)cl["sheet"] ?? "");
                foreach (JObject fr in (JArray)cl["frames"])
                {
                    var fa = fr["foot_anchor"] as JArray; double ax = fa != null ? (double)fa[0] : 256, ay = fa != null ? (double)fa[1] : 448;
                    var fp = Path.Combine(srcDir, (string)fr["file"] ?? "");
                    Img img = null;
                    if (File.Exists(fp)) img = CartoonTools.Load(fp);
                    else if (File.Exists(sheetPath))
                    {
                        // 시트의 source_rect를 frame_size 캔버스의 placement에 붙인다
                        sheet ??= CartoonTools.Load(sheetPath);
                        var sr = (JArray)fr["source_rect"]; var pl = (JArray)fr["placement"]; var fs = (JArray)(cl["frame_size"] ?? anim["frame_size"]);
                        var crop = CartoonSheet.Crop(sheet, new IRect((int)sr[0], (int)sr[1], (int)sr[2], (int)sr[3]));
                        var put = CartoonSheet.Resize(crop, (int)pl[2], (int)pl[3]);
                        img = new Img((int)fs[0], (int)fs[1]);
                        for (int y = 0; y < put.H; y++) for (int x = 0; x < put.W; x++)
                        {
                            int tx = (int)pl[0] + x, ty = (int)pl[1] + y; if (tx < 0 || ty < 0 || tx >= img.W || ty >= img.H) continue;
                            Buffer.BlockCopy(put.Px, (y * put.W + x) * 4, img.Px, (ty * img.W + tx) * 4, 4);
                        }
                    }
                    list.Add(img == null ? null : new FrameIn { Image = img, AnchorX = ax, AnchorY = ay, Name = (string)fr["file"] });
                }
                loaded[id] = list;
            }
            // 공통 배율: 기준 클립 0번 프레임의 보이는 키 → targetHeight
            var refId = (string)cfg["scaleFrom"] ?? "idle_s";
            var refF = loaded.TryGetValue(refId, out var rl) ? rl.FirstOrDefault(f => f != null) : loaded.Values.SelectMany(v => v).FirstOrDefault(f => f != null);
            if (refF == null) { rows.Add(new CartoonTools.Row { Sheet = "animations.json", Category = cat, Key = "(몸통 클립)", State = "없음", Note = "프레임 그림이 하나도 없음" }); return keys; }
            var refImg = refF.Image.Copy(); CartoonSheet.CleanHalo(refImg);
            var refH = BodyFrames.VisibleHeight(refImg, refF.AnchorY);
            set.K = targetH / Math.Max(1, refH);
            foreach (var cl in clips)
            {
                var id = (string)cl["id"]; var state = (string)cl["state"]; var dir = (string)cl["direction"];
                var frames = loaded[id];
                var outs = BodyFrames.ProcessSet(frames.Select(f => f ?? new FrameIn { Image = new Img(1, 1) }).ToList(), set.K);
                int n = 0;
                for (int i = 0; i < outs.Count; i++)
                {
                    var key = fmt.Replace("{dir}", dir).Replace("{state}", state).Replace("{i}", i.ToString());
                    if (frames[i] == null || outs[i].Empty) { rows.Add(new CartoonTools.Row { Sheet = (string)cl["sheet"], Category = cat, Key = key, State = "없음(빠짐)", Note = "프레임 그림 없음" }); continue; }
                    Write(outDir, cat, key, outs[i], frames[i].Name, dir == "s" || dir == "se" || dir == "e", set, rows, $"배율 {set.K:0.###}");
                    keys.Add(key); n = i + 1;
                    if (id == refId && i == 0) { set.RefKey = key; set.RefVisiblePx = refH * set.K; }
                }
                if (!set.Frames.TryGetValue(state, out var byDir)) set.Frames[state] = byDir = new Dictionary<string, int>();
                byDir[dir] = n;
                if (!set.StateMeta.ContainsKey(state))
                {
                    var m = new JObject { ["fps"] = cl["fps"], ["loop"] = cl["loop"], ["hit"] = cl["hit_frame_index"] };
                    var sf = cfg["stepFrames"]?[state]; if (sf != null) m["stepFrames"] = sf;
                    set.StateMeta[state] = m;
                }
            }
            lastSets["clips"] = set;
            return keys;
        }

        // ---------------- 2) 자동 시트 ----------------
        public static void AutoSheet(Img sheet, string file, string cat, JToken sh, JObject catCfg, string outDir, List<CartoonTools.Row> rows, Dictionary<string, SetInfo> sets)
        {
            JToken Get(string k) => sh[k] ?? catCfg[k];
            var setName = (string)sh["set"] ?? "default"; var dir = (string)sh["dir"] ?? "s"; var state = (string)sh["state"] ?? "default";
            var prefix = (string)sh["prefix"] ?? $"body_{dir}_";
            if (!sets.TryGetValue(setName, out var set)) sets[setName] = set = new SetInfo { Name = setName, KeyFormat = prefix.Replace("_" + dir + "_", "_{dir}_") + "{i}" };
            if ((bool?)Get("cleanHalo") ?? true) CartoonSheet.CleanHalo(sheet);
            var blobs = CartoonSheet.Blobs(sheet, (int?)Get("gap") ?? 6, Math.Max(64, sheet.W * sheet.H / 2000));
            var frames = new List<FrameIn>();
            foreach (var b in blobs)
            {
                var r = new IRect(Math.Max(0, b.X - 3), Math.Max(0, b.Y - 3), Math.Min(sheet.W - Math.Max(0, b.X - 3), b.W + 6), Math.Min(sheet.H - Math.Max(0, b.Y - 3), b.H + 6));
                var img = CartoonSheet.Crop(sheet, r); var f = CartoonSheet.Foot(img);
                frames.Add(new FrameIn { Image = img, AnchorX = f.x, AnchorY = f.y, Name = file });
            }
            if (frames.Count == 0) { rows.Add(new CartoonTools.Row { Sheet = file, Category = cat, Key = prefix + "*", State = "없음", Note = "덩어리 없음" }); return; }
            var target = Get("target") as JArray; var th = target != null ? (double)target[1] : 384;
            if (set.K < 0) { set.K = th / Math.Max(1, BodyFrames.VisibleHeight(frames[0].Image, frames[0].AnchorY)); set.RefKey = prefix + "0"; set.RefVisiblePx = th; }
            var outs = BodyFrames.ProcessSet(frames, set.K, 2, false);
            for (int i = 0; i < outs.Count; i++) if (!outs[i].Empty) Write(outDir, cat, prefix + i, outs[i], file, dir == "s" || dir == "se" || dir == "e", set, rows, $"자동 {outs.Count}칸 · 배율 {set.K:0.###}");
            if (!set.Frames.TryGetValue(state, out var byDir)) set.Frames[state] = byDir = new Dictionary<string, int>();
            byDir[dir] = outs.Count;
            if (!set.StateMeta.ContainsKey(state)) { var m = new JObject(); if (sh["stepFrames"] != null) m["stepFrames"] = sh["stepFrames"]; if (sh["fps"] != null) m["fps"] = sh["fps"]; set.StateMeta[state] = m; }
        }

        public static void WriteIndex(string outDir, JObject layout, Dictionary<string, SetInfo> sheetSets)
        {
            var all = new Dictionary<string, SetInfo>(lastSets); foreach (var kv in sheetSets) all[kv.Key] = kv.Value;
            var cat = (string)layout["bodyClips"]?["category"] ?? "player";
            var path = Path.Combine(outDir, cat, "body_index.json");
            if (all.Count == 0) { if (File.Exists(path)) File.Delete(path); return; }
            var sets = new JObject();
            foreach (var s in all.Values)
            {
                var st = new JObject();
                foreach (var kv in s.Frames)
                {
                    var o = s.StateMeta.TryGetValue(kv.Key, out var m) ? (JObject)m.DeepClone() : new JObject();
                    o["frames"] = JObject.FromObject(kv.Value);
                    st[kv.Key] = o;
                }
                sets[s.Name] = new JObject { ["key"] = s.KeyFormat, ["refKey"] = s.RefKey, ["refVisiblePx"] = Math.Round(s.RefVisiblePx, 1), ["scale"] = Math.Round(s.K, 5), ["states"] = st, ["scarf"] = s.Scarf, ["face"] = s.Face };
            }
            var j = new JObject { ["_comment"] = "u0.16.2 Tools/Art/Process Cartoon Sources가 만든다. 게임(ArtLib.Body)은 clips → default 순서로 쓴다.", ["sets"] = sets };
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, j.ToString());
        }
    }
}
