// u0.15.0 잉크 이펙트 규칙: fx.json "ink"를 읽어 값만 계산한다 (그리기 없음 — 테스트 가능).
// 연쇄 단계(cascadeTiers)·원소 색·얼룩/파티클 상한·반음. 화면 연출 전용이라 Sim 결과에는 영향이 없다.
using System;
using System.Collections.Generic;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Runtime
{
    public class CascadeTier
    {
        public int Index, Min; public string Name = "";
        public double Width = 1, Bright = 1, Splat = 1, Shake, Darken; public bool EdgeScribble, Glow;
    }

    public static class InkRules
    {
        static JObject Ink => (JObject)Db.Raw("fx")["ink"] ?? new JObject();

        /// <summary>원소 → 색 (없으면 물리 = 진한 회색)</summary>
        public static uint ElementColor(string element)
        {
            var el = Ink["elements"] as JObject;
            var css = (string)el?[element ?? "physical"] ?? (string)el?["physical"] ?? "#2b2b2b";
            return Css(css);
        }
        public static uint Blood => Css((string)Ink["blood"] ?? "#b3221a");
        public static uint Telegraph => Css((string)Ink["telegraph"] ?? "#e0302a");
        public static double HopDelay => (double?)Ink["hopDelay"] ?? 0.04;
        public static double SplatFade => (double?)Ink["splat"]?["fadeSec"] ?? 4.5;
        public static double SplatSize(bool kill) => (double?)Ink["splat"]?[kill ? "killSize" : "hitSize"] ?? (kill ? 0.9 : 0.45);
        public static int ImpactFrames => (int?)Ink["impactFrame"]?["frames"] ?? 2;
        public static double ImpactCooldown => (double?)Ink["impactFrame"]?["cooldown"] ?? 1.5;
        /// <summary>u0.19.2 흑백 반전은 줌 펀치가 이 값 이상일 때만 (치명타 0.025는 빠짐)</summary>
        /// <summary>u0.19.2 잉크 무기 궤적 그림 키 (fx.json ink.trail). 없으면 null → 이전 선 궤적</summary>
        public static string TrailKey(string weaponId, double widthPx)
        {
            if (!(Ink["trail"] is Newtonsoft.Json.Linq.JObject t)) return null;
            if (weaponId != null && t["thrust"] is Newtonsoft.Json.Linq.JArray th) foreach (var x in th) if ((string)x == weaponId) return (string)t["thrustKey"];
            if (t["byWidth"] is Newtonsoft.Json.Linq.JArray bw) foreach (var r in bw) if (widthPx <= (double)r[0]) return (string)r[1];
            return null;
        }
        /// <summary>u0.19.2 잉크 모드 파편·먼지 색: 원래 색의 밝기로 흑·진회색·옅은 회색 (fx.json ink.debris)</summary>
        public static uint Debris(uint c)
        {
            var d = Ink["debris"];
            double r = (c >> 16 & 255) / 255.0, g = (c >> 8 & 255) / 255.0, b = (c & 255) / 255.0, l = 0.299 * r + 0.587 * g + 0.114 * b;
            var key = l < ((double?)d?["darkBelow"] ?? 0.3) ? "dark" : l < ((double?)d?["midBelow"] ?? 0.6) ? "mid" : "light";
            return Css((string)d?[key] ?? (key == "dark" ? "#1e1b18" : key == "mid" ? "#6e6a63" : "#b9b4aa"));
        }
        /// <summary>u0.19.2 카툰 몬스터 보이는 키(월드 단위). 값이 없으면 null (fx.json ink.actorSize)</summary>
        public static double? MonsterHeight(string id)
        {
            var a = Ink["actorSize"]; if (a == null) return null;
            return (double?)a["monsters"]?[id ?? ""] ?? (double?)a["default"];
        }
        public static double DebrisLife => (double?)Ink["debris"]?["life"] ?? 0.6;
        public static double TrailWidthMul => (double?)Ink["trail"]?["widthMul"] ?? 4.5;
        public static double TrailMinK => (double?)Ink["trail"]?["minK"] ?? 0.35;
        public static double ImpactMinZoom => (double?)Ink["impactFrame"]?["minZoom"] ?? 0.035;
        // u0.18.1 이펙트 시트 (fx.json ink.sheets)
        public static double SheetFps => Math.Max(1, (double?)Ink["sheets"]?["animFps"] ?? 11);
        public static double ChainSwap => Math.Max(0.01, (double?)Ink["sheets"]?["chainSwap"] ?? 0.05);
        public static bool LowUsesCode => (bool?)Ink["sheets"]?["lowUsesCode"] ?? true;
        /// <summary>스킬 오브젝트 크기 배율 (종류별, 없으면 1)</summary>
        public static double ObjectScale(string kind) => (double?)Ink["sheets"]?["objectScale"]?[kind ?? ""] ?? 1;

        /// <summary>품질 이름 정리: low / med / high (모르는 값은 high)</summary>
        public static string Quality(string q) => q == "low" || q == "med" ? q : "high";
        public static int SplatMax(string quality) => (int?)Ink["splat"]?["max"]?[Quality(quality)] ?? 24;
        /// <summary>u0.19.1 큰 이펙트 예산·크기 단계 (fx.json ink.bigFx · ink.size)</summary>
        public static int BigMax => (int?)Ink["bigFx"]?["max"] ?? 12;
        public static double BigFade => (double?)Ink["bigFx"]?["fadeSec"] ?? 0.15;
        /// <summary>반지름이 이 칸 수 이상이면 큰 이펙트 (고리·장판)</summary>
        public static double BigTiles => (double?)Ink["bigFx"]?["minTiles"] ?? 1.5;
        /// <summary>시트 그림이 이 웹 픽셀 폭 이상이면 큰 이펙트</summary>
        public static double BigPx => (double?)Ink["bigFx"]?["minPx"] ?? 96;
        /// <summary>한 이펙트의 최대 화면 폭 비율 (폭주 제외)</summary>
        public static double MaxScreenShare => (double?)Ink["size"]?["maxScreen"] ?? 0.35;
        /// <summary>작은 타격 불꽃의 최대 폭 = 몸 높이 × 이 값</summary>
        /// <summary>u0.19.2 시트 그림 크기 배율 (범위를 뜻하는 keepArea 그림은 1)</summary>
        public static double SheetScale(string codeKey)
        {
            var z = Ink["size"]; if (z == null) return 1;
            if (z["keepArea"] is JArray keep) foreach (var k in keep) if ((string)k == codeKey) return 1;
            return (double?)z["fx"] ?? 1;
        }
        public static double HitBodyShare => (double?)Ink["size"]?["hit"] ?? 0.6;

        /// <summary>u0.19.1 줄 이펙트의 잉크 규칙: 검은 펜 외곽선 + (원소 색 몸통) + 심지. 모든 줄 이펙트가 이 표를 쓴다</summary>
        public struct InkLine { public double Outline, Body, Core; }
        /// <summary>체인 번개 (시트가 없을 때): 외곽선 4px + 심지 2px (이전 6/2.6의 약 60%)</summary>
        public static InkLine BoltInk(double tierWidth) => new InkLine { Outline = 4 * tierWidth, Body = 2 * tierWidth, Core = 2 * tierWidth };
        /// <summary>광선: 외곽선 = 몸통 + 4px, 몸통 = 반지름 × 0.6, 흰 심지 = 몸통의 1/3</summary>
        public static InkLine BeamInk(double r) { var b = Math.Max(2, r * 0.6); return new InkLine { Outline = b + 4, Body = b, Core = Math.Max(1, b / 3) }; }
        /// <summary>시험용 목록: 잉크 화면의 줄 이펙트 이름 → 규칙 (외곽선이 몸통보다 굵어야 한다)</summary>
        public static string[] LineEffects => new[] { "bolt", "beam" };
        public static InkLine LineFor(string name, double w) => name == "beam" ? BeamInk(w) : BoltInk(w);

        /// <summary>u0.19.1 얼룩 절제: 처치 때 작은 방울 수·크기, 맞을 때 바닥 얼룩 여부, 흩뿌림 배율, 채도 배율</summary>
        public static int SplatKillDrops => (int?)Ink["splat"]?["killDrops"] ?? 2;
        public static double SplatDropSize => (double?)Ink["splat"]?["dropSize"] ?? 0.3;
        public static bool SplatOnHit => (bool?)Ink["splat"]?["hitSplat"] ?? false;
        public static double SplatSpread => (double?)Ink["splat"]?["spread"] ?? 0.5;
        public static double SplatSaturation => (double?)Ink["splat"]?["saturation"] ?? 0.7;
        /// <summary>얼룩·튀김 색: 피(무채색 피격) 또는 원소 색을 진하게 한 뒤 채도를 SplatSaturation배로 낮춘다</summary>
        public static uint StainColor(uint rgb)
        {
            var c = IsPale(rgb) ? Blood : Saturate(rgb);
            double k = SplatSaturation, r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255, y = 0.3 * r + 0.59 * g + 0.11 * b;
            uint M(double q) => (uint)Math.Max(0, Math.Min(255, Math.Round(y + (q - y) * k)));
            return M(r) << 16 | M(g) << 8 | M(b);
        }
        public static int Budget(string quality) => (int?)Ink["budget"]?[Quality(quality)] ?? 2500;
        /// <summary>임팩트 프레임을 이 품질에서 쓰는가 (낮음은 impactFrame.low)</summary>
        public static bool ImpactAllowed(string quality) => Quality(quality) != "low" || ((bool?)Ink["impactFrame"]?["low"] ?? false);

        static List<CascadeTier> tiers;   // 다시 읽기 때 비워진다 (readonly 아님)
        public static List<CascadeTier> Tiers
        {
            get
            {
                if (tiers != null) return tiers;
                var l = new List<CascadeTier>();
                if (Ink["cascadeTiers"] is JArray a)
                    foreach (var t in a)
                        l.Add(new CascadeTier
                        {
                            Index = l.Count, Min = (int?)t["min"] ?? 1, Name = (string)t["name"] ?? "",
                            Width = (double?)t["width"] ?? 1, Bright = (double?)t["bright"] ?? 1, Splat = (double?)t["splat"] ?? 1,
                            EdgeScribble = (bool?)t["edgeScribble"] ?? false, Shake = (double?)t["shake"] ?? 0, Darken = (double?)t["darken"] ?? 0, Glow = (bool?)t["glow"] ?? false,
                        });
                if (l.Count == 0) l.Add(new CascadeTier());
                l.Sort((x, y) => x.Min.CompareTo(y.Min));
                for (int i = 0; i < l.Count; i++) l[i].Index = i;
                return tiers = l;
            }
        }
        public static void Reset() => tiers = null;

        /// <summary>연쇄 깊이(1부터) → 단계</summary>
        public static CascadeTier Tier(int depth)
        {
            var l = Tiers; var r = l[0];
            foreach (var t in l) if (depth >= t.Min) r = t;
            return r;
        }
        /// <summary>연쇄 소리 피치: 깊이마다 +1반음 (깊이 1 = 원래 음, 최대 semitoneMax)</summary>
        public static double Pitch(int depth)
        {
            var max = (int?)Ink["semitoneMax"] ?? 12;
            var st = Math.Max(0, Math.Min(max, depth - 1));
            return Math.Pow(2, st / 12.0);
        }

        /// <summary>잉크 색: 종이 위에서 읽히게 채도를 올리고 너무 밝은 색은 조금 누른다. 회색(채도 낮음)은 그대로</summary>
        public static uint Saturate(uint rgb)
        {
            double r = (rgb >> 16 & 255) / 255.0, g = (rgb >> 8 & 255) / 255.0, b = (rgb & 255) / 255.0;
            double mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn;
            double s = mx <= 0 ? 0 : d / mx, v = mx;
            if (s < 0.12) return rgb;
            double h;
            if (d == 0) h = 0; else if (mx == r) h = ((g - b) / d % 6 + 6) % 6; else if (mx == g) h = (b - r) / d + 2; else h = (r - g) / d + 4;
            s = Math.Min(1, s * 1.5 + 0.2); v = Math.Min(v, 0.95);
            double c = v * s, x = c * (1 - Math.Abs(h % 2 - 1)), m = v - c;
            double rr, gg, bb;
            switch ((int)h) { case 0: rr = c; gg = x; bb = 0; break; case 1: rr = x; gg = c; bb = 0; break; case 2: rr = 0; gg = c; bb = x; break; case 3: rr = 0; gg = x; bb = c; break; case 4: rr = x; gg = 0; bb = c; break; default: rr = c; gg = 0; bb = x; break; }
            uint R(double q) => (uint)Math.Max(0, Math.Min(255, Math.Round((q + m) * 255)));
            return R(rr) << 16 | R(gg) << 8 | R(bb);
        }
        /// <summary>거의 흰색·회색이면 true (얼룩을 피 색으로 바꿀 때)</summary>
        public static bool IsPale(uint rgb)
        {
            double r = (rgb >> 16 & 255), g = (rgb >> 8 & 255), b = (rgb & 255);
            double mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
            return mx <= 0 || (mx - mn) / mx < 0.25;
        }

        public static uint Css(string css)
        {
            if (string.IsNullOrEmpty(css)) return 0;
            var s = css.TrimStart('#');
            if (s.Length == 3) s = $"{s[0]}{s[0]}{s[1]}{s[1]}{s[2]}{s[2]}";
            return Convert.ToUInt32(s.Length >= 6 ? s.Substring(0, 6) : "000000", 16);
        }

        /// <summary>얼룩 상한 넘침: 넣은 순서 목록에서 지울 개수</summary>
        public static int Overflow(int count, int max) => Math.Max(0, count - Math.Max(0, max));
    }
}
