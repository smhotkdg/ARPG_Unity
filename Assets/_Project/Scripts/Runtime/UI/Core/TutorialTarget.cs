// 튜토리얼이 밝힐 대상 표시. Key = tutorials.json의 target 선택자 그대로 (예: ".minimap", ".overlay.levelup .choice-row").
// 문서(DocView) 안 블록은 Presenter가 Blk.Target으로 넣고, DocView가 템플릿의 이 컴포넌트에 옮긴다.
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Tutorial Target")]
    public class TutorialTarget : MonoBehaviour
    {
        [Tooltip("tutorials.json target 선택자 (비우면 대상 아님)")] public string Key;
        [ResetOnPlay] static readonly List<TutorialTarget> live = new List<TutorialTarget>();
        void OnEnable() => live.Add(this);
        void OnDisable() => live.Remove(this);
        public static string Normalize(string sel) => (sel ?? "").Replace("\"", "").Replace("'", "").Trim();
        /// <summary>켜져 있는 대상 중 선택자가 같은 마지막 것</summary>
        public static RectTransform Find(string selector)
        {
            var key = Normalize(selector);
            if (key == "") return null;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var t = live[i];
                if (t && t.isActiveAndEnabled && Normalize(t.Key) == key) return t.transform as RectTransform;
            }
            return null;
        }
    }
}
