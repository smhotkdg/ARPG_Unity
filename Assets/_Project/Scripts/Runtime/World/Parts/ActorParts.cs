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
        double labelGap = LabelGapPx, lastH = double.NaN, lastOff;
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

        /// <summary>체력바가 몸 그림 윗변 위로 떨어진 간격 (px)</summary>
        public const double HpGapPx = 8, LabelGapPx = 22;
        /// <summary>몸 그림 높이(px, 고정)에 맞춰 체력바·이름표를 둔다. bodyOffsetY = 몸의 세로 이동(px, 아래 +) — u0.16.1 몸을 따라간다</summary>
        public void SetHeight(double heightPx, double bodyOffsetY = 0)
        {
            Capture(); lastH = heightPx; lastOff = bodyOffsetY;
            if (hpBar) hpBar.localPosition = hpAuthored + Coords.Screen(0, bodyOffsetY - heightPx - HpGapPx);
            if (label) label.transform.localPosition = labelAuthored + Coords.Screen(0, bodyOffsetY - heightPx - labelGap);
        }
        /// <summary>체력바 높이 (루트 기준 px, 위로 +) — 테스트·도구용</summary>
        public double HpBarHeightPx => hpBar ? hpBar.localPosition.y * Coords.PPU : 0;
        /// <summary>프리팹에서 옮긴 체력바 높이 (px, 위로 +)</summary>
        public double HpAuthoredPx { get { Capture(); return hpAuthored.y * Coords.PPU; } }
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
            labelGap = text != null ? NameGapPx(label, hpBar && hpBg && hpBg.gameObject.activeInHierarchy ? hpBg : null) : LabelGapPx;
            if (!double.IsNaN(lastH)) SetHeight(lastH, lastOff);
        }
        /// <summary>u0.19.1 카툰: 이름 아랫변 = 체력 바 윗변 위 InkStyle.NameAboveBar(4px). 도트·바 없음 = 이전 간격</summary>
        static double NameGapPx(TMPro.TextMeshPro label, SpriteRenderer bar)
        {
            if (!ArtLib.IsCartoon || bar == null || bar.sprite == null) return LabelGapPx;
            var barH = bar.sprite.bounds.size.y * Mathf.Abs(bar.transform.lossyScale.y) * Coords.PPU;
            var textH = WorldText.SizePx(label).y;
            return HpGapPx + barH / 2 + InkStyle.NameAboveBar + textH / 2;
        }
        public void ShowShield(bool on) { if (shield) shield.gameObject.SetActive(on); if (guard) guard.gameObject.SetActive(on); }
    }
}
