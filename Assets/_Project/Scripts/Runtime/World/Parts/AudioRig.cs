// u0.12.0 소리 프리팹 (Audio): 효과음 소스 여러 개 + 환경음 소스 하나. 재생 규칙은 AudioBank.
using System.Collections.Generic;
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime
{
    public class AudioRig : ViewBase
    {
        [SerializeField] AudioSource ambient;
        [SerializeField, Tooltip("효과음 소스 (같은 오브젝트의 AudioSource들)")] List<AudioSource> sfx = new List<AudioSource>();
        public AudioSource Ambient => ambient;
        public IReadOnlyList<AudioSource> Sfx => sfx;
    }
}
