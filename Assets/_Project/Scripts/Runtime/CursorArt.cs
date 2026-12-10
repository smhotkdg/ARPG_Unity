// web ui/cursors.ts: 상황별 커서 — 기본(화살표) / 몬스터 위(검) / 아이템 위(손) / 상호작용 대상 위(문). 같은 SVG 경로를 Ctx2D로 그린다
using System.Collections.Generic;
using Game.Core;
using Game.Art;
using UnityEngine;

namespace Game.Runtime
{
    public static class CursorArt
    {
        class Shape { public string D, Fill, Stroke; public double Width; }
        static readonly Dictionary<string, (Shape[] shapes, Vector2 hot)> DEFS = new Dictionary<string, (Shape[], Vector2)>
        {
            ["default"] = (new[] { new Shape { D = "M3 2 L3 24 L9 18 L13 28 L17 26 L13 17 L21 17 Z", Fill = "#e8d8b0", Stroke = "#2a1c0c", Width = 1.6 } }, new Vector2(3, 2)),
            ["attack"] = (new[]
            {
                new Shape { D = "M4 4 L8 4 L22 18 L18 22 L4 8 Z", Fill = "#d8dce8", Stroke = "#20242c", Width = 1.4 },
                new Shape { D = "M17 23 L23 17 L26 20 L20 26 Z", Fill = "#8a5a2a", Stroke = "#20242c", Width = 1.2 },
                new Shape { D = "M23 23 L28 28", Stroke = "#5a3a1a", Width = 3 },
                new Shape { D = "M6 6 L20 20", Stroke = "rgba(255,255,255,0.7)", Width = 1 },
            }, new Vector2(5, 5)),
            ["item"] = (new[] { new Shape { D = "M11 15 L11 5 Q11 3 13 3 Q15 3 15 5 L15 13 L15 10 Q15 8 17 8 Q19 8 19 10 L19 13 L19 11 Q19 9 21 9 Q23 9 23 11 L23 14 L23 13 Q23 11 25 11 Q27 11 27 13 L27 20 Q27 28 19 29 L16 29 Q12 29 9 25 L5 19 Q4 17 6 16 Q8 15 10 18 Z", Fill = "#f0d8a8", Stroke = "#3a2410", Width = 1.4 } }, new Vector2(13, 4)),
            ["interact"] = (new[]
            {
                new Shape { D = "M6 29 L6 7 Q6 3 16 3 Q26 3 26 7 L26 29 Z", Fill = "#6a4a26", Stroke = "#20140a", Width = 1.6 },
                new Shape { D = "M10 29 L10 9 Q10 7 16 7 Q22 7 22 9 L22 29 Z", Fill = "#2a1a0c" },
                new Shape { D = "M3 29 L29 29", Stroke = "#9fd0ff", Width = 2 },
            }, new Vector2(16, 16)),
        };
        [ResetOnPlay] static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        [ResetOnPlay] static string current;   // 플레이 시작에 커서를 다시 입히게

        public static Texture2D Texture(string kind)
        {
            if (UnityCache.CacheGet(cache, kind, out var t) && t != null) return t;
            var c = new Game.Art.Canvas(32, 32); var x = new Ctx2D(c);
            foreach (var s in DEFS[kind].shapes)
            {
                SvgPath.Trace(x, s.D);
                if (s.Fill != null) { x.FillStyle = s.Fill; x.Fill(); }
                if (s.Stroke != null) { x.StrokeStyle = s.Stroke; x.LineWidth = s.Width; x.Stroke(); }
            }
            if (kind == "interact") { x.BeginPath(); x.Arc(19, 19, 1.6, 0, System.Math.PI * 2); x.FillStyle = "#e8c060"; x.Fill(); }
            t = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
#if UNITY_EDITOR
            t.alphaIsTransparency = true;   // 에디터 전용 속성 — 빌드에는 없다 (u0.13.0 빌드에서 발견)
#endif
            t.LoadRawTextureData(c.ToBytes(true)); t.Apply();
            return cache[kind] = t;
        }

        /// <summary>바뀔 때만 OS 커서를 바꾼다</summary>
        public static void Set(string kind)
        {
            if (kind == current) return;
            current = kind;
            var o = UI.UiColors.Cursor(kind);   // UiColors 덮어쓰기 (하드웨어 커서)
            if (o != null) Cursor.SetCursor(o.Texture, o.Hotspot, CursorMode.Auto);
            else Cursor.SetCursor(Texture(kind), DEFS[kind].hot, CursorMode.Auto);
        }
    }
}
