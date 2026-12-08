// 화면 목록: 화면 ID → 화면 프리팹 + 층. 화면을 통째로 바꾸려면 새 프리팹에 같은 View를 붙이고 여기 칸만 바꾼다(코드 수정 없음).
// 데이터 색(희귀도 등)·커서 그림 덮어쓰기는 UiColors.cs.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.UI
{
    public enum UiLayer { Hud, Panel, Modal, Tooltip, Notify, Tutorial }

    [CreateAssetMenu(menuName = "Game/UI Screens", fileName = "UiScreens")]
    public class UiScreens : ScriptableObject
    {
        [Serializable] public class Entry { public string Id; public GameObject Prefab; public UiLayer Layer; }
        public List<Entry> Screens = new List<Entry>();
        public Entry Find(string id) { foreach (var e in Screens) if (e.Id == id) return e; return null; }
    }
}
