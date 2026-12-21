// u0.15.0 이펙트 가독성 설정. 세이브 Settings의 확장 칸(Extra)에 둔다 — 웹 세이브 형식·골든 비교를 바꾸지 않으려고.
//   fxOpacity  내 이펙트 불투명도 0.25~1 (기본 1)   fxQuality  low / med / high (기본 high)   impactFrame  흑백 반전 프레임 (기본 켬)
// 화면 흔들림 세기는 기존 Settings.Shake.
using System;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Runtime
{
    public static class FxPrefs
    {
        public static double Opacity(Settings s) => Math.Max(0.1, Math.Min(1, Num(s, "fxOpacity", 1)));
        public static void SetOpacity(Settings s, double v) => Put(s, "fxOpacity", Math.Max(0.1, Math.Min(1, v)));
        public static string Quality(Settings s) => InkRules.Quality(Str(s, "fxQuality", "high"));
        public static void SetQuality(Settings s, string q) => Put(s, "fxQuality", InkRules.Quality(q));
        public static bool ImpactFrame(Settings s) => Bool(s, "impactFrame", true);
        public static void SetImpactFrame(Settings s, bool on) => Put(s, "impactFrame", on);

        /// <summary>u0.20.0 플레이어 주변 빛 (가장자리 어둡게)</summary>
        public static bool PlayerLight(Settings s) => Bool(s, "playerLight", true);
        public static void SetPlayerLight(Settings s, bool on) => Put(s, "playerLight", on);
        static double Num(Settings s, string k, double d) => s?.Extra != null && s.Extra.TryGetValue(k, out var t) && t != null && (t.Type == JTokenType.Float || t.Type == JTokenType.Integer) ? (double)t : d;
        static string Str(Settings s, string k, string d) => s?.Extra != null && s.Extra.TryGetValue(k, out var t) && t?.Type == JTokenType.String ? (string)t : d;
        static bool Bool(Settings s, string k, bool d) => s?.Extra != null && s.Extra.TryGetValue(k, out var t) && t?.Type == JTokenType.Boolean ? (bool)t : d;
        static void Put(Settings s, string k, JToken v) { if (s?.Extra != null) s.Extra[k] = v; }
    }
}
