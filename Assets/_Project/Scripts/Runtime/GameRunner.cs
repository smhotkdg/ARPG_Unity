// 게임 진입점 (Game.unity의 "Game" 오브젝트). 웹 GameScene 흐름의 Unity 쪽: 세션(Sim) 만들기 → 뷰 붙이기 → 매 프레임 입력·갱신·그리기.
// 맵이 바뀌면 세션과 뷰를 통째로 다시 만든다 (봇 BotRunner와 같은 흐름). dt = 실제 경과(가변) — World가 0.05로 자른다.
using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    public class GameRunner : MonoBehaviour
    {
        [ResetOnPlay] public static GameRunner Instance;
        /// <summary>u0.13.0 PlayMode 테스트: 실제 세이브 폴더 대신 메모리에 저장</summary>
        public static bool MemorySaves;
        public CameraRig CameraRig;
        [Tooltip("u0.12.0부터 쓰지 않는다 (Map 프리팹에 Grid가 있다). 씬에 남은 Grid는 지워도 된다")] public Grid Grid;

        public Profile Profile;
        public RunState Run;
        public GameSession Session;
        public ISaveStore Store;
        public InputBridge Input = new InputBridge();
        public MapView Map;
        public EntityViews Entities;
        public FxView Fx;
        public ActorView PlayerView;
        public HandRigView Rig;
        public HazardView Hazards;
        /// <summary>u0.18.0 스킬 오브젝트(회오리·구름·웅덩이…) 그리기</summary>
        public SkillObjectView SkillObjects;
        /// <summary>저체력 정도 0~1 (붉은 비네트 — U3 HUD)</summary>
        public double LowHp;
        public AudioBank Audio;
        public UI.GameUi Ui;
        Transform worldRoot;
        bool nextMap;
        public RunResultData LastResult;
        public List<Choice> PendingChoices; public double PendingLevel;
        public string Status = "";
        // syncRig 상태
        double rigMoving; Vec rigFace; double lastX, lastY; bool rigInit;
        public RigState LastRig;
        public double TimeScale = 1;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 120;
#if !UNITY_EDITOR
            Db.DataDir = Path.Combine(Application.streamingAssetsPath, "Data");
#endif
            Store = SmokeTest.Requested || MemorySaves ? (ISaveStore)new MemorySaveStore() : new FileSaveStore(Path.Combine(Application.persistentDataPath, "saves"));   // 자동 확인은 실제 세이브를 건드리지 않는다
            DataTools.CheckAndLog();   // u0.12.0: 빠진 키·틀린 타입·없는 id를 콘솔에 (게임은 계속)
            Profile = Save.LoadProfile(Store);
            if (CameraRig == null) CameraRig = (Camera.main != null ? Camera.main : new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>()).gameObject.GetComponent<CameraRig>() ?? Camera.main.gameObject.AddComponent<CameraRig>();
            CameraRig.Setup();
            CameraRig.SetZoom(ViewZoom);
            CameraRig.SetWheel(Profile.Settings.Extra.TryGetValue("wheelZoom", out var wz) ? (float)(double)wz : 1);
            Audio = new AudioBank(transform);
            Input.Build(Profile.Settings);
            Input.Pressed += OnPressed; Input.Released += OnReleased;
            var uiRoot = UI.UiRoot.Create(transform);   // 씬의 UiRoot 프리팹 (없으면 Resources/UiRoot)
            Ui = uiRoot ? new UI.GameUi(uiRoot, this) : null;
            if (SmokeTest.Requested) { UI.TutorialsPresenter.Disabled = true; gameObject.AddComponent<SmokeTest>(); }
        }
        /// <summary>마우스가 UI(디버그 HUD 포함) 위인가 — 월드 클릭을 막는다</summary>
        public bool PointerOverUi => Ui != null && Ui.PointerOver();
        void OnDestroy() { Input.Dispose(); World.HitstopScale = 1; if (Instance == this) Instance = null; }

        /// <summary>판 없이 베이스캠프에서 시작 (web BootScene → Town). 봇·디버그는 NewRun을 바로 부른다</summary>
        public bool StartInTown = true;
        void Start() { if (StartInTown && Ui != null && Ui.Ready) GoTown(); else NewRun(); }

        public int ViewZoom
        {
            get => Profile.Settings.Extra.TryGetValue("viewZoom", out var t) ? (int)t : 0;
            set { Profile.Settings.Extra["viewZoom"] = value; CameraRig.SetZoom(value); Persist(); }
        }
        public void Persist() => Save.SaveProfile(Profile, Store);

        // ---------------- 흐름 ----------------
        /// <summary>베이스캠프로 (web scene.start('Town'))</summary>
        public void GoTown(bool openBulk = false)
        {
            TearDown();
            Session = null; Run = null; LastResult = null;
            Audio.SetHeartbeat(0, 1, 1);
            Audio.StartAmbient("town", Profile.Settings);
            Status = "베이스캠프";
            if (townBackdrop == null) townBackdrop = TownBackdrop.Create(transform);
            TownBackdrop.CenterCamera(CameraRig);
            // u0.20.0 걷는 베이스캠프 (카툰만 — 도트는 옛 캠프 화면)
            town?.Destroy(); town = ArtLib.IsCartoon && WalkTown ? new TownWalk(this, townBackdrop) : null;
            Ui?.ShowTown(openBulk, town != null);
            if (town == null) return;
            System.Action enter = () => { if (town == null) return; town.Enabled = true; Ui?.Notify.Banner("베이스캠프", "원정대의 마지막 야영지 — 북쪽 발굴 갱으로 내려간다", 2400, null, "ui_frame_torn_wide"); };
            // u0.20.0 제목 화면: 게임을 켰을 때 한 번 (자동 확인·튜토리얼 끔에서는 건너뛴다)
            if (!titleShown && Ui != null && !SmokeTest.Requested && !UI.TutorialsPresenter.Disabled) { titleShown = true; town.Enabled = false; Ui.ShowTitle(enter); }
            else enter();
        }
        [ResetOnPlay] static bool titleShown;
        TownBackdrop townBackdrop; TownWalk town;
        /// <summary>u0.20.0 베이스캠프를 걷는 마을로 (끄면 u0.19.2 캠프 장면 UI)</summary>
        [KeepOnPlay("설정 스위치 (테스트가 끈다)")] public static bool WalkTown = true;
        public TownWalk Town => town;

        /// <summary>베이스캠프의 출발 버튼 (web TownScene.depart)</summary>
        public void Depart()
        {
            if (Salvage.OverflowBlocksDeparture(Profile)) { Ui?.Notify.Toast($"임시 보관함에 장비 {Profile.Overflow.Count}개 — 창고로 옮기거나 처분한 뒤 출발하세요", 3000); Audio.Play("fail", 1, 1, Profile.Settings); return; }
            Audio.Play("portal", 1, 1, Profile.Settings);
            NewRun();
        }

        /// <summary>웹 세이브 가져오기 (개발 메뉴): persistentDataPath/import/ 의 v3.json · v2.json · v1.json
        /// (브라우저 localStorage 'rune-arpg/save/v3' 등의 값을 그대로 저장한 파일). 지금 세이브는 .bak로 남는다</summary>
        public string ImportWebSave()
        {
            var dir = Path.Combine(Application.persistentDataPath, "import");
            var mem = new MemorySaveStore(); var found = new List<string>();
            foreach (var (file, key) in new[] { ("v3.json", Save.SAVE_KEY), ("v2.json", Save.SAVE_KEY_V2), ("v1.json", Save.SAVE_KEY_V1) })
            {
                var f = Path.Combine(dir, file);
                if (File.Exists(f)) { mem.SetItem(key, File.ReadAllText(f)); found.Add(file); }
            }
            if (found.Count == 0) { Directory.CreateDirectory(dir); return $"가져올 파일이 없습니다: {dir}\v3.json"; }
            Profile = Save.LoadProfile(mem);
            Persist();
            Input.Build(Profile.Settings);
            if (Ui != null) { Ui.RebindProfile(); }
            GoTown();
            return $"웹 세이브를 가져왔습니다 ({string.Join(", ", found)})";
        }

        /// <summary>설정이 바뀐 뒤 (일시정지 메뉴)</summary>
        public void ApplySettings() { Audio.Update(0, Profile.Settings); }

        public void NewRun(string weaponBase = null)
        {
            var run = Departure.Depart(Profile, out var autoKit);
            if (run == null) { Status = "출발할 수 없습니다 (임시 보관함)"; return; }
            if (autoKit) Ui?.Notify.Toast("반입 장비가 없어 기본 보급을 장착했습니다");
            town?.Destroy(); town = null;
            if (Ui?.Title != null) { Ui.Title.Destroy(); Ui.Title = null; }   // u0.20.0 제목 화면이 떠 있는 채로 원정이 시작되면(테스트·디버그) 걷어낸다
            if (townBackdrop != null) { Destroy(townBackdrop.gameObject); townBackdrop = null; }
            if (weaponBase != null) Departure.EquipWeapon(run, weaponBase);
            Run = run; LastResult = null;
            Persist();
            BuildSession();
        }

        void BuildSession()
        {
            TearDown();
            Session = new GameSession(Run, Profile);
            var s = Session;
            s.Persist = Persist;
            s.NextMap += () => nextMap = true;
            s.Finished += r => { LastResult = r; Persist(); Ui?.ShowResult(r); };
            s.Picked += _ => Rig?.FaceEvent("pickup");
            s.World.PlayerDamaged += _ => Rig?.FaceEvent("hit");
            s.LevelUpRequested += (lvl, ch) => { Rig?.FaceEvent("levelUp"); PendingLevel = lvl; PendingChoices = ch; Ui?.ShowLevelUp(lvl, ch); };
            s.Banner += (t, sub, ms, c) => { Status = $"{t} {sub}"; Ui?.Notify.Banner(t, sub, ms, c, s.IsBossMap ? "ui_banner_boss" : "ui_frame_torn_wide"); };   // u0.19.2 보스 층 배너 = 리본, 나머지 = 찢은 종이
            s.Toast += (t, ms) => { Status = t; Ui?.Notify.Toast(t, ms); };
            s.EquipmentChanged += SyncEquipment;
            s.GateRequested += kind => { if (Ui != null) Ui.ShowGate(kind); else if (kind == "zone") s.GotoNextMap(); else if (kind == "deeper") s.GoDeeper(); else s.FinishRun("extract", "boss"); };
            s.OnEquipmentChanged();
            BuildViews();
            dragPicked.Clear();
            CameraRig.Snap();
            rigInit = false;
            Ui?.OnSession(s);
            s.Announce();
        }

        /// <summary>u0.14.0 그림 스타일 전환: 세션은 그대로 두고 화면(지도·개체·이펙트·플레이어)만 다시 만든다</summary>
        public void SetArtStyle(ArtStyleKind style)
        {
            ArtLib.SetStyle(style);
            if (Session == null) return;
            Fx?.Clear(); Rig?.Destroy(); Rig = null;
            if (worldRoot) DestroyImmediate(worldRoot.gameObject);
            BuildViews(); rigInit = false;
            Status = "그림: " + style;
        }

        void BuildViews()
        {
            var s = Session;
            worldRoot = WorldConfig.I.Prefabs.Spawn("Group", null, "World").transform;
            Map = new MapView(s.World, worldRoot);
            Entities = new EntityViews(s, worldRoot);
            Fx = new FxView(worldRoot) { Cam = CameraRig, Settings = Profile.Settings, ViewOf = a => a == s.World.Player ? PlayerView : Entities.ViewOf(a) };
            Fx.OnSfx = (n, v, p, bus, delay) => Audio.Play(n, v, p, Profile.Settings, bus, delay);
            Fx.Ink.OnHop = d => Ui?.Cascade?.Hop(d);
            Fx.Ink.OnCombo = (n, first, css) => Ui?.Cascade?.Combo(n, first, css);
            Audio.StartAmbient(JsFmt.Num(Math.Min(4, Run.Depth)), Profile.Settings);
            Fx.OnRigPlay = (a, ms) => Rig?.Play(a, ms.HasValue ? ms.Value / 1000 : (double?)null);
            Fx.OnRigFire = () => Rig?.Fire();
            Fx.OnPlayerCrit = () => Rig?.FaceEvent("crit");
            Fx.OnRigPlayRc = k => Rig?.PlayRc(k);
            Hazards = new HazardView(s, worldRoot) { PlayerHeight = () => PlayerView != null ? PlayerView.Height - PlayerView.BodyOffsetY : 60 };
            SkillObjects = new SkillObjectView(s, worldRoot);
            Fx.LootAt = (x, y) => { foreach (var g in s.Loot.Items) if (Math.Abs(g.X - x) < 0.05 && Math.Abs(g.Y - y) < 0.05) return true; return false; };
            MakePlayerView();
            var w = s.World;
            w.GunTip = () => Rig?.TipWorld();
            w.GripWorld = () => Rig?.GripWorld();
            s.Ctrl.UpdatePointerHook = UpdatePointer;
            s.Ctrl.InputBlocked = () => Session.Modal || Session.Gate || PendingChoices != null;
            s.Ctrl.ClickResolver = ResolveClick;
        }

        // ---------------- 클릭 대상 (web GameScene clickResolver · interactAt) ----------------
        readonly HashSet<int> dragPicked = new HashSet<int>();
        Action ResolveClick(double wx, double wy, bool hidden)
        {
            var s = Session;
            // u0.20.0 전투 중: 몬스터가 커서 아래(자석 포함)에 있으면 아이템보다 몬스터가 먼저. 줍기는 아이템 그림을 정확히(pickPx) 눌렀을 때만
            var combat = Entities.CombatView && !Entities.ShowAllLabels;
            if (combat && s.Ctrl.Hovered != null) return null;
            if (hidden) { var h = Entities.ItemAtScreen(wx, wy, "sprite", combat ? EntityViews.CombatClick("pickPx", 14) : 0); return h != null ? () => s.WalkPickup(h) : (Action)null; }
            var gi = Entities.ItemAtScreen(wx, wy, "label");
            if (gi != null) return () => { dragPicked.Clear(); dragPicked.Add(gi.Id); s.WalkPickup(gi); };
            // 접힌 더미 라벨: 걸어가서 주변 패널을 연다
            var pile = Entities.PileAtScreen(wx, wy);
            if (pile != null) return () =>
            {
                var p = s.World.Player; Action open = () => { if (Ui?.Inventory != null && !Ui.Inventory.IsOpen) Ui.Inventory.Toggle(true); };
                if (JsMath.Hypot(pile.Cx - p.X, pile.Cy - p.Y) <= LabelLayout.LABELS.ReachRadius) open(); else s.Ctrl.MoveTo(new Vec(pile.Cx, pile.Cy), open, 1.4);
            };
            return InteractAt(wx, wy);
        }
        /// <summary>커서 아래 출구 · 보스 포탈 · 무너진 갱</summary>
        Action InteractAt(double wx, double wy)
        {
            var s = Session;
            var ex = s.Exit;
            if (ex != null && ex.Open) { var sp = Iso.TileToScreen(ex.X, ex.Y); if (JsMath.Hypot(sp.X - wx, sp.Y - 40 - wy) < 40) return () => s.WalkThen(new Vec(ex.X, ex.Y), s.OpenZoneGate); }
            foreach (var po in s.Portals) { var sp = Iso.TileToScreen(po.X, po.Y); if (JsMath.Hypot(sp.X - wx, sp.Y - 40 - wy) < 40) { var k = po.Kind; return () => s.WalkThen(new Vec(po.X, po.Y), () => s.OpenPortal(k)); } }
            var se = s.Sealed;
            if (se != null) { var sp = Iso.TileToScreen(se.X, se.Y); if (JsMath.Hypot(sp.X - wx, sp.Y - wy) < 36) return () => { if (Iso.Dist(s.World.Player.Pos, new Vec(se.X, se.Y)) <= 1.2) s.StartChannel(); else s.Ctrl.MoveTo(new Vec(se.X, se.Y), s.StartChannel); }; }
            return null;
        }
        /// <summary>연속 줍기: 라벨을 누른 채 다른 라벨 위로 끌면 범위 안의 것을 차례로 (web v0.13.0)</summary>
        void UpdateDragPickup()
        {
            var c = Session.Ctrl;
            if (c.PointerDown && c.PressKind == "item")
            {
                var over = Entities.ItemAtScreen(c.PointerWorld.X, c.PointerWorld.Y, "label");
                if (over != null && dragPicked.Add(over.Id) && Iso.Dist(Session.World.Player.Pos, new Vec(over.X, over.Y)) <= LabelLayout.LABELS.ReachRadius) Session.TryPickup(over, "bag", true);
            }
            else if (!c.PointerDown) dragPicked.Clear();
        }
        /// <summary>u0.19.2 마우스 휠 = 카메라 줌 (UI 위·창이 떠 있을 때는 무시). 배율은 세이브 Extra.wheelZoom</summary>
        void WheelZoom()
        {
            var m = Mouse.current; if (m == null || PointerOverUi || (Session != null && (Session.Modal || Session.Gate)) || (Session == null && town == null)) return;   // u0.20.0 걷는 마을에서도
            var dy = m.scroll.ReadValue().y; if (dy == 0) return;
            var f = Tune.Feel; var w = CameraRig.SetWheel(CameraRig.Wheel + (dy > 0 ? f.WheelZoomStep : -f.WheelZoomStep));
            Profile.Settings.Extra["wheelZoom"] = Math.Round(w, 2); Persist();
        }
        /// <summary>web updateCursor: 라벨(손) → 상호작용(문) → 몬스터(검) → 숨은 아이템(손) → 기본</summary>
        void UpdateCursor()
        {
            var c = Session.Ctrl; double wx = c.PointerWorld.X, wy = c.PointerWorld.Y;
            var k = "default";
            if (!Session.Modal && !Session.Paused && !PointerOverUi)
            {
                var combat = Entities.CombatView && !Entities.ShowAllLabels;
                if (combat && c.Hovered != null) k = "attack";   // u0.20.0 전투 중에는 몬스터가 먼저 (ResolveClick과 같은 순서)
                else if (Entities.ItemAtScreen(wx, wy, "label") != null || Entities.PileAtScreen(wx, wy) != null) k = "item";
                else if (InteractAt(wx, wy) != null || Session.Dig?.SiteUnder(c.PointerTile) != null) k = "interact";
                else if (c.Hovered != null) k = "attack";
                else if (Entities.ItemAtScreen(wx, wy, "sprite", combat ? EntityViews.CombatClick("pickPx", 14) : 0) != null) k = "item";
            }
            CursorArt.Set(Tune.Feel.CursorReact ? k : "default");
        }

        void MakePlayerView()
        {
            var w = Session.World; var settings = Profile.Settings;
            var scale = settings.PixelCrisp ? 4.0 / 3 : 1.5;   // VIEW.playerSprite crispScale / scale
            ArtLib.LoadChibi();
            var go = WorldConfig.I.Prefabs.Spawn("Player", worldRoot, "Player");
            PlayerView = new ActorView(go.GetComponent<ActorParts>(), ArtLib.Chibi("idle_se_0") ?? ArtLib.Code("warrior"), scale);
            var rigParts = go.GetComponent<HandRigParts>();
            var useRig = w.HandArt && ArtLib.Chibi("idle_se_0") != null && rigParts != null;
            if (rigParts != null) foreach (var sr in new[] { rigParts.Weapon, rigParts.Offhand, rigParts.OffHand, rigParts.MainHand, rigParts.Glow }) if (sr) sr.gameObject.SetActive(useRig);
            if (useRig)
            {
                Rig = new HandRigView(PlayerView, rigParts, worldRoot);
                PlayerView.OnFlash = () => Rig?.CartoonHit();
                var dust = Game.Art.ColorUtil.Lighten(Game.Art.ColorUtil.Hex((string)GameData.GetDepth(Run.Depth).Biome["floor"][0]), 25);
                Rig.OnTurn = () => w.Fx.Dust(w.Player.X, w.Player.Y, 1, 0.35, dust);
                Rig.OnStep = () => w.Fx.Dust(w.Player.X, w.Player.Y, 1, 0.25, dust);
                Rig.OnImpact = (name, tip) => { if (tip != null) { var t = Iso.ScreenToTile(tip.X, tip.Y); w.Fx.Dust(t.X, t.Y, 4, 0.6, dust); } };
            }
            else Rig = null;
            // u0.16.1 고정 높이: s 대기 프레임 기준 (카툰이면 카툰 몸통)
            PlayerView.RefreshHeight(ArtLib.CartoonBody("s", 0) ?? ArtLib.Chibi("idle_s_0"));
            SyncEquipment();
        }

        void SyncEquipment()
        {
            if (Rig == null || Run == null) return;
            var wpn = Run.Equipment.Get("weapon"); var off = Run.Equipment.Get("shield");
            Rig.SetEquipment(wpn?.BaseId, wpn != null ? GameData.GetBase(wpn.BaseId)?.WeaponType : null, off?.BaseId, wpn?.UniqueId);
        }

        void TearDown()
        {
            Fx?.Clear();
            Rig?.Destroy(); Rig = null;
            if (worldRoot) Destroy(worldRoot.gameObject);
            Map = null; Entities = null; PlayerView = null; Hazards = null; SkillObjects = null;
            PendingChoices = null;
        }

        // ---------------- 입력 ----------------
        void UpdatePointer()
        {
            var c = Session.Ctrl;
            if (Mouse.current != null) c.PointerWorld = CameraRig.ScreenToWorldPx(Mouse.current.position.ReadValue());
            c.PointerTile = Iso.ScreenToTile(c.PointerWorld.X, c.PointerWorld.Y);
            c.Hovered = Session.World.MonsterAtScreen(c.PointerWorld.X, c.PointerWorld.Y);
            // u0.20.0 전투 중 자석: 커서가 몬스터 그림을 살짝 벗어나도 magnetPx 안이면 그 몬스터를 노린다
            if (c.Hovered == null && Entities != null && Entities.CombatView) c.Hovered = MonsterNear(c.PointerWorld.X, c.PointerWorld.Y, EntityViews.CombatClick("magnetPx", 28));
        }
        Game.Sim.Monster MonsterNear(double sx, double sy, double px)
        {
            Game.Sim.Monster best = null; var bd = px * px;
            foreach (var m in Session.World.Monsters)
            {
                if (m.Dead || m.Breakable != null) continue;
                var p = Iso.TileToScreen(m.X, m.Y); double dx = p.X - sx, dy = p.Y - m.View.Height * 0.5 - sy;
                // 몸 가운데까지 거리에서 몸 반지름만큼 빼고 잰다
                var r = Math.Max(16, m.Radius * 50); var d = Math.Max(0, Math.Sqrt(dx * dx + dy * dy) - r); d *= d;
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }
        int SkillIndex(string action) => action.StartsWith("skill") ? int.Parse(action.Substring(5)) - 1 : -1;
        void OnPressed(string action, string key)
        {
            if (Ui != null && Ui.CapturingKey) return;
            if (action == "codex" && (Session == null || (!Session.Modal && !Session.Gate))) { Ui?.Codex.Toggle(); return; }
            if (Session == null)
            {
                // u0.20.0 걷는 베이스캠프: E = 가까운 시설과 대화, I = 창고·장비
                if (town == null || DebugHud.Typing) return;
                if (action == "interact") town.Interact();
                else if (action == "inventory" || action == "nearby") Ui?.Town?.ToggleStash();
                return;
            }
            if (action == "skillInfo") { if (!Session.Modal && !Session.Gate && LastResult == null) Ui?.SkillInfo?.Toggle(); return; }
            if (action == "map") { Ui?.Minimap?.ToggleBig(); return; }
            if (action == "inventory" || action == "nearby") { if (!Session.Modal && !Session.Gate && LastResult == null) Ui?.Inventory?.Toggle(); return; }
            if (PointerOverUi && key != null && key.StartsWith("MOUSE")) return;
            var c = Session.Ctrl; var interactKey = Input.Keymap.Get("interact");
            var si = SkillIndex(action);
            if (si >= 0) { c.SkillDown(si, key == interactKey ? "interact" : key); return; }
            switch (action)
            {
                case "interact": Session.TryInteract(); break;
                case "dash": c.DashKey(); break;
                case "potion": Session.UsePotion(); break;
                case "pickup": Session.QuickPickup(); break;
                case "rightClick": Session.Rc.Down(); break;
            }
        }
        void OnReleased(string action, string key)
        {
            if (Session == null) return;
            var si = SkillIndex(action); if (si >= 0) Session.Ctrl.SkillUp(si);
            if (action == "rightClick") Session.Rc.Up();
        }

        void PollInput()
        {
            var c = Session.Ctrl;
            c.MoveKeys["W"] = Input.MoveW.IsPressed(); c.MoveKeys["A"] = Input.MoveA.IsPressed();
            c.MoveKeys["S"] = Input.MoveS.IsPressed(); c.MoveKeys["D"] = Input.MoveD.IsPressed();
            c.ShiftDown = Input.Shift.IsPressed();
            if (PointerOverUi) { if (Input.Click.WasReleasedThisFrame()) c.PointerUpEvent(); return; }
            if (Input.Click.WasPressedThisFrame()) c.PointerDownEvent(c.ShiftDown);
            if (Input.Click.WasReleasedThisFrame()) c.PointerUpEvent();
            Entities.ShowAllLabels = Keyboard.current != null && Keyboard.current.altKey.isPressed;
        }

        // ---------------- 매 프레임 ----------------
        // u0.13.0 프로파일러 구간 (Profiler 창 · 콘솔 perf에서 어디가 할당하는지 보려고)
        static Unity.Profiling.ProfilerMarker PM_Input = new Unity.Profiling.ProfilerMarker("Game.Input"), PM_Sim = new Unity.Profiling.ProfilerMarker("Game.Sim"),
            PM_Cursor = new Unity.Profiling.ProfilerMarker("Game.Cursor"), PM_Player = new Unity.Profiling.ProfilerMarker("Game.PlayerView"),
            PM_Entities = new Unity.Profiling.ProfilerMarker("Game.Entities"), PM_Fx = new Unity.Profiling.ProfilerMarker("Game.Fx"),
            PM_Map = new Unity.Profiling.ProfilerMarker("Game.MapHazards"), PM_Audio = new Unity.Profiling.ProfilerMarker("Game.Audio"), PM_Ui = new Unity.Profiling.ProfilerMarker("Game.Ui");

        void Update()
        {
            if (!DebugHud.Typing)   // 콘솔에 치는 중이면 게임 단축키를 건너뛴다 (u0.13.0)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Ui?.Escape();
                if (Keyboard.current != null && Keyboard.current.f11Key.wasPressedThisFrame) Screen.fullScreen = !Screen.fullScreen;
                if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame && DataTools.Allowed) { Status = DataTools.Reload(); Ui?.Notify.Toast(Status); }
            }
            Platform.PlatformServices.Current.Tick();
            World.HitstopScale = Tune.Feel.HitstopScale;   // u0.12.0 FeelSettings (플레이 중 바로 반영)
            if (Session == null)
            {
                if (town != null) { town.Update(Time.deltaTime); WheelZoom(); } else CursorArt.Set("default");
                Audio.Update(Time.deltaTime, Profile.Settings); Ui?.Update(); return;
            }
            var dtReal = Session.Paused ? 0 : Time.deltaTime * TimeScale;
            if (LastResult == null)
            {
                using (PM_Input.Auto()) PollInput();
                using (PM_Sim.Auto()) Session.Update(dtReal);
                if (Session != null && Entities != null) using (PM_Cursor.Auto()) { UpdateDragPickup(); UpdateCursor(); }
                WheelZoom();
            }
            var w = Session.World;
            using (PM_Player.Auto()) SyncPlayer(dtReal);
            using (PM_Entities.Auto()) Entities.Sync(dtReal, Fx);
            using (PM_Fx.Auto()) Fx.Update(dtReal, w.Fx, w);
            using (PM_Map.Auto()) { Map.Update(); Hazards.Update(dtReal); SkillObjects?.Update(dtReal); }
            using (PM_Audio.Auto())
            {
                // v0.15.0 저체력 심장 박동 (설정에서 끔)
                var lh = Combat.COMBAT_CFG["lowHp"]; var pl = w.Player;
                var r = pl.Dead ? 1 : pl.Hp / pl.MaxHp; var th = (double)lh["threshold"];
                var k = Profile.Settings.LowHpFx && r <= th ? 1 - r / th : 0;
                LowHp = k;
                Audio.SetHeartbeat(Session.Paused ? 0 : k > 0 ? 0.2 + k * 0.8 : 0, (double)lh["heartbeatMin"], (double)lh["heartbeatMax"]);
                Audio.Update(dtReal, Profile.Settings);
            }
            using (PM_Ui.Auto()) Ui?.Update();
            CameraRig.Follow(PlayerView.Root.transform.position + new Vector3(0, -Coords.U(PlayerView.Height * 0.3), 0), Time.deltaTime, PendingChoices != null);
            if (nextMap) { nextMap = false; BuildSession(); }
        }

        void SyncPlayer(double dt)
        {
            var w = Session.World; var p = w.Player; var nowMs = w.Time * 1000;
            if (Rig != null)
            {
                // web World.syncRig
                if (!rigInit) { lastX = p.X; lastY = p.Y; rigInit = true; }
                double mx = p.X - lastX, my = p.Y - lastY;
                if (JsMath.Hypot(mx, my) > 0.002) { rigMoving = 0.08; rigFace = Iso.TileToScreen(mx, my); }
                else rigMoving = Math.Max(0, rigMoving - dt);
                lastX = p.X; lastY = p.Y;
                var aim = Session.Ctrl.AimFaceVec();
                if (aim != null && p.Motion == null) rigFace = aim;
                var sw = p.Swing;
                var startDir = sw?.LockDir != null ? Iso.TileToScreen(sw.LockDir.X, sw.LockDir.Y) : null;
                var locked = Session.Ctrl.FacingLock.Update(sw, startDir, sw != null ? (aim ?? rigFace) : null);
                var st = new RigState { Dead = p.Dead };
                if (sw != null)
                {
                    if (locked != null) { rigFace = locked; aim = locked; }
                    st.AttackAnim = Rig.AttackAnim; st.AttackProgress = Math.Min(1, sw.T / sw.Total); st.AttackTotal = sw.Total; st.AttackImpact = sw.ImpactAt;
                }
                if (p.Motion != null) { var ms = Iso.TileToScreen(p.Motion.ToX - p.Motion.FromX, p.Motion.ToY - p.Motion.FromY); if (JsMath.Hypot(ms.X, ms.Y) > 0.01) rigFace = ms; }
                // v0.18.0 우클릭 자세: 바라볼 방향 · 손 자세(hold)
                var rc = sw == null && p.Motion == null && !p.Dead ? w.RcPoseFn?.Invoke() : null;
                if (rc?.Face != null) { rigFace = rc.Face; aim = rc.Face; }
                if (rc != null) { st.RcKind = rc.Kind; st.RcStage = rc.Stage; }
                st.Aiming = aim != null || sw != null;
                st.Rolling = p.Motion != null && p.Motion.Arc > 0;
                st.RollProgress = p.Motion != null ? Math.Min(1, p.Motion.T / Math.Max(1e-6, p.Motion.Dur)) : (double?)null;
                st.Moving = rigMoving > 0 && p.Motion == null;
                st.Face = rigFace; st.Aim = aim ?? rigFace;
                var msv = Iso.TileToScreen(mx, my); st.MoveX = msv.X; st.MoveY = msv.Y;   // u0.16.2 걷기 거리·머플러
                st.Stunned = p.StunUntil > w.Time; st.HpFrac = p.MaxHp > 0 ? p.Hp / p.MaxHp : 1;
                LastRig = st;
                Rig.Update(Math.Min(0.1, dt), st);
            }
            else PlayerView.SetFacing(p.View.FacingSx);
            PlayerView.Lift = Session.Ctrl.Lift;
            PlayerView.SetPosition(p.X, p.Y, nowMs, PlayerDepthBias(w, p));
            // u0.19.2 경고(빨간 빗금) 안에 서 있으면 플레이어를 경고 위에 — 겹치면 캐릭터가 사라졌다. 몬스터는 그대로 아래
            if (Fx != null && Fx.InWarning(p.X, p.Y, WarnPad)) PlayerView.Parts.Group.sortingOrder = InkStyle.PlayerOverWarn;
            PlayerView.SetAlpha(p.View.Alpha);
            PlayerMark(p); PlayerLight();
            if (Rig != null) PlayerView.Tick(dt, Rig.BodySx, Rig.BodySy, Rig.BodyAngle); else PlayerView.Tick(dt);
        }

        // ---------------- u0.19.0 플레이어 강조 ----------------
        /// <summary>몬스터와 겹치면(0.9칸 안, 앞쪽에 있는 몬스터) 플레이어를 그 위에 그린다. 할당 없음</summary>
        /// <summary>경고 안인지 볼 때 몸 반폭만큼 넓힌다 (타일)</summary>
        const double WarnPad = 0.3;
        public static double PlayerDepthBias(World w, Player p)
        {
            double bias = 1, mine = Iso.DepthOf(p.X, p.Y, 1);
            if (!ArtLib.IsCartoon) return bias;
            foreach (var m in w.Monsters)
            {
                if (m.Dead) continue;
                double dx = m.X - p.X, dy = m.Y - p.Y; if (dx * dx + dy * dy > 0.81) continue;
                var md = Iso.DepthOf(m.X, m.Y, 1) + 0.5;
                if (md >= mine + bias - 1) bias = Math.Max(bias, md - mine + 1.5);
            }
            return Math.Min(bias, 24);
        }
        SpriteRenderer playerMark;
        /// <summary>발밑 옅은 빨간 잉크 원 (머플러 색, 알파 25%) — 무리 속에서 플레이어를 찾게</summary>
        void PlayerMark(Player p)
        {
            if (!ArtLib.IsCartoon || p.Dead) { if (playerMark) playerMark.enabled = false; return; }
            if (!playerMark)
            {
                playerMark = WorldConfig.I.Prefabs.Spawn("Fx_Sprite", worldRoot, "PlayerMark").GetComponent<SpriteRenderer>();
                playerMark.sprite = ArtLib.SoftDisc(true); playerMark.sortingOrder = InkStyle.PlayerMark;
                playerMark.color = InkStyle.C(InkStyle.Muffler, InkStyle.PlayerMarkAlpha);
                playerMark.transform.localScale = new Vector3(1.3f, 0.65f, 1);
            }
            playerMark.enabled = true;
            playerMark.transform.position = Coords.Tile(p.X, p.Y);
        }
        public SpriteRenderer PlayerMarkRenderer => playerMark;
        SpriteRenderer playerLight;
        /// <summary>u0.20.0 플레이어 주변 빛: 카메라 화면을 덮는 한 장 (가운데 투명 → 가장자리 잉크). 월드 글자 아래, 큰 지도·설정 끔이면 숨김</summary>
        void PlayerLight()
        {
            var on = ArtLib.IsCartoon && FxPrefs.PlayerLight(Profile.Settings) && Ui?.Minimap?.BigOpen != true;
            if (!on) { if (playerLight) playerLight.enabled = false; return; }
            if (!playerLight)
            {
                playerLight = WorldConfig.I.Prefabs.Spawn("Fx_Sprite", worldRoot, "PlayerLight").GetComponent<SpriteRenderer>();
                playerLight.sprite = ArtLib.PlayerLight(); playerLight.sortingOrder = InkStyle.WorldText - 1;
            }
            var cam = CameraRig.Cam; if (!cam) return;
            playerLight.enabled = true;
            var h = cam.orthographicSize * 2 * 1.08f; var pos = cam.transform.position;
            playerLight.transform.position = new Vector3(pos.x, pos.y, 0);
            playerLight.transform.localScale = new Vector3(h * cam.aspect, h, 1);
        }

        // ---------------- 디버그 HUD에서 ----------------
        public void PickChoice(Choice c, int? slot)
        {
            Session.PickChoice(c, slot); PendingChoices = null;
        }
        public void Reroll() { var n = Session.RerollChoices(); if (n != null) PendingChoices = n; }
        public void RebuildInput() { Input.Build(Profile.Settings); }
    }
}
