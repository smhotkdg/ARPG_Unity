// 필수 패키지 지킴이: Packages/manifest.json 에서 필수 패키지 줄이 빠져 있으면 되살리고 다시 해석한다.
//
// 왜: 에디터를 연 채로 pull 하면 Package Manager가 예전 해석 결과(캐시)로 manifest를 다시 써서
//     com.unity.ugui(TextMeshPro 포함) 줄이 지워질 수 있다. 그러면 Game.Runtime·Game.Editor가
//     TMP·UnityEngine.UI를 못 찾아 컴파일되지 않는다.
//
// 이 어셈블리(Game.PackageGuard)는 다른 어셈블리·패키지를 하나도 참조하지 않는다.
// 그래서 ugui가 없어 나머지 코드가 컴파일되지 않아도 이것만은 컴파일되어 실행된다.
// 손으로 돌리기: Tools/Packages/Check Required Packages
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace Game.PackageGuard
{
    [InitializeOnLoad]
    static class RequiredPackages
    {
        struct Req
        {
            public string Name;
            public string Version;   // null = 에디터 내장 버전(BuiltInPackages)을 그대로 쓴다
            public Req(string name, string version) { Name = name; Version = version; }
        }

        // 코드(asmdef 참조)가 실제로 쓰는 패키지만. 버전은 커밋된 manifest와 같게.
        static readonly Req[] Required =
        {
            new Req("com.unity.ugui", null),                        // uGUI + TextMeshPro (Unity 6에서 한 패키지)
            new Req("com.unity.inputsystem", "1.20.1"),
            new Req("com.unity.nuget.newtonsoft-json", "3.2.2"),
            new Req("com.unity.render-pipelines.universal", "17.6.0"),
            new Req("com.unity.2d.sprite", "1.0.0"),
            new Req("com.unity.2d.tilemap", "1.0.0"),
            new Req("com.unity.2d.tilemap.extras", "9.0.1"),
            new Req("com.unity.test-framework", "1.8.0"),
        };

        static RequiredPackages()
        {
            EditorApplication.delayCall += () => Check(false);
        }

        [MenuItem("Tools/Packages/Check Required Packages")]
        static void CheckMenu() => Check(true);

        static string ManifestPath => Path.Combine(Directory.GetCurrentDirectory(), "Packages", "manifest.json");

        static void Check(bool verbose)
        {
            string path = ManifestPath;
            if (!File.Exists(path)) return;
            string text = File.ReadAllText(path);

            var add = new StringBuilder();
            var names = new StringBuilder();
            foreach (var r in Required)
            {
                if (Regex.IsMatch(text, "\"" + Regex.Escape(r.Name) + "\"\\s*:")) continue;
                string ver = r.Version ?? BuiltInVersion(r.Name);
                if (ver == null)
                {
                    Debug.LogError($"[PackageGuard] {r.Name} 이(가) manifest에 없고, 이 에디터의 내장 패키지에서도 찾지 못했습니다. " +
                                   "ProjectSettings/ProjectVersion.txt 의 Unity 버전으로 여세요.");
                    continue;
                }
                add.Append("\n    \"").Append(r.Name).Append("\": \"").Append(ver).Append("\",");
                names.Append(names.Length > 0 ? ", " : "").Append(r.Name).Append('@').Append(ver);
            }

            if (add.Length == 0)
            {
                if (verbose) Debug.Log("[PackageGuard] 필수 패키지가 모두 manifest에 있습니다.");
                return;
            }

            var m = Regex.Match(text, "\"dependencies\"\\s*:\\s*\\{");
            if (!m.Success)
            {
                Debug.LogError("[PackageGuard] manifest.json 에서 \"dependencies\" 를 찾지 못했습니다. 직접 확인하세요: " + path);
                return;
            }
            int at = m.Index + m.Length;
            // 비어 있는 dependencies 면 마지막 쉼표를 뺀다
            string rest = text.Substring(at);
            string insert = add.ToString();
            if (Regex.IsMatch(rest, "^\\s*\\}")) insert = insert.TrimEnd(',');
            File.WriteAllText(path, text.Substring(0, at) + insert + rest);

            Debug.LogWarning($"[PackageGuard] manifest.json 에 빠진 필수 패키지를 되살렸습니다: {names}. 패키지를 다시 해석합니다. " +
                             "(에디터를 연 채로 pull 하면 생길 수 있습니다 — pull 은 에디터를 닫고 하세요)");
            Client.Resolve();
        }

        static string BuiltInVersion(string name)
        {
            string pj = Path.Combine(EditorApplication.applicationContentsPath,
                "Resources", "PackageManager", "BuiltInPackages", name, "package.json");
            if (!File.Exists(pj)) return null;
            var m = Regex.Match(File.ReadAllText(pj), "\"version\"\\s*:\\s*\"([^\"]+)\"");
            return m.Success ? m.Groups[1].Value : null;
        }
    }
}
