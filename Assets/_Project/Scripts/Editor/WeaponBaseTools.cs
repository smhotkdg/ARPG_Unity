// u0.17.0 Tools/Data/Build Weapon Bases: Data/weaponForms.json → items.json bases의 무기 줄 100개.
//   locked: true 바탕은 손대지 않는다(에디터에서 고친 수치 지키기). 기존 19개 id는 수치·크기를 그대로 두고 새 칸만 더한다.
using System.IO;
using Game.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class WeaponBaseTools
    {
        const string ITEMS = "Assets/_Project/Data/items.json";

        [MenuItem("Tools/Data/Build Weapon Bases")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            Db.ClearCache(); WeaponForms.DATA = Db.Raw("weaponForms");
            if (WeaponForms.DATA == null) return "[Weapons] Data/weaponForms.json 이 없습니다";
            var root = JObject.Parse(File.ReadAllText(ITEMS));
            var rep = new WeaponForms.BuildReport();
            root["bases"] = WeaponForms.Build((JArray)root["bases"], (JObject)root["weaponTypes"], rep);
            File.WriteAllText(ITEMS, root.ToString(Formatting.Indented) + "\n");
            AssetDatabase.ImportAsset(ITEMS);
            var msg = Game.Runtime.DataTools.Reload();
            var weapons = 0; foreach (var b in GameData.BASES) if (b.Slot == "weapon") weapons++;
            return $"[Weapons] 무기 바탕 {weapons}개 (새로 {rep.Made} · 기존 유지 {rep.Kept} · 잠금 {rep.Locked}){(rep.Notes.Count > 0 ? "\n  " + string.Join("\n  ", rep.Notes) : "")}\n{msg}";
        }
    }
}
