// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>전투 HUD: 체력·기력 구슬, 경험치, 스킬 줄(우클릭·좌클릭·1~4·구르기), 버프, 대상·보스 체력바, 맵 정보, 실패 문구, 구급 상자 벨트,
    /// 저체력 비네트, 줍기 줄(머리 위), '사거리 밖' 글자. 자주 바뀌는 구슬·칸은 프리팹 안 별도 Canvas.</summary>
    public class HudView : ViewBase
    {
        [SerializeField] BarView hpOrb;
        [SerializeField] BarView mpOrb;
        [SerializeField, Optional] UiStateSwitch mpGain;
        [SerializeField] BarView xpBar;
        [SerializeField] SkillSlotView rightClickSlot;
        [SerializeField] SkillSlotView mainSlot;
        [SerializeField] SkillSlotView[] skillSlots = Array.Empty<SkillSlotView>();
        [SerializeField] SkillSlotView dashSlot;
        [SerializeField, Optional] TMP_Text inactiveCards;
        [SerializeField, Optional] LabelView buffTemplate;
        [SerializeField] GameObject targetFrame;
        [SerializeField] TMP_Text targetName;
        [SerializeField, Optional] UiStateSwitch targetElite;
        [SerializeField] BarView targetBar;
        [SerializeField] GameObject bossFrame;
        [SerializeField] TMP_Text bossName;
        [SerializeField] BarView bossBar;
        [SerializeField, Optional] BarView bossStagger;
        [SerializeField] TMP_Text mapInfo;
        [SerializeField, Optional] LabelView failMessage;
        [SerializeField, Optional] CanvasGroup lowHpVignette;
        [SerializeField, Optional] GameObject potionBelt;
        [SerializeField, Optional] LabelView potionTemplate;
        [SerializeField, Optional] TMP_Text potionKey;
        [SerializeField, Optional] LabelView feedTemplate;
        [SerializeField, Optional] LabelView rangeText;
        UiPool<LabelView> buffs, pips, feeds;

        public SkillSlotView RightClick => rightClickSlot;
        public SkillSlotView Main => mainSlot;
        public SkillSlotView Dash => dashSlot;
        public IReadOnlyList<SkillSlotView> Skills => skillSlots;

        public void SetHp(float frac, string text) { if (Has(hpOrb, "hpOrb")) { hpOrb.Set(frac); hpOrb.SetText(text); } }
        public void SetMp(float frac, string text) { if (Has(mpOrb, "mpOrb")) { mpOrb.Set(frac); mpOrb.SetText(text); } }
        public void SetMpGain(bool on) { if (mpGain) mpGain.Set(on ? "Gain" : "Normal"); }
        public void SetXp(float frac, string text) { if (Has(xpBar, "xpBar")) { xpBar.Set(frac); xpBar.SetText(text); } }
        public void SetInactive(string s) { if (inactiveCards) { UiText.Show(inactiveCards, !string.IsNullOrEmpty(s)); UiText.Set(inactiveCards, s); } }
        public void SetBuffs(IReadOnlyList<(string text, string state)> list)
        {
            if (!buffTemplate) return;
            buffs ??= new UiPool<LabelView>(buffTemplate);
            buffs.Sync(list, (v, b, _) => { v.Set(b.text); v.SetState(b.state); });
        }
        public void SetTarget(bool on, string name, bool elite, float frac)
        {
            if (!Has(targetFrame, "targetFrame")) return;
            UiText.Show(targetFrame, on); if (!on) return;
            UiText.Set(targetName, name); if (targetElite) targetElite.Set(elite ? "Elite" : "Normal"); targetBar?.Set(frac);
        }
        public void SetBoss(bool on, string name, float frac, float stagger, bool staggered)
        {
            if (!Has(bossFrame, "bossFrame")) return;
            UiText.Show(bossFrame, on); if (!on) return;
            UiText.Set(bossName, name); bossBar?.Set(frac);
            if (bossStagger) { bossStagger.Set(stagger); bossStagger.SetState(staggered ? "Active" : "Normal"); }
        }
        public void SetInfo(string s) { if (Has(mapInfo, "mapInfo")) UiText.Set(mapInfo, s); }
        public void SetFail(string text, float alpha) { if (!failMessage) return; if (text != null) failMessage.Set(text); failMessage.SetAlpha(alpha); }
        public void SetLowHp(float alpha) { if (lowHpVignette) lowHpVignette.alpha = alpha; }
        public void SetPotions(int cap, int full, string key)
        {
            if (potionBelt) UiText.Show(potionBelt, cap > 0);
            if (potionKey) UiText.Set(potionKey, key);
            if (!potionTemplate) return;
            pips ??= new UiPool<LabelView>(potionTemplate);
            pips.ReleaseAll();
            for (int i = 0; i < cap; i++) pips.Get().SetState(i < full ? "Full" : "Empty");
            if (potionKey) potionKey.transform.SetAsLastSibling();
        }
        // 머리 위 줍기 줄 (패널 좌표로 놓는다)
        public LabelView NewFeed() { if (!feedTemplate) return null; feeds ??= new UiPool<LabelView>(feedTemplate); return feeds.Get(); }
        public void ReleaseFeed(LabelView v) => feeds?.Release(v);
        public void ClearFeed() => feeds?.ReleaseAll();
        public void SetRange(bool on, Vector2 panel, string text, Color color)
        {
            if (!rangeText) return;
            UiText.Show(rangeText, on); if (!on) return;
            rangeText.Set(text); rangeText.SetColor(color); UiRoot.Place(rangeText.Rect, panel);
        }
        public override void PreviewSample()
        {
            SetHp(0.7f, "70 / 100"); SetMp(0.4f, "40 / 100"); SetXp(0.55f, "Lv 7  ·  550 / 1000");
            SetInfo("<b>지하 1층 — 무너진 회랑</b>\n처치 42 · 골드 315"); SetTarget(true, "정예 구울", true, 0.6f); SetBoss(false, "", 0, 0, false);
            SetBuffs(new[] { ("함성 5s", "Buff"), ("분노 ×3", "Rage") }); SetPotions(3, 2, "Q");
        }
    }
}
