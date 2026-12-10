// web src/ui/UiStack.ts — 열린 패널을 연 순서대로 기록하고, ESC는 가장 위의 패널 하나만 닫는다.
// 닫을 수 없는 선택창(레벨업·탈출 선택·사망)은 여기에 넣지 않는다. 엔진 비의존 (UI Toolkit 쪽은 OnOrder로 정렬 순서를 받는다).
using System;
using Game.Core;
using System.Collections.Generic;
using System.Linq;

namespace Game.Sim
{
    public class UiEntry
    {
        public string Id; public Action Close;
        /// <summary>쌓인 순서가 바뀌면 불린다 (웹 zIndex = 40 + i)</summary>
        public Action<int> OnOrder;
    }

    public class UiStack
    {
        public static UiStack Instance = new UiStack();
        [ResetOnPlay] static void ResetOnPlay() => Instance = new UiStack();
        List<UiEntry> items = new List<UiEntry>();
        /// <summary>같은 id가 이미 있으면 맨 위로 옮긴다</summary>
        public void Push(UiEntry e)
        {
            items = items.Where(x => x.Id != e.Id).ToList();
            items.Add(e);
            for (int i = 0; i < items.Count; i++) items[i].OnOrder?.Invoke(40 + i);
        }
        public void Remove(string id) { items = items.Where(x => x.Id != id).ToList(); }
        public bool Has(string id) => items.Any(x => x.Id == id);
        public UiEntry Top() => items.Count > 0 ? items[items.Count - 1] : null;
        public int Size => items.Count;
        public List<string> Ids() => items.Select(x => x.Id).ToList();
        /// <summary>맨 위 하나를 닫는다. 닫은 게 있으면 true</summary>
        public bool CloseTop()
        {
            if (items.Count == 0) return false;
            var e = items[items.Count - 1]; items.RemoveAt(items.Count - 1);
            e.Close?.Invoke();
            return true;
        }
        public void Clear() { items = new List<UiEntry>(); }
    }
}
