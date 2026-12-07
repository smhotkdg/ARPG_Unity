// 에디터 메뉴: 데이터·그림 동기화, 프로젝트 설정(URP 2D·Boot 씬) — 씬·설정 에셋은 코드로 만든다.
using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;

namespace Game.EditorTools
{
    public static class ProjectTools
    {
        const string SettingsDir = "Assets/_Project/Settings";
        const string UrpAssetPath = SettingsDir + "/URP-2D.asset";
        const string Renderer2DPath = SettingsDir + "/URP-2D-Renderer.asset";
        const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";

        [MenuItem("Tools/Sync Data & Art")]
        public static void SyncDataAndArt()
        {
            var root = Path.GetFullPath(".");
            var psi = new ProcessStartInfo("node", "tools/sync.mjs")
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8,
            };
            try
            {
                using var p = Process.Start(psi);
                var stdout = p.StandardOutput.ReadToEnd();
                var stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0) Debug.LogError($"[Sync] 실패 ({p.ExitCode})\n{stderr}\n{stdout}");
                else Debug.Log($"[Sync]\n{stdout}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[Sync] node를 실행할 수 없습니다: {e.Message}");
                return;
            }
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/Reimport Art (pixel settings)")]
        public static void ReimportArt()
        {
            AssetDatabase.ImportAsset(PixelArtImporter.ArtRoot.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }

        /// <summary>배치 모드 진입점: -executeMethod Game.EditorTools.ProjectTools.SetupProject</summary>
        [MenuItem("Tools/Setup/Project (URP 2D + Boot scene)")]
        public static void SetupProject()
        {
            SetupUrp2D();
            CreateBootScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] URP 2D 렌더러 · Boot 씬 준비 완료");
        }

        public static void SetupUrp2D()
        {
            Directory.CreateDirectory(SettingsDir);
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null)
            {
                var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(Renderer2DPath) ?? CreateRenderer2D();
                urp = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(urp, UrpAssetPath);
            }
            if (GraphicsSettings.defaultRenderPipeline != urp) GraphicsSettings.defaultRenderPipeline = urp;
            var cur = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(cur, false);
            // 2D 프로젝트 기본값: 씬 뷰 2D 모드, 스프라이트 기본 임포트
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
        }

        static ScriptableRendererData CreateRenderer2D()
        {
            // URP 메뉴와 같은 경로(내부 API)로 만들어 기본 머티리얼·셰이더 참조가 채워지게 한다
            var t = Type.GetType("UnityEditor.Rendering.Universal.Renderer2DMenus, Unity.RenderPipelines.Universal.Editor");
            var m = t?.GetMethod("CreateRendererAsset", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (m != null)
            {
                var enumType = Type.GetType("UnityEngine.Rendering.Universal.RendererType, Unity.RenderPipelines.Universal.Runtime");
                var type2D = Enum.Parse(enumType, "_2DRenderer");
                var r = m.Invoke(null, new object[] { Renderer2DPath, type2D, false, "Renderer" }) as ScriptableRendererData;
                if (r != null) return r;
            }
            var data = ScriptableObject.CreateInstance<Renderer2DData>();
            AssetDatabase.CreateAsset(data, Renderer2DPath);
            return data;
        }

        /// <summary>최소 Boot 씬: 직교 카메라 하나. 이미 있으면 그대로 둔다(에디터에서 고친 씬을 덮어쓰지 않음)</summary>
        public static void CreateBootScene()
        {
            if (!File.Exists(BootScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(BootScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cam = new GameObject("Main Camera") { tag = "MainCamera" };
                var c = cam.AddComponent<Camera>();
                c.orthographic = true;
                c.orthographicSize = 5.625f;   // 720 / 2 / 64 (논리 1280×720, 타일 폭 64px = 1 유닛) — U2에서 Pixel Perfect Camera로 바꾼다
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = new Color(0.08f, 0.06f, 0.05f);
                cam.transform.position = new Vector3(0, 0, -10);
                cam.AddComponent<UniversalAdditionalCameraData>();
                EditorSceneManager.SaveScene(scene, BootScenePath);
            }
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes) if (s.path == BootScenePath) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes) { new EditorBuildSettingsScene(BootScenePath, true) };
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
