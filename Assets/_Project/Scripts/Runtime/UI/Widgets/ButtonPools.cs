// 버튼 템플릿 세 가지(보통·주요·위험)를 데이터 순서대로 꺼내 쓰는 풀 묶음 (MonoBehaviour 아님)
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    public class ButtonPools
    {
        readonly UiPool<ButtonView> normal, primary, danger;
        public ButtonPools(ButtonView n, ButtonView p, ButtonView d)
        {
            normal = new UiPool<ButtonView>(n);
            primary = p ? new UiPool<ButtonView>(p) : null; danger = d ? new UiPool<ButtonView>(d) : null;
        }
        public void Release() { normal.ReleaseAll(); primary?.ReleaseAll(); danger?.ReleaseAll(); }
        public ButtonView Add(BtnData b)
        {
            var pool = b.Variant == "go" && primary != null ? primary : b.Variant == "danger" && danger != null ? danger : normal;
            var v = pool.Get(); v?.Set(b); return v;
        }
    }
}
