// u0.12.0 풀 표시: 등록표 프리팹의 루트에 붙는다. Reusable이면 FxPool이 숨겼다가 다시 쓴다 (만들 때의 모양으로 되돌린 뒤).
using UnityEngine;

namespace Game.Runtime
{
    [DisallowMultipleComponent]
    public class PoolItem : MonoBehaviour
    {
        [Tooltip("다 쓰면 지우지 않고 숨겼다가 다시 쓴다 (자식이 프리팹 그대로일 때만)")] public bool Reusable = true;

        // 프리팹 기본값 (처음 만들 때 한 번 기록)
        [System.NonSerialized] public GameObject Source;
        [System.NonSerialized] public int ChildCount;
        [System.NonSerialized] public Vector3 Scale;
        [System.NonSerialized] public SpriteRenderer Sr;
        [System.NonSerialized] public Sprite Sprite;
        [System.NonSerialized] public Color Color;
        [System.NonSerialized] public int Order;
        [System.NonSerialized] public Material Mat;

        public void Capture(GameObject source)
        {
            Source = source; ChildCount = transform.childCount; Scale = transform.localScale;
            Sr = GetComponent<SpriteRenderer>();
            if (Sr != null) { Sprite = Sr.sprite; Color = Sr.color; Order = Sr.sortingOrder; Mat = Sr.sharedMaterial; }
        }

        /// <summary>만들 때 모양으로 (위치는 부르는 쪽이 정한다)</summary>
        public void ResetLook()
        {
            transform.localRotation = Quaternion.identity; transform.localScale = Scale;
            if (Sr != null)
            {
                Sr.sprite = Sprite; Sr.color = Color; Sr.sortingOrder = Order; Sr.sharedMaterial = Mat;
                Sr.flipX = false; Sr.flipY = false; Sr.enabled = true; Sr.drawMode = SpriteDrawMode.Simple;
            }
        }
    }
}
