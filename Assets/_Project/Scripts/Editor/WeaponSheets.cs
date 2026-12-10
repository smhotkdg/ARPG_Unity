// u0.17.0 무기 형태 시트 (ArtSource/cartoon/weapons/<형태>.png, 세로 4줄 = T1~T4, 1024×1536) 처리 도우미.
//   - layout.json에 형태 25장 줄을 만든다 (Tools/Art/Add Weapon Form Sheets — 이미 있는 줄은 그대로)
//   - 쥐는 점: 마젠타 점(WeaponGrip) → 처리 결과 그림 비율 좌표. 왼쪽 점 = grip, 다음 = support. 없으면 기본값(18%·45%)
//   - 빠진 단계: 같은 형태의 가까운 단계 그림 + 단계 장식(T3 리벳 점, T4 상형문자 문양)
//   - 결과 → Data/weaponAnchors.json cartoon.grips.<키> (locked: true 인 줄은 그대로). grips 블록만 다시 쓴다
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Art;
using Game.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class WeaponSheets
    {
        public const string ANCHORS = "Assets/_Project/Data/weaponAnchors.json";

        public static Img Join(Img a, Img b)
        {
            if (b == null) return a;
            var w = Math.Max(a.W, b.W); var o = new Img(w, a.H + b.H);
            for (int y = 0; y < a.H; y++) Array.Copy(a.Px, y * a.W * 4, o.Px, y * w * 4, a.W * 4);
            for (int y = 0; y < b.H; y++) Array.Copy(b.Px, y * b.W * 4, o.Px, (a.H + y) * w * 4, b.W * 4);
            return o;
        }

        static BaseItemDef BaseOf(string key)
        {
            if (key == null || !key.StartsWith("wpn_")) return null;
            var id = key.Substring(4); return GameData.BASES.FirstOrDefault(b => b.Id == id);
        }
        static JArray P(double x, double y) => new JArray(Math.Round(x, 4), Math.Round(y, 4));

        /// <summary>처리 결과 그림의 grip·support·tip (비율). dots = 시트 좌표 마젠타 점</summary>
        public static JObject Anchors(string key, Img img, CellOut cell, List<WeaponGrip.Dot> dots, int pad)
        {
            double ox = cell.Src.X - pad, oy = cell.Src.Y - pad, sw = cell.Src.W + pad * 2, shh = cell.Src.H + pad * 2;
            var pts = (dots ?? new List<WeaponGrip.Dot>()).Select(d => ((d.X - ox) / sw, (d.Y - oy) / shh)).Where(p => p.Item1 >= -0.05 && p.Item1 <= 1.05 && p.Item2 >= -0.05 && p.Item2 <= 1.05).ToList();
            var b = BaseOf(key); var two = b != null && WeaponForms.HandsOf(b) == 2;
            var j = new JObject();
            if (pts.Count > 0) { j["grip"] = P(pts[0].Item1, pts[0].Item2); j["auto"] = "magenta"; }
            else { var g = WeaponGrip.Default(img, 0.18); j["grip"] = P(g.x, g.y); j["auto"] = "default"; }
            if (pts.Count > 1) j["support"] = P(pts[1].Item1, pts[1].Item2);
            else if (two) { var s = WeaponGrip.Default(img, 0.45); j["support"] = P(s.x, s.y); if (pts.Count == 1) j["auto"] = "magenta+default"; }
            var t = WeaponGrip.Tip(img); j["tip"] = P(t.x, t.y);
            return j;
        }

        /// <summary>빠진 단계: 가장 가까운 단계 그림을 복사하고 장식을 덧그린다</summary>
        public static bool FillFromNearest(string dir, string key, List<string> names, JObject grips, out string how)
        {
            how = null; var ti = names.IndexOf(key); if (ti < 0) return false;
            var order = Enumerable.Range(0, names.Count).Where(i => i != ti).OrderBy(i => Math.Abs(i - ti)).ThenByDescending(i => i);
            foreach (var i in order)
            {
                var src = Path.Combine(dir, names[i] + ".png"); if (!File.Exists(src) || grips[names[i]] == null) continue;
                var img = CartoonTools.Load(src);
                Decorate(img, ti + 1, (JObject)grips[names[i]]);
                File.WriteAllBytes(Path.Combine(dir, key + ".png"), Png.Encode(img.W, img.H, img.Px));
                var sj = Path.Combine(dir, names[i] + ".json");
                if (File.Exists(sj)) { var j = JObject.Parse(File.ReadAllText(sj)); j["key"] = key; j["from"] = names[i]; File.WriteAllText(Path.Combine(dir, key + ".json"), j.ToString()); }
                var g = (JObject)grips[names[i]].DeepClone(); g["auto"] = (string)g["auto"] + " (T" + (i + 1) + "에서)"; grips[key] = g;
                how = $"T{i + 1} 그림 + 단계 장식";
                return true;
            }
            return false;
        }

        /// <summary>단계 장식: T3 리벳 점 3개, T4 리벳 + 상형문자 문양 (칼날 가운데 줄, 흑백)</summary>
        public static void Decorate(Img img, int tier, JObject g)
        {
            if (tier < 3) return;
            var grip = (JArray)g["grip"]; var tip = (JArray)g["tip"];
            double gx = (double)grip[0] * img.W, tx = (double)tip[0] * img.W;
            for (int k = 0; k < 3; k++)
            {
                var x = gx + (tx - gx) * (0.35 + k * 0.18); var y = WeaponGrip.MidY(img, x / img.W) * img.H;
                if (!Solid(img, (int)x, (int)y)) continue;
                Circle(img, x, y, img.H * 0.035, 20); Circle(img, x, y, img.H * 0.02, 245);
            }
            if (tier < 4) return;
            for (int k = 0; k < 2; k++)
            {
                var x = gx + (tx - gx) * (0.44 + k * 0.18); var y = WeaponGrip.MidY(img, x / img.W) * img.H; var r = img.H * 0.05;
                if (!Solid(img, (int)x, (int)y)) continue;
                // 눈 모양: 바깥 타원 선 + 눈동자
                for (double a = 0; a < Math.PI * 2; a += 0.02) Dot(img, x + Math.Cos(a) * r, y + Math.Sin(a) * r * 0.45, 1.2, 20);
                Circle(img, x, y, r * 0.25, 20);
            }
        }
        static bool Solid(Img img, int x, int y) => x >= 0 && y >= 0 && x < img.W && y < img.H && img.A(x, y) >= 200;
        static void Circle(Img img, double cx, double cy, double r, byte v)
        {
            for (int y = (int)(cy - r - 1); y <= cy + r + 1; y++) for (int x = (int)(cx - r - 1); x <= cx + r + 1; x++)
                if ((x + 0.5 - cx) * (x + 0.5 - cx) + (y + 0.5 - cy) * (y + 0.5 - cy) <= r * r) Set(img, x, y, v);
        }
        static void Dot(Img img, double cx, double cy, double r, byte v) => Circle(img, cx, cy, r, v);
        static void Set(Img img, int x, int y, byte v)
        {
            if (!Solid(img, x, y)) return; var i = (y * img.W + x) * 4; img.Px[i] = img.Px[i + 1] = img.Px[i + 2] = v;
        }

        /// <summary>grips 블록만 다시 쓴다. locked: true 인 키는 그대로</summary>
        public static void WriteGrips(JObject found, List<CartoonTools.Row> rows)
        {
            if (!File.Exists(ANCHORS)) return;
            var text = File.ReadAllText(ANCHORS);
            var root = JObject.Parse(text);
            var old = root["cartoon"]?["grips"] as JObject ?? new JObject();
            var merged = new JObject();
            foreach (var p in old.Properties()) merged[p.Name] = p.Value.DeepClone();
            int locked = 0;
            foreach (var p in found.Properties())
            {
                if (merged[p.Name] is JObject o && (bool?)o["locked"] == true) { locked++; continue; }
                merged[p.Name] = p.Value;
            }
            // "grips": { ... } 위치 찾기 (문자열 안 괄호는 건너뜀)
            var at = text.IndexOf("\"grips\"", text.IndexOf("\"cartoon\"", StringComparison.Ordinal), StringComparison.Ordinal);
            var open = text.IndexOf('{', at); var close = Match(text, open, '{', '}');
            var sb = new StringBuilder("{\n");
            var props = merged.Properties().ToList();
            for (int i = 0; i < props.Count; i++)
                sb.Append("      ").Append(JsonConvert.ToString(props[i].Name)).Append(": ").Append(props[i].Value.Type == JTokenType.String ? props[i].Value.ToString(Formatting.None) : props[i].Value.ToString(Formatting.None).Replace(",", ", ").Replace(":", ": ")).Append(i < props.Count - 1 ? ",\n" : "\n");
            sb.Append("    }");
            var next = text.Substring(0, open) + sb + text.Substring(close + 1);
            JObject.Parse(next);   // 깨지면 여기서 멈춘다
            File.WriteAllText(ANCHORS, next);
            rows?.Add(new CartoonTools.Row { Sheet = "weaponAnchors.json", Category = "weapons", Key = "(쥐는 점)", State = "있음", Note = $"grips {found.Count}개 기록 · 잠금 {locked}개 그대로" });
        }
        static int Match(string s, int open, char o, char c0)
        {
            int depth = 0; bool str = false;
            for (int i = open; i < s.Length; i++)
            {
                var c = s[i];
                if (str) { if (c == '\\') i++; else if (c == '"') str = false; continue; }
                if (c == '"') str = true; else if (c == o) depth++; else if (c == c0 && --depth == 0) return i;
            }
            throw new FormatException("괄호가 맞지 않습니다");
        }

        /// <summary>layout.json에 형태 시트 줄을 더한다 (이미 있는 file은 그대로)</summary>
        [MenuItem("Tools/Art/Add Weapon Form Sheets")]
        public static void AddSheetsMenu() => Debug.Log(AddSheets(Path.Combine(CartoonTools.SOURCE, "layout.json")));
        public static string AddSheets(string layoutPath)
        {
            var text = File.ReadAllText(layoutPath);
            var layout = JObject.Parse(text);
            var have = new HashSet<string>(((JArray)layout["sheets"]).Select(s => (string)s["file"]));
            var add = new StringBuilder(); int added = 0;
            foreach (var f in WeaponForms.Forms)
            {
                var file = "weapons/" + (string)f["id"]; if (have.Contains(file)) continue;
                var j = new JObject
                {
                    ["file"] = file, ["category"] = "weapons", ["cols"] = 1, ["rows"] = 4, ["sheetSize"] = new JArray(1024, 1536), ["magenta"] = true,
                    ["cartoonLength"] = f["cartoonLength"], ["names"] = new JArray(Enumerable.Range(1, 4).Select(t => "wpn_" + WeaponForms.BaseIdOf(f, t))),
                };
                add.Append(",\n    ").Append(j.ToString(Formatting.None).Replace("\",\"", "\", \"").Replace("\":", "\": "));
                added++;
            }
            if (added == 0) return "[Art] layout.json 무기 형태 시트 — 더할 것 없음";
            // sheets 배열 끝(]) 바로 앞, 마지막 줄 뒤에 붙인다 (손으로 쓴 모양 유지)
            var at = text.IndexOf("\"sheets\"", StringComparison.Ordinal); var open = text.IndexOf('[', at); var close = Match(text, open, '[', ']');
            var end = close; while (end > open && char.IsWhiteSpace(text[end - 1])) end--;
            var next = text.Substring(0, end) + add + text.Substring(end);
            JObject.Parse(next);
            File.WriteAllText(layoutPath, next);
            return $"[Art] layout.json 무기 형태 시트 {added}줄 추가";
        }
    }
}
