// 판 중 UI 묶음: HUD · 알림 · 오버레이(레벨업·확인창·결과·일시정지) · 미니맵. GameRunner가 세션마다 OnSession을 부른다.
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime.UI
{
    public class GameUi
    {
        public readonly UiRoot Root;
        public readonly NotifyView Notify;
        public readonly OverlayViews Overlays;
        public HudView Hud;
        public MinimapView Minimap;
        readonly GameRunner g;
        GameSession s;
        /// <summary>UXML·USS를 찾았는가 (못 찾으면 디버그 HUD가 레벨업·결과를 대신 그린다)</summary>
        public bool Ready => Root != null && Root.Assets != null;

        public GameUi(UiRoot root, GameRunner g)
        {
            Root = root; this.g = g;
            Notify = new NotifyView(root);
            Overlays = new OverlayViews(root, g);
            UiStack.Instance.Clear();
        }

        public void OnSession(GameSession session)
        {
            Hud?.Root.RemoveFromHierarchy(); Minimap?.Destroy();
            Overlays.CloseLevelUp(); Overlays.CloseGate(); Overlays.CloseResult();
            UiStack.Instance.Clear();
            s = session;
            Hud = new HudView(Root, g);
            Minimap = new MinimapView(Root, s, g.Profile.Settings);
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
            Overlays.ShowResult(r, () => g.NewRun());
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
        }
    }
}
