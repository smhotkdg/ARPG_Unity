// u0.13.0 디버그 패널 Presenter (u0.12.0까지의 IMGUI DebugHud 내용) + 치트 콘솔 연결.
// F1 = 패널 펴기/접기 · ` = 콘솔 (에디터·개발 빌드만) · 콘솔에서 ↑↓ 기록 · Tab 자동완성 · Esc 닫기.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime.UI
{
    public class DebugPresenter
    {
        public const string ID = "debug";
        const int LOG_LINES = 11;   // 콘솔 기록 칸에 들어가는 줄 수
        readonly UiRoot root;
        readonly GameRunner g;
        DebugPanelView v;
        public readonly DevConsole Console;
        public bool Open = true;
        /// <summary>패널 펴기/접기 (캡처 도구)</summary>
        public void SetOpen(bool o) { Open = o; Refresh(true); }
        double fps; int frames; float acc, infoT;
        int weaponIdx;
        string lastLog;

        public DebugPresenter(UiRoot root, GameRunner g)
        {
            this.root = root; this.g = g;
            Console = new DevConsole(() => GameRunner.Instance);
            v = root.Show<DebugPanelView>(ID);
            if (!v) return;
            v.OpenClicked += () => { Open = true; Refresh(true); };
            v.CloseClicked += () => { Open = false; Refresh(true); };
            v.Submitted += line => { Console.Execute(line); SetLine(""); v.SetSuggest(""); RenderLog(); };
            v.InputChanged += s =>
            {
                if (s.Contains("`") || s.Contains("\t")) { s = s.Replace("`", "").Replace("\t", ""); SetLine(s); }
                v.SetSuggest(s.Length == 0 ? "" : string.Join(" · ", Console.Suggest(s)));
            };
            v.SetConsoleOpen(false);
            Refresh(true);
        }

        /// <summary>콘솔에 글자를 치는 중 (게임 입력을 막는다)</summary>
        public bool Typing => (v && v.ConsoleOpen) || closedFrame == Time.frameCount;
        public bool Alive => v;
        int closedFrame = -1;
        public bool ConsoleOpen => v && v.ConsoleOpen;

        public void Update()
        {
            if (!v) return;
            frames++; acc += Time.unscaledDeltaTime;
            if (acc >= 0.5f) { fps = frames / acc; frames = 0; acc = 0; }
            Console.Tick();
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.backquoteKey.wasPressedThisFrame && DevConsole.Allowed) ToggleConsole(!v.ConsoleOpen);
                else if (v.ConsoleOpen)
                {
                    if (kb.escapeKey.wasPressedThisFrame) ToggleConsole(false);
                    else if (kb.upArrowKey.wasPressedThisFrame) { var h = Console.History(-1); if (h != null) SetLine(h); }
                    else if (kb.downArrowKey.wasPressedThisFrame) { var h = Console.History(+1); if (h != null) SetLine(h); }
                    else if (kb.tabKey.wasPressedThisFrame) { var cur = CurrentInput; var c = Console.Complete(cur); SetLine(c); v.SetSuggest(string.Join(" · ", Console.Suggest(c))); }
                }
                else if (kb.f1Key.wasPressedThisFrame) { Open = !Open; Refresh(true); }
            }
            infoT -= Time.unscaledDeltaTime;
            if (infoT <= 0) { infoT = 0.2f; Refresh(false); if (v.ConsoleOpen) RenderLog(); }
        }
        string typed = "";
        string CurrentInput => typed;
        void SetLine(string s) { typed = s ?? ""; v.SetInput(typed); }

        void ToggleConsole(bool on)
        {
            if (!on && v.ConsoleOpen) closedFrame = Time.frameCount;
            v.SetConsoleOpen(on);
            g.Input?.Map?.Enable(); if (on) g.Input?.Map?.Disable();
            if (on) { SetLine(""); v.SetSuggest(""); RenderLog(); }
        }

        void RenderLog()
        {
            var s = string.Join("\n", Console.Log.Skip(Mathf.Max(0, Console.Log.Count - LOG_LINES)));
            if (s != lastLog) { lastLog = s; v.SetLog(s.Length == 0 ? "<color=#9a917e>help · item · spawn · boss · next · depth · gold · god · reveal · time · killall · levelup · reload</color>" : s); }
        }

        public void Destroy() { if (v) root.Hide(ID); g.Input?.Map?.Enable(); }

        // ---------------- 패널 ----------------
        void Refresh(bool buttons)
        {
            v.SetOpen(Open);
            v.SetCollapsedLabel(g.Session == null ? "개발 (F1)" : "HUD (F1)");
            if (!Open) return;
            v.SetInfo(Info());
            if (buttons || g.Session != lastSession) { lastSession = g.Session; v.SetButtons(Buttons()); }
        }
        GameSession lastSession;

        string Info()
        {
            var sb = new StringBuilder();
            if (g.Session == null)
            {
                sb.Append($"<b>베이스캠프</b>  FPS {fps:0}");
                if (!string.IsNullOrEmpty(g.Status)) sb.Append($"\n<color=#ffe080>{g.Status}</color>");
                if (Console.God) sb.Append("  <color=#80ff80>무적</color>");
                return sb.ToString();
            }
            var s = g.Session; var w = s.World; var p = w.Player; var run = g.Run;
            sb.AppendLine($"<b>{s.MapName}</b>  FPS {fps:0}{(Console.God ? "  <color=#80ff80>무적</color>" : "")}");
            sb.AppendLine($"HP {p.Hp:0}/{p.MaxHp:0}  마나 {p.Mana:0}  Lv {run.Level} ({run.Xp:0}/{StatCalc.XpToNext(run.Level):0})  처치 {run.Kills}");
            sb.AppendLine($"몬스터 {w.Monsters.Count(m => !m.Dead)}  투사체 {w.Projectiles.Count + w.PlayerProjectiles.Count}  전리품 {s.Loot.Items.Count}  이펙트 {g.Fx.Live}");
            sb.AppendLine($"스킬 {string.Join(",", run.Slots.Select(x => x ?? "-"))}  무기 {run.Equipment.Get("weapon")?.BaseId ?? "-"}");
            if (g.Rig != null)
            {
                var r = g.Rig;
                sb.AppendLine($"리그 {r.Mode} dir={r.Dir8}→{r.Draw}{(r.Flip ? "(반전)" : "")} 조준 {r.Aim:0}° {(r.Front ? "앞" : "뒤")} {(r.Mirrored ? "거울" : "")} carry {r.Carry:0.00}");
                sb.AppendLine($"  {r.FacingKey} 회전 {r.Counters["turns"]} 층 {r.Counters["layerSwaps"]} 거울 {r.Counters["flips"]} 사격 {r.Counters["shots"]}");
            }
            var rh = s.Rc.Hud(); var c = s.Rc.C;
            sb.AppendLine($"우클릭 {rh.Glyph}{rh.Name}{(rh.Active ? "(누름)" : "")} {rh.Text}  패링 {c.Parries} 막기 {c.Blocks} 밀기 {c.Kicks} 당기기 {c.Pulls} 차지 {c.Charges.Count}  기름 {run.Oil:0}");
            sb.AppendLine($"함정 {(s.Traps != null ? $"{s.Traps.Defs.Count}(드러남 {s.Traps.RevealedCount})" : "-")}  오브젝트 {(s.Breakables != null ? $"{s.Breakables.Objects.Count(m => !m.Dead)}/{s.Breakables.Objects.Count}" : "-")}  발굴 {s.Dig.Sites.Count(x => x.Done)}/{s.Dig.Sites.Count}  라벨 배치 {g.Entities.LayoutCount}");
            sb.Append($"소리 {g.Audio.Played} (건너뜀 {g.Audio.Skipped})  줌 펀치 {g.CameraRig.ZoomPunches}");
            if (!string.IsNullOrEmpty(g.Status)) sb.Append($"\n<color=#ffe080>{g.Status}</color>");
            if (s.ChannelProgress.HasValue) sb.Append($"\n탈출 정신 집중 {s.ChannelProgress.Value * 100:0}%");
            return sb.ToString();
        }

        List<BtnData> Buttons()
        {
            var b = new List<BtnData>();
            void Add(string label, System.Action a, string variant = "") => b.Add(new BtnData(label, () => { a(); Refresh(true); }, null, variant));
            if (g.Session == null)
            {
                Add("웹 세이브 가져오기", () => g.Status = g.ImportWebSave());
                Add("골드 +5000", () => { g.Profile.Gold += 5000; g.Profile.Crystals += 20; g.Persist(); g.Ui?.Town?.Render(); });
                Add(TutorialsPresenter.Disabled ? "튜토리얼 켜기" : "튜토리얼 끄기", () => { TutorialsPresenter.Disabled = !TutorialsPresenter.Disabled; g.Status = TutorialsPresenter.Disabled ? "튜토리얼 끔" : "튜토리얼 켬"; });
            }
            else
            {
                var s = g.Session; var run = g.Run; var p = s.World.Player;
                Add("레벨업", () => s.GainXp(StatCalc.XpToNext(run.Level) - run.Xp + 0.01));
                Add("다음 맵", () => s.GotoNextMap());
                Add("한 층 ↓", () => s.GoDeeper());
                Add("새 판", () => g.NewRun(), "danger");
                Add("캠프", () => g.GoTown());
                var bases = CombatBot.BASES.Where(kv => kv.Value != null).ToList();
                Add("무기 ▶", () => { if (bases.Count == 0) return; weaponIdx = (weaponIdx + 1) % bases.Count; Departure.EquipWeapon(run, bases[weaponIdx].Value); s.OnEquipmentChanged(); g.Status = "무기: " + bases[weaponIdx].Key; });
                Add(g.TimeScale < 1 ? "속도 ×1" : "속도 ×¼", () => g.TimeScale = g.TimeScale < 1 ? 1 : 0.25);
                Add(g.ViewZoom == 0 ? "화면: 보통" : "화면: 크게", () => g.ViewZoom = 1 - g.ViewZoom);
                if (g.Rig != null) Add(g.Rig.DebugBodyOnly ? "손 보이기" : "몸만", () => g.Rig.DebugBodyOnly = !g.Rig.DebugBodyOnly);
                if (s.Traps != null) Add("함정 작동", () => s.Traps.TriggerAll());
                Add("기름 +50", () => s.Rc.AddOil(50));
                Add("회복", () => { p.Hp = p.MaxHp; p.Mana = p.Stats?.MaxMana ?? p.Mana; });
                Add("저장", () => { g.Persist(); g.Status = "저장함: " + (g.Store is FileSaveStore fs ? fs.Dir : "메모리"); });
                Add(g.Profile.Settings.ControlMode == "classic" ? "조작: 클래식" : "조작: 액션", () => { g.Profile.Settings.ControlMode = g.Profile.Settings.ControlMode == "classic" ? "action" : "classic"; g.RebuildInput(); g.Persist(); });
            }
#if UNITY_EDITOR
            Add("Feel 에셋 열기", () => { var f = Tune.Feel; UnityEditor.Selection.activeObject = f; UnityEditor.EditorGUIUtility.PingObject(f); });
#endif
            Add(ArtLib.IsCartoon ? "그림: Cartoon → Pixel" : "그림: Pixel → Cartoon", () => g.SetArtStyle(ArtLib.IsCartoon ? ArtStyleKind.Pixel : ArtStyleKind.Cartoon));
            Add("다시 읽기 (F5)", () => g.Status = DataTools.Reload());
            if (DevConsole.Allowed) Add("콘솔 (`)", () => ToggleConsole(!v.ConsoleOpen));
            return b;
        }
    }
}
