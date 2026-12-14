// u0.18.1 이펙트 넘겨보기: Tools/Art/Fx Sheet Browser — 시트별 칸 전체를 애니메이션으로 재생 (번호 칸은 animFps로 순환, 낱칸은 그대로).
// 원소 색 미리보기(InkTint와 같은 곱하기: 흰 면 → 색, 검은 선 유지). 칸 이름 = layout.json fx 시트.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Runtime;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public class FxSheetBrowser : EditorWindow
    {
        class Group { public string Name; public List<Texture2D> Frames = new List<Texture2D>(); }
        List<(string sheet, List<Group> groups)> sheets;
        int pick; Vector2 scroll; double t0; int tint; float fps = 11;
        static readonly (string name, Color c)[] TINTS = { ("흑백", Color.white), ("불", new Color(1f, 0.55f, 0.2f)), ("번개", new Color(1f, 0.85f, 0.2f)), ("냉기", new Color(0.55f, 0.85f, 1f)), ("독", new Color(0.55f, 0.9f, 0.3f)), ("피", new Color(0.85f, 0.15f, 0.12f)), ("공허", new Color(0.65f, 0.35f, 1f)) };

        [MenuItem("Tools/Art/Fx Sheet Browser")]
        public static void Open() { var w = GetWindow<FxSheetBrowser>("이펙트 넘겨보기"); w.Load(); w.Show(); }

        void Load()
        {
            sheets = new List<(string, List<Group>)>(); t0 = EditorApplication.timeSinceStartup;
            try { fps = (float)InkRules.SheetFps; } catch { fps = 11; }
            var layout = JObject.Parse(File.ReadAllText(CartoonTools.LAYOUT)); var rx = new Regex(@"^(.*)_(\d+)$");
            foreach (var sh in (JArray)layout["sheets"])
            {
                var file = (string)sh["file"]; if (!file.StartsWith("fx/") || file == "fx/fx_parts") continue;
                var groups = new List<Group>();
                foreach (var n in ((JArray)sh["names"]).Select(x => (string)x))
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CartoonTools.OUT}/fx/{n}.png");
                    var m = rx.Match(n); var gname = m.Success ? m.Groups[1].Value : n;
                    var g = groups.FirstOrDefault(x => x.Name == gname);
                    if (g == null) { g = new Group { Name = gname }; groups.Add(g); }
                    g.Frames.Add(tex);
                }
                sheets.Add((file.Substring(3), groups));
            }
        }

        void OnGUI()
        {
            if (sheets == null) Load();
            using (new EditorGUILayout.HorizontalScope())
            {
                pick = GUILayout.Toolbar(pick, sheets.Select(s => s.sheet).ToArray());
                if (GUILayout.Button("다시 읽기", GUILayout.Width(80))) Load();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                tint = GUILayout.Toolbar(tint, TINTS.Select(x => x.name).ToArray());
                fps = EditorGUILayout.Slider("fps", fps, 2, 30, GUILayout.Width(260));
            }
            if (sheets.Count == 0) { EditorGUILayout.HelpBox("layout.json에 fx 시트가 없다", MessageType.Info); return; }
            pick = Mathf.Clamp(pick, 0, sheets.Count - 1);
            var (name, groups) = sheets[pick];
            var t = EditorApplication.timeSinceStartup - t0; const int cell = 150;
            int perRow = Mathf.Max(1, (int)(position.width - 20) / (cell + 8));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var missing = 0;
            for (int i = 0; i < groups.Count; i += perRow)
            {
                var r = GUILayoutUtility.GetRect(position.width - 20, cell + 22);
                for (int j = 0; j < perRow && i + j < groups.Count; j++)
                {
                    var g = groups[i + j]; var f = g.Frames[(int)(t * fps) % g.Frames.Count];
                    var box = new Rect(r.x + j * (cell + 8), r.y, cell, cell);
                    EditorGUI.DrawRect(box, new Color(0.83f, 0.8f, 0.72f));
                    if (f != null) { var prev = GUI.color; GUI.color = TINTS[tint].c; GUI.DrawTexture(box, f, ScaleMode.ScaleToFit); GUI.color = prev; }
                    else { missing++; GUI.Label(box, "없음 (코드 연출)", EditorStyles.centeredGreyMiniLabel); }
                    GUI.Label(new Rect(box.x, box.yMax + 2, cell, 18), g.Frames.Count > 1 ? $"{g.Name} ×{g.Frames.Count}" : g.Name, EditorStyles.miniLabel);
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.LabelField($"{name}: 그룹 {groups.Count} · 칸 {groups.Sum(g => g.Frames.Count)}" + (missing > 0 ? $" · 그림 없음 {missing}" : ""));
            Repaint();
        }
    }
}
