// 판 중 UI 묶음: HUD · 알림 · 오버레이(레벨업·확인창·결과·일시정지) · 미니맵. GameRunner가 세션마다 OnSession을 부른다.
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class GameUi
    {
        public readonly UiRoot Root;
        public readonly NotifyView Notify;
        public readonly OverlayViews Overlays;
        public HudView Hud;
        public MinimapView Minimap;
        public InventoryPanel Inventory;
        public readonly TooltipView Tooltip;
        /// <summary>툴팁·아이템 보드가 보는 상태</summary>
        public ItemCtx Ctx;
        class Feed { public Label L; public float Until; public int Slot; }
        readonly System.Collections.Generic.List<Feed> feed = new System.Collections.Generic.List<Feed>();
        readonly GameRunner g;
        GameSession s;
        /// <summary>UXML·USS를 찾았는가 (못 찾으면 디버그 HUD가 레벨업·결과를 대신 그린다)</summary>
        public bool Ready => Root != null && Root.Assets != null;

        public GameUi(UiRoot root, GameRunner g)
        {
            Root = root; this.g = g;
            Notify = new NotifyView(root);
            Overlays = new OverlayViews(root, g);
            Tooltip = new TooltipView(root.NotifyLayer);
            UiStack.Instance.Clear();
        }

        public void OnSession(GameSession session)
        {
            Hud?.Root.RemoveFromHierarchy(); Minimap?.Destroy(); Inventory?.Destroy(); Menus.Close(); Tooltip.Hide();
            foreach (var f in feed) f.L.RemoveFromHierarchy(); feed.Clear();
            Overlays.CloseLevelUp(); Overlays.CloseGate(); Overlays.CloseResult();
            UiStack.Instance.Clear();
            s = session;
            Hud = new HudView(Root, g);
            Minimap = new MinimapView(Root, s, g.Profile.Settings);
            Ctx = new ItemCtx { Profile = g.Profile, Run = s.Run, Equipment = s.Run.Equipment, KeyOf = a => Keybinds.KeyLabel((g.Input.Keymap ?? Keybinds.KeymapOf(g.Profile.Settings.ControlMode ?? "action", g.Profile.Settings.Keybinds)).Get(a)) };
            Inventory = new InventoryPanel(Root, g, s, Ctx);
            s.FeedLine += PushFeed;
            s.Ctrl.SkillFail += (id, reason, extra) => { Hud.ShowFail(id, reason, extra); Hud.PulseSlot(s, id, true); };
            s.World.SkillCast += id => Hud.PulseSlot(s, id);
            s.World.ManaGain += _ => Hud.ManaSparkle();
        }

        public bool PointerOver() => Root != null && Mouse.current != null && Root.PointerOver(Mouse.current.position.ReadValue());

        public void ShowLevelUp(double level, System.Collections.Generic.List<Choice> choices)
        {
            if (!Ready) return;
            Overlays.ShowLevelUp(level, choices, (c, slot) => { g.PickChoice(c, slot); g.Audio?.Play("ui", 1, 1, g.Profile.Settings); });
        }

        /// <summary>web GameScene.showGate</summary>
        public void ShowGate(string kind)
        {
            var w = s.World;
            s.Ctrl.PointerDown = false; w.Player.Path.Clear(); w.Player.Pending = null;
            s.Gate = true;
            var info = s.BuildGateInfo(kind);
            System.Action go = kind == "zone" ? (System.Action)s.GotoNextMap : kind == "deeper" ? s.GoDeeper : () => s.FinishRun("extract", "boss");
            System.Action<bool> onlyRare = kind == "zone" ? v => { g.Profile.Settings.ExitConfirm = v ? "rare" : "always"; g.Persist(); } : (System.Action<bool>)null;
            Overlays.ShowGate(info,
                () => { s.Gate = false; go(); },
                () => { s.Gate = false; g.Audio?.Play("ui", 1, 1, g.Profile.Settings); },
                onlyRare);
            g.Audio?.Play("portal", 0.5, 1, g.Profile.Settings);
        }

        public void ShowResult(RunResultData r)
        {
            if (!Ready) return;
            Notify.ClearBanner();
            Inventory?.Toggle(false);
            Overlays.ShowResult(r, () =>
            {
                // 창고·반입 장비에서 미감정 장비를 찾아 감정 연출 → (베이스캠프 U3c 전까지) 새 판
                var p = g.Profile;
                var unid = r.UnidUids.Select(uid => (p.Stash.Get(uid)?.Item as EquipItem) ?? p.Loadout.Values.FirstOrDefault(x => x?.Uid == uid)).Where(x => x != null && x.Unid == true).ToList();
                if (unid.Count > 0) new IdentifyView(Root.OverlayLayer, unid, new ItemCtx { Profile = p, Equipment = new Equipment(p.Loadout) }, n => g.Audio?.Play(n, 1, 1, p.Settings), g.Persist, () => g.NewRun());
                else g.NewRun();
            });
        }

        /// <summary>주운 결과: 머리 위 정해진 칸에 한 줄씩 (web pushFeed)</summary>
        void PushFeed(string text, string color)
        {
            var L = LabelLayout.LABELS; var used = new System.Collections.Generic.HashSet<int>(feed.Select(f => f.Slot));
            int slot = 0; while (used.Contains(slot) && slot < L.FeedLines - 1) slot++;
            var old = feed.FirstOrDefault(f => f.Slot == slot); if (old != null) { old.L.RemoveFromHierarchy(); feed.Remove(old); }
            var l = El.Text("feed-line", Root.WorldLayer, text); l.style.color = El.Css(color);
            feed.Add(new Feed { L = l, Until = Time.time + (float)L.FeedSec, Slot = slot });
        }
        void UpdateFeed()
        {
            if (feed.Count == 0 || g.PlayerView == null || Camera.main == null) return;
            var p = s.World.Player; var basePos = g.PlayerView.Root.transform.position;
            foreach (var f in feed.ToList())
            {
                var left = f.Until - Time.time;
                if (left <= 0) { f.L.RemoveFromHierarchy(); feed.Remove(f); continue; }
                var wp = basePos + new Vector3(0, Coords.U(p.View.Height + 26 + f.Slot * 15), 0);
                var pp = Root.WorldToPanel(Camera.main, wp);
                f.L.style.left = pp.x - 150; f.L.style.top = pp.y - 16;
                f.L.style.opacity = Mathf.Clamp01(left / 0.3f);
            }
        }

        /// <summary>ESC: 맨 위 패널을 닫고, 없으면 일시정지</summary>
        public void Escape()
        {
            if (s == null || Overlays.LevelUpOpen) return;
            if (UiStack.Instance.CloseTop()) return;
            if (g.LastResult != null) return;
            TogglePause(true);
        }
        public void TogglePause(bool v)
        {
            if (s == null) return;
            if (v) { s.Paused = true; Overlays.TogglePause(true, () => s.Paused = false, () => { s.Paused = false; g.NewRun(); }); }
            else Overlays.TogglePause(false, () => s.Paused = false, null);
        }

        public void Update()
        {
            Notify.Update(); Overlays.Update();
            if (s == null) return;
            Hud?.Update(s);
            Minimap?.Update();
            Inventory?.RefreshNearby();
            UpdateFeed();
        }
    }
}
