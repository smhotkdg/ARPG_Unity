// u0.18.1 이펙트 시트 그림 찾기: Art/Cartoon/fx/fx_<시트>_<칸>.png (Tools/Art/Process Cartoon Sources, 칸 이름표 = layout.json fx 시트).
// 애니메이션 칸 = <키>_0, _1, … (번호 순서 그대로). 그림이 없거나(도트 스타일·시트 없음) 이펙트 품질 "낮음"이면 null → 부르는 쪽이 지금 코드 연출을 쓴다.
// 매 프레임 할당 없음: 칸 묶음(Sprite[])을 기본 키 문자열로 한 번만 만든다.
using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    public static class FxSheets
    {
        [ResetOnPlay] static Dictionary<string, Sprite[]> frames = new Dictionary<string, Sprite[]>();
        [ResetOnPlay] static Dictionary<string, Sprite> single = new Dictionary<string, Sprite>();
        [ResetOnPlay] static Dictionary<(string, string), Sprite> fitted = new Dictionary<(string, string), Sprite>();
        /// <summary>이펙트 품질 "낮음" (InkFx가 매 프레임 넣는다)</summary>
        [ResetOnPlay] public static bool Low;
        [KeepOnPlay("빈 배열 상수 (Unity 오브젝트 없음)")] static readonly Sprite[] None = new Sprite[0];

        public static bool On => ArtLib.IsCartoon && !(Low && InkRules.LowUsesCode);
        public static string Key(string sheet, string cell) => "fx_" + sheet + "_" + cell;

        /// <summary>칸 하나 (없으면 null)</summary>
        public static Sprite Get(string key)
        {
            if (!On || key == null) return null;
            if (single.TryGetValue(key, out var s) && s) return s;
            s = ArtLib.CartoonSprite(key);
            single[key] = s; return s;
        }
        public static bool Has(string key) => Get(key) != null;

        /// <summary>애니메이션 칸 묶음 &lt;키&gt;_0… (빠진 번호에서 멈춘다, 없으면 빈 배열)</summary>
        public static Sprite[] Frames(string baseKey)
        {
            if (!On || baseKey == null) return None;
            if (frames.TryGetValue(baseKey, out var a) && (a.Length == 0 || a[0])) return a;
            var l = new List<Sprite>();
            for (int i = 0; i < 64; i++) { var s = ArtLib.CartoonSprite(baseKey + "_" + i); if (s == null) break; l.Add(s); }
            a = l.ToArray(); frames[baseKey] = a; return a;
        }
        /// <summary>반복 재생: t초 + phase(칸 수 단위 어긋남) → 칸 (없으면 null)</summary>
        public static Sprite Loop(string baseKey, double t, int phase = 0)
        {
            var a = Frames(baseKey); if (a.Length == 0) return null;
            var i = (int)Math.Floor(t * InkRules.SheetFps) + phase;
            return a[((i % a.Length) + a.Length) % a.Length];
        }
        /// <summary>한 번 재생: 끝 칸에서 멈춘다</summary>
        public static Sprite Once(string baseKey, double t)
        {
            var a = Frames(baseKey); if (a.Length == 0) return null;
            return a[Math.Min(a.Length - 1, Math.Max(0, (int)Math.Floor(t * InkRules.SheetFps)))];
        }
        /// <summary>번호로 고르기 (무작위 칸)</summary>
        public static Sprite Pick(string baseKey, int i)
        {
            var a = Frames(baseKey); if (a.Length == 0) return null;
            return a[((i % a.Length) + a.Length) % a.Length];
        }

        /// <summary>코드 그림 codeKey와 월드 폭이 같은 시트 칸 (기존 연출의 배율·트윈을 그대로 쓰려고). 없으면 null</summary>
        public static Sprite Fit(string key, string codeKey)
        {
            if (!On || key == null) return null;
            var ck = (key, codeKey);
            if (fitted.TryGetValue(ck, out var s) && s) return s;
            var src = Get(key); var code = ArtLib.Code(codeKey);
            if (src == null) { fitted[ck] = null; return null; }
            var w = code != null ? code.bounds.size.x : src.bounds.size.x; if (w <= 0) w = src.bounds.size.x;
            w *= (float)InkRules.SheetScale(codeKey);   // u0.19.2 시트 그림을 한 단계 작게 (범위 그림 제외)
            var r = src.rect;
            s = Sprite.Create(src.texture, r, new Vector2(src.pivot.x / r.width, src.pivot.y / r.height), r.width / w, 0, SpriteMeshType.FullRect);
            s.name = key; fitted[ck] = s; return s;
        }

        /// <summary>ArtLib 캐시를 비울 때 같이 (그림을 다시 처리한 뒤)</summary>
        public static void Clear() { frames.Clear(); single.Clear(); fitted.Clear(); }
    }
}
