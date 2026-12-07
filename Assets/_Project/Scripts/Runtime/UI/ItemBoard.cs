// web ui/ItemBoard.ts 이식: 여러 격자(가방·안전 주머니·창고)와 장비 칸 사이의 끌어다 놓기.
// 판 중 인벤토리와 베이스캠프 창고가 함께 쓴다. 장착 규칙은 Sim EquipRules.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class BoardHooks
    {
        public Func<Equipment> Equipment;
        public Func<double> Level;
        public Action OnChanged;
        public Func<Item, ItemBoard.Src, bool> OnDropOutside;
        public Func<Item, EquipItem, bool> OnSocket;
        public Func<Item, BoardGrid, bool> OnRightClick;
        public Action<Item> OnPick;
        public Func<Item, string, string> Hint;
        /// <summary>이 요소 안에 놓으면 패널 안으로 취급</summary>
        public VisualElement Panel;
        /// <summary>바닥 '주변' 목록 (여기에 놓으면 버리기)</summary>
        public VisualElement NearbyCol;
        public Action<Item, BoardGrid, string, Vector2> OnContextMenu;
        public Func<Item, string, List<string>> ExtraTooltip;
        public Action<string> Toast;
        public Func<ItemCtx> Ctx;
    }

    public class ItemBoard
    {
        /// <summary>장비 칸 배치 (equip-box 안 px)</summary>
        public static readonly Dictionary<string, (int x, int y, int w, int h)> SLOT_LAYOUT = new Dictionary<string, (int, int, int, int)>
        {
            ["helm"] = (114, 0, 2, 2), ["amulet"] = (194, 17, 1, 1), ["weapon"] = (6, 82, 2, 3), ["armor"] = (114, 82, 2, 3), ["shield"] = (222, 82, 2, 3),
            ["gloves"] = (6, 196, 2, 2), ["belt"] = (114, 196, 2, 1), ["boots"] = (222, 196, 2, 2), ["ring1"] = (112, 238, 1, 1), ["ring2"] = (150, 238, 1, 1),
        };
        const int CELL = ItemIcons.CELL;

        public class Src
        {
            public Item Item; public string From;   // grid | equip | ext
            public BoardGrid Grid; public string Slot;
            public Action<bool, bool> OnClick; public Action Take; public Func<bool> Equip;   // ext
        }
        class GridView { public BoardGrid G; public VisualElement El, Highlight; }

        public readonly List<BoardGrid> Grids = new List<BoardGrid>();
        readonly List<GridView> views = new List<GridView>();
        readonly BoardHooks hooks; readonly VisualElement root;
        VisualElement equipBox;
        Src drag; VisualElement dragEl, ghost, previewEl, previewTarget; Vector2 downAt;
        public int? SelectedUid;
        readonly Dictionary<int, VisualElement> itemEls = new Dictionary<int, VisualElement>();

        public ItemBoard(BoardHooks hooks, VisualElement uiRoot)
        {
            this.hooks = hooks; root = uiRoot;
            root.RegisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
        }
        public void Destroy()
        {
            root.UnregisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            root.UnregisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            CancelDrag();
        }

        public VisualElement MountEquip(VisualElement parent) { equipBox = El.Div("equip-box", parent); return equipBox; }
        public VisualElement MountGrid(VisualElement parent, BoardGrid g)
        {
            var el = El.Div("inv-grid", parent, PickingMode.Position);
            el.userData = g;
            el.generateVisualContent += ctx => DrawGridLines(ctx, g);
            var hl = El.Div("inv-highlight", el); hl.style.display = DisplayStyle.None;
            views.Add(new GridView { G = g, El = el, Highlight = hl }); Grids.Add(g);
            SizeGrid(views[views.Count - 1]);
            return el;
        }
        static void DrawGridLines(MeshGenerationContext ctx, BoardGrid g)
        {
            var p = ctx.painter2D; p.strokeColor = new Color(1, 1, 1, 0.05f); p.lineWidth = 1;
            p.BeginPath();
            for (int x = 1; x < g.Inv.Cols; x++) { p.MoveTo(new Vector2(x * CELL, 0)); p.LineTo(new Vector2(x * CELL, g.Inv.Rows * CELL)); }
            for (int y = 1; y < g.Inv.Rows; y++) { p.MoveTo(new Vector2(0, y * CELL)); p.LineTo(new Vector2(g.Inv.Cols * CELL, y * CELL)); }
            p.Stroke();
        }
        void SizeGrid(GridView v) { v.El.style.width = v.G.Inv.Cols * CELL; v.El.style.height = v.G.Inv.Rows * CELL; v.El.MarkDirtyRepaint(); }

        public void Render()
        {
            itemEls.Clear();
            var eq = hooks.Equipment();
            if (equipBox != null)
            {
                equipBox.Clear();
                foreach (var slot in Slots.SLOTS)
                {
                    var L = SLOT_LAYOUT[slot];
                    var box = El.Div("equip-slot", equipBox, PickingMode.Position);
                    box.style.left = L.x; box.style.top = L.y; box.style.width = L.w * CELL + 4; box.style.height = L.h * CELL + 4;
                    box.userData = slot; box.name = "slot-" + slot;
                    var it = eq.Get(slot);
                    if (it == null && slot == "shield" && Weapons.IsTwoHanded(eq.Get("weapon"))) { box.AddToClassList("disabled"); El.Text("equip-label", box, "양손 무기"); continue; }
                    if (it == null) { El.Text("equip-label", box, Slots.SLOT_NAMES.Get(slot)); continue; }
                    var d = ItemEl(it, box, "equip");
                    var (sw, sh) = Items.ItemSize(it);
                    d.style.left = (L.w - sw) * CELL / 2f + 2; d.style.top = (L.h - sh) * CELL / 2f + 2;
                    var sl = slot;
                    d.RegisterCallback<PointerDownEvent>(e =>
                    {
                        if (e.button == 0) StartDrag(new Src { Item = it, From = "equip", Slot = sl }, d, e.position);
                        else if (e.button == 1) { TooltipView.Instance?.Hide(); if (hooks.OnContextMenu != null) { hooks.OnContextMenu(it, null, sl, e.position); return; } if (EquipRules.UnequipTo(eq, sl, Grids.FirstOrDefault())) Changed(); }
                        e.StopPropagation();
                    });
                }
            }
            foreach (var v in views)
            {
                SizeGrid(v);
                foreach (var c in v.El.Children().Where(c => c.ClassListContains("inv-item")).ToList()) c.RemoveFromHierarchy();
                foreach (var en in v.G.Inv.Entries.ToList())
                {
                    var d = ItemEl(en.Item, v.El, "grid");
                    d.style.left = en.X * CELL; d.style.top = en.Y * CELL;
                    var g = v.G; var item = en.Item;
                    d.RegisterCallback<PointerDownEvent>(e =>
                    {
                        if (e.button == 0) StartDrag(new Src { Item = item, From = "grid", Grid = g }, d, e.position);
                        else if (e.button == 1)
                        {
                            if (hooks.OnContextMenu != null) { TooltipView.Instance?.Hide(); hooks.OnContextMenu(item, g, null, e.position); }
                            else
                            {
                                var handled = hooks.OnRightClick != null ? hooks.OnRightClick(item, g) : (item is EquipItem ei && EquipRules.EquipFrom(eq, g, ei, hooks.Toast));
                                if (handled) Changed();
                            }
                        }
                        e.StopPropagation();
                    });
                }
                v.Highlight.BringToFront();
            }
        }

        VisualElement ItemEl(Item it, VisualElement parent, string where)
        {
            var (w, h) = Items.ItemSize(it);
            var ck = Items.ItemColorKey(it);
            var d = El.Div($"inv-item {ck}" + (it.Uid == SelectedUid ? " selected" : ""), parent, PickingMode.Position);
            d.style.width = w * CELL; d.style.height = h * CELL;
            var rc = El.Css(LootModel.RarityCss(ck));
            d.style.borderTopColor = d.style.borderBottomColor = d.style.borderLeftColor = d.style.borderRightColor = new Color(rc.r, rc.g, rc.b, 0.55f);
            d.style.backgroundColor = new Color(rc.r, rc.g, rc.b, 0.12f);
            d.userData = it;
            var ctx = hooks.Ctx();
            var ic = ItemIcons.Make(it, CELL, true, ctx.Profile.Settings);
            ic.style.position = Position.Absolute; ic.style.left = 0; ic.style.top = 0;
            d.Add(ic);
            if (it is EquipItem e && e.Runeword != null) d.AddToClassList("rw-glow");
            itemEls[it.Uid] = d;
            d.RegisterCallback<PointerEnterEvent>(ev =>
            {
                if (drag != null) return;
                var hint = hooks.Hint?.Invoke(it, where) ?? (it is EquipItem ? (where == "grid" ? "우클릭: 장착" : "우클릭: 해제") : null);
                var c2 = hooks.Ctx();
                TooltipView.Instance?.Show(ItemTooltip.Build(it, c2, new TooltipOpts { Compare = where == "grid" && it is EquipItem, Hint = hint, Equipment = hooks.Equipment(), Level = hooks.Level(), Extra = hooks.ExtraTooltip?.Invoke(it, where) }), ev.position);
            });
            d.RegisterCallback<PointerMoveEvent>(ev => { if (drag == null) TooltipView.Instance?.Move(ev.position); });
            d.RegisterCallback<PointerLeaveEvent>(_ => TooltipView.Instance?.Hide());
            return d;
        }
        public void Flash(int uid)
        {
            if (!itemEls.TryGetValue(uid, out var e)) return;
            e.AddToClassList("flash"); e.schedule.Execute(() => e.RemoveFromClassList("flash")).StartingIn(900);
        }

        // ---------------- 끌기 ----------------
        public void StartExternalDrag(Src src, VisualElement el, Vector2 pos) => StartDrag(src, el, pos);
        void StartDrag(Src src, VisualElement el, Vector2 pos)
        {
            TooltipView.Instance?.Hide();
            drag = src; dragEl = el; downAt = pos;
            el.AddToClassList("dragging");
            var (w, h) = Items.ItemSize(src.Item);
            ghost = ItemIcons.Make(src.Item, CELL, false);
            ghost.AddToClassList("drag-ghost"); ghost.pickingMode = PickingMode.Ignore;
            ghost.style.position = Position.Absolute;
            root.Add(ghost);
            MoveGhost(pos);
        }
        void MoveGhost(Vector2 p)
        {
            if (ghost == null) return;
            var (w, h) = Items.ItemSize(drag.Item);
            ghost.style.left = p.x - w * CELL / 2f; ghost.style.top = p.y - h * CELL / 2f;
        }
        public void CancelDrag()
        {
            ClearSocketPreview();
            ghost?.RemoveFromHierarchy(); ghost = null;
            dragEl?.RemoveFromClassList("dragging"); dragEl = null;
            drag = null;
            foreach (var v in views) v.Highlight.style.display = DisplayStyle.None;
        }

        VisualElement Pick(Vector2 p) => root.panel?.Pick(p);
        static T Up<T>(VisualElement e, Func<VisualElement, bool> f) where T : class { for (var x = e; x != null; x = x.parent) if (f(x)) return x as T; return null; }
        VisualElement ItemElUnder(Vector2 p) => Up<VisualElement>(Pick(p), x => x.ClassListContains("inv-item"));
        VisualElement SlotUnder(Vector2 p) { var s = Up<VisualElement>(Pick(p), x => x.ClassListContains("equip-slot")); return s != null && equipBox != null && equipBox.Contains(s) ? s : null; }
        GridView GridUnder(Vector2 p) { var g = Up<VisualElement>(Pick(p), x => x.ClassListContains("inv-grid")); return g == null ? null : views.FirstOrDefault(v => v.El == g); }
        (int x, int y, double fx, double fy) CellAt(Vector2 p, GridView v, Item item)
        {
            var l = v.El.WorldToLocal(p);
            double fx = l.x / CELL, fy = l.y / CELL;
            var (w, h) = Items.ItemSize(item);
            return ((int)JsMath.Round(fx - w / 2.0), (int)JsMath.Round(fy - h / 2.0), fx, fy);
        }

        void ClearSocketPreview()
        {
            previewEl?.RemoveFromHierarchy(); previewEl = null;
            if (previewTarget != null)
            {
                previewTarget.RemoveFromClassList("sock-target"); previewTarget.RemoveFromClassList("sock-bad");
                previewTarget.Query<Label>(className: "sk-hole").ForEach(n => { if (n.ClassListContains("next")) { n.RemoveFromClassList("next"); n.text = ""; } });
            }
            previewTarget = null;
        }
        /// <summary>석판을 들고 각인 홈 아이템 위: 다음 홈 번호, 알려진 주문 진행도. 박을 수 없으면 붉은 테두리</summary>
        void ShowSocketPreview(Vector2 p)
        {
            ClearSocketPreview();
            if (drag == null || !(drag.Item is RuneItem rune)) return;
            var itemEl = ItemElUnder(p);
            if (itemEl == null || itemEl == dragEl || !(itemEl.userData is EquipItem target)) return;
            if (target.Sockets <= 0 && target.Runeword == null) return;
            previewTarget = itemEl;
            previewEl = El.Text("sock-preview", root, ""); previewEl.style.left = p.x + 18; previewEl.style.top = p.y - 30;
            var lbl = (Label)previewEl;
            if (!EquipRules.CanTakeRune(target))
            {
                itemEl.AddToClassList("sock-bad");
                lbl.text = target.Runeword != null ? "이미 고대 주문이 완성되었다" : target.Rarity != "normal" ? "일반 등급만 석판을 박을 수 있다" : "각인 홈이 가득 찼다";
                lbl.AddToClassList("bad"); return;
            }
            itemEl.AddToClassList("sock-target");
            var next = itemEl.Q<Label>("hole" + target.Socketed.Count);
            if (next != null) { next.AddToClassList("next"); next.text = (target.Socketed.Count + 1).ToString(); }
            var prof = hooks.Ctx().Profile;
            var pv = Runewords.SocketPreview(target, rune.RuneId, prof.Codex, prof.Hints);
            lbl.text = pv.Text; lbl.AddToClassList(pv.Kind);
        }

        void OnMove(PointerMoveEvent e)
        {
            if (drag == null || ghost == null) return;
            var p = (Vector2)e.position;
            MoveGhost(p);
            foreach (var v in views) v.Highlight.style.display = DisplayStyle.None;
            ShowSocketPreview(p);
            var g = GridUnder(p);
            if (g == null) return;
            if (SocketTarget(p) != null) return;
            var c = CellAt(p, g, drag.Item);
            var ok = (g.G.Accept == null || g.G.Accept(drag.Item)) && g.G.Inv.CanPlace(drag.Item, c.x, c.y, drag.Item.Uid);
            var (w, h) = Items.ItemSize(drag.Item);
            var hl = g.Highlight;
            hl.style.display = DisplayStyle.Flex; hl.style.left = c.x * CELL; hl.style.top = c.y * CELL; hl.style.width = w * CELL; hl.style.height = h * CELL;
            hl.EnableInClassList("ok", ok); hl.EnableInClassList("bad", !ok);
        }

        /// <summary>석판(또는 감정 키트)을 끌 때 커서 아래의 대상 장비</summary>
        EquipItem SocketTarget(Vector2 p)
        {
            if (drag == null || hooks.OnSocket == null) return null;
            var isScroll = drag.Item is ConsumableItem ci && ci.Cid == "identify_scroll";
            if (!(drag.Item is RuneItem) && !isScroll) return null;
            bool Ok(EquipItem it) => isScroll ? it.Unid == true : EquipRules.CanTakeRune(it);
            var slotEl = SlotUnder(p);
            if (slotEl != null) { var it = hooks.Equipment().Get((string)slotEl.userData); return it != null && Ok(it) ? it : null; }
            var g = GridUnder(p);
            if (g == null) return null;
            var c = CellAt(p, g, new RuneItem { Uid = -1, RuneId = "" });
            var en = g.G.Inv.ItemAt((int)Math.Floor(c.fx), (int)Math.Floor(c.fy));
            return en != null && en.Item is EquipItem ei && Ok(ei) ? ei : null;
        }

        void OnUp(PointerUpEvent e)
        {
            if (drag == null || e.button != 0) return;
            var src = drag; var p = (Vector2)e.position;
            var moved = (p - downAt).magnitude;
            var shift = e.shiftKey; var ctrl = e.ctrlKey || e.commandKey;
            if (src.From == "ext" && moved < 4) { CancelDrag(); src.OnClick?.Invoke(ctrl, shift); return; }
            if (moved < 4 && hooks.OnPick != null && src.From != "ext") { CancelDrag(); hooks.OnPick(src.Item); return; }
            var changed = false;
            var sockTarget = SocketTarget(p);
            var slotEl = SlotUnder(p);
            var g = GridUnder(p);
            var eq = hooks.Equipment();
            void RemoveFromSrc() { if (src.From == "grid") src.Grid.Inv.Remove(src.Item.Uid); else if (src.From == "ext") src.Take(); else eq[src.Slot] = null; }
            var under = Pick(p);
            bool Inside(VisualElement container) => container != null && under != null && (under == container || container.Contains(under));

            if (sockTarget != null && !(src.Item is EquipItem) && hooks.OnSocket != null)
            {
                if (hooks.OnSocket(src.Item, sockTarget)) { RemoveFromSrc(); changed = true; }
            }
            else if (slotEl != null && src.Item is EquipItem ei)
            {
                var slot = (string)slotEl.userData; var bslot = GameData.GetBase(ei.BaseId).Slot;
                if (Slots.FitsSlot(bslot, slot) && src.From == "grid") changed = EquipRules.EquipFrom(eq, src.Grid, ei, hooks.Toast, slot);
                else if (Slots.FitsSlot(bslot, slot) && src.From == "ext") changed = src.Equip();
            }
            else if (g != null)
            {
                var c = CellAt(p, g, src.Item);
                if (g.G.Accept != null && !g.G.Accept(src.Item)) changed = false;
                else if (src.From == "equip") changed = EquipRules.UnequipTo(eq, src.Slot, g.G, new GridPos { X = c.x, Y = c.y });
                else if (src.From == "ext") { if (g.G.Inv.CanPlace(src.Item, c.x, c.y)) { g.G.Inv.Entries.Add(new InvEntry { Item = src.Item, X = c.x, Y = c.y }); src.Take(); changed = true; } }
                else if (src.Grid == g.G) changed = g.G.Inv.Place(src.Item, c.x, c.y);
                else if (g.G.Inv.CanPlace(src.Item, c.x, c.y)) { src.Grid.Inv.Remove(src.Item.Uid); g.G.Inv.Entries.Add(new InvEntry { Item = src.Item, X = c.x, Y = c.y }); changed = true; }
            }
            else if (src.From != "ext" && Inside(hooks.NearbyCol) && hooks.OnDropOutside != null)
            {
                if (hooks.OnDropOutside(src.Item, src)) { RemoveFromSrc(); changed = true; }
            }
            else if (src.From != "ext" && !Inside(hooks.Panel) && hooks.OnDropOutside != null)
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
