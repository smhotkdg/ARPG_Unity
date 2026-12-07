// Assets/_Project/UI/** 의 UXML·USS + 글꼴 + 런타임 테마를 모아 Assets/_Project/Resources/UiAssets.asset 을 만든다/갱신한다.
// 스크립트를 다시 불러올 때와 UI 파일이 바뀔 때 자동으로. 메뉴: Tools/Setup/UI assets (U3)
using System.IO;
using System.Linq;
using Game.Runtime.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.EditorTools
{
    [InitializeOnLoad]
    public static class UiAssetsBuilder
    {
        const string UI_DIR = "Assets/_Project/UI";
        const string OUT = "Assets/_Project/Resources/UiAssets.asset";
        const string FONTS = "Assets/_Project/Fonts";

        static UiAssetsBuilder() { EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) Build(); }; }

        [MenuItem("Tools/Setup/UI assets (U3)")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(UI_DIR)) return;
            var a = AssetDatabase.LoadAssetAtPath<UiAssets>(OUT);
            var created = a == null;
            if (created) a = ScriptableObject.CreateInstance<UiAssets>();
            a.Theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>($"{UI_DIR}/Common/RuntimeTheme.tss");
            a.Body = AssetDatabase.LoadAssetAtPath<Font>($"{FONTS}/NotoSansKR-VF.ttf");
            a.Pixel = AssetDatabase.LoadAssetAtPath<Font>($"{FONTS}/Galmuri11.ttf");
            a.PixelBold = AssetDatabase.LoadAssetAtPath<Font>($"{FONTS}/Galmuri11-Bold.ttf");
            var trees = AssetDatabase.FindAssets("t:VisualTreeAsset", new[] { UI_DIR }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToList();
            var sheets = AssetDatabase.FindAssets("t:StyleSheet", new[] { UI_DIR }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".uss")).OrderBy(p => p.Contains("/Common/") ? "0" + p : "1" + p).ToList();
            a.TreeNames = trees.Select(Path.GetFileNameWithoutExtension).ToList();
            a.Trees = trees.Select(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>).ToList();
            a.SheetNames = sheets.Select(Path.GetFileNameWithoutExtension).ToList();
            a.Sheets = sheets.Select(AssetDatabase.LoadAssetAtPath<StyleSheet>).ToList();
            if (created) { Directory.CreateDirectory(Path.GetDirectoryName(OUT)); AssetDatabase.CreateAsset(a, OUT); }
            else EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>UI 폴더의 UXML·USS가 바뀌면 목록을 다시 만든다</summary>
    class UiAssetsPostprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool Hit(string p) => p.StartsWith("Assets/_Project/UI/") || p.StartsWith("Assets/_Project/Fonts/");
            if (imported.Any(Hit) || deleted.Any(Hit) || moved.Any(Hit)) EditorApplication.delayCall += UiAssetsBuilder.Build;
        }
    }
}
