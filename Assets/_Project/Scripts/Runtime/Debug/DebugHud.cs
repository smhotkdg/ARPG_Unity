// 디버그 HUD (IMGUI, U3 UI 전까지): 상태 표시 + 레벨업 선택 + 검증용 버튼. F1로 접기/펴기.
// U3에서 UI Toolkit 화면이 들어와도 이 HUD는 개발용으로 남긴다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    public class DebugHud : MonoBehaviour
    {
        public static bool PointerOverHud;
        public bool Open = true;
        Rect panel = new Rect(8, 8, 330, 0);
        Rect choiceRect, resultRect;
        double fps; int frames; float acc;
        int weaponIdx;
        GUIStyle small;
        readonly List<Rect> rects = new List<Rect>();

        void Update()
        {
            frames++; acc += Time.unscaledDeltaTime;
            if (acc >= 0.5f) { fps = frames / acc; frames = 0; acc = 0; }
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) Open = !Open;
            var m = Mouse.current; if (m == null) { PointerOverHud = false; return; }
            var mp = m.position.ReadValue(); var gp = new Vector2(mp.x, Screen.height - mp.y);
            PointerOverHud = rects.Any(r => r.Contains(gp));
        }

        static string Name(Choice c)
        {
            try
            {
                if (c.CardId != null) { var cd = GameData.GetCard(c.CardId); return $"[카드] {cd.Name} — {cd.Text}"; }
                if (c.SkillId != null) { var sd = GameData.GetSkill(c.SkillId); return $"[{(c.Replace ? "교체" : "스킬")}] {sd.Name}"; }
            }
            catch (Exception) { }
            return $"{c.Type} {c.SkillId ?? c.CardId}";
        }

        /// <summary>접힌 버튼: 오른쪽 아래 구석 (u0.12.0 — 왼쪽 위 지도 정보와 겹치지 않게)</summary>
        static Rect Corner() => new Rect(Screen.width - 88, Screen.height - 30, 80, 22);

        /// <summary>Feel 에셋 열기 · 데이터 다시 읽기 (u0.12.0)</summary>
        static void ToolRow(GameRunner g)
        {
            GUILayout.BeginHorizontal();
#if UNITY_EDITOR
            if (GUILayout.Button("Feel 에셋 열기")) { var f = Tune.Feel; UnityEditor.Selection.activeObject = f; UnityEditor.EditorGUIUtility.PingObject(f); }
#endif
            if (GUILayout.Button("데이터 다시 읽기 (F5)")) g.Status = DataTools.Reload();
            GUILayout.EndHorizontal();
        }

        void OnGUI()
        {
            var g = GameRunner.Instance; rects.Clear();
            if (g == null) return;
            if (small == null) { small = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true }; }
            if (g.Session == null)
            {
                // 베이스캠프: 개발 메뉴만
                if (!Open) { var r1 = Corner(); rects.Add(r1); if (GUI.Button(r1, "개발 (F1)")) Open = true; return; }
                var pr = new Rect(8, 566, 330, 146); rects.Add(pr); GUI.Box(pr, GUIContent.none);
                GUILayout.BeginArea(new Rect(pr.x + 6, pr.y + 4, pr.width - 12, pr.height - 8));
                GUILayout.Label($"<b>베이스캠프</b>  FPS {fps:0}  {g.Status}", small);
                if (GUILayout.Button("웹 세이브 가져오기 (import/v3.json)")) g.Status = g.ImportWebSave();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("골드 +5000")) { g.Profile.Gold += 5000; g.Profile.Crystals += 20; g.Persist(); g.Ui?.Town?.Render(); }
                if (GUILayout.Button("튜토리얼 끄기")) { UI.TutorialsPresenter.Disabled = !UI.TutorialsPresenter.Disabled; g.Status = UI.TutorialsPresenter.Disabled ? "튜토리얼 끔" : "튜토리얼 켬"; }
                if (GUILayout.Button("닫기")) Open = false;
                GUILayout.EndHorizontal();
                ToolRow(g);
                GUILayout.EndArea();
                return;
            }
            var s = g.Session; var w = s.World; var p = w.Player; var run = g.Run;
            if (!Open) { var r0 = Corner(); rects.Add(r0); if (GUI.Button(r0, "HUD (F1)")) Open = true; return; }
            var sb = new StringBuilder();
            sb.AppendLine($"<b>{s.MapName}</b>  FPS {fps:0}");
            sb.AppendLine($"HP {p.Hp:0}/{p.MaxHp:0}  마나 {p.Mana:0}  Lv {run.Level} ({run.Xp:0}/{StatCalc.XpToNext(run.Level):0})  처치 {run.Kills}");
            sb.AppendLine($"몬스터 {w.Monsters.Count(m => !m.Dead)}  투사체 {w.Projectiles.Count + w.PlayerProjectiles.Count}  전리품 {s.Loot.Items.Count}  이펙트 {g.Fx.Live}");
            sb.AppendLine($"스킬 {string.Join(",", run.Slots.Select(x => x ?? "-"))}  무기 {run.Equipment.Get("weapon")?.BaseId ?? "-"}");
            if (g.Rig != null)
            {
                var r = g.Rig;
                sb.AppendLine($"리그 {r.Mode} dir={r.Dir8}→{r.Draw}{(r.Flip ? "(반전)" : "")} 조준 {r.Aim:0}° {(r.Front ? "앞" : "뒤")} {(r.Mirrored ? "거울" : "")} carry {r.Carry:0.00}");
                sb.AppendLine($"  {r.FacingKey} 회전 {r.Counters["turns"]} 층 {r.Counters["layerSwaps"]} 거울 {r.Counters["flips"]} 사격 {r.Counters["shots"]}");
            }
            {
                var rh = s.Rc.Hud(); var c = s.Rc.C;
                sb.AppendLine($"우클릭 {rh.Glyph}{rh.Name}{(rh.Active ? "(누름)" : "")} {rh.Text}  패링 {c.Parries} 막기 {c.Blocks} 밀기 {c.Kicks} 당기기 {c.Pulls} 차지 {c.Charges.Count}  기름 {run.Oil:0}");
                sb.AppendLine($"함정 {(s.Traps != null ? $"{s.Traps.Defs.Count}(드러남 {s.Traps.RevealedCount})" : "-")}  오브젝트 {(s.Breakables != null ? $"{s.Breakables.Objects.Count(m => !m.Dead)}/{s.Breakables.Objects.Count}" : "-")}  발굴 {s.Dig.Sites.Count(x => x.Done)}/{s.Dig.Sites.Count} (드러남 {s.Dig.Sites.Count(x => x.Revealed)})  라벨 배치 {g.Entities.LayoutCount}");
            }
            sb.AppendLine($"소리 {g.Audio.Played} (건너뜀 {g.Audio.Skipped})  줌 펀치 {g.CameraRig.ZoomPunches}");
            if (!string.IsNullOrEmpty(g.Status)) sb.AppendLine($"<color=#ffe080>{g.Status}</color>");
            if (s.ChannelProgress.HasValue) sb.AppendLine($"탈출 정신 집중 {s.ChannelProgress.Value * 100:0}%");
            var text = sb.ToString();
            var h = small.CalcHeight(new GUIContent(text), panel.width - 12) + 216;
            panel.height = h; rects.Add(panel);
            GUI.Box(panel, GUIContent.none);
            GUILayout.BeginArea(new Rect(panel.x + 6, panel.y + 4, panel.width - 12, panel.height - 8));
            GUILayout.Label(text, small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("레벨업")) s.GainXp(StatCalc.XpToNext(run.Level) - run.Xp + 0.01);
            if (GUILayout.Button("다음 맵")) s.GotoNextMap();
            if (GUILayout.Button("한 층 ↓")) s.GoDeeper();
            if (GUILayout.Button("새 판")) g.NewRun();
            if (GUILayout.Button("캠프")) g.GoTown();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            var bases = CombatBot.BASES.Where(kv => kv.Value != null).ToList();
            if (GUILayout.Button("무기 ▶") && bases.Count > 0) { weaponIdx = (weaponIdx + 1) % bases.Count; Departure.EquipWeapon(run, bases[weaponIdx].Value); s.OnEquipmentChanged(); g.Status = "무기: " + bases[weaponIdx].Key; }
            if (GUILayout.Button(g.TimeScale < 1 ? "속도 ×1" : "속도 ×¼")) g.TimeScale = g.TimeScale < 1 ? 1 : 0.25;
            if (GUILayout.Button(g.ViewZoom == 0 ? "화면: 보통" : "화면: 크게")) g.ViewZoom = 1 - g.ViewZoom;
            if (g.Rig != null && GUILayout.Button(g.Rig.DebugBodyOnly ? "손 보이기" : "몸만")) g.Rig.DebugBodyOnly = !g.Rig.DebugBodyOnly;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (s.Traps != null && GUILayout.Button("함정 작동")) s.Traps.TriggerAll();
            if (GUILayout.Button("기름 +50")) s.Rc.AddOil(50);
            if (GUILayout.Button("회복")) { p.Hp = p.MaxHp; p.Mana = p.Stats?.MaxMana ?? p.Mana; }
            if (GUILayout.Button("저장")) { g.Persist(); g.Status = "저장함: " + (g.Store is FileSaveStore fs ? fs.Dir : "메모리"); }
            if (GUILayout.Button(g.Profile.Settings.ControlMode == "classic" ? "조작: 클래식" : "조작: 액션")) { g.Profile.Settings.ControlMode = g.Profile.Settings.ControlMode == "classic" ? "action" : "classic"; g.RebuildInput(); g.Persist(); }
            GUILayout.EndHorizontal();
            ToolRow(g);
            GUILayout.EndArea();

            // 레벨업 선택
            var uiReady = g.Ui != null && g.Ui.Ready;   // U3 UI가 있으면 레벨업·결과는 그쪽이 그린다
            if (g.PendingChoices != null && !uiReady)
            {
                choiceRect = new Rect(Screen.width / 2f - 220, Screen.height / 2f - 120, 440, 60 + g.PendingChoices.Count * 34 + 34);
                rects.Add(choiceRect);
                GUI.Box(choiceRect, $"레벨 {g.PendingLevel} — 하나 고르기");
                GUILayout.BeginArea(new Rect(choiceRect.x + 10, choiceRect.y + 26, choiceRect.width - 20, choiceRect.height - 30));
                foreach (var c in g.PendingChoices.ToList())
                {
                    GUILayout.BeginHorizontal();
                    if (c.Replace)
                    {
                        GUILayout.Label(Name(c), GUILayout.Width(250));
                        for (int i = 0; i < run.Slots.Count; i++) if (GUILayout.Button($"칸{i + 1}")) g.PickChoice(c, i);
                    }
                    else if (GUILayout.Button(Name(c))) g.PickChoice(c, null);
                    GUILayout.EndHorizontal();
                }
                if (GUILayout.Button($"다시 뽑기 ({run.RefreshesLeft})")) g.Reroll();
                GUILayout.EndArea();
            }
            // 판 결과
            if (g.LastResult != null && !uiReady)
            {
                var r = g.LastResult;
                resultRect = new Rect(Screen.width / 2f - 180, Screen.height / 2f - 90, 360, 180); rects.Add(resultRect);
                GUI.Box(resultRect, r.Outcome == "extract" ? "탈출 성공" : "사망");
                GUILayout.BeginArea(new Rect(resultRect.x + 10, resultRect.y + 26, resultRect.width - 20, resultRect.height - 30));
                GUILayout.Label($"처치 {r.Kills} · 레벨 {r.Level} · 지하 {r.Depth}층\n가져온 것 {r.Brought.Count} · 잃은 것 {r.Lost.Count}\n골드 +{r.GoldKept}", small);
                if (GUILayout.Button("다시 출발")) g.NewRun();
                GUILayout.EndArea();
            }
        }
    }
}
