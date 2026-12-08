// web ui/Identify.ts: 미감정 장비가 카드처럼 한 장씩 뒤집히며 옵션 공개
using System;
using System.Collections.Generic;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class IdentifyPresenter
    {
        public const string ID = "identify";
        readonly UiRoot root; IdentifyView v;
        List<EquipItem> items; IReadOnlyList<IdCardView> cards; ItemCtx ctx;
        Action<string> sfx; Action persist, onDone; Action<string, string> jackpot;
        int i; bool finished, open; float nextAt;
        public bool Open => open;
        public IdentifyPresenter(UiRoot root) { this.root = root; }

        public void Show(List<EquipItem> list, ItemCtx c, Action<string> playSfx, Action save, Action done, string title = "감정", Action<string, string> jp = null)
        {
            v = root.Show<IdentifyView>(ID); if (!v) { done?.Invoke(); return; }
            items = list; ctx = c; sfx = playSfx; persist = save; onDone = done; jackpot = jp;
            i = 0; finished = false; open = true; nextAt = Time.unscaledTime + 0.6f;
            cards = v.Set(title, $"{list.Count}점 — 카드를 한 장씩 뒤집는다", list.Count);
            for (int k = 0; k < cards.Count; k++) cards[k].SetBack(list[k].Name);
            v.Button.SetLabel("건너뛰기 ▶▶");
            v.Button.Bind(() => { if (finished) Close(); else Finish(); });
            UiStack.Instance.Remove(ID);
            UiStack.Instance.Push(new UiEntry { Id = ID, Close = Finish });
        }

        void Reveal(int k)
        {
            var it = items[k];
            Gamble.Appraise(ctx.Profile, it);
            cards[k].SetFront(ItemTooltip.Icon(it, ctx), ItemTooltip.Build(it, ctx), Items.IdentifyQuality(it));
        }
        void Flip()
        {
            if (i >= items.Count) { Finish(); return; }
            var k = i++; Reveal(k);
            var q = Items.IdentifyQuality(items[k]);
            if (q == "great") { sfx("jackpot"); jackpot?.Invoke("감정 대성공!", items[k].Name); } else sfx(q == "good" ? "dropRare" : "drop");
            nextAt = Time.unscaledTime + (q == "great" ? 1.5f : 0.75f);
        }
        void Finish()
        {
            if (finished) return;
            finished = true;
            for (; i < items.Count; i++) Reveal(i);
            persist();
            v.Button.SetLabel("베이스캠프로 ▶");
            UiStack.Instance.Remove(ID);
            UiStack.Instance.Push(new UiEntry { Id = ID, Close = Close });
        }
        void Close() { if (!open) return; open = false; UiStack.Instance.Remove(ID); root.Hide(ID); onDone?.Invoke(); }

        public void Update() { if (open && !finished && Time.unscaledTime >= nextAt) Flip(); }
    }
}
