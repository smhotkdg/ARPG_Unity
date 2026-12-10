// 모든 View의 바탕: 필수 참조 검사(비면 경고 한 번 + 그 기능만 끔), [Optional] 표시, 에디터 우클릭 메뉴 Auto Bind · Preview Sample.
// View 규칙: [SerializeField] 참조 + Set 함수 + 이벤트만. 계산·Sim 접근·Find·new GameObject·AddComponent 금지 (Instantiate는 템플릿 풀로만).
using System;
using Game.Core;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Runtime.UI
{
    /// <summary>없어도 되는 참조 (장식 등) — 비어 있어도 경고하지 않는다</summary>
    [AttributeUsage(AttributeTargets.Field)] public class OptionalAttribute : PropertyAttribute { }

    public abstract class ViewBase : MonoBehaviour
    {
        HashSet<string> warned;
        /// <summary>참조가 있으면 true. 없으면 경고를 한 번만 남기고 false (그 기능만 건너뛴다)</summary>
        protected bool Has(Object o, string what)
        {
            if (o) return true;
            warned ??= new HashSet<string>();
            if (warned.Add(what)) Debug.LogWarning($"[UI] {GetType().Name}({name}): '{what}' 참조가 비어 있어 그 기능을 끕니다 — 프리팹에서 연결하거나 우클릭 › Auto Bind", this);
            return false;
        }

        static IEnumerable<FieldInfo> RefFields(Type t)
        {
            for (var x = t; x != null && x != typeof(ViewBase); x = x.BaseType)
                foreach (var f in x.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (f.IsNotSerialized || (!f.IsPublic && f.GetCustomAttribute<SerializeField>() == null)) continue;
                    if (typeof(Object).IsAssignableFrom(f.FieldType)) yield return f;
                }
        }
        /// <summary>비어 있는 필수 참조 이름 (검사기·테스트용)</summary>
        public List<string> MissingRequired() =>
            RefFields(GetType()).Where(f => f.GetCustomAttribute<OptionalAttribute>() == null && !(Object)f.GetValue(this)).Select(f => f.Name).ToList();
        /// <summary>이 View가 참조하는 오브젝트 (Inspector 표시용)</summary>
        public IEnumerable<Object> References() => RefFields(GetType()).Select(f => (Object)f.GetValue(this)).Where(o => o);

        /// <summary>샘플 데이터로 채우기 (갤러리·프리팹 미리보기) — 각 View가 덮어쓴다</summary>
        public virtual void PreviewSample() { }
        /// <summary>샘플 에셋(UI/Samples)으로 채우기. 덮어쓰지 않은 View는 PreviewSample()의 기본 값</summary>
        public virtual void ApplySample(UiSample s) => PreviewSample();
        /// <summary>에디터가 넣는다: 프리팹 편집 중 샘플을 넣기 전에 상태를 저장해 두고, 프리팹 저장 때 되돌린다</summary>
        [KeepOnPlay("에디터 미리보기 훅 — 에디터 코드가 로드 때 한 번 넣는다")] public static Action<ViewBase, UiSample> EditorPreview;

#if UNITY_EDITOR
        [ContextMenu("Auto Bind")]
        public void AutoBind()
        {
            UnityEditor.Undo.RecordObject(this, "Auto Bind");
            var all = GetComponentsInChildren<Transform>(true);
            int n = 0;
            foreach (var f in RefFields(GetType()))
            {
                if ((Object)f.GetValue(this)) continue;
                var key = f.Name.TrimStart('_').Replace("m_", "");
                var tr = all.FirstOrDefault(t => t != transform && string.Equals(t.name, key, StringComparison.OrdinalIgnoreCase));
                if (tr == null) continue;
                Object v = f.FieldType == typeof(GameObject) ? tr.gameObject : f.FieldType == typeof(Transform) ? tr : (Object)tr.GetComponent(f.FieldType);
                if (v) { f.SetValue(this, v); n++; }
            }
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[UI] Auto Bind: {name} — {n}개 연결, 남은 필수 참조 {MissingRequired().Count}개");
        }
        [ContextMenu("Preview Sample")]
        void PreviewSampleMenu() { if (EditorPreview != null) EditorPreview(this, null); else PreviewSample(); }
#endif
    }
}
