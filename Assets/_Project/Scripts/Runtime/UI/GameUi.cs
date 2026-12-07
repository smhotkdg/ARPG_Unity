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
        public SkillInfoPanel SkillInfo;
        public readonly CodexPanel Codex;
        public TownView Town;
        public PauseMenu Pause;
        public readonly TooltipView Tooltip;
        /// <summary>키 지정 대기 중 — 게임 입력을 받지 않는다</summary>
        public bool CapturingKey => Pause != null && Pause.IsCapturing;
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
            Codex = new CodexPanel(root.OverlayLayer, () => g.Profile, () => Ctx ?? Town?.Ctx ?? new ItemCtx { Profile = g.Profile, Equipment = g.Profile.Loadout });
            Tutorials.Root = root; Tutorials.Profile = g.Profile; Tutorials.Persist = g.Persist; Tutorials.Sfx = n => g.Audio?.Play(n, 1, 1, g.Profile.Settings);
            Tutorials.OnOpen = () => { if (s != null) s.Paused = true; };
            Tutorials.OnClose = () => { if (s != null && Pause == null) s.Paused = false; };
            UiStack.Instance.Clear();
        }

        void ClearSession()
        {
            Hud?.Root.RemoveFromHierarchy(); Hud = null; Minimap?.Destroy(); Minimap = null; Inventory?.Destroy(); Inventory = null; SkillInfo?.Destroy(); SkillInfo = null;
            Menus.Close(); Tooltip.Hide(); Pause?.Close(); Pause = null; Tutorials.ClearQueue();
            foreach (var f in feed) f.L.RemoveFromHierarchy(); feed.Clear();
            if (rangeText != null) rangeText.style.display = DisplayStyle.None;
            Overlays.CloseLevelUp(); Overlays.CloseGate(); Overlays.CloseResult();
            Codex.Toggle(false);
            UiStack.Instance.Clear();
            s = null; Ctx = null;
        }

        /// <summary>프로필이 바뀌었을 때 (웹 세이브 가져오기)</summary>
        public void RebindProfile() { Tutorials.Profile = g.Profile; }

        /// <summary>베이스캠프 화면 (web TownScene)</summary>
        public void ShowTown(bool openBulk)
        {
            ClearSession();
            Town?.Destroy();
            Town = new TownView(Root, g, openBulk);
        }

        public void OnSession(GameSession session)
        {
            ClearSession();
            Town?.Destroy(); Town = null;
            s = session;
            Hud = new HudView(Root, g);
            Minimap = new MinimapView(Root, s, g.Profile.Settings);
            Ctx = new ItemCtx { Profile = g.Profile, Run = s.Run, Equipment = s.Run.Equipment, KeyOf = a => Keybinds.KeyLabel((g.Input.Keymap ?? Keybinds.KeymapOf(g.Profile.Settings.ControlMode ?? "action", g.Profile.Settings.Keybinds)).Get(a)) };
            Inventory = new InventoryPanel(Root, g, s, Ctx);
            SkillInfo = new SkillInfoPanel(Root.OverlayLayer, s, it => { Inventory.Toggle(true); Inventory.Flash(it.Uid); }, n => g.Audio?.Play(n, 1, 1, g.Profile.Settings));
            s.FeedLine += PushFeed;
            s.Tutorial += id => Tutorials.Show(id);
            s.LevelUpRequested += (_, __) => Tutorials.Show("levelup");
            // web GameScene.create: 시작 튜토리얼 · 우클릭 행동 (보조구·무기별 한 번)
            var ses = s; string lastRc = null;
            Root.Root.schedule.Execute(() => { if (s == ses) Tutorials.Show("run_start"); }).StartingIn(1700);
            Root.Root.schedule.Execute(() => { if (s == ses) { lastRc = s.Rc.EquipAction(); Tutorials.Show("rc_" + lastRc); } }).StartingIn(2600);
            s.EquipmentChanged += () => { SkillInfo?.Render(); if (lastRc != null) { var a = s.Rc.EquipAction(); if (a != lastRc) { lastRc = a; Tutorials.Show("rc_" + a); } } };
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
            if (kind != "zone") Root.Root.schedule.Execute(() => Tutorials.Show("boss_choice"));
        }

        public void ShowResult(RunResultData r)
        {
            if (!Ready) return;
            Notify.ClearBanner();
            Inventory?.Toggle(false);
            Overlays.ShowResult(r, openBulk =>
            {
                if (openBulk) { g.GoTown(true); return; }
                // 창고·반입 장비에서 미감정 장비를 찾아 감정 연출 → 베이스캠프
                var p = g.Profile;
                var unid = r.UnidUids.Select(uid => (p.Stash.Get(uid)?.Item as EquipItem) ?? p.Loadout.Values.FirstOrDefault(x => x?.Uid == uid)).Where(x => x != null && x.Unid == true).ToList();
                if (unid.Count > 0) new IdentifyView(Root.OverlayLayer, unid, new ItemCtx { Profile = p, Equipment = p.Loadout }, n => g.Audio?.Play(n, 1, 1, p.Settings), g.Persist, () => g.GoTown(false), "감정", (a, b) => Tutorials.Jackpot(a, b));
                else g.GoTown(false);
            });
        }

        Label rangeText;
        /// <summary>web rangeText: 커서가 사거리 밖 적 위면 '사거리 밖'</summary>
        void UpdateRangeText()
        {
            if (rangeText == null) { rangeText = El.Text("range-text", Root.WorldLayer, "사거리 밖"); rangeText.style.color = El.Css((string)Controls.CONTROLS["range"]["outColor"]); }
            var on = s.Ctrl.RangeOut && Mouse.current != null;
            rangeText.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) return;
            var pp = RuntimePanelUtils.ScreenToPanel(Root.Root.panel, new Vector2(Mouse.current.position.ReadValue().x, Screen.height - Mouse.current.position.ReadValue().y));
            rangeText.style.left = pp.x + 14; rangeText.style.top = pp.y - 20;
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

        /// <summary>ESC: 맨 위 패널을 닫고, 없으면 일시정지 메뉴 (web onEsc)</summary>
        public void Escape()
        {
            if (CapturingKey) return;
            if (s != null && Overlays.LevelUpOpen) return;
            if (UiStack.Instance.CloseTop()) { g.Audio?.Play("ui", 1, 1, g.Profile.Settings); return; }
            if (s != null && g.LastResult != null) return;
            OpenPause();
        }
        public void OpenPause()
        {
            if (Pause != null) return;
            var inRun = s != null;
            if (inRun) { s.Paused = true; s.Ctrl.PointerDown = false; s.Rc.Up(); }
            Pause = new PauseMenu(Root.OverlayLayer, g, inRun,
                () => { Pause = null; if (s != null && !Tutorials.Active) s.Paused = false; },
                inRun ? (System.Action)(() => s?.AbandonRun()) : null,
                OnSettingsChanged);
        }
        /// <summary>설정·키가 바뀌면 입력 맵·HUD 키 이름·베이스캠프를 다시</summary>
        void OnSettingsChanged()
        {
            g.Input.Build(g.Profile.Settings);
            Hud?.RefreshKeys();
            Town?.Render();
            g.ApplySettings();
        }

        public void Update()
        {
            Notify.Update(); Overlays.Update();
            Pause?.PollCapture();
            if (s == null) return;
            Hud?.Update(s);
            Minimap?.Update();
            Inventory?.RefreshNearby();
            UpdateFeed();
            UpdateRangeText();
        }
    }
}
