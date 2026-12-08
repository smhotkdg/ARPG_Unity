// 상태 표현 = 자식 켜고 끄기. 상태 이름 → 켤 오브젝트 목록. 다른 상태 목록에만 있는 오브젝트는 끈다.
// 코드는 Set("Locked")만 부르고, 각 상태가 어떻게 보이는지는 프리팹에서 자식을 꾸며 정한다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Ui State Switch")]
    public class UiStateSwitch : MonoBehaviour
    {
        [Serializable] public class State { public string Name; public GameObject[] On = Array.Empty<GameObject>(); }
        public State[] States = Array.Empty<State>();
        [SerializeField] string current;
        public string Current => current;

        public bool HasState(string name) { foreach (var s in States) if (s.Name == name) return true; return false; }

        public void Set(string name, bool force = false)
        {
            if (!force && name == current) return;
            current = name;
            State target = null;
            foreach (var s in States) if (s.Name == name) target = s;
            var on = new HashSet<GameObject>(); if (target != null) foreach (var o in target.On) if (o) on.Add(o);
            foreach (var s in States) foreach (var o in s.On) if (o && !on.Contains(o) && o.activeSelf) o.SetActive(false);
            foreach (var o in on) if (!o.activeSelf) o.SetActive(true);
        }
        public void Set(bool on, string whenTrue, string whenFalse) => Set(on ? whenTrue : whenFalse);
    }
}
