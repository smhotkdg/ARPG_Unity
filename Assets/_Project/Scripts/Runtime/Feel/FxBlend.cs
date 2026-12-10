// u0.13.0 가산(ADD) 블렌드 켜고 끄기 — 웹에서 BlendModes.ADD로 그리던 것(경고 장판·포탈·화면 번쩍임)에 쓴다.
// FeelSettings.AddBlend가 켜져 있고 WorldConfig.AddMaterial이 있으면 가산 재질, 아니면 그 오브젝트의 원래 재질(프리팹 값).
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    public static class FxBlend
    {
        // 렌더러 → 원래 재질 (끌 때 되돌리려고). 렌더러가 지워지면 키도 의미가 없어지므로 가끔 비운다
        [ResetOnPlay] static Dictionary<Renderer, Material> original = new Dictionary<Renderer, Material>();

        /// <summary>u0.15.0 잉크(Cartoon)에서는 기본 알파 블렌드 — 가산은 어두운 바이옴(심연)이나 연쇄 "폭주" 단계에서만</summary>
        public static bool Overload, DarkBiome;
        public static bool On => Tune.Feel.AddBlend && WorldConfig.I.AddMaterial != null && (!ArtLib.IsCartoon || Overload || DarkBiome);

        /// <summary>렌더러 하나에 지금 설정을 적용한다 (생성·풀에서 꺼낼 때 부른다)</summary>
        public static void Apply(Renderer r)
        {
            if (r == null) return;
            if (!original.TryGetValue(r, out var orig))
            {
                if (original.Count > 512) Prune();
                orig = r.sharedMaterial; original[r] = orig;
            }
            var want = On ? WorldConfig.I.AddMaterial : orig;
            if (r.sharedMaterial != want) r.sharedMaterial = want;
        }
        public static void Apply(params Renderer[] rs) { foreach (var r in rs) Apply(r); }

        static void Prune()
        {
            var dead = new List<Renderer>();
            foreach (var kv in original) if (kv.Key == null) dead.Add(kv.Key);
            foreach (var k in dead) original.Remove(k);
        }
    }
}
