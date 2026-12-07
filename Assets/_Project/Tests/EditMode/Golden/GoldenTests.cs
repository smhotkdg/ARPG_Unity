// 골든 비교 NUnit: Tests/Golden/<module>.json의 케이스마다 C# 결과가 TS 결과와 1e-9 안에서 같은지 본다.
// 골든 다시 만들기: cd tools && npm run golden
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Golden
{
    public class GoldenTests
    {
        public static IEnumerable<TestCaseData> AllCases()
        {
            foreach (var m in G.MODULES)
                foreach (var id in G.CaseIds(m))
                    yield return new TestCaseData(m, id).SetName(G.IsUnityBasis(m, id) ? $"Golden.{m}.{id}[Unity기준]" : $"Golden.{m}.{id}");
        }

        [TestCaseSource(nameof(AllCases))]
        public void Matches(string module, string id)
        {
            var actual = Scenarios.Run(module);
            Assert.IsTrue(actual.ContainsKey(id), $"C# 장면에 케이스 {id}가 없다");
            var diff = G.Diff(G.Expected(module, id), actual[id]);
            Assert.IsNull(diff, diff);
        }

        [Test]
        public void CaseSetsAreIdentical()
        {
            foreach (var m in G.MODULES)
                CollectionAssert.AreEquivalent(G.CaseIds(m).ToList(), Scenarios.Run(m).Keys.ToList(), m);
        }
    }
}
