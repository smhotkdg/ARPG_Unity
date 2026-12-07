// UI Toolkit 자산 목록 (에디터 도구 UiAssetsBuilder가 Assets/_Project/UI/** 를 모아 Resources/UiAssets.asset 으로 만든다).
// 실행 중엔 Resources.Load 하나로 UXML·USS·글꼴·테마를 찾는다 — 씬에 참조를 걸지 않아도 된다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class UiAssets : ScriptableObject
    {
        public ThemeStyleSheet Theme;
        public Font Body, Pixel, PixelBold;
        public List<string> TreeNames = new List<string>();
        public List<VisualTreeAsset> Trees = new List<VisualTreeAsset>();
        public List<string> SheetNames = new List<string>();
        public List<StyleSheet> Sheets = new List<StyleSheet>();

        public VisualTreeAsset Tree(string name) { var i = TreeNames.IndexOf(name); return i >= 0 ? Trees[i] : null; }
        public StyleSheet Sheet(string name) { var i = SheetNames.IndexOf(name); return i >= 0 ? Sheets[i] : null; }

        static UiAssets cached;
        public static UiAssets Load() { if (cached == null) cached = Resources.Load<UiAssets>("UiAssets"); return cached; }
    }
}
