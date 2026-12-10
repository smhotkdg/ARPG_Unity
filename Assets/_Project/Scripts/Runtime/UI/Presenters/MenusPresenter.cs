// web ui/ContextMenu.ts: 우클릭 메뉴 · 확인 창. 메뉴 밖을 누르면 닫힌다.
using System;
using System.Collections.Generic;
using Game.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime.UI
{
    public class MenuEntry { public string Label, Hint, Disabled; public bool Danger; public Action Action; }

    public class MenusPresenter
    {
        public const string MENU = "context-menu", CONFIRM = "confirm";
        [field: Game.Core.ResetOnPlay] public static MenusPresenter Instance { get; private set; }
        readonly UiRoot root; ContextMenuView menu; int openedFrame = -1;
        public MenusPresenter(UiRoot root) { this.root = root; Instance = this; }
        public bool MenuOpen => root.IsShown(MENU);

        public void Close() { if (root.IsShown(MENU)) root.Hide(MENU); UiStack.Instance.Remove(MENU); }

        /// <summary>화면 좌표 at에 메뉴</summary>
        public void Show(Vector2 screen, string title, List<MenuEntry> items)
        {
            Close();
            menu = root.Show<ContextMenuView>(MENU); if (!menu) return;
            var rows = new List<(string, string, string)>();
            foreach (var it in items) rows.Add((it.Label + (it.Hint != null ? $"  <color=#9a917e><size=11>{it.Hint}</size></color>" : ""), it.Disabled != null ? "Off" : it.Danger ? "Danger" : "Normal", it.Disabled));
            var views = menu.Set(title, rows);
            for (int i = 0; i < views.Count && i < items.Count; i++)
            {
                var cur = items[i];
                views[i].Pointer.Click += e => { if (e.Button != 0 || cur.Disabled != null) return; Close(); cur.Action(); };
            }
            var at = root.ScreenToPanel(screen); var panel = root.PanelSize;
            menu.Place(new Vector2(Mathf.Min(at.x, panel.x - 230), Mathf.Min(at.y, panel.y - 30 - items.Count * 30)));
            openedFrame = Time.frameCount;
            UiStack.Instance.Push(new UiEntry { Id = MENU, Close = Close });
        }

        /// <summary>확인 창: 확인을 누르면 onYes</summary>
        public void Confirm(string title, string body, string yes, Action onYes, bool danger = true)
        {
            var v = root.Show<DocScreenView>(CONFIRM); if (!v) return;
            void CloseIt() { UiStack.Instance.Remove(CONFIRM); root.Hide(CONFIRM); }
            v.SetTitle(title);
            v.SetBody(new Doc { Blk.T(body, "Desc") });
            v.SetFooter(new List<BtnData> { new BtnData(yes, () => { CloseIt(); onYes(); }, null, danger ? "danger" : "go"), new BtnData("취소", CloseIt) });
            UiStack.Instance.Remove(CONFIRM);
            UiStack.Instance.Push(new UiEntry { Id = CONFIRM, Close = CloseIt });
        }

        /// <summary>메뉴 밖을 누르면 닫기</summary>
        public void Update()
        {
            if (!MenuOpen || Mouse.current == null || Time.frameCount == openedFrame) return;
            var m = Mouse.current;
            if (!m.leftButton.wasPressedThisFrame && !m.rightButton.wasPressedThisFrame) return;
            var top = root.TopUnder(m.position.ReadValue());
            if (!top || !menu || !top.transform.IsChildOf(menu.transform)) Close();
        }
    }
}
