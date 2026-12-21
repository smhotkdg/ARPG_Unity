// web ui/InventoryPanel.ts: 판 중 가방 — 장비 + 가방 + 안전 주머니 + 능력치 + '주변'(바닥 아이템) 목록.
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class InventoryPresenter
    {
        public const string ID = "inventory";
        public bool IsOpen { get; private set; }
        readonly UiRoot root; readonly InventoryView v;
        readonly ItemBoardPresenter board; readonly GameSession s; readonly GameRunner g; readonly ItemCtx ctx;
        string nearbySig = ""; bool skipEquip;
        public ItemBoardPresenter Board => board;

        public InventoryPresenter(UiRoot root, GameRunner g, GameSession s, ItemCtx ctx)
        {
            this.root = root; this.g = g; this.s = s; this.ctx = ctx;
            v = root.Get<InventoryView>(ID);
            board = new ItemBoardPresenter(new BoardHooks
            {
                Equipment = () => s.Run.Equipment, Level = () => s.Run.Level,
                OnChanged = () => s.OnEquipmentChanged(),
                OnDropOutside = (item, _) => { s.DropItemToGround(item); return true; },
                OnSocket = (rune, target) => s.Socket(rune, target),
                ExtraTooltip = (it, where) => s.WeaponSwapLines(it, where),
                Panel = v, NearbyCol = v ? v.NearbyColumn : null,
                Toast = t => g.Ui?.Notify.Toast(t),
                Ctx = () => ctx,
            }, root);
            if (!v) return;
            board.MountEquip(v.Equip);
            board.MountGrid(v.Bag, new BoardGrid { Id = "bag", Inv = s.Run.Inventory });
            board.MountGrid(v.Safe, new BoardGrid { Id = "safe", Inv = s.Run.SafePouch });
            v.Close.Clicked += () => Toggle(false);
            if (v.SkipEquip) { v.SkipEquip.Set(" 장비 제외", false); v.SkipEquip.Changed += b => skipEquip = b; }
            if (v.PickAll) v.PickAll.Clicked += () => { s.PickAllNearby(skipEquip); Render(); };
            s.EquipmentChanged += () => { if (IsOpen) Render(); };
        }

        public void Toggle(bool? on = null)
        {
            var want = on ?? !IsOpen;
            if (want == IsOpen) { if (want) UiStack.Instance.Push(new UiEntry { Id = ID, Close = () => Toggle(false) }); return; }
            IsOpen = want;
            if (want) { root.Show<InventoryView>(ID); UiStack.Instance.Push(new UiEntry { Id = ID, Close = () => Toggle(false) }); Render(); }
            else { root.Hide(ID); UiStack.Instance.Remove(ID); TooltipPresenter.Instance?.Hide(); board.CancelDrag(); }
        }

        public void Render()
        {
            if (!IsOpen || !v) return;
            board.Render(); RenderStats(); RefreshNearby(true);
        }

        public void Update()
        {
            if (!IsOpen) return;
            board.Update();
            RefreshNearby();
        }

        /// <summary>'주변' 목록: 내용이 바뀐 경우에만 다시 그린다</summary>
        public void RefreshNearby(bool force = false)
        {
            if (!IsOpen || !v) return;
            var rows = s.NearbyRows();
            // u0.19.2 골드 더미는 한 줄로 합친다 (더미마다 한 줄이라 목록이 골드로 덮였다). 누르면 골드를 모두 줍는다
            var goldIds = rows.Where(r => r.Item == null && r.Glyph == "◎").Select(r => r.Id).ToList();
            if (goldIds.Count > 1)
            {
                double sum = 0; foreach (var id in goldIds) sum += s.Loot.ById(id)?.Drop.Amount ?? 0;
                var first = rows.First(r => r.Id == goldIds[0]);
                rows = rows.Where(r => !goldIds.Contains(r.Id)).ToList();
                rows.Insert(0, new NearbyRow { Id = first.Id, Name = $"{JsFmt.Num(sum)} 골드 ({goldIds.Count}더미)", Color = first.Color, Size = "", Glyph = "◎" });
            }
            var sig = string.Join(",", rows.Select(r => r.Id)) + "/" + goldIds.Count;
            if (!force && sig == nearbySig) return;
            nearbySig = sig;
            v.ClearNearby(rows.Count == 0);
            foreach (var r in rows)
            {
                var row = v.AddNearby(); if (!row) break;
                row.Set(r.Item != null ? ItemArt.Texture(r.Item) : null, r.Glyph, $"<color={r.Color}>{r.Name}</color>" + (r.Item != null ? ItemArt.SocketDots(r.Item) : ""), r.Size);
                var rr = r; var ptr = row.Pointer; if (!ptr) continue;
                ptr.ClearHandlers();
                ptr.Down += e =>
                {
                    if (e.Button != 0) return;
                    if (rr.Item == null)
                    {
                        if (rr.Glyph == "◎" && goldIds.Count > 1) foreach (var id in goldIds) s.NearbyClick(id, false, false);
                        else s.NearbyClick(rr.Id, e.Ctrl, e.Shift);
                        RefreshNearby(true); return;
                    }
                    board.StartExternalDrag(new ItemBoardPresenter.Src
                    {
                        Item = rr.Item, From = "ext",
                        OnClick = (ctrl, shift) => { s.NearbyClick(rr.Id, ctrl, shift); Render(); },
                        Take = () => s.TakeFromGround(rr.Id),
                        Equip = () => s.EquipFromGroundId(rr.Id),
                    }, null, e.Screen);
                };
                if (r.Item != null)
                {
                    var it = r.Item;
                    ptr.Enter += p => TooltipPresenter.Instance?.Show(ItemTooltip.Build(it, ctx, new TooltipOpts { Compare = it is EquipItem, Equipment = s.Run.Equipment, Level = s.Run.Level, Hint = it is EquipItem ? "Ctrl+클릭: 바로 장착" : null, Extra = s.WeaponSwapLines(it, "grid") }), ItemTooltip.Icon(it, ctx), p);
                    ptr.Move += p => TooltipPresenter.Instance?.Move(p);
                    ptr.Exit += () => TooltipPresenter.Instance?.Hide();
                }
            }
        }

        void RenderStats()
        {
            var st = s.World.Player.Stats; var run = s.Run;
            var d = new Doc();
            void Row(string k, string val) => d.Kv(k, $"<b>{val}</b>");
            Row("레벨", JsFmt.Num(run.Level)); Row("피해", $"{JsFmt.Num(st.MinDamage)} - {JsFmt.Num(st.MaxDamage)}"); Row("초당 공격", JsFmt.Fixed(st.AttacksPerSecond, 2));
            Row("화염/냉기 피해", $"{JsFmt.Num(st.FireDamage)} / {JsFmt.Num(st.ColdDamage)}"); Row("최대 체력", JsFmt.Num(st.MaxHp)); Row("최대 기력", JsFmt.Num(st.MaxMana));
            Row("방어도", $"{JsFmt.Num(st.Armor)} ({JsFmt.Num(JsMath.Round(st.DamageReduction * 100))}%)"); Row("화염/냉기 저항", $"{JsFmt.Num(st.FireRes)}% / {JsFmt.Num(st.ColdRes)}%");
            Row("치명타", $"{JsFmt.Num(st.CritChance)}%"); Row("이동 속도", $"{(st.MoveSpeedPct >= 0 ? "+" : "")}{JsFmt.Num(st.MoveSpeedPct)}%");
            Row("골드/매직 발견", $"{JsFmt.Num(st.GoldFind)}% / {JsFmt.Num(st.MagicFind)}%"); Row("골드 (이번 판)", JsFmt.Num(run.Gold));
            v.SetStats(d);
        }

        public void Flash(int uid) => board.Flash(uid);
        public void Destroy() { UiStack.Instance.Remove(ID); board.Destroy(); TooltipPresenter.Instance?.Hide(); root.Hide(ID); IsOpen = false; }
    }
}
