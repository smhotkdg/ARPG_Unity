// u0.12.0 그림 바꿔 끼우기 도구.
//   Tools/Art/Export Placeholders: 코드로 그리는 모든 그림 키를 같은 크기 PNG로 Art/Placeholders/ 에 내보낸다 (+ <키>.json 피벗·발 위치).
//   사용자는 이 PNG를 고쳐 Art/Overrides/<키>.png 로 넣기만 하면 된다 → ArtLib가 코드 그림 대신 쓴다 (다음 실행·다음에 만드는 것부터).
//   Tools/Art/Open Overrides Folder · Tools/Art/List Overrides (어떤 키가 덮어써졌나)
using System.IO;
using System.Linq;
using Game.Art;
using Game.Core;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class ArtTools
    {
        public const string PLACEHOLDERS = "Assets/_Project/Art/Placeholders";
        public const string OVERRIDES = "Assets/_Project/Art/Overrides";

        /// <summary>바이옴 4개·파괴 오브젝트·주먹까지 만든 뒤의 모든 코드 그림 키</summary>
        public static string[] AllKeys()
        {
            for (int d = 1; d <= 4; d++) { var b = GameData.GetDepth(d).Biome; Textures.EnsureBiome(d - 1, b["floor"].ToObject<string[]>(), (string)b["wall"], (string)b["wallTop"], (string)b["accent"]); }
            foreach (var bt in (JArray)Db.Raw("breakables")["types"] ?? new JArray()) Textures.EnsureBreakable((string)bt["id"], (string)bt["color"] ?? "#a08060");
            var R = (JObject)HandAnims.HAND["rig"];
            Textures.EnsureFist((int)(double)R["handSize"], (string)R["outline"], (string)R["skin"], (string)R["skinShade"]);
            return Textures.Keys.OrderBy(k => k).ToArray();
        }

        [MenuItem("Tools/Art/Export Placeholders")]
        public static void ExportPlaceholders() { var n = Export(); Debug.Log($"[Art] 자리 그림 {n}개 → {PLACEHOLDERS} (고친 PNG를 {OVERRIDES}/ 에 같은 이름으로 넣으세요)"); }

        public static int Export()
        {
            Directory.CreateDirectory(PLACEHOLDERS); Directory.CreateDirectory(OVERRIDES);
            int n = 0;
            foreach (var k in AllKeys())
            {
                var d = Textures.Get(k); if (d == null) continue;
                Png.Save(Path.Combine(PLACEHOLDERS, k + ".png"), Textures.Render(d));
                var j = new JObject
                {
                    ["key"] = k,
                    ["size"] = new JArray(d.W, d.H),
                    ["pivot"] = new JArray(d.PivotX, d.PivotY),
                    ["foot"] = new JArray(d.PivotX * d.W, d.PivotY * d.H),
                    ["_note"] = "pivot = 그림 안의 기준점 비율 (왼쪽 위 0,0 → 오른쪽 아래 1,1). foot = 같은 점의 픽셀 좌표. 크기를 바꿔도 비율은 유지된다",
                };
                File.WriteAllText(Path.Combine(PLACEHOLDERS, k + ".json"), j.ToString());
                n++;
            }
            var readme = Path.Combine(OVERRIDES, "README.txt");
            if (!File.Exists(readme))
                File.WriteAllText(readme, "여기에 <그림 키>.png 를 넣으면 코드 그림 대신 쓴다.\n원본 크기·피벗: ../Placeholders/<키>.png · <키>.json (Tools/Art/Export Placeholders)\n피벗을 바꾸려면 같은 이름 .json 에 {\"pivot\": [x, y]} (왼쪽 위 기준 비율).\n가져오기 설정(Point·압축 없음·PPU 64)은 PixelArtImporter가 자동으로 맞춘다.\n");
            AssetDatabase.Refresh();
            return n;
        }

        [MenuItem("Tools/Art/List Overrides")]
        public static void ListOverrides()
        {
            if (!Directory.Exists(OVERRIDES)) { Debug.Log("[Art] Overrides 폴더 없음"); return; }
            var keys = Directory.GetFiles(OVERRIDES, "*.png").Select(Path.GetFileNameWithoutExtension).ToList();
            var known = AllKeys().ToHashSet();
            Debug.Log($"[Art] 덮어쓴 그림 {keys.Count}개: " + string.Join(", ", keys.Select(k => known.Contains(k) ? k : k + "(모르는 키)")));
        }

        [MenuItem("Tools/Art/Open Overrides Folder")]
        public static void OpenOverrides() { Directory.CreateDirectory(OVERRIDES); EditorUtility.RevealInFinder(OVERRIDES); }
    }
}
