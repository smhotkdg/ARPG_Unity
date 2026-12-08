// u0.12.0 데이터 검사·다시 읽기 테스트. 이 어셈블리는 원본 Data/를 읽는다 (사용자가 고친 밸런스 JSON을 검사한다).
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Sim.Tests
{
    public class DataCheckTests
    {
        [Test]
        public void 원본_데이터에_문제가_없다()
        {
            var issues = DataCheck.Run();
            Assert.IsEmpty(issues, string.Join("\n", issues));
        }

        static System.Func<string, string> Patched(string file, System.Action<JObject> edit)
        {
            return name =>
            {
                var raw = Db.Reader(name);
                if (name != file) return raw;
                var j = JObject.Parse(raw); edit(j); return j.ToString();
            };
        }

        [Test]
        public void 빠진_키_틀린_타입_없는_id를_파일_경로_값으로_알린다()
        {
            var issues = DataCheck.Run(Patched("monsters", j =>
            {
                var m = (JObject)j["monsters"][0];
                m.Remove("xp"); m["hp"] = "많이"; m["drop"] = "no_such_table";
                ((JObject)j["spawns"].First.First["weights"])["ghost_x"] = 3;
            }));
            var id = (string)Db.Raw("monsters")["monsters"][0]["id"];
            Assert.That(issues, Has.Some.Contains($"monsters.json · monsters[0] ({id}).xp · (없음) — 필수 키"));
            Assert.That(issues, Has.Some.Contains($"monsters.json · monsters[0] ({id}).hp · \"많이\" — 숫자여야"));
            Assert.That(issues, Has.Some.Contains("\"no_such_table\" — droptables.json categories에 없는 id"));
            Assert.That(issues, Has.Some.Contains("\"ghost_x\" — monsters.json monsters에 없는 id"));
            Assert.AreEqual(4, issues.Count, string.Join("\n", issues));
        }

        [Test]
        public void 같은_id_두번()
        {
            var issues = DataCheck.Run(Patched("runes", j => ((JArray)j["runes"]).Add(j["runes"][0].DeepClone())));
            Assert.That(issues, Has.Some.Contains("같은 id가 두 번"));
        }

        [Test]
        public void 다시_읽으면_새_정의를_쓰고_진행_상태는_그대로()
        {
            var before = GameData.MONSTERS; var rng = World.MathRandom;
            var targets = DataReload.ReloadAll();
            Assert.Greater(targets, 10);
            Assert.AreNotSame(before, GameData.MONSTERS, "목록을 다시 만들어야 한다");
            Assert.AreEqual(before.Select(m => m.Id), GameData.MONSTERS.Select(m => m.Id));
            Assert.AreSame(rng, World.MathRandom, "진행 중 상태(Rng)는 그대로");
            Assert.DoesNotThrow(() => GameData.GetMonster(before[0].Id));
        }

        [Test]
        public void 다시_읽는_형식에_readonly_참조_정적_필드가_없다()
        {
            // Mono JIT는 초기화된 readonly 정적 참조를 상수로 접는다 → 다시 읽으면 옛(수거된) 개체를 가리켜 에디터가 멈춘다
            const System.Reflection.BindingFlags SF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
            var bad = DataReload.Targets().SelectMany(t => t.GetFields(SF).Where(f => f.IsInitOnly && !f.FieldType.IsValueType).Select(f => $"{t.FullName}.{f.Name}")).ToList();
            Assert.IsEmpty(bad, string.Join(", ", bad));
            Assert.IsFalse(DataReload.Targets().Any(t => t.Name.StartsWith("<")), "컴파일러가 만든 람다 캐시 형식은 다시 돌리지 않는다");
        }
    }
}
