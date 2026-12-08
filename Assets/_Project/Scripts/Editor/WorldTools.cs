// u0.12.0 월드 도구: 튜닝 에셋 선택 · World_Gallery 씬 (없을 때만 만든다)
using System.IO;
using Game.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    public static class WorldTools
    {
        public const string GalleryScene = "Assets/_Project/Scenes/World_Gallery.unity";

        [MenuItem("Tools/Feel/Select Feel Settings")]
        public static void SelectFeel() => Pick(WorldConfig.I.Feel);
        [MenuItem("Tools/Feel/Select Audio Mix")]
        public static void SelectAudio() => Pick(WorldConfig.I.Audio);
        [MenuItem("Tools/Feel/Select Hand Rig Feel")]
        public static void SelectRig() => Pick(WorldConfig.I.Rig);
        [MenuItem("Tools/World/Select Prefab Registry")]
        public static void SelectRegistry() => Pick(WorldConfig.I.Prefabs);

        static void Pick(Object o)
        {
            if (o == null) { Debug.LogWarning("[World] Resources/WorldConfig.asset에 연결되지 않음"); return; }
            Selection.activeObject = o; EditorGUIUtility.PingObject(o);
        }

        [MenuItem("Tools/World/Gallery Scene")]
        public static void OpenGallery()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(GalleryScene)) { EditorSceneManager.OpenScene(GalleryScene); return; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/World/Prefabs/Main Camera.prefab"));
            var rig = cam.GetComponent<CameraRig>(); if (rig) rig.enabled = false;
            cam.transform.position = new Vector3(0, -1.5f, -10);
            new GameObject("WorldGallery").AddComponent<WorldGallery>();
            EditorSceneManager.SaveScene(scene, GalleryScene);
            Debug.Log("[World] " + GalleryScene + " 생성");
        }
    }
}
