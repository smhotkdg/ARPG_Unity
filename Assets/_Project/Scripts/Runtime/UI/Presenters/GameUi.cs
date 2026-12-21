// 판 중·베이스캠프 UI 묶음: HUD · 알림 · 오버레이(레벨업·확인창·결과·일시정지) · 미니맵 · 가방 · 도감 · 툴팁 · 메뉴 · 튜토리얼.
// GameRunner가 세션마다 OnSession을 부른다. 화면(프리팹)은 UiRoot가 UiScreens.asset에서 처음 열 때 만든다.
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class GameUi
    {
        public const string HUD = "hud", MINIMAP = "minimap", NOTIFY = "notify";
        public readonly UiRoot Root;
        public readonly NotifyPresenter Notify;
        /// <summary>u0.15.0 연쇄 카운터 + 조합 배너 (UiScreens "Cascade", 없으면 꺼짐)</summary>
        public readonly CascadePresenter Cascade;
        public readonly LevelUpPresenter LevelUp;
        public readonly GatePresenter Gate;
        public readonly ResultPresenter Result;
        public readonly IdentifyPresenter Identify;
        public readonly BulkPresenter Bulk;
        public readonly MenusPresenter Menus;
        public readonly TooltipPresenter Tooltip;
        public readonly CodexPresenter Codex;
        public HudPresenter Hud;
        public MinimapPresenter Minimap;
        public InventoryPresenter Inventory;
        public SkillInfoPresenter SkillInfo;
        public TownPresenter Town;
        public PausePresenter Pause;
        /// <summary>키 지정 대기 중 — 게임 입력을 받지 않는다</summary>
        public bool CapturingKey => Pause != null && Pause.IsCapturing;
        /// <summary>툴팁·아이템 보드가 보는 상태</summary>
        public ItemCtx Ctx;
        class Feed { public LabelView L; public float Until; public int Slot; }
        readonly List<Feed> feed = new List<Feed>();
        readonly List<(float at, GameSession s, System.Action fn)> later = new List<(float, GameSession, System.Action)>();
        readonly GameRunner g;
        GameSession s;
        /// <summary>UI 프리팹을 찾았는가 (못 찾으면 디버그 HUD가 레벨업·결과를 대신 그린다)</summary>
        public bool Ready => Root != null && Root.HasScreens;

        public GameUi(UiRoot root, GameRunner g)
        {
            Root = root; this.g = g;
            Notify = new NotifyPresenter(root.Show<NotifyView>(NOTIFY)) { Covered = () => root && root.Covered };
            Cascade = new CascadePresenter(root.Has("Cascade") ? root.Show<CascadeView>("Cascade") : null);
            LevelUp = new LevelUpPresenter(root, g);
            Gate = new GatePresenter(root);
            Result = new ResultPresenter(root);
            Identify = new IdentifyPresenter(root);
            Bulk = new BulkPresenter(root);
            Menus = new MenusPresenter(root);
            Tooltip = new TooltipPresenter(root);
            Codex = new CodexPresenter(root, () => g.Profile, () => Ctx ?? Town?.Ctx ?? new ItemCtx { Profile = g.Profile, Equipment = g.Profile.Loadout });
            TutorialsPresenter.Root = root; TutorialsPresenter.Profile = g.Profile; TutorialsPresenter.Persist = g.Persist; TutorialsPresenter.Sfx = n => g.Audio?.Play(n, 1, 1, g.Profile.Settings);
            TutorialsPresenter.OnOpen = () => { if (s != null) s.Paused = true; };
            TutorialsPresenter.OnClose = () => { if (s != null && Pause == null) s.Paused = false; };
            UiStack.Instance.Clear();
        }

        void ClearSession()
        {
            if (Hud != null) { Root.Hide(HUD); Hud = null; }
            Minimap?.Destroy(); Minimap = null; Root.Hide(MINIMAP);
            Inventory?.Destroy(); Inventory = null; SkillInfo?.Destroy(); SkillInfo = null;
            Menus.Close(); Tooltip.Hide(); Pause?.Close(); Pause = null; TutorialsPresenter.ClearQueue();
            foreach (var f in feed) Hud?.V.ReleaseFeed(f.L);
            feed.Clear(); later.Clear();
            var hv = Root.Get<HudView>(HUD); if (hv) { hv.ClearFeed(); hv.SetRange(false, Vector2.zero, null, Color.white); }
            LevelUp.Close(); Gate.Close(); Result.Close();
            Codex.Toggle(false);
            UiStack.Instance.Clear();
            s = null; Ctx = null;
        }

        /// <summary>프로필이 바뀌었을 때 (웹 세이브 가져오기)</summary>
        public void RebindProfile() { TutorialsPresenter.Profile = g.Profile; }

        /// <summary>베이스캠프 화면 (web TownScene)</summary>
        /// <summary>u0.20.0 제목 화면 (게임을 켰을 때 한 번)</summary>
        public TitlePresenter Title;
        public void ShowTitle(System.Action onStart) { Title?.Destroy(); Title = new TitlePresenter(Root, g, onStart); }
        public void ShowTown(bool openBulk, bool walk = false)
        {
            ClearSession();
            Town?.Destroy();
            Town = new TownPresenter(Root, g, openBulk, walk);
        }

        void After(float sec, System.Action fn) => later.Add((Time.unscaledTime + sec, s, fn));

        public void OnSession(GameSession session)
        {
            ClearSession();
            Town?.Destroy(); Town = null;
            s = session;
            Hud = new HudPresenter(Root.Show<HudView>(HUD), g);
            Minimap = new MinimapPresenter(Root, Root.Show<MinimapView>(MINIMAP), s, g.Profile.Settings);
            Ctx = new ItemCtx { Profile = g.Profile, Run = s.Run, Equipment = s.Run.Equipment, KeyOf = a => Keybinds.KeyLabel((g.Input.Keymap ?? Keybinds.KeymapOf(g.Profile.Settings.ControlMode ?? "action", g.Profile.Settings.Keybinds)).Get(a)) };
            Inventory = new InventoryPresenter(Root, g, s, Ctx);
            SkillInfo = new SkillInfoPresenter(Root, s, it => { Inventory.Toggle(true); Inventory.Flash(it.Uid); }, n => g.Audio?.Play(n, 1, 1, g.Profile.Settings));
            s.FeedLine += PushFeed;
            s.Tutorial += id => TutorialsPresenter.Show(id);
            s.LevelUpRequested += (_, __) => TutorialsPresenter.Show("levelup");
            // web GameScene.create: 시작 튜토리얼 · 우클릭 행동 (보조구·무기별 한 번)
            string lastRc = null;
            After(1.7f, () => TutorialsPresenter.Show("run_start"));
            After(2.6f, () => { lastRc = s.Rc.EquipAction(); TutorialsPresenter.Show("rc_" + lastRc); });
            s.EquipmentChanged += () => { SkillInfo?.Render(); if (lastRc != null) { var a = s.Rc.EquipAction(); if (a != lastRc) { lastRc = a; TutorialsPresenter.Show("rc_" + a); } } };
            s.Ctrl.SkillFail += (id, reason, extra) => { Hud?.ShowFail(id, reason, extra); Hud?.PulseSlot(s, id, true); };
            s.World.SkillCast += id => Hud?.PulseSlot(s, id);
            s.World.ManaGain += _ => Hud?.ManaSparkle();
        }

        public bool PointerOver() => Root != null && Root.PointerOver();

        public void ShowLevelUp(double level, List<Choice> choices)
        {
            if (!Ready) return;
            LevelUp.Show(level, choices, (c, slot) => { g.PickChoice(c, slot); g.Audio?.Play("ui", 1, 1, g.Profile.Settings); });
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
            var ses = s;
            Gate.Show(info,
                () => { ses.Gate = false; go(); },
                () => { ses.Gate = false; g.Audio?.Play("ui", 1, 1, g.Profile.Settings); },
                onlyRare);
            g.Audio?.Play("portal", 0.5, 1, g.Profile.Settings);
            if (kind != "zone") After(0, () => TutorialsPresenter.Show("boss_choice"));
        }

        public void ShowResult(RunResultData r)
        {
            if (!Ready) return;
            Notify.ClearBanner();
            Inventory?.Toggle(false);
            Result.Show(r, openBulk =>
            {
                if (openBulk) { g.GoTown(true); return; }
                // 창고·반입 장비에서 미감정 장비를 찾아 감정 연출 → 베이스캠프
                var p = g.Profile;
                var unid = r.UnidUids.Select(uid => (p.Stash.Get(uid)?.Item as EquipItem) ?? p.Loadout.Values.FirstOrDefault(x => x?.Uid == uid)).Where(x => x != null && x.Unid == true).ToList();
                if (unid.Count > 0) Identify.Show(unid, new ItemCtx { Profile = p, Equipment = p.Loadout }, n => g.Audio?.Play(n, 1, 1, p.Settings), g.Persist, () => g.GoTown(false), "감정", (a, b) => TutorialsPresenter.Jackpot(a, b));
                else g.GoTown(false);
            });
        }

        /// <summary>web rangeText: 커서가 사거리 밖 적 위면 '사거리 밖'</summary>
        void UpdateRangeText()
        {
            if (Hud == null || !Hud.V) return;
            var on = s.Ctrl.RangeOut && UnityEngine.InputSystem.Mouse.current != null;
            Hud.V.SetRange(on, Root.MousePanel + new Vector2(14, -20), "사거리 밖", Coords.Css((string)Controls.CONTROLS["range"]["outColor"]));
        }

        /// <summary>주운 결과: 머리 위 정해진 칸에 한 줄씩 (web pushFeed)</summary>
        void PushFeed(string text, string color)
        {
            if (Hud == null || !Hud.V) return;
            var L = LabelLayout.LABELS; var used = new HashSet<int>(feed.Select(f => f.Slot));
            int slot = 0; while (used.Contains(slot) && slot < L.FeedLines - 1) slot++;
            var old = feed.FirstOrDefault(f => f.Slot == slot); if (old != null) { Hud.V.ReleaseFeed(old.L); feed.Remove(old); }
            var l = Hud.V.NewFeed(); if (!l) return;
            l.Set(text); l.SetColor(Coords.Css(color)); l.SetAlpha(1);
            feed.Add(new Feed { L = l, Until = Time.time + (float)L.FeedSec, Slot = slot });
        }
        void UpdateFeed()
        {
            if (feed.Count == 0 || g.PlayerView == null || Camera.main == null || Hud == null) return;
            var p = s.World.Player; var basePos = g.PlayerView.Root.transform.position;
            var hide = Root && Root.Covered;   // u0.19.2 패널이 열려 있으면 머리 위 알림을 숨긴다 (판넬 빈 곳으로 비쳐 보였다)
            foreach (var f in feed.ToList())
            {
                var left = f.Until - Time.time;
                if (left <= 0) { Hud.V.ReleaseFeed(f.L); feed.Remove(f); continue; }
                var wp = basePos + new Vector3(0, Coords.U(g.PlayerView.Height - g.PlayerView.BodyOffsetY + 26 + f.Slot * 15), 0);
                var pp = Root.ScreenToPanel(Camera.main.WorldToScreenPoint(wp));
                UiRoot.Place(f.L.Rect, new Vector2(pp.x - 150, pp.y - 16));
                f.L.SetAlpha(hide ? 0 : Mathf.Clamp01(left / 0.3f));
            }
        }

        /// <summary>ESC: 맨 위 패널을 닫고, 없으면 일시정지 메뉴 (web onEsc). 레벨업은 닫을 수 없다 → 흔들기</summary>
        public void Escape()
        {
            if (CapturingKey) return;
            if (s != null && LevelUp.Open) { LevelUp.Shake(); return; }
            if (UiStack.Instance.CloseTop()) { g.Audio?.Play("ui", 1, 1, g.Profile.Settings); return; }
            if (s != null && g.LastResult != null) return;
            OpenPause();
        }
        public void OpenPause()
        {
            if (Pause != null) return;
            var inRun = s != null;
            if (inRun) { s.Paused = true; s.Ctrl.PointerDown = false; s.Rc.Up(); }
            Pause = new PausePresenter(Root, g, inRun,
                () => { Pause = null; if (s != null && !TutorialsPresenter.Active) s.Paused = false; },
                inRun ? (System.Action)(() => s?.AbandonRun()) : null,
                OnSettingsChanged);
        }
        /// <summary>설정·키가 바뀌면 입력 맵·HUD 키 이름·미니맵·베이스캠프를 다시</summary>
        void OnSettingsChanged()
        {
            g.Input.Build(g.Profile.Settings);
            Hud?.RefreshKeys();
            Minimap?.Apply(g.Profile.Settings);
            Town?.Render();
            g.ApplySettings();
        }

        public void Update()
        {
            Notify.Update(); Cascade.Update(); LevelUp.Update(); Gate.Update(); Identify.Update(); Menus.Update();
            TutorialsPresenter.Update();
            Pause?.PollCapture();
            Town?.Update();
            if (Title != null) { Title.Update(); if (Title.Done) Title = null; }
            if (later.Count > 0)
            {
                var now = Time.unscaledTime;
                foreach (var x in later.Where(x => now >= x.at).ToList()) { later.Remove(x); if (x.s == s) x.fn(); }
            }
            if (s == null) return;
            Hud?.Update(s);
            Minimap?.Update();
            Inventory?.Update();
            UpdateFeed();
            UpdateRangeText();
        }
    }
}
