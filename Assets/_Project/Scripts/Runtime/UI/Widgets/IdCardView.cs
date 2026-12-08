// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>감정 카드: 뒷면(?) → 앞면(툴팁 내용). 상태 face: Back·Front / quality: Normal·Good·Great</summary>
    public class IdCardView : ViewBase
    {
        [SerializeField] UiStateSwitch face;
        [SerializeField, Optional] UiStateSwitch quality;
        [SerializeField, Optional] TMP_Text backName;
        [SerializeField] DocView front;
        [SerializeField, Optional] ItemCellView frontIcon;
        public void SetBack(string name) { if (backName) UiText.Set(backName, name); if (Has(face, "face")) face.Set("Back"); if (quality) quality.Set("Normal"); }
        public void SetFront(ItemCellData icon, IReadOnlyList<Blk> lines, string q)
        {
            if (Has(face, "face")) face.Set("Front");
            if (quality) quality.Set(q == "great" ? "Great" : q == "good" ? "Good" : "Normal");
            if (frontIcon) { UiText.Show(frontIcon, icon != null); if (icon != null) frontIcon.Set(icon); }
            if (Has(front, "front")) front.Set(lines);
        }
    }
}
