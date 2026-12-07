// web ui/InventoryPanel.ts: 판 중 인벤토리 — 장비 + 가방 + 안전 주머니 + 스탯 요약 + '주변'(바닥 아이템) 목록.
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class InventoryPanel
    {
        public readonly VisualElement Root;
        public bool IsOpen { get; private set; }
        readonly ItemBoard board; readonly GameSession s; readonly GameRunner g;
        readonly VisualElement statsBox, nearbyList;
        string nearbySig = ""; bool skipEquip;
        public ItemBoard Board => board;

        public InventoryPanel(UiRoot ui, GameRunner g, GameSession s, ItemCtx ctx)
        {
            this.g = g; this.s = s;
            Root = El.Div("panel inv-panel centered with-nearby", ui.OverlayLayer, PickingMode.Position);
            var head = El.Div("panel-head", Root);
            El.Text("panel-title", head, "인벤토리 · 장비");
            El.Btn("close", head, "✕", () => Toggle(false));
            var body = El.Div("inv-body", Root);
            // 주변
            var col = El.Div("nearby-col", body, PickingMode.Position);
            El.Text("nearby-title", col, "주변 <color=#9a917e><size=11>바닥 아이템</size></color>");
            nearbyList = new ScrollView(ScrollViewMode.Vertical); nearbyList.AddToClassList("nearby-list"); col.Add(nearbyList);
            var foot = El.Div("nearby-foot", col);
            var tg = new Toggle(" 장비 제외"); tg.AddToClassList("nearby-skip"); tg.RegisterValueChangedCallback(e => skipEquip = e.newValue); foot.Add(tg);
            El.Btn("small", foot, "모두 줍기", () => { s.PickAllNearby(skipEquip); Render(); });
            El.Text("hint nearby-help", col, "클릭: 가방 · Shift: 안전 주머니 · Ctrl: 장착\n드래그: 원하는 칸 · 가방 → 여기: 버리기");
            board = new ItemBoard(new BoardHooks
            {
                Equipment = () => s.Run.Equipment, Level = () => s.Run.Level,
                OnChanged = () => s.OnEquipmentChanged(),
                OnDropOutside = (item, _) => { s.DropItemToGround(item); return true; },
                OnSocket = (rune, target) => s.Socket(rune, target),
                ExtraTooltip = (it, where) => s.WeaponSwapLines(it, where),
                Panel = Root, NearbyCol = col,
                Toast = t => g.Ui?.Notify.Toast(t),
                Ctx = () => ctx,
            }, ui.Root);
            var left = El.Div("inv-left", body);
            board.MountEquip(left);
            var safeWrap = El.Div("safe-wrap", left);
            El.Text("safe-title", safeWrap, "안전 주머니 <color=#9a917e><size=11>죽어도 남는다</size></color>");
            var right = El.Div("inv-right", body);
            board.MountGrid(right, new BoardGrid { Id = "bag", Inv = s.Run.Inventory });
            board.MountGrid(safeWrap, new BoardGrid { Id = "safe", Inv = s.Run.SafePouch }).AddToClassList("safe-grid");
            statsBox = El.Div("stats-box", right);
            El.Text("hint", right, "드래그: 이동/장착 · 우클릭: 장착/해제 · 패널 밖으로 드래그: 버리기\n석판을 각인 홈 아이템 위로 드래그: 석판 장착 · 안전 주머니에 넣은 것은 사망해도 창고로");
            Root.style.display = DisplayStyle.None;
            s.EquipmentChanged += () => { if (IsOpen) Render(); };
        }

        public void Toggle(bool? v = null)
        {
            var on = v ?? !IsOpen;
            if (on == IsOpen) { if (on) UiStack.Instance.Push(new UiEntry { Id = "inventory", Close = () => Toggle(false) }); return; }
            IsOpen = on;
            Root.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (on) { UiStack.Instance.Push(new UiEntry { Id = "inventory", Close = () => Toggle(false) }); Render(); }
            else { UiStack.Instance.Remove("inventory"); TooltipView.Instance?.Hide(); board.CancelDrag(); }
        }

        public void Render()
        {
            if (!IsOpen) return;
            board.Render(); RenderStats(); RefreshNearby(true);
        }

        /// <summary>'주변' 목록: 내용이 바뀐 경우에만 다시 그린다</summary>
        public void RefreshNearby(bool force = false)
        {
            if (!IsOpen) return;
            var rows = s.NearbyRows();
            var sig = string.Join(",", rows.Select(r => r.Id));
            if (!force && sig == nearbySig) return;
            nearbySig = sig;
            nearbyList.Clear();
            if (rows.Count == 0) { El.Text("hint nearby-empty", nearbyList, "주변에 아이템이 없다"); return; }
            foreach (var r in rows)
            {
                var row = El.Div("nearby-row", nearbyList, PickingMode.Position);
                var ic = El.Div("nearby-ic", row);
                if (r.Item != null) { var img = new Image { image = ItemIcons.Texture(r.Item), scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }; img.style.width = 24; img.style.height = 24; ic.Add(img); }
                else El.Text("", ic, r.Glyph ?? "·");
                El.Text("nearby-name", row, $"<color={r.Color}>{r.Name}</color>" + (r.Item != null ? ItemIcons.SocketDots(r.Item) : ""));
                El.Text("nearby-size hint", row, r.Size);
                var rr = r;
                row.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (e.button != 0) return;
                    e.StopPropagation();
                    if (rr.Item == null) { s.NearbyClick(rr.Id, e.ctrlKey, e.shiftKey); RefreshNearby(true); return; }
                    board.StartExternalDrag(new ItemBoard.Src
                    {
                        Item = rr.Item, From = "ext",
                        OnClick = (ctrl, shift) => { s.NearbyClick(rr.Id, ctrl, shift); Render(); },
                        Take = () => s.TakeFromGround(rr.Id),
                        Equip = () => s.EquipFromGroundId(rr.Id),
                    }, row, e.position);
                });
                if (r.Item != null)
                {
                    var it = r.Item;
                    row.RegisterCallback<PointerEnterEvent>(e => TooltipView.Instance?.Show(ItemTooltip.Build(it, g.Ui.Ctx, new TooltipOpts { Compare = it is EquipItem, Equipment = s.Run.Equipment, Level = s.Run.Level, Hint = it is EquipItem ? "Ctrl+클릭: 바로 장착" : null, Extra = s.WeaponSwapLines(it, "grid") }), e.position));
                    row.RegisterCallback<PointerLeaveEvent>(_ => TooltipView.Instance?.Hide());
                }
            }
        }

        void RenderStats()
        {
            var st = s.World.Player.Stats; var run = s.Run;
            statsBox.Clear();
            void Row(string k, string v) { var r = El.Div("stat-row", statsBox); El.Text("k", r, k); El.Text("v", r, $"<b>{v}</b>"); }
            Row("레벨", JsFmt.Num(run.Level)); Row("피해", $"{JsFmt.Num(st.MinDamage)} - {JsFmt.Num(st.MaxDamage)}"); Row("초당 공격", JsFmt.Fixed(st.AttacksPerSecond, 2));
            Row("화염/냉기 피해", $"{JsFmt.Num(st.FireDamage)} / {JsFmt.Num(st.ColdDamage)}"); Row("최대 체력", JsFmt.Num(st.MaxHp)); Row("최대 기력", JsFmt.Num(st.MaxMana));
            Row("방어도", $"{JsFmt.Num(st.Armor)} ({JsFmt.Num(JsMath.Round(st.DamageReduction * 100))}%)"); Row("화염/냉기 저항", $"{JsFmt.Num(st.FireRes)}% / {JsFmt.Num(st.ColdRes)}%");
            Row("치명타", $"{JsFmt.Num(st.CritChance)}%"); Row("이동 속도", $"{(st.MoveSpeedPct >= 0 ? "+" : "")}{JsFmt.Num(st.MoveSpeedPct)}%");
            Row("골드/매직 발견", $"{JsFmt.Num(st.GoldFind)}% / {JsFmt.Num(st.MagicFind)}%"); Row("골드 (이번 판)", JsFmt.Num(run.Gold));
        }

        public void Flash(int uid) => board.Flash(uid);
        public void Destroy() { UiStack.Instance.Remove("inventory"); board.Destroy(); TooltipView.Instance?.Hide(); Root.RemoveFromHierarchy(); }
    }

    /// <summary>web ui/ContextMenu.ts: 우클릭 메뉴 · 확인 창</summary>
    public static class Menus
    {
        public class MenuItem { public string Label, Hint, Disabled; public bool Danger; public System.Action Action; }
        static VisualElement open;
        static EventCallback<PointerDownEvent> outside;
        public static void Close()
        {
            if (open != null) { var r = open.panel?.visualTree; if (r != null && outside != null) r.UnregisterCallback(outside, TrickleDown.TrickleDown); open.RemoveFromHierarchy(); }
            open = null; UiStack.Instance.Remove("context-menu");
        }
        public static void Show(VisualElement layer, Vector2 at, string title, List<MenuItem> items)
        {
            Close();
            var m = El.Div("ctx-menu", layer, PickingMode.Position);
            El.Text("ctx-title", m, title);
            foreach (var it in items)
            {
                var r = El.Text($"ctx-item {(it.Danger ? "danger" : "")} {(it.Disabled != null ? "off" : "")}", m, it.Label + (it.Hint != null ? $"  <color=#9a917e><size=11>{it.Hint}</size></color>" : ""), PickingMode.Position);
                if (it.Disabled != null) r.tooltip = it.Disabled;
                var cur = it;
                r.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (cur.Disabled != null) return; Close(); cur.Action(); });
            }
            m.style.left = Mathf.Min(at.x, 1280 - 230); m.style.top = Mathf.Min(at.y, 720 - 30 - items.Count * 30);
            open = m;
            UiStack.Instance.Push(new UiEntry { Id = "context-menu", Close = Close });
            var vt = layer.panel?.visualTree;
            outside = e => { if (open != null && !(e.target is VisualElement t && (t == open || open.Contains(t)))) Close(); };
            m.schedule.Execute(() => vt?.RegisterCallback(outside, TrickleDown.TrickleDown)).StartingIn(1);
        }
        /// <summary>확인 창: 확인을 누르면 onYes</summary>
        public static VisualElement Confirm(VisualElement layer, string title, string body, string yes, System.Action onYes, bool danger = true)
        {
            var o = El.Div("overlay confirm-box", layer, PickingMode.Position);
            var box = El.Div("panel pause-box", o, PickingMode.Position);
            El.Text("overlay-title", box, title);
            El.Text("desc", box, body);
            var row = El.Div("confirm-row", box);
            void CloseIt() { UiStack.Instance.Remove("confirm"); o.RemoveFromHierarchy(); }
            El.Btn(danger ? "danger" : "go", row, yes, () => { CloseIt(); onYes(); });
            El.Btn("", row, "취소", CloseIt);
            UiStack.Instance.Push(new UiEntry { Id = "confirm", Close = CloseIt });
            return o;
        }
    }
}
