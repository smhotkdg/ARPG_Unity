// audio/sfx.ts 이식: sfx.json 소리를 ZzFX(Game.Art.Zzfx)로 만들어 AudioClip으로 재생. 같은 소리 동시 재생 수 제한, 재생마다 피치·볼륨 ±변주.
// 같은 생성기로 Generated/Audio/*.wav 도 굽는다(에디터 메뉴·헤드리스 도구) — 실행 중엔 메모리에서 바로 만든다(빌드에도 같은 소리).
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Runtime
{
    public class AudioBank
    {
        static JObject SFX = Db.Raw("sfx");
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly Dictionary<AudioSource, string> owner = new Dictionary<AudioSource, string>();
        readonly Transform root;
        public int Played, Skipped;
        readonly AudioRig rig;
        static AudioMix Mix => Tune.Audio;
        /// <summary>Audio 프리팹 (효과음 소스 여러 개 + 환경음 소스)</summary>
        public AudioBank(Transform parent)
        {
            rig = WorldConfig.I.Prefabs.Spawn("Audio", parent, "Audio").GetComponent<AudioRig>();
            root = rig.transform;
            foreach (var s in rig.Sfx) { s.playOnAwake = false; s.spatialBlend = 0; pool.Add(s); }
        }
        static (string key, JObject def) Resolve(string name)
        {
            var n = name; var d = SFX["sounds"][n] as JObject;
            for (int i = 0; d?["alias"] != null && i < 3; i++) { n = (string)d["alias"]; d = SFX["sounds"][n] as JObject; }
            return d == null ? (null, null) : (n, d);
        }
        public AudioClip Clip(string key, JObject d)
        {
            if (clips.TryGetValue(key, out var c)) return c;
            var p = d["zzfx"]?.Select(x => (double)x).ToList();
            if (p == null) { clips[key] = null; return null; }
            var samples = Game.Art.Zzfx.Generate(p);
            c = AudioClip.Create(key, Mathf.Max(1, samples.Length), 1, Game.Art.Zzfx.RATE, false);
            if (samples.Length > 0) c.SetData(samples, 0);
            clips[key] = c; return c;
        }
        public void Play(string name, double vol, double pitch, Settings st, string bus = null, double delay = 0)
        {
            var (key, d) = Resolve(name);
            if (key == null || st == null || st.Muted) { Skipped++; return; }
            var lim = (int?)SFX["maxConcurrent"]?[key] ?? (int)SFX["maxConcurrent"]["_default"];
            int busy = 0; AudioSource free = null;
            var voices = Mathf.Min(pool.Count, Mathf.Max(1, Mix.Voices));
            for (int i = 0; i < voices; i++) { var s = pool[i]; if (s.isPlaying) { if (owner.TryGetValue(s, out var o) && o == key) busy++; } else if (free == null) free = s; }
            if (busy >= lim || free == null) { Skipped++; return; }
            var clip = Clip(key, d); if (clip == null) { Skipped++; return; }
            double pv = (double)SFX["pitchVar"], vv = (double)SFX["volVar"];
            free.clip = clip;
            free.pitch = (float)(pitch * (1 + (Random.value * 2 - 1) * pv));
            var mix = bus == "ambient" ? Mix.AmbientMul : Mix.SfxMul; var per = Mix.VolumeOf(key);
            var vol0 = ((double?)d["vol"] ?? 1) * vol * (1 + (Random.value * 2 - 1) * vv) * st.MasterVolume * (bus == "ambient" ? st.AmbientVolume : st.SfxVolume);
            free.volume = Mathf.Clamp01((float)(mix == 1 && per == 1 ? vol0 : vol0 * mix * per));
            owner[free] = key;
            if (delay > 0) free.PlayDelayed((float)delay); else free.Play();
            Played++;
        }

        // ---------------- 환경음 (web startAmbient) ----------------
        // 바람: 갈색 잡음 → 대역 통과(420Hz, Q 0.7, 0.09Hz로 ±260Hz 흔들림), 웅웅거림: 사인 48·48.7·96.3Hz + 느린 떨림.
        // WebAudio 그래프 대신 4초 반복 클립을 미리 계산한다. 물방울·벌레는 0.25초마다 확률로 짧은 소리.
        AudioSource ambSrc; JObject ambCfg; double ambTick; Settings ambSt;
        public string AmbientKey { get; private set; }
        public void StartAmbient(string key, Settings st)
        {
            StopAmbient();
            ambCfg = (SFX["ambient"][key] ?? SFX["ambient"]["1"]) as JObject; ambSt = st; AmbientKey = key;
            double wind = (double)ambCfg["wind"], hum = (double)ambCfg["hum"];
            if (wind <= 0 && hum <= 0) return;
            const int rate = 44100; int len = rate * 4; var data = new float[len];
            var rnd = new System.Random(key.GetHashCode());
            double last = 0;
            // 대역 통과 (RBJ biquad, 중심 주파수를 LFO로 흔듦)
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int i = 0; i < len; i++)
            {
                double t = (double)i / rate, v = 0;
                if (wind > 0)
                {
                    last = (last + 0.02 * (rnd.NextDouble() * 2 - 1)) / 1.02; var x = last * 3.5;
                    // 4초 반복에 맞춰 LFO 주기를 4초 배수 근처로 (0.09Hz → 0.25Hz 단위로 맞추면 너무 빨라 0.0 지점만 맞춘다)
                    var f0 = 420 + 260 * System.Math.Sin(2 * System.Math.PI * 0.25 * t);
                    var w0 = 2 * System.Math.PI * f0 / rate; var al = System.Math.Sin(w0) / (2 * 0.7);
                    double b0 = al, b2 = -al, a0 = 1 + al, a1 = -2 * System.Math.Cos(w0), a2 = 1 - al;
                    var y = (b0 * x + b2 * x2 - a1 * y1 - a2 * y2) / a0;
                    x2 = x1; x1 = x; y2 = y1; y1 = y;
                    v += y * wind * Mix.WindGain;
                }
                if (hum > 0)
                {
                    foreach (var (f, d) in new[] { (48.0, 0.0), (48.75, 0.0), (96.25, 0.25) })
                    {
                        var g = hum * (d > 0 ? Mix.HumOvertoneGain : Mix.HumGain) + hum * Mix.HumWobble * System.Math.Sin(2 * System.Math.PI * (0.25 + d) * t);
                        v += System.Math.Sin(2 * System.Math.PI * f * t) * g;
                    }
                }
                data[i] = (float)v;
            }
            // 이음매: 앞뒤 50ms 교차
            int fade = rate / 20; for (int i = 0; i < fade; i++) { var k = (float)i / fade; data[i] = data[i] * k + data[len - fade + i] * (1 - k); }
            var clip = AudioClip.Create("ambient_" + key, len - fade, 1, rate, false); var trimmed = new float[len - fade]; System.Array.Copy(data, trimmed, len - fade); clip.SetData(trimmed, 0);
            ambSrc = rig.Ambient; ambSrc.clip = clip; ambSrc.loop = true; ambSrc.playOnAwake = false;
            ambSrc.volume = Mathf.Clamp01((float)(st.MasterVolume * st.AmbientVolume * Mix.AmbientMul)); ambSrc.mute = st.Muted; ambSrc.Play();
        }
        public void StopAmbient()
        {
            if (ambSrc) { ambSrc.Stop(); Object.Destroy(ambSrc.clip); ambSrc.clip = null; }
            ambSrc = null; ambCfg = null; AmbientKey = null;
        }

        // ---------------- 저체력 심장 박동 (web setHeartbeat) ----------------
        double beatRate, beatInt, beatT;

        /// <summary>매 프레임: 물방울·벌레 타이머, 심장 박동, 환경음 볼륨</summary>
        public void Update(double dt, Settings st)
        {
            if (ambCfg != null)
            {
                if (ambSrc) { ambSrc.volume = Mathf.Clamp01((float)(st.MasterVolume * st.AmbientVolume * Mix.AmbientMul)); ambSrc.mute = st.Muted; }
                ambTick -= dt;
                while (ambTick <= 0)
                {
                    var tick = Mathf.Max(0.01f, Mix.AmbientTick); ambTick += tick;
                    double drips = (double)ambCfg["drips"], insects = (double)ambCfg["insects"];
                    if (drips > 0 && Random.value < drips * tick) Play("drip", Mix.DripVolume.x + Random.value * (Mix.DripVolume.y - Mix.DripVolume.x), 0.7 + Random.value * 0.8, st, "ambient");
                    if (insects > 0 && Random.value < insects * tick) Play("insect", Mix.InsectVolume, 0.8 + Random.value * 0.5, st, "ambient");
                }
            }
            if (beatRate > 0)
            {
                beatT -= dt;
                if (beatT <= 0) { Play("heartbeat", Mix.HeartbeatVolume + beatInt * Mix.HeartbeatBoost, 1, st); Play("heartbeat", Mix.Heartbeat2Volume, Mix.Heartbeat2Pitch, st, null, Mix.Heartbeat2Delay); beatT = beatRate; }
            }
        }
        /// <summary>intensity 0이면 멈춤, 0~1이면 낮을수록 느리게</summary>
        public void SetHeartbeat(double intensity, double minSec = 0.55, double maxSec = 1.1)
        {
            var rate = intensity <= 0 ? 0 : maxSec - (maxSec - minSec) * intensity;
            beatInt = intensity;
            if (System.Math.Abs(rate - beatRate) < 0.05) return;
            var was = beatRate; beatRate = rate;
            if (rate > 0 && was <= 0) beatT = 0;   // 처음엔 바로 한 번
        }
    }
}
