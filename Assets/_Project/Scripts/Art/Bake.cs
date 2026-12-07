// 코드 그림(textures.ts 이식)과 ZzFX 효과음을 파일로 굽는다: Generated/Textures/*.png · Generated/Audio/*.wav
// 실행 중에는 메모리에서 바로 만들므로 이 파일들은 확인·교체(실제 에셋)용이다. 에디터 메뉴와 헤드리스 도구가 같은 코드를 쓴다.
using System.IO;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;

namespace Game.Art
{
    public static class Bake
    {
        public static int All(string generatedDir)
        {
            var tdir = Path.Combine(generatedDir, "Textures"); var adir = Path.Combine(generatedDir, "Audio");
            Directory.CreateDirectory(tdir); Directory.CreateDirectory(adir);
            int n = 0;
            for (int d = 1; d <= 4; d++) { var b = GameData.GetDepth(d).Biome; Textures.EnsureBiome(d - 1, b["floor"].ToObject<string[]>(), (string)b["wall"], (string)b["wallTop"], (string)b["accent"]); }
            foreach (var bt in (JArray)Db.Raw("breakables")["types"] ?? new JArray()) Textures.EnsureBreakable((string)bt["id"], (string)bt["color"] ?? "#a08060");
            foreach (var k in Textures.Keys) { Png.Save(Path.Combine(tdir, k + ".png"), Textures.Render(Textures.Get(k))); n++; }
            foreach (var p in ((JObject)Db.Raw("sfx")["sounds"]).Properties())
            {
                var z = p.Value["zzfx"]; if (z == null) continue;
                Zzfx.SaveWav(Path.Combine(adir, p.Name + ".wav"), Zzfx.Generate(z.Select(x => (double)x).ToList())); n++;
            }
            return n;
        }
    }
}
