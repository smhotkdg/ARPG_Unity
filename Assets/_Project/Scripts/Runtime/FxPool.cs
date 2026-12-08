// u0.8.0 성능 풀 → u0.12.0 프리팹 풀: 등록표(WorldPrefabs)의 프리팹을 Instantiate하고, 다 쓰면 숨겼다가 다시 쓴다.
// 동작(그림·순서·시간)은 그대로. 코드로 GameObject를 만들지 않는다.
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    public class FxPool
    {
        readonly Dictionary<GameObject, Stack<PoolItem>> free = new Dictionary<GameObject, Stack<PoolItem>>();
        readonly Transform root;
        public int Created, Reused;
        public FxPool(Transform root) { this.root = root; }

        static WorldPrefabs P => WorldConfig.I.Prefabs;

        /// <summary>프리팹 하나 꺼내기 (parent 없으면 풀 루트 아래)</summary>
        public GameObject Spawn(GameObject prefab, Transform parent = null, string name = null)
        {
            var at = parent != null ? parent : root;
            if (free.TryGetValue(prefab, out var st))
                while (st.Count > 0)
                {
                    var it = st.Pop(); if (!it) continue;
                    Reused++;
                    it.transform.SetParent(at, false); it.ResetLook();
                    if (name != null) it.gameObject.name = name;
                    it.gameObject.SetActive(true);
                    return it.gameObject;
                }
            Created++;
            var go = Object.Instantiate(prefab, at, false);
            if (name != null) go.name = name;
            var pi = go.GetComponent<PoolItem>(); if (pi != null) pi.Capture(prefab);
            return go;
        }
        public GameObject Spawn(string kind, Transform parent = null, string name = null) => Spawn(P.Kind(kind), parent, name);

        /// <summary>그림 키의 이펙트 스프라이트 (등록표 Fx 칸 → 없으면 Fx_Sprite). 프리팹에 그림이 있으면 그 그림, 없으면 ArtLib</summary>
        public SpriteRenderer Sprite(string key)
        {
            var go = Spawn(P.FxFor(key), null, key);
            var sr = go.GetComponent<SpriteRenderer>();
            var pi = go.GetComponent<PoolItem>();
            if (pi == null || pi.Sprite == null) sr.sprite = ArtLib.Code(key);
            return sr;
        }

        /// <summary>월드 글자 (피해 숫자 프리팹: 글자 + 그림자)</summary>
        public TMPro.TextMeshPro Text(string text, double px, Color color, int order, string kind = "DamageNumber")
        {
            var tm = Spawn(kind).GetComponent<TMPro.TextMeshPro>();
            WorldText.Reset(tm, text, px, color, order);
            return tm;
        }

        /// <summary>풀 프리팹이면 숨기고 돌려놓는다. 자식 구성이 바뀌었거나(다른 것이 붙음) 풀 대상이 아니면 지운다</summary>
        public void Release(GameObject go)
        {
            if (!go) return;
            var pi = go.GetComponent<PoolItem>();
            if (pi == null || !pi.Reusable || pi.Source == null || go.transform.childCount != pi.ChildCount) { Object.Destroy(go); return; }
            go.SetActive(false);
            go.transform.SetParent(root, false);
            if (!free.TryGetValue(pi.Source, out var st)) free[pi.Source] = st = new Stack<PoolItem>();
            st.Push(pi);
        }
    }
}
