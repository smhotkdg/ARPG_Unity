// 파일 세이브 저장소 (ISaveStore): 키마다 <dir>/<key>.json. 원자적 쓰기(임시 파일 → 교체) + 직전 본 1개(.bak) 보관.
// 위치는 Runtime이 정한다 (Application.persistentDataPath/saves). 웹 localStorage와 같은 키·같은 JSON 문자열.
using System.IO;
using System.Text;

namespace Game.Sim
{
    public class FileSaveStore : Game.Core.ISaveStore
    {
        public readonly string Dir;
        public FileSaveStore(string dir) { Dir = dir; Directory.CreateDirectory(dir); }
        /// <summary>키의 / 등은 _ 로 (rune-arpg/save/v3 → rune-arpg_save_v3.json)</summary>
        string PathOf(string key) { var n = key; foreach (var c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); return Path.Combine(Dir, n.Replace('/', '_') + ".json"); }
        public string GetItem(string key)
        {
            var p = PathOf(key);
            try { if (File.Exists(p)) return File.ReadAllText(p, Encoding.UTF8); } catch (IOException) { }
            var bak = p + ".bak";   // 본 파일이 깨졌거나 없으면 백업
            try { if (File.Exists(bak)) return File.ReadAllText(bak, Encoding.UTF8); } catch (IOException) { }
            return null;
        }
        public void SetItem(string key, string value)
        {
            var p = PathOf(key); var tmp = p + ".tmp";
            File.WriteAllText(tmp, value, new UTF8Encoding(false));
            if (File.Exists(p)) File.Replace(tmp, p, p + ".bak");
            else File.Move(tmp, p);
        }
        public void Remove(string key) { var p = PathOf(key); if (File.Exists(p)) File.Delete(p); }
    }
}
