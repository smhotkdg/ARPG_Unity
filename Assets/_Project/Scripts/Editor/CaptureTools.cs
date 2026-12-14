// u0.14.0 스크린샷 도구 (플레이 중): 같은 장면을 Cartoon / Pixel 두 스타일로 찍어 docs/screenshots/<버전>/ 에 둔다.
//   Tools/Capture/Dungeon Compare  — 베이스캠프면 출발하고, 몬스터를 조금 불러 세운 뒤 두 스타일로 찍는다
//   Tools/Capture/Gallery Compare  — World_Gallery 씬(플레이 중)에서 두 스타일
//   Tools/Capture/Game View        — 지금 화면 한 장
//   Tools/Capture/Ink Effects      — u0.15.0 잉크 이펙트: 연쇄 단계 4개(콘솔 cascade) · 타격 얼룩 (Cartoon)
using System;
using System.Collections.Generic;
using System.IO;
using Game.Runtime;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class CaptureTools
    {
        /// <summary>스크린샷 폴더 버전 (버전을 올릴 때 바꾼다)</summary>
        public const string VERSION = "u0.19.0";
        public static string Dir => Path.Combine("docs", "screenshots", VERSION);

        class Step { public double Wait; public Action Do; }
        static readonly Queue<Step> steps = new Queue<Step>();
        static double until;

        static void Start(IEnumerable<Step> s)
        {
            steps.Clear(); foreach (var x in s) steps.Enqueue(x);
            until = EditorApplication.timeSinceStartup;
            Application.runInBackground = true;   // 에디터 포커스가 없을 때도 프레임이 돌게
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying) { steps.Clear(); EditorApplication.update -= Tick; return; }
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.timeSinceStartup < until) return;
            if (steps.Count == 0) { EditorApplication.update -= Tick; Debug.Log("[Capture] 끝 → " + Dir); return; }
            var st = steps.Dequeue();
            try { st.Do?.Invoke(); } catch (Exception e) { Debug.LogWarning("[Capture] " + e.Message); }
            until = EditorApplication.timeSinceStartup + st.Wait;
        }
        static Step Shot(string name) => new Step { Wait = 0.3, Do = () => { Directory.CreateDirectory(Dir); RenderCamera(Path.Combine(Dir, name + ".png")); } };
        /// <summary>월드 카메라를 1920×1080으로 그려 저장한다 (화면 UI는 빠진다 — 월드 그림 비교용)</summary>
        public static void RenderCamera(string path, int w = 1920, int h = 1080)
        {
            var cam = Camera.main; if (cam == null) { Debug.LogWarning("[Capture] 카메라 없음"); return; }
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("[Capture] " + path);
        }
        static Step Style(ArtStyleKind k) => new Step
        {
            Wait = 1.2,
            Do = () => { var g = GameRunner.Instance; if (g != null && g.Session != null) g.SetArtStyle(k); else ArtLib.SetStyle(k); }
        };
        /// <summary>실행 중인 콘솔(무적 같은 상태가 남는 것)에 친다. 없으면 임시 콘솔</summary>
        static Step Console(string line) => new Step { Wait = 0.1, Do = () => { var g = GameRunner.Instance; if (g != null) Debug.Log("[Capture] " + (DebugHud.Panel?.Console ?? new DevConsole(() => g)).Execute(line)); } };

        [MenuItem("Tools/Capture/Game View")]
        public static void GameView() { if (!EditorApplication.isPlaying) { Debug.LogWarning("[Capture] 플레이 중에만"); return; } Start(new[] { Shot("shot_" + DateTime.Now.ToString("HHmmss")) }); }

        [MenuItem("Tools/Capture/Dungeon Compare")]
        public static void Dungeon()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Capture] 플레이 중에만"); return; }
            var before = ArtLib.Style;
            Start(new[]
            {
                new Step { Wait = 3, Do = () => { var g = GameRunner.Instance; if (g != null && g.Session == null) g.Depart(); } },
                NoTutorials(), Console("spawn mummy_laborer 3"), Console("spawn sand_jackal 2"), new Step { Wait = 1.5 },
                Style(ArtStyleKind.Cartoon), Shot("dungeon_cartoon"),
                Style(ArtStyleKind.Pixel), Shot("dungeon_pixel"),
                Style(before),
            });
        }

        /// <summary>튜토리얼 창이 게임을 멈추지 않게 (캡처 동안만)</summary>
        static Step NoTutorials() => new Step { Wait = 0.2, Do = () => { Game.Runtime.UI.TutorialsPresenter.Disabled = true; Game.Runtime.UI.TutorialsPresenter.ClearQueue(); var g = GameRunner.Instance; if (g?.Session != null) g.Session.Paused = false; } };
        static Step Console(string line, double wait) { var st = Console(line); st.Wait = wait; return st; }

        [MenuItem("Tools/Capture/Ink Effects")]
        public static void Ink()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Capture] 플레이 중에만"); return; }
            Start(new[]
            {
                new Step { Wait = 3, Do = () => { var g = GameRunner.Instance; if (g != null && g.Session == null) g.Depart(); } },
                Style(ArtStyleKind.Cartoon), Console("god on"), NoTutorials(),
                Console("spawn mummy_laborer 4"), Console("spawn sand_jackal 4"), new Step { Wait = 2.0 }, NoTutorials(),
                Console("killall", 0.3), Shot("ink_kill_splats"), new Step { Wait = 0.5 },
                Console("cascade 2 lightning lightning", 0.1), Shot("ink_tier1_lightning"), new Step { Wait = 1.0 },
                Console("cascade 5 cold chain", 0.22), Shot("ink_tier2_chain"), new Step { Wait = 1.0 },
                Console("cascade 8 fire spread", 0.33), Shot("ink_tier3_spread"), new Step { Wait = 1.2 },
                Console("cascade 12 lightning lightning", 0.47), Shot("ink_tier4_overload"), new Step { Wait = 1.5 },
            });
        }

        /// <summary>HUD 연쇄 카운터·조합 배너 데모 (화면 UI는 MCP/게임 뷰 스크린샷으로)</summary>
        [MenuItem("Tools/Capture/Ink Hud Demo")]
        public static void InkHud()
        {
            if (!EditorApplication.isPlaying) return;
            Start(new[] { NoTutorials(), Console("cascade 10 lightning lightning", 0.05), Console("combo 천둥_사슬 first", 0.05) });
        }

        /// <summary>u0.16.0 조합 6종: 몬스터를 모으고 콘솔 combodemo로 실제 연쇄를 터뜨려 월드를 찍는다 (배너 UI는 Combo Hud + 게임 뷰 스크린샷)</summary>
        public static readonly string[] COMBO_SHOTS = { "thunder_chain", "steam_blast", "endless_fireworks", "plague_storm", "blood_circus", "ouroboros" };
        [MenuItem("Tools/Capture/Combos")]
        public static void Combos()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Capture] 플레이 중에만"); return; }
            var s = new List<Step>
            {
                new Step { Wait = 3, Do = () => { var g = GameRunner.Instance; if (g != null && g.Session == null) g.Depart(); } },
                Style(ArtStyleKind.Cartoon), Console("god on"), NoTutorials(),
            };
            foreach (var id in COMBO_SHOTS)
            {
                s.Add(Console("killall", 0.6)); s.Add(NoTutorials());
                s.Add(Console("spawn sand_jackal 8")); s.Add(Console("spawn mummy_laborer 8", 1.6)); s.Add(NoTutorials());
                s.Add(Console("combodemo " + id, 0.28)); s.Add(Shot("combo_" + id)); s.Add(new Step { Wait = 1.2 });
            }
            Start(s);
        }
        /// <summary>조합 하나씩 (부를 때마다 다음): 몬스터 모으기 → 느린 시간 → combodemo → 월드 사진. 게임 뷰(UI 포함) 사진은 바깥(MCP)에서</summary>
        static int comboStep;
        [MenuItem("Tools/Capture/Combo Step")]
        public static void ComboStep()
        {
            if (!EditorApplication.isPlaying) return;
            var id = COMBO_SHOTS[comboStep++ % COMBO_SHOTS.Length];
            Start(new[]
            {
                new Step { Wait = 2, Do = () => { var g = GameRunner.Instance; if (g != null && g.Session == null) g.Depart(); } },
                Style(ArtStyleKind.Cartoon), Console("god on"), NoTutorials(), Console("time 1"),
                new Step { Wait = 0.1, Do = () => Game.Runtime.DebugHud.Panel?.SetOpen(false) },
                Console("despawn", 0.3), Console("spawn sand_jackal 8"), Console("spawn mummy_laborer 8", 1.8), Console("monsterhp 100"), NoTutorials(),
                Console("time 0.25"), Console("combodemo " + id, 0.35), Shot("combo_" + id + "_world"),
            });
        }
        /// <summary>도감 › 조합 탭 (게임 뷰 스크린샷은 바깥에서)</summary>
        [MenuItem("Tools/Capture/Codex Combos")]
        public static void CodexCombos() { if (EditorApplication.isPlaying) Start(new[] { NoTutorials(), Console("time 1"), Console("codex combos", 0.5) }); }
        /// <summary>조합 배너 + 연쇄 카운터가 뜬 순간 (게임 뷰 스크린샷은 바깥에서)</summary>
        [MenuItem("Tools/Capture/Combo Hud")]
        public static void ComboHud()
        {
            if (!EditorApplication.isPlaying) return;
            Start(new[] { NoTutorials(), Console("killall", 0.4), Console("spawn sand_jackal 8"), Console("spawn mummy_laborer 8", 1.5), NoTutorials(), Console("combodemo thunder_chain", 0.05) });
        }

        /// <summary>u0.17.0 무기 형태: 원정에서 무기를 바꿔 들며 월드를 찍고, 도감 › 무기 탭은 게임 뷰(화면 UI 포함)로</summary>
        [MenuItem("Tools/Capture/Weapons Play (u0.17.0)")]
        public static void WeaponsPlay()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Capture] 플레이 중에만"); return; }
            var l = new List<Step>
            {
                new Step { Wait = 3, Do = () => { var g = GameRunner.Instance; if (g != null && g.Session == null) g.Depart(); } },
                Style(ArtStyleKind.Cartoon), Console("god on"), NoTutorials(),
                new Step { Wait = 0.1, Do = () => Game.Runtime.DebugHud.Panel?.SetOpen(false) },
                Console("despawn", 0.3), Console("spawn mummy_laborer 4"), Console("spawn sand_jackal 3", 1.5), Console("monsterhp 50"), NoTutorials(),
            };
            foreach (var id in new[] { "kukri_t4", "great_cleaver_t3", "great_pick_t4", "trident_t4", "shotgun_t4", "arc_gun_t2" })
            { l.Add(Console("weapon " + id, 1.0)); l.Add(NoTutorials()); l.Add(Shot("play_" + id)); }
            l.Add(Console("codex weapons", 0.8)); l.Add(GameShot("codex_weapons"));
            Start(l);
        }
        /// <summary>u0.18.0 상호작용 19 · 새 스킬 19 · 유물 14: 원정에서 콘솔(interact·lab·relic·relicfx)로 일으켜 월드를 찍는다</summary>
        [MenuItem("Tools/Capture/Interactions (u0.18.0)")]
        public static void Interactions()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Capture] 플레이 중에만"); return; }
            var l = new List<Step>
            {
                new Step { Wait = 3, Do = () => { var g = GameRunner.Instance; if (g != null && g.Session == null) g.Depart(); } },
                Style(ArtStyleKind.Cartoon), Console("god on"), NoTutorials(), Console("time 1"),
                new Step { Wait = 0.1, Do = () => Game.Runtime.DebugHud.Panel?.SetOpen(false) },
            };
            void Mobs() { l.Add(Console("objclear")); l.Add(Console("despawn", 0.2)); l.Add(Console("spawn sand_jackal 5")); l.Add(Console("spawn mummy_laborer 4", 1.2)); l.Add(Console("monsterhp 100")); l.Add(NoTutorials()); }
            foreach (var r in Game.Core.InteractData.RULES)
            { Mobs(); l.Add(Console("interact " + r.Id, 0.45)); l.Add(Shot("interact_" + r.Id)); }
            foreach (var id in new[] { "tornado", "twin_tornado", "cyclone_spin", "gust_shot", "thunderbolt", "thundercloud", "orbit_orbs", "fire_pillar", "oil_flask", "meteor_shower", "frost_comet", "hailstorm", "locust_swarm", "toad_rain", "blood_river", "sun_beam", "prism_totem", "void_orb", "dynamite_line" })
            { Mobs(); l.Add(Console("lab " + id, 0.7)); l.Add(Shot("skill_" + id)); }
            foreach (var id in new[] { "shu_whirl_harpoon", "set_storm_pick", "locust_khopesh", "ra_prism_gun", "hail_shotgun", "blood_river_trident", "eye_of_storm_helm", "lightning_rod_coat", "plague_scroll", "thundercloud_boots", "oil_belt", "prism_gloves", "void_lantern", "storm_ring" })
            { Mobs(); l.Add(Console("relic " + id, 0.6)); l.Add(Console("relicfx", 0.5)); l.Add(Shot("relic_" + id)); }
            l.Add(Console("objclear")); l.Add(Console("codex combos", 0.8)); l.Add(GameShot("codex_combos"));
            Start(l);
        }
        /// <summary>u0.18.1 이펙트 시트: 체인 번개·사슬 근접 · 낙뢰 · 조합 배너·연쇄 카운터(게임 뷰) · 유물 무기 6 손에 든 모습(대기·공격)</summary>
        // ---------------- u0.19 화면 정리: 같은 6장면(+ 연쇄 폭주) 전후 비교 ----------------
        // 고정 시드(GameSession.NextSeed)로 같은 맵을 만들고, 화면 전체(UI 포함)를 Game 뷰 크기로 찍는다.
        // 장면: 1층 빈 방 · 1층 전투 · 3층 전투 · 연쇄 ×10 · 베이스캠프 · 가방 (+ 폭주 = 연쇄 ×12 불)
        public const double VisualSeed = 190190;
        [MenuItem("Tools/Capture/Visual Scenes - Before")] public static void VisualBefore() => VisualScenes("before");
        [MenuItem("Tools/Capture/Visual Scenes - After")] public static void VisualAfter() => VisualScenes("after");
        public static void VisualScenes(string prefix)
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Capture] 플레이 중에만"); return; }
            var l = new List<Step>();
            Step Snap(string name, double wait = 0.4) => new Step { Wait = wait, Do = () => { Directory.CreateDirectory(Dir); ScreenCapture.CaptureScreenshot(Path.Combine(Dir, prefix + "_" + name + ".png")); } };
            Step Town() => new Step { Wait = 1.5, Do = () => { var g = GameRunner.Instance; if (g == null) return; g.Ui?.Inventory?.Toggle(false); g.GoTown(); } };
            Step Go(int depth) => new Step { Wait = 2.5, Do = () =>
            {
                var g = GameRunner.Instance; if (g == null) return;
                Game.Sim.GameSession.NextSeed = VisualSeed; g.Depart();
                if (depth > 1) { Game.Sim.GameSession.NextSeed = VisualSeed + depth; (DebugHud.Panel?.Console ?? new DevConsole(() => g)).Execute("depth " + depth); }
            } };
            Step Quiet() => new Step { Wait = 0.3, Do = () => { var g = GameRunner.Instance; if (g?.Ui?.Codex != null && g.Ui.Codex.IsOpen) g.Ui.Codex.Toggle(false); g?.Ui?.Inventory?.Toggle(false); } };
            l.Add(Style(ArtStyleKind.Cartoon)); l.Add(Town()); l.Add(NoTutorials());
            // 1층 빈 방
            l.Add(Go(1)); l.Add(NoTutorials()); l.Add(Console("god on")); l.Add(Console("time 1")); l.Add(Quiet()); l.Add(Console("despawn", 0.6)); l.Add(Snap("f1_empty"));
            // 1층 전투
            l.Add(Console("spawn sand_jackal 5")); l.Add(Console("spawn mummy_laborer 3")); l.Add(Console("monsterhp 20", 1.6)); l.Add(NoTutorials()); l.Add(Quiet()); l.Add(Snap("f1_fight"));
            // 연쇄 ×10
            l.Add(Console("cascade 10 lightning lightning", 0.12)); l.Add(Snap("cascade10", 0.1));
            // 연쇄 폭주
            l.Add(new Step { Wait = 1.5 }); l.Add(Console("spawn sand_jackal 5", 1.0)); l.Add(Console("cascade 12 fire fire", 0.15)); l.Add(Snap("cascade_frenzy", 0.1));
            // 3층 전투
            l.Add(Town()); l.Add(Go(3)); l.Add(NoTutorials()); l.Add(Console("god on")); l.Add(Quiet()); l.Add(Console("despawn", 0.3));
            l.Add(Console("spawn sand_jackal 4")); l.Add(Console("spawn mummy_laborer 4")); l.Add(Console("monsterhp 20", 1.6)); l.Add(NoTutorials()); l.Add(Quiet()); l.Add(Snap("f3_fight"));
            // 베이스캠프 · 가방
            l.Add(Town()); l.Add(NoTutorials()); l.Add(Quiet()); l.Add(Snap("town", 0.8));
            l.Add(new Step { Wait = 0.6, Do = () => GameRunner.Instance?.Ui?.Inventory?.Toggle(true) }); l.Add(Snap("bag", 0.3));
            l.Add(new Step { Wait = 0.3, Do = () => GameRunner.Instance?.Ui?.Inventory?.Toggle(false) });
            Start(l);
        }

        [MenuItem("Tools/Capture/Fx Sheets (u0.18.1)")]
        public static void FxSheets()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Capture] 플레이 중에만"); return; }
            var l = new List<Step>
            {
                new Step { Wait = 3, Do = () => { var g = GameRunner.Instance; if (g != null && g.Session == null) g.Depart(); } },
                Style(ArtStyleKind.Cartoon), Console("god on"), NoTutorials(), Console("time 1"),
                new Step { Wait = 0.1, Do = () => Game.Runtime.DebugHud.Panel?.SetOpen(false) },
            };
            void Mobs() { l.Add(Console("objclear")); l.Add(Console("despawn", 0.2)); l.Add(Console("spawn sand_jackal 5")); l.Add(Console("spawn mummy_laborer 4", 1.2)); l.Add(Console("monsterhp 100")); l.Add(NoTutorials()); }
            Mobs(); l.Add(Console("cascade 4 lightning lightning", 0.12)); l.Add(Shot("fx_chain_lightning"));
            Mobs(); l.Add(Console("cascade 4 curse chain", 0.15)); l.Add(Shot("fx_chain_tether"));
            // 낙뢰 연출은 0.32초라 기다리면 놓친다: 같은 프레임에 두 번 내리꽂고 바로 찍는다
            Mobs(); l.Add(new Step { Wait = 0.2, Do = () =>
            {
                var g = GameRunner.Instance; var p = g?.Session?.World?.Player; if (p == null) return;
                g.Fx.Ink.Strike(p.X + 1.5, p.Y - 0.5, 1.2, 0xffe14a); g.Fx.Ink.Strike(p.X - 1.2, p.Y + 1.0, 1.2, 0xffe14a);
                Directory.CreateDirectory(Dir); RenderCamera(Path.Combine(Dir, "fx_strike.png"));
            } });
            // 하늘에서 떨어지는 것 (유성·혜성·우박·두꺼비) + 폭발: 떨어지는 중 한 장, 닿은 뒤 한 장
            l.Add(Console("objclear")); l.Add(Console("despawn", 0.2));
            l.Add(new Step { Wait = 0.1, Do = () =>
            {
                var g = GameRunner.Instance; var p = g?.Session?.World?.Player; if (p == null) return;
                var ink = g.Fx.Ink; string[] k = { "meteor_shower", "frost_comet", "hailstorm", "toad_rain" };
                for (int i = 0; i < 4; i++) { ink.SkyDrop(p.X - 3 + i * 2, p.Y - 1.5, 1.2, 0.4, k[i]); ink.SkyDrop(p.X - 3 + i * 2, p.Y + 1.5, 1.2, 0.05, k[i]); }
                ink.Blast(p.X + 3.5, p.Y + 3, 1.6, "fire");
            } });
            l.Add(new Step { Wait = 0.2, Do = () => { Directory.CreateDirectory(Dir); RenderCamera(Path.Combine(Dir, "fx_skydrop.png")); } });
            // 도감이 열려 있으면 닫는다 (앞 캡처가 열어 둔 것)
            Mobs(); l.Add(new Step { Wait = 0.1, Do = () => { var c = GameRunner.Instance?.Ui?.Codex; if (c != null && c.IsOpen) c.Toggle(false); } });
            l.Add(Console("cascade 9 lightning lightning", 0.05)); l.Add(Console("combo 천둥_사슬 first", 0.3));
            l.Add(new Step { Wait = 0.25, Do = () => { Directory.CreateDirectory(Dir); ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "fx_banner_counter.png")); } });
            l.Add(new Step { Wait = 3.5 });
            foreach (var id in new[] { "shu_whirl_harpoon", "set_storm_pick", "locust_khopesh", "ra_prism_gun", "hail_shotgun", "blood_river_trident" })
            {
                l.Add(Console("objclear")); l.Add(Console("despawn", 0.2)); l.Add(Console("relic " + id, 0.8)); l.Add(Shot("hold_" + id + "_idle"));   // 몬스터 없이 (손이 가려지지 않게)
                l.Add(new Step { Wait = 0.05, Do = () => GameRunner.Instance?.Session?.World?.Fx.RigPlay("heavy", 300) }); l.Add(new Step { Wait = 0.12 }); l.Add(Shot("hold_" + id + "_attack"));
            }
            Start(l);
        }
        /// <summary>게임 뷰 그대로(화면 UI 포함)</summary>
        static Step GameShot(string name) => new Step { Wait = 1.0, Do = () => { Directory.CreateDirectory(Dir); ScreenCapture.CaptureScreenshot(Path.Combine(Dir, name + ".png")); Debug.Log("[Capture] " + name); } };

        [MenuItem("Tools/Capture/Gallery Compare")]
        public static void Gallery()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Capture] World_Gallery를 플레이한 뒤"); return; }
            var before = ArtLib.Style;
            Start(new[] { Style(ArtStyleKind.Cartoon), Shot("gallery_cartoon"), Style(ArtStyleKind.Pixel), Shot("gallery_pixel"), Style(before) });
        }
    }
}
