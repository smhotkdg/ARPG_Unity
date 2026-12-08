// u0.12.0: 이 어셈블리(골든·이식·UI 테스트)는 Assets/_Project/Tests/GoldenData/ 의 고정 사본을 읽는다.
// 데이터 원본이 Unity로 바뀌어 사용자가 Data/*.json(밸런스)을 고쳐도 골든 테스트는 깨지지 않는다.
// 실제 데이터 변경은 Sim 테스트(Game.Sim.Tests — 원본 Data/를 읽는다)·데이터 검사·봇으로 확인한다.
// 사본 갱신: 일부러 동작을 바꿨을 때만 Data/*.json을 GoldenData/로 복사하고 npm run golden 결과와 함께 커밋한다.
using System.IO;
using Game.Core;
using NUnit.Framework;

[SetUpFixture]
public class GoldenDataFixture
{
    string prev;

    public static string GoldenDir
    {
        get
        {
            var d = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "_Project", "Tests", "GoldenData"))) d = d.Parent;
            return d == null ? null : Path.Combine(d.FullName, "Assets", "_Project", "Tests", "GoldenData");
        }
    }

    [OneTimeSetUp]
    public void Use()
    {
        var dir = GoldenDir; Assert.IsNotNull(dir, "Tests/GoldenData 가 없습니다");
        prev = Db.DataDir;
        Db.DataDir = dir;
        DataReload.ReloadAll();
    }

    [OneTimeTearDown]
    public void Restore()
    {
        Db.DataDir = prev;
        DataReload.ReloadAll();
    }
}
