// u0.14.0 스크린샷 도구 (플레이 중): 같은 장면을 Cartoon / Pixel 두 스타일로 찍어 docs/screenshots/<버전>/ 에 둔다.
//   Tools/Capture/Dungeon Compare  — 베이스캠프면 출발하고, 몬스터를 조금 불러 세운 뒤 두 스타일로 찍는다
//   Tools/Capture/Gallery Compare  — World_Gallery 씬(플레이 중)에서 두 스타일
//   Tools/Capture/Game View        — 지금 화면 한 장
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
        public const string VERSION = "u0.14.0";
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
        static Step Console(string line) => new Step { Wait = 0.1, Do = () => { var g = GameRunner.Instance; if (g != null) Debug.Log("[Capture] " + new DevConsole(() => g).Execute(line)); } };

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
                Console("spawn mummy_laborer 3"), Console("spawn sand_jackal 2"), new Step { Wait = 1.5 },
                Style(ArtStyleKind.Cartoon), Shot("dungeon_cartoon"),
                Style(ArtStyleKind.Pixel), Shot("dungeon_pixel"),
                Style(before),
            });
        }

        [MenuItem("Tools/Capture/Gallery Compare")]
        public static void Gallery()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Capture] World_Gallery를 플레이한 뒤"); return; }
            var before = ArtLib.Style;
            Start(new[] { Style(ArtStyleKind.Cartoon), Shot("gallery_cartoon"), Style(ArtStyleKind.Pixel), Shot("gallery_pixel"), Style(before) });
        }
    }
}
