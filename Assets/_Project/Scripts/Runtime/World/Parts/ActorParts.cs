// u0.12.0 캐릭터·몬스터 프리팹의 View: 그림자·몸·체력바·무력화 게이지·이름표·방패 참조 + Set 함수. 움직임(트윈·번쩍임)은 ActorView가 한다.
// 체력바(HpBar)·이름표(Label)의 위치는 몸 그림 높이에서 정하고, 프리팹에서 옮긴 만큼 더한다.
using Game.Runtime.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Runtime
{
    public class ActorParts : ViewBase
    {
        [SerializeField] SortingGroup group;
        [SerializeField] SpriteRenderer shadow;
        [SerializeField] SpriteRenderer body;
        [Optional, SerializeField] Transform hpBar;
        [Optional, SerializeField] SpriteRenderer hpBg, hpFill, stgBg, stgFill;
        [Optional, SerializeField] TMPro.TextMeshPro label;
        [Optional, SerializeField] SpriteRenderer shield, guard;
        [Optional, SerializeField, Tooltip("시체 연출 (처음엔 꺼 둔다)")] CorpseAnim corpse;

        Vector3 hpAuthored, labelAuthored; bool captured;
        Sprite authoredBody;

        public SortingGroup Group => group;
        public SpriteRenderer Shadow => shadow;
        public SpriteRenderer Body => body;
        public SpriteRenderer HpBg => hpBg; public SpriteRenderer HpFill => hpFill;
        public SpriteRenderer StgBg => stgBg; public SpriteRenderer StgFill => stgFill;
        public TMPro.TextMeshPro Label => label;
        public SpriteRenderer Shield => shield; public SpriteRenderer Guard => guard;
        public CorpseAnim Corpse => corpse;
        /// <summary>프리팹(변형)에 넣어 둔 몸 그림 — 있으면 코드 그림 대신 쓴다</summary>
        public Sprite AuthoredBody { get { Capture(); return authoredBody; } }

        void Capture()
        {
            if (captured) return; captured = true;
            authoredBody = body != null ? body.sprite : null;
            if (hpBar) hpAuthored = hpBar.localPosition;
            if (label) labelAuthored = label.transform.localPosition;
        }

        /// <summary>몸 그림 높이(px)에 맞춰 체력바·이름표를 둔다</summary>
        public void SetHeight(double heightPx)
        {
            Capture();
            if (hpBar) hpBar.localPosition = hpAuthored + Coords.Screen(0, -heightPx - 8);
            if (label) label.transform.localPosition = labelAuthored + Coords.Screen(0, -heightPx - 22);
        }
        public void SetHpVisible(bool hp, bool stagger)
        {
            if (hpBg) hpBg.enabled = hp; if (hpFill) hpFill.enabled = hp;
            if (stgBg) stgBg.enabled = stagger; if (stgFill) stgFill.enabled = stagger;
        }
        public void ShowHpBar(bool on) { if (hpBar) hpBar.gameObject.SetActive(on); }
        public void ShowLabel(string text, Color color)
        {
            if (!label) return;
            label.gameObject.SetActive(text != null);
            if (text != null) WorldText.Set(label, text, color);
        }
        public void ShowShield(bool on) { if (shield) shield.gameObject.SetActive(on); if (guard) guard.gameObject.SetActive(on); }
    }
}
