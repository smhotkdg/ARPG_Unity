// ZzFX 이식 확인: 웹 zzfxG 샘플을 JSON으로 (무작위 0)
import { zzfxG } from '../../../ARPG_web/src/audio/zzfx';
import SFX from '../../../ARPG_web/src/data/sfx.json';
const out: Record<string, { n: number; sum: number; sumsq: number; s: number[] }> = {};
for (const [k, d] of Object.entries(SFX.sounds as Record<string, { zzfx?: number[] }>)) {
  if (!d.zzfx) continue;
  const p = [...d.zzfx]; p[1] = 0;
  const b = zzfxG(...(p as Parameters<typeof zzfxG>));
  let sum = 0, sumsq = 0; for (const v of b) { sum += v; sumsq += v * v; }
  out[k] = { n: b.length, sum, sumsq, s: [b[100] ?? 0, b[1000] ?? 0, b[Math.floor(b.length / 2)] ?? 0] };
}
console.log(JSON.stringify(out));
