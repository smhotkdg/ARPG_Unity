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
        static readonly JObject SFX = Db.Raw("sfx");
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly Dictionary<AudioSource, string> owner = new Dictionary<AudioSource, string>();
        readonly Transform root;
        public int Played, Skipped;
        public AudioBank(Transform parent)
        {
            root = new GameObject("Audio").transform; root.SetParent(parent, false);
            for (int i = 0; i < 24; i++) { var s = root.gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; pool.Add(s); }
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
        public void Play(string name, double vol, double pitch, Settings st)
        {
            var (key, d) = Resolve(name);
            if (key == null || st == null || st.Muted) { Skipped++; return; }
            var lim = (int?)SFX["maxConcurrent"]?[key] ?? (int)SFX["maxConcurrent"]["_default"];
            int busy = 0; AudioSource free = null;
            foreach (var s in pool) { if (s.isPlaying) { if (owner.TryGetValue(s, out var o) && o == key) busy++; } else if (free == null) free = s; }
            if (busy >= lim || free == null) { Skipped++; return; }
            var clip = Clip(key, d); if (clip == null) { Skipped++; return; }
            double pv = (double)SFX["pitchVar"], vv = (double)SFX["volVar"];
            free.clip = clip;
            free.pitch = (float)(pitch * (1 + (Random.value * 2 - 1) * pv));
            free.volume = Mathf.Clamp01((float)(((double?)d["vol"] ?? 1) * vol * (1 + (Random.value * 2 - 1) * vv) * st.MasterVolume * st.SfxVolume));
            owner[free] = key;
            free.Play(); Played++;
        }
    }
}
