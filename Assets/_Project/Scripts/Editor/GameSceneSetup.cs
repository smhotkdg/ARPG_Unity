// Game.unity를 코드로 만든다 (없을 때만 — 에디터에서 고친 씬은 덮어쓰지 않는다).
// 에디터가 스크립트를 다시 불러올 때(InitializeOnLoad) 씬이 없으면 한 번 자동으로 만든다 → 사람이 메뉴를 누르지 않아도 된다.
// 함께: 빌드 씬 목록(Game 먼저), URP 2D 렌더러 정렬 축(Custom Axis 0,1,0), 코드 그림·효과음 굽기(Generated/).
using System.IO;
using System.Linq;
using Game.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.EditorTools
{
    [InitializeOnLoad]
    public static class GameSceneSetup
    {
        public const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        const string Renderer2DPath = "Assets/_Project/Settings/URP-2D-Renderer.asset";

        static GameSceneSetup()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(GameScenePath)) return;
                Debug.Log("[Setup] Game.unity 없음 → 자동 생성");
                CreateGameScene();
            };
        }

        [MenuItem("Tools/Setup/Game scene (U2)")]
        public static void CreateGameSceneMenu() => CreateGameScene();

        public static void CreateGameScene()
        {
            SetSortAxis();
            if (!File.Exists(GameScenePath))
            {
                if (EditorSceneManager.GetActiveScene().isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                Directory.CreateDirectory(Path.GetDirectoryName(GameScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // u0.12.0: 카메라·게임 오브젝트는 World/Prefabs의 프리팹으로 (씬에서 고친 값은 프리팹 덮어쓰기로 남는다)
                var camGo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/World/Prefabs/Main Camera.prefab"));
                var game = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/World/Prefabs/Game.prefab"));
                game.GetComponent<GameRunner>().CameraRig = camGo.GetComponent<CameraRig>();
                EditorSceneManager.SaveScene(scene, GameScenePath);
                Debug.Log("[Setup] " + GameScenePath + " 생성");
            }
            var list = EditorBuildSettings.scenes.Where(s => s.path != GameScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(GameScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        /// <summary>URP 2D 렌더러: 투명 정렬 = Custom Axis (0,1,0) — 같은 sortingOrder끼리는 피벗 y로</summary>
        static void SetSortAxis()
        {
            var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Renderer2DPath);
            if (data == null) return;
            var so = new SerializedObject(data);
            var mode = so.FindProperty("m_TransparencySortMode"); var axis = so.FindProperty("m_TransparencySortAxis");
            if (mode == null || axis == null) return;
            mode.intValue = (int)TransparencySortMode.CustomAxis; axis.vector3Value = new Vector3(0, 1, 0);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Tools/Bake Generated (textures + audio)")]
        public static void BakeGenerated()
        {
            var n = Game.Art.Bake.All(Path.GetFullPath("Assets/_Project/Generated"));
            AssetDatabase.Refresh();
            Debug.Log($"[Bake] 그림·소리 {n}개 → Assets/_Project/Generated");
        }
    }
}
