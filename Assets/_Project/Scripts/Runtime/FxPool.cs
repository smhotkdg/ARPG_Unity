// u0.8.0 성능: 연출용 스프라이트·월드 글자 오브젝트 풀. 동작(그림·순서·시간)은 그대로, 만들고 지우는 대신 숨겼다가 다시 쓴다.
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    public class FxPool
    {
        /// <summary>풀에서 나온 오브젝트 표시 (0 = 스프라이트, 1 = 글자)</summary>
        public class Tag : MonoBehaviour { public int Kind; }
        readonly Stack<SpriteRenderer> sprites = new Stack<SpriteRenderer>();
        readonly Stack<TMPro.TextMeshPro> texts = new Stack<TMPro.TextMeshPro>();
        readonly Transform root;
        public int Created, Reused;
        public FxPool(Transform root) { this.root = root; }

        public SpriteRenderer Sprite(string name)
        {
            while (sprites.Count > 0)
            {
                var sr = sprites.Pop(); if (!sr) continue;
                Reused++;
                var go = sr.gameObject; go.name = name; go.transform.SetParent(root, false);
                go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
                sr.flipX = false; sr.flipY = false; sr.enabled = true; sr.drawMode = SpriteDrawMode.Simple;
                go.SetActive(true);
                return sr;
            }
            Created++;
            var g = new GameObject(name); g.transform.SetParent(root, false);
            g.AddComponent<Tag>().Kind = 0;
            return g.AddComponent<SpriteRenderer>();
        }

        public TMPro.TextMeshPro Text(string text, double px, Color color, int order)
        {
            while (texts.Count > 0)
            {
                var tm = texts.Pop(); if (!tm) continue;
                Reused++;
                tm.transform.SetParent(root, false); tm.transform.localRotation = Quaternion.identity;
                WorldText.Reset(tm, text, px, color, order);
                tm.gameObject.SetActive(true);
                return tm;
            }
            Created++;
            var t = WorldText.Make(root, text, px, color, order);
            t.gameObject.AddComponent<Tag>().Kind = 1;
            return t;
        }

        /// <summary>풀 오브젝트면 숨기고 돌려놓는다. 다른 부품이 붙었으면(자식 등) 그냥 지운다</summary>
        public void Release(GameObject go)
        {
            if (!go) return;
            var tag = go.GetComponent<Tag>();
            var extraChildren = tag != null && go.transform.childCount > (tag.Kind == 1 ? 1 : 0);
            if (tag == null || extraChildren || go.GetComponents<Component>().Length != (tag != null && tag.Kind == 1 ? 4 : 3)) { Object.Destroy(go); return; }
            go.SetActive(false);
            if (tag.Kind == 0) sprites.Push(go.GetComponent<SpriteRenderer>());
            else texts.Push(go.GetComponent<TMPro.TextMeshPro>());
        }
    }
}
