// u0.16.1 스프라이트의 보이는 윗변: 칸 위쪽 투명 여백을 빼고 가장 위 불투명(알파 > 16) 줄. 스프라이트마다 한 번만 재고 기억한다.
//   읽을 수 없는 텍스처(실행 중 만든 것)는 RenderTexture로 한 번 복사해 읽는다. 체력바·이름표 높이(ActorView.RefreshHeight)용 — 매 프레임 쓰지 않는다.
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    public static class SpriteTop
    {
        const byte Cut = 16;
        [ResetOnPlay] static readonly Dictionary<Sprite, float> cache = new Dictionary<Sprite, float>();

        /// <summary>피벗 기준 보이는 윗변 (스프라이트 로컬 유닛, 위로 +). 그림을 못 읽으면 bounds.max.y</summary>
        public static float Units(Sprite s)
        {
            if (s == null) return 0;
            if (cache.TryGetValue(s, out var v)) return v;
            v = s.bounds.max.y;
            var row = TopRow(s);   // 칸 아래에서 센 가장 위 불투명 줄 (없으면 -1)
            if (row >= 0) v = (row + 1 - s.pivot.y) / s.pixelsPerUnit;
            if (cache.Count > 4096) cache.Clear();
            cache[s] = v; return v;
        }

        static int TopRow(Sprite s)
        {
            var t = s.texture; if (t == null) return -1;
            var r = s.textureRect; int x0 = (int)r.x, y0 = (int)r.y, w = (int)r.width, h = (int)r.height;
            if (w <= 0 || h <= 0) return -1;
            Color32[] px = null; int stride = w, ox = 0, oy = 0;
            try { if (t.isReadable) { px = t.GetPixels32(); stride = t.width; ox = x0; oy = y0; } }
            catch { px = null; }
            Texture2D tmp = null;
            if (px == null)
            {
                var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(t, rt);
                var old = RenderTexture.active; RenderTexture.active = rt;
                tmp = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tmp.ReadPixels(new Rect(x0, y0, w, h), 0, 0); tmp.Apply();
                RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
                px = tmp.GetPixels32(); stride = w;
            }
            int top = -1;
            for (int y = h - 1; y >= 0 && top < 0; y--)
                for (int x = 0; x < w; x++) if (px[(y + oy) * stride + x + ox].a > Cut) { top = y; break; }
            if (tmp != null) { if (Application.isPlaying) Object.Destroy(tmp); else Object.DestroyImmediate(tmp); }
            return top;
        }
        public static void Clear() => cache.Clear();
    }
}
