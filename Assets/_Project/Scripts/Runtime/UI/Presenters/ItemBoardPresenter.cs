// web ui/ItemBoard.ts 이식: 여러 격자(가방·안전 주머니·창고)와 장비 칸 사이의 끌어다 놓기.
// 판 중 가방과 베이스캠프 창고가 함께 쓴다. 장착 규칙은 Sim EquipRules. 칸 찾기는 레이캐스트 결과의 컴포넌트(이름 아님).
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime.UI
{
    public class BoardHooks
    {
        public Func<Equipment> Equipment;
        public Func<double> Level;
        public Action OnChanged;
        public Func<Item, ItemBoardPresenter.Src, bool> OnDropOutside;
        public Func<Item, EquipItem, bool> OnSocket;
        public Func<Item, BoardGrid, bool> OnRightClick;
        public Action<Item> OnPick;
        public Func<Item, string, string> Hint;
        /// <summary>이 화면 안에 놓으면 패널 안으로 취급</summary>
        public Component Panel;
        /// <summary>바닥 '주변' 목록 (여기에 놓으면 버리기)</summary>
        public Component NearbyCol;
        /// <summary>우클릭 메뉴 (아이템, 격자 또는 null, 장비 칸 또는 null, 화면 좌표)</summary>
        public Action<Item, BoardGrid, string, Vector2> OnContextMenu;
        public Func<Item, string, List<string>> ExtraTooltip;
        public Action<string> Toast;
        public Func<ItemCtx> Ctx;
    }

    public class ItemBoardPresenter
    {
        public const string DRAG = "drag";
        const int CELL = ItemArt.CELL;

        public class Src
        {
            public Item Item; public string From;   // grid | equip | ext
            public BoardGrid Grid; public string Slot;
            public Action<bool, bool> OnClick; public Action Take; public Func<bool> Equip;   // ext
        }

        public readonly List<BoardGrid> Grids = new List<BoardGrid>();
        readonly List<ItemGridView> views = new List<ItemGridView>();
        readonly BoardHooks hooks; readonly UiRoot root;
        EquipBoxView equipBox;
        Src drag; ItemCellView dragEl; Vector2 downAt; DragView dv;
        ItemCellView previewTarget;
        public int? SelectedUid;
        readonly Dictionary<int, ItemCellView> itemEls = new Dictionary<int, ItemCellView>();
        readonly Dictionary<ItemCellView, ItemCellData> cellData = new Dictionary<ItemCellView, ItemCellData>();
        readonly Dictionary<ItemCellView, float> flashes = new Dictionary<ItemCellView, float>();

        public ItemBoardPresenter(BoardHooks hooks, UiRoot root) { this.hooks = hooks; this.root = root; }
        public void Destroy() => CancelDrag();
        public bool Dragging => drag != null;

        public void MountEquip(EquipBoxView box) => equipBox = box;
        public void MountGrid(ItemGridView v, BoardGrid g)
        {
            if (!v) return;
            v.Grid = g; views.Add(v); Grids.Add(g);
            v.SetSize(g.Inv.Cols, g.Inv.Rows, CELL);
        }

        ItemCellData Data(Item it) => ItemArt.Cell(it, CELL, true, hooks.Ctx().Profile.Settings);

        public void Render()
        {
            itemEls.Clear(); cellData.Clear();
            var eq = hooks.Equipment();
            if (equipBox)
                foreach (var sv in equipBox.Slots)
                {
                    if (!sv) continue;
                    var slot = sv.Slot; var it = eq.Get(slot);
                    if (it == null && slot == "shield" && Weapons.IsTwoHanded(eq.Get("weapon"))) { sv.SetEmpty("양손 무기", true); continue; }
                    if (it == null) { sv.SetEmpty(Slots.SLOT_NAMES.Get(slot), false, ItemArt.SlotGhost(slot)); continue; }
                    var d = Data(it);
                    var cell = sv.SetItem(d); if (!cell) continue;
                    Bind(cell, it, d, "equip", null, slot);
                }
            foreach (var v in views)
            {
                var g = (BoardGrid)v.Grid;
                v.SetSize(g.Inv.Cols, g.Inv.Rows, CELL);
                v.Clear();
                foreach (var en in g.Inv.Entries.ToList())
                {
                    var d = Data(en.Item);
                    var cell = v.Add(d, en.X, en.Y); if (!cell) continue;
                    Bind(cell, en.Item, d, "grid", g, null);
                }
            }
        }

        void Bind(ItemCellView cell, Item it, ItemCellData d, string where, BoardGrid g, string slot)
        {
            cell.Item = it; itemEls[it.Uid] = cell; cellData[cell] = d;
            cell.SetState(it.Uid == SelectedUid ? "Selected" : "Normal");
            var ptr = cell.Pointer; if (!ptr) return;
            ptr.ClearHandlers();
            ptr.Down += e =>
            {
                var eq = hooks.Equipment();
                if (e.Button == 0) StartDrag(where == "equip" ? new Src { Item = it, From = "equip", Slot = slot } : new Src { Item = it, From = "grid", Grid = g }, cell, e.Screen);
                else if (e.Button == 1)
                {
                    TooltipPresenter.Instance?.Hide();
                    if (hooks.OnContextMenu != null) { hooks.OnContextMenu(it, g, slot, e.Screen); return; }
                    if (where == "equip") { if (EquipRules.UnequipTo(eq, slot, Grids.FirstOrDefault())) Changed(); return; }
                    var handled = hooks.OnRightClick != null ? hooks.OnRightClick(it, g) : (it is EquipItem ei && EquipRules.EquipFrom(eq, g, ei, hooks.Toast));
                    if (handled) Changed();
                }
            };
            ptr.Enter += p =>
            {
                cell.SetHover(true);
                if (drag != null) return;
                var hint = hooks.Hint?.Invoke(it, where) ?? (it is EquipItem ? (where == "grid" ? "우클릭: 장착" : "우클릭: 해제") : null);
                var c2 = hooks.Ctx();
                TooltipPresenter.Instance?.Show(ItemTooltip.Build(it, c2, new TooltipOpts { Compare = where == "grid" && it is EquipItem, Hint = hint, Equipment = hooks.Equipment(), Level = hooks.Level(), Extra = hooks.ExtraTooltip?.Invoke(it, where) }), ItemTooltip.Icon(it, c2), p);
            };
            ptr.Move += p => { if (drag == null) TooltipPresenter.Instance?.Move(p); };
            ptr.Exit += () => { cell.SetHover(false); TooltipPresenter.Instance?.Hide(); };
        }

        public void Flash(int uid)
        {
            if (!itemEls.TryGetValue(uid, out var e) || !e) return;
            e.SetState("Flash"); flashes[e] = Time.unscaledTime + 0.9f;
        }

        // ---------------- 끌기 ----------------
        public void StartExternalDrag(Src src, ItemCellView el, Vector2 screen) => StartDrag(src, el, screen);
        void StartDrag(Src src, ItemCellView el, Vector2 screen)
        {
            TooltipPresenter.Instance?.Hide();
            drag = src; dragEl = el; downAt = screen;
            if (el) el.SetState("Dragging");
            dv = root.Show<DragView>(DRAG);
            if (dv) dv.SetGhost(ItemArt.Cell(src.Item, CELL, false));
            MoveGhost(screen);
        }
        void MoveGhost(Vector2 screen)
        {
            if (!dv || drag == null) return;
            var (w, h) = Items.ItemSize(drag.Item); var p = root.ScreenToPanel(screen);
            dv.MoveGhost(new Vector2(p.x - w * CELL / 2f, p.y - h * CELL / 2f));
        }
        public void CancelDrag()
        {
            ClearSocketPreview();
            if (dv) dv.Hide();
            if (dragEl && dragEl.Item != null) dragEl.SetState(dragEl.Item is Item i && i.Uid == SelectedUid ? "Selected" : "Normal");
            dragEl = null; drag = null;
            foreach (var v in views) if (v) v.HideHighlight();
        }

        EquipSlotView SlotUnder(Vector2 p) { var s = root.Under<EquipSlotView>(p); return s && equipBox && s.transform.IsChildOf(equipBox.transform) ? s : null; }
        ItemGridView GridUnder(Vector2 p) { var g = root.Under<ItemGridView>(p); return g && views.Contains(g) ? g : null; }
        ItemCellView CellUnder(Vector2 p) => root.Under<ItemCellView>(p);
        static (int x, int y, double fx, double fy) CellAt(Vector2 p, ItemGridView v, Item item)
        {
            var c = v.CellAt(p);
            double fx = c.x, fy = c.y;
            var (w, h) = Items.ItemSize(item);
            return ((int)JsMath.Round(fx - w / 2.0), (int)JsMath.Round(fy - h / 2.0), fx, fy);
        }

        void ClearSocketPreview()
        {
            if (dv) dv.SetPreview(null, null, Vector2.zero);
            if (previewTarget && cellData.TryGetValue(previewTarget, out var d)) { previewTarget.Set(d); previewTarget.SetState(previewTarget.Item is Item i && i.Uid == SelectedUid ? "Selected" : "Normal"); }
            previewTarget = null;
        }
        static readonly Dictionary<string, string> PV = new Dictionary<string, string> { ["done"] = "Done", ["progress"] = "Progress", ["unknown"] = "Unknown", ["mismatch"] = "Mismatch", ["plain"] = "Plain" };
        /// <summary>석판을 들고 각인 홈 아이템 위: 다음 홈 번호, 알려진 주문 진행도. 박을 수 없으면 붉은 테두리</summary>
        void ShowSocketPreview(Vector2 screen)
        {
            ClearSocketPreview();
            if (drag == null || !(drag.Item is RuneItem rune)) return;
            var cell = CellUnder(screen);
            if (!cell || cell == dragEl || !(cell.Item is EquipItem target)) return;
            if (target.Sockets <= 0 && target.Runeword == null) return;
            previewTarget = cell;
            var at = root.ScreenToPanel(screen) + new Vector2(18, -30);
            if (!EquipRules.CanTakeRune(target))
            {
                cell.SetState("SockBad");
                dv?.SetPreview(target.Runeword != null ? "이미 고대 주문이 완성되었다" : target.Rarity != "normal" ? "일반 등급만 석판을 박을 수 있다" : "각인 홈이 가득 찼다", "Bad", at);
                return;
            }
            cell.SetState("SockTarget");
            cell.ShowNextHole(target.Socketed.Count, (target.Socketed.Count + 1).ToString());
            var prof = hooks.Ctx().Profile;
            var pv = Runewords.SocketPreview(target, rune.RuneId, prof.Codex, prof.Hints);
            dv?.SetPreview(pv.Text, PV.TryGetValue(pv.Kind ?? "", out var st) ? st : "Plain", at);
        }

        /// <summary>매 프레임 (화면이 열려 있을 때): 끌기 이동·놓기, 번쩍임 시간</summary>
        public void Update()
        {
            if (flashes.Count > 0)
                foreach (var kv in flashes.ToList()) if (Time.unscaledTime > kv.Value) { flashes.Remove(kv.Key); if (kv.Key) kv.Key.SetState("Normal"); }
            if (drag == null || Mouse.current == null) return;
            var p = Mouse.current.position.ReadValue();
            if (Mouse.current.leftButton.wasReleasedThisFrame) { OnUp(p); return; }
            MoveGhost(p);
            foreach (var v in views) v.HideHighlight();
            ShowSocketPreview(p);
            var g = GridUnder(p);
            if (!g || SocketTarget(p) != null) return;
            var grid = (BoardGrid)g.Grid;
            var c = CellAt(p, g, drag.Item);
            var ok = (grid.Accept == null || grid.Accept(drag.Item)) && grid.Inv.CanPlace(drag.Item, c.x, c.y, drag.Item.Uid);
            var (w, h) = Items.ItemSize(drag.Item);
            g.ShowHighlight(c.x, c.y, w, h, ok);
        }

        /// <summary>석판(또는 감정 키트)을 끌 때 커서 아래의 대상 장비</summary>
        EquipItem SocketTarget(Vector2 p)
        {
            if (drag == null || hooks.OnSocket == null) return null;
            var isScroll = drag.Item is ConsumableItem ci && ci.Cid == "identify_scroll";
            if (!(drag.Item is RuneItem) && !isScroll) return null;
            bool Ok(EquipItem it) => isScroll ? it.Unid == true : EquipRules.CanTakeRune(it);
            var slotEl = SlotUnder(p);
            if (slotEl) { var it = hooks.Equipment().Get(slotEl.Slot); return it != null && Ok(it) ? it : null; }
            var g = GridUnder(p);
            if (!g) return null;
            var c = CellAt(p, g, new RuneItem { Uid = -1, RuneId = "" });
            var en = ((BoardGrid)g.Grid).Inv.ItemAt((int)Math.Floor(c.fx), (int)Math.Floor(c.fy));
            return en != null && en.Item is EquipItem ei && Ok(ei) ? ei : null;
        }

        bool Inside(Component container, Vector2 p)
        {
            if (!container) return false;
            var top = root.TopUnder(p);
            return top && top.transform.IsChildOf(container.transform);
        }

        void OnUp(Vector2 p)
        {
            var src = drag;
            var moved = (root.ScreenToPanel(p) - root.ScreenToPanel(downAt)).magnitude;
            var kb = Keyboard.current;
            var shift = kb != null && kb.shiftKey.isPressed; var ctrl = kb != null && (kb.ctrlKey.isPressed || kb.leftCommandKey.isPressed);
            if (src.From == "ext" && moved < 4) { CancelDrag(); src.OnClick?.Invoke(ctrl, shift); return; }
            if (moved < 4 && hooks.OnPick != null && src.From != "ext") { CancelDrag(); hooks.OnPick(src.Item); return; }
            var changed = false;
            var sockTarget = SocketTarget(p);
            var slotEl = SlotUnder(p);
            var g = GridUnder(p);
            var eq = hooks.Equipment();
            void RemoveFromSrc() { if (src.From == "grid") src.Grid.Inv.Remove(src.Item.Uid); else if (src.From == "ext") src.Take(); else eq[src.Slot] = null; }

            if (sockTarget != null && !(src.Item is EquipItem) && hooks.OnSocket != null)
            {
                if (hooks.OnSocket(src.Item, sockTarget)) { RemoveFromSrc(); changed = true; }
            }
            else if (slotEl && src.Item is EquipItem ei)
            {
                var slot = slotEl.Slot; var bslot = GameData.GetBase(ei.BaseId).Slot;
                if (Slots.FitsSlot(bslot, slot) && src.From == "grid") changed = EquipRules.EquipFrom(eq, src.Grid, ei, hooks.Toast, slot);
                else if (Slots.FitsSlot(bslot, slot) && src.From == "ext") changed = src.Equip();
            }
            else if (g)
            {
                var grid = (BoardGrid)g.Grid;
                var c = CellAt(p, g, src.Item);
                if (grid.Accept != null && !grid.Accept(src.Item)) changed = false;
                else if (src.From == "equip") changed = EquipRules.UnequipTo(eq, src.Slot, grid, new GridPos { X = c.x, Y = c.y });
                else if (src.From == "ext") { if (grid.Inv.CanPlace(src.Item, c.x, c.y)) { grid.Inv.Entries.Add(new InvEntry { Item = src.Item, X = c.x, Y = c.y }); src.Take(); changed = true; } }
                else if (src.Grid == grid) changed = grid.Inv.Place(src.Item, c.x, c.y);
                else if (grid.Inv.CanPlace(src.Item, c.x, c.y)) { src.Grid.Inv.Remove(src.Item.Uid); grid.Inv.Entries.Add(new InvEntry { Item = src.Item, X = c.x, Y = c.y }); changed = true; }
            }
            else if (src.From != "ext" && Inside(hooks.NearbyCol, p) && hooks.OnDropOutside != null)
            {
                if (hooks.OnDropOutside(src.Item, src)) { RemoveFromSrc(); changed = true; }
            }
            else if (src.From != "ext" && !Inside(hooks.Panel, p) && hooks.OnDropOutside != null)
            {
                if (hooks.OnDropOutside(src.Item, src)) { RemoveFromSrc(); changed = true; }
            }
            CancelDrag();
            if (changed) Changed(); else Render();
        }

        void Changed() { hooks.OnChanged?.Invoke(); Render(); }
        public bool EquipFrom(BoardGrid g, EquipItem it, string slot = null) => EquipRules.EquipFrom(hooks.Equipment(), g, it, hooks.Toast, slot);
    }
}
