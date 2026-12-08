// 반복 요소(가방 칸·목록 줄·알림 등) 풀: 템플릿(꺼 둔 자식 또는 위젯 프리팹)을 Instantiate해 재사용한다.
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Runtime.UI
{
    public class UiPool<T> where T : Component
    {
        readonly T template; readonly Transform parent;
        readonly List<T> live = new List<T>(); readonly Stack<T> free = new Stack<T>();
        public IReadOnlyList<T> Live => live;
        public UiPool(T template, Transform parent = null)
        {
            this.template = template; this.parent = parent != null ? parent : template != null ? template.transform.parent : null;
            if (template != null && template.gameObject.scene.IsValid() && template.transform.parent == this.parent) template.gameObject.SetActive(false);
        }
        public bool Valid => template != null && parent != null;

        public T Get()
        {
            if (!Valid) return null;
            var t = free.Count > 0 ? free.Pop() : Object.Instantiate(template, parent, false);
            t.gameObject.SetActive(true); t.transform.SetAsLastSibling();
            live.Add(t); return t;
        }
        public void Release(T t) { if (t == null || !live.Remove(t)) return; t.gameObject.SetActive(false); free.Push(t); }
        public void ReleaseAll() { foreach (var t in live) if (t) { t.gameObject.SetActive(false); free.Push(t); } live.Clear(); }

        /// <summary>개수만큼 맞추고 각각 채운다</summary>
        public void Sync<D>(IReadOnlyList<D> data, Action<T, D, int> fill)
        {
            ReleaseAll();
            if (data == null || !Valid) return;
            for (int i = 0; i < data.Count; i++) fill(Get(), data[i], i);
        }
    }
}
