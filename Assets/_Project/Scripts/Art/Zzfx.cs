// ZzFX - Zuper Zmall Zound Zynth (Micro Edition) — MIT License, Copyright 2019 Frank Force (https://github.com/KilledByAPixel/ZzFX)
// 웹 audio/zzfx.ts(zzfxG) 이식. 무작위(randomness)는 웹처럼 0으로 굽고 변주는 재생할 때 준다 → 결정적.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Game.Art
{
    public static class Zzfx
    {
        public const int RATE = 44100;
        static double Get(IList<double> p, int i, double def) => p != null && i < p.Count ? p[i] : def;
        static int I32(double v) => (int)(long)Math.Truncate(v);   // JS |0 (값 범위 안에서)
        static double JsRound(double x) => Math.Floor(x + 0.5);

        /// <summary>zzfx 파라미터 배열 → 샘플 (-1~1). p[1](무작위)은 무시(0)</summary>
        public static float[] Generate(IList<double> p)
        {
            double volume = Get(p, 0, 1), frequency = Get(p, 2, 220), attack = Get(p, 3, 0), sustain = Get(p, 4, 0), release = Get(p, 5, 0.1);
            double shape = Get(p, 6, 0), shapeCurve = Get(p, 7, 1), slide = Get(p, 8, 0), deltaSlide = Get(p, 9, 0), pitchJump = Get(p, 10, 0), pitchJumpTime = Get(p, 11, 0);
            double repeatTime = Get(p, 12, 0), noise = Get(p, 13, 0), modulation = Get(p, 14, 0), bitCrush = Get(p, 15, 0), delay = Get(p, 16, 0), sustainVolume = Get(p, 17, 1);
            double decay = Get(p, 18, 0), tremolo = Get(p, 19, 0), filter = Get(p, 20, 0);
            const double R = RATE, PI2 = Math.PI * 2;
            double Sign(double v) => v < 0 ? -1 : 1;
            var startSlide = slide *= 500 * PI2 / R / R;
            var startFrequency = frequency *= PI2 / R;   // (1 + 0·2·rand − 0)
            var b = new List<double>();
            double t = 0, tm = 0, s = 0, f; int i = 0, j = 1, r = 0, c = 0;
            const double quality = 2; var w = PI2 * Math.Abs(filter) * 2 / R;
            double cos = Math.Cos(w), alpha = Math.Sin(w) / 2 / quality;
            double a0 = 1 + alpha, a1 = -2 * cos / a0, a2 = (1 - alpha) / a0;
            double b0 = (1 + Sign(filter) * cos) / 2 / a0, b1 = -(Sign(filter) + cos) / a0, b2 = b0;
            double x2 = 0, x1 = 0, y2 = 0, y1 = 0;
            attack = attack * R + 9; decay *= R; sustain *= R; release *= R; delay *= R;
            deltaSlide *= 500 * PI2 / (R * R * R); modulation *= PI2 / R; pitchJump *= PI2 / R; pitchJumpTime *= R;
            var rep = I32(repeatTime * R);
            var length = I32(attack + decay + sustain + release + delay);
            var crush = I32(bitCrush * 100);
            for (; i < length; i++)
            {
                ++c;
                if (crush == 0 || c % crush == 0)   // JS: !(++c % 0) = !NaN = true
                {
                    s = shape != 0 ? (shape > 1 ? (shape > 2 ? (shape > 3 ? Math.Sin(t * t * t) : Math.Max(Math.Min(Math.Tan(t), 1), -1)) : 1 - (((2 * t / PI2) % 2) + 2) % 2) : 1 - 4 * Math.Abs(JsRound(t / PI2) - t / PI2)) : Math.Sin(t);
                    s = (rep != 0 ? 1 - tremolo + tremolo * Math.Sin(PI2 * i / rep) : 1) * Sign(s) * Math.Pow(Math.Abs(s), shapeCurve) *
                        (i < attack ? i / attack : i < attack + decay ? 1 - (i - attack) / decay * (1 - sustainVolume) : i < attack + decay + sustain ? sustainVolume : i < length - delay ? (length - i - delay) / release * sustainVolume : 0);
                    s = delay != 0 ? s / 2 + (delay > i ? 0 : (i < length - delay ? 1 : (length - i) / delay) * b[I32(i - delay)] / 2 / volume) : s;
                    if (filter != 0) { var nx = b2 * x2 + b1 * x1 + b0 * s - a2 * y2 - a1 * y1; x2 = x1; x1 = s; y2 = y1; s = y1 = nx; }
                }
                f = (frequency += slide += deltaSlide) * Math.Cos(modulation * tm++);
                t += f + f * noise * Math.Sin((double)i * i * i * i * i);
                if (j != 0 && ++j > pitchJumpTime) { frequency += pitchJump; startFrequency += pitchJump; j = 0; }
                if (rep != 0 && ++r % rep == 0) { frequency = startFrequency; slide = startSlide; j = j != 0 ? j : 1; }
                b.Add(s * volume);
            }
            var o = new float[b.Count]; for (int k = 0; k < o.Length; k++) o[k] = (float)b[k];
            return o;
        }

        /// <summary>16비트 모노 WAV</summary>
        public static void SaveWav(string path, float[] samples, int rate = RATE)
        {
            using (var fs = File.Create(path))
            using (var bw = new BinaryWriter(fs, Encoding.ASCII))
            {
                int n = samples.Length;
                bw.Write(Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + n * 2); bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt ")); bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(rate); bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16);
                bw.Write(Encoding.ASCII.GetBytes("data")); bw.Write(n * 2);
                foreach (var v in samples) bw.Write((short)Math.Max(-32768, Math.Min(32767, Math.Round(v * 32767))));
            }
        }
    }
}
