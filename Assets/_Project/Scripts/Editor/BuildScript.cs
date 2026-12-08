// u0.8.0 Windows 빌드: 메뉴 Tools/Build/Windows (IL2CPP x64) · 배치 모드 -executeMethod Game.EditorTools.BuildScript.BuildWindows
//   Unity.exe -batchmode -quit -projectPath . -executeMethod Game.EditorTools.BuildScript.BuildWindows [-mono] [-buildOut Build/Win64]
// Data/·Art/(+ Art/Overrides)·Generated/Textures 를 StreamingAssets 로 복사(빌드가 끝나면 지운다) → Build/Win64/ARPG.exe
// IL2CPP 백엔드가 설치되지 않았으면 Mono로 다시 시도하고 그 이유를 Build/build-report.txt 에 남긴다.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    public static class BuildScript
    {
        const string GameScene = "Assets/_Project/Scenes/Game.unity";   // u0.13.0 Boot.unity(옛 코드 생성 씬) → 지금 게임 씬
        const string Streaming = "Assets/StreamingAssets";

        [MenuItem("Tools/Build/Windows (IL2CPP x64)")]
        public static void MenuBuild() => Build(false, "Build/Win64");
        [MenuItem("Tools/Build/Windows (Mono x64)")]
        public static void MenuBuildMono() => Build(true, "Build/Win64-Mono");

        /// <summary>-executeMethod 진입점. 실패하면 종료 코드 1</summary>
        public static void BuildWindows()
        {
            var args = Environment.GetCommandLineArgs();
            var mono = args.Contains("-mono");
            var i = Array.IndexOf(args, "-buildOut");
            var outDir = i >= 0 && i + 1 < args.Length ? args[i + 1] : mono ? "Build/Win64-Mono" : "Build/Win64";
            var ok = Build(mono, outDir);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool Build(bool mono, string outDir)
        {
            var log = new System.Text.StringBuilder();
            void Log(string s) { Debug.Log("[Build] " + s); log.AppendLine(s); }
            if (!File.Exists(GameScene)) throw new System.Exception("게임 씬이 없다: " + GameScene);
            var target = NamedBuildTarget.Standalone;
            var prevBackend = PlayerSettings.GetScriptingBackend(target); var prevArch = PlayerSettings.GetArchitecture(target);
            bool copied = false;
            try
            {
                copied = CopyStreaming(Log);
                // 회사·제품 이름은 바꾸지 않는다 (persistentDataPath = 세이브 위치가 이 이름을 따른다 — 에디터와 빌드가 같은 세이브를 쓰게)
                // u0.13.0 화면 크기·창 모드 등 Player Settings는 사용자 값 그대로 쓴다 (예전에는 1280×720으로 덮어썼다). 빌드에만 필요한 값은 끝나면 되돌린다
                PlayerSettings.SetArchitecture(target, 1);   // x64
                var result = Run(mono ? ScriptingImplementation.Mono2x : ScriptingImplementation.IL2CPP, outDir, Log);
                if (!result && !mono)
                {
                    Log("IL2CPP 빌드 실패 → Mono로 다시 시도 (IL2CPP 모듈 또는 Visual Studio C++ 도구가 없을 수 있음)");
                    result = Run(ScriptingImplementation.Mono2x, outDir + "-Mono", Log);
                }
                return result;
            }
            catch (Exception e) { Log("예외: " + e); return false; }
            finally
            {
                PlayerSettings.SetScriptingBackend(target, prevBackend); PlayerSettings.SetArchitecture(target, prevArch);
                if (copied) { FileUtil.DeleteFileOrDirectory(Streaming); FileUtil.DeleteFileOrDirectory(Streaming + ".meta"); AssetDatabase.Refresh(); }
                Directory.CreateDirectory("Build");
                File.WriteAllText("Build/build-report.txt", log.ToString());
            }
        }

        static bool Run(ScriptingImplementation backend, string outDir, Action<string> Log)
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backend);
            Log($"백엔드 {backend} → {outDir}");
            var opt = new BuildPlayerOptions
            {
                scenes = new[] { GameScene },
                locationPathName = Path.Combine(outDir, "ARPG.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var rep = BuildPipeline.BuildPlayer(opt);
            var s = rep.summary;
            Log($"결과 {s.result} · {s.totalSize / 1048576.0:0.0} MB · {s.totalTime.TotalSeconds:0}초 · 오류 {s.totalErrors} · 경고 {s.totalWarnings}");
            foreach (var st in rep.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Log("  " + m.content);
            return s.result == BuildResult.Succeeded;
        }

        /// <summary>동기화본을 StreamingAssets 로 (실행 파일은 이 사본을 읽는다). 이미 StreamingAssets가 있으면 건드리지 않는다</summary>
        static bool CopyStreaming(Action<string> Log)
        {
            if (Directory.Exists(Streaming)) { Log("Assets/StreamingAssets 가 이미 있어 그대로 씀 (복사 생략)"); return false; }
            CopyDir("Assets/_Project/Data", Path.Combine(Streaming, "Data"));
            CopyDir("Assets/_Project/Art", Path.Combine(Streaming, "Art"));
            if (Directory.Exists("Assets/_Project/Generated/Textures")) CopyDir("Assets/_Project/Generated/Textures", Path.Combine(Streaming, "Generated", "Textures"));   // u0.12.0 ArtLib 2순위 (구운 코드 그림)
            AssetDatabase.Refresh();
            Log("Data·Art → StreamingAssets 복사");
            return true;
        }
        static void CopyDir(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
            {
                if (f.EndsWith(".meta")) continue;
                var rel = f.Substring(from.Length + 1);
                var dst = Path.Combine(to, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.Copy(f, dst, true);
            }
        }
    }
}
