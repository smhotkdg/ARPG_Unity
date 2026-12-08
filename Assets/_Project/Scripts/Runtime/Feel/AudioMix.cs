// u0.12.0 소리 섞기 (Settings/Feel/AudioMix.asset): 종류별 볼륨 배율 · 환경음 · 심장 박동. 플레이 중에 고치면 다음 재생부터 반영.
// 기본값 = u0.11.0 코드 값 (배율 1). 소리 자체(ZzFX 매개변수)는 Data/sfx.json.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    [CreateAssetMenu(menuName = "Game/Audio Mix", fileName = "AudioMix")]
    public class AudioMix : ScriptableObject
    {
        [Serializable] public class SoundVolume { [Tooltip("sfx.json 소리 이름 (별칭을 따라간 뒤의 이름)")] public string Name; [Range(0, 2)] public float Volume = 1; }

        [Header("전체")]
        [Range(0, 2)] public float SfxMul = 1;
        [Range(0, 2)] public float AmbientMul = 1;
        [Tooltip("동시에 쓸 효과음 소스 수 (Audio 프리팹의 AudioSource 수가 한도)")] public int Voices = 24;
        [Tooltip("소리별 볼륨 배율 (없으면 1)")] public List<SoundVolume> Sounds = new List<SoundVolume>();

        [Header("환경음 (4초 반복 클립 — 바꾸면 다음 층부터)")]
        public float WindGain = 0.5f;
        public float HumGain = 0.14f;
        public float HumOvertoneGain = 0.06f;
        public float HumWobble = 0.05f;
        [Tooltip("물방울·벌레 확률 검사 간격 (초)")] public float AmbientTick = 0.25f;
        [Tooltip("물방울 볼륨 범위")] public Vector2 DripVolume = new Vector2(0.5f, 1f);
        public float InsectVolume = 0.6f;

        [Header("저체력 심장 박동")]
        public float HeartbeatVolume = 0.6f;
        [Tooltip("위험할수록 더하는 볼륨")] public float HeartbeatBoost = 0.5f;
        [Tooltip("두 번째 박동: 볼륨 · 높이 · 늦춤(초)")] public float Heartbeat2Volume = 0.4f, Heartbeat2Pitch = 0.9f, Heartbeat2Delay = 0.16f;

        Dictionary<string, float> map; int mapCount = -1;
        public float VolumeOf(string sound)
        {
            if (Sounds.Count == 0) return 1;
            if (map == null || mapCount != Sounds.Count) { map = new Dictionary<string, float>(); foreach (var s in Sounds) if (!string.IsNullOrEmpty(s.Name)) map[s.Name] = s.Volume; mapCount = Sounds.Count; }
            return map.TryGetValue(sound, out var v) ? v : 1;
        }
        void OnValidate() { map = null; }
    }
}
