// 헤드리스 NUnit 러너 (에디터 Test Runner 대신, MCP·배치 모드를 쓸 수 없을 때 — blocked.md #1).
// [Test] [TestCase] [TestCaseSource] [SetUp] [TearDown] [OneTimeSetUp] [Ignore]만 다룬다. 결과는 에디터 Test Runner가 최종 기준.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

public static class TestRunnerMain
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var filter = args.Length > 0 ? args[0] : null;
        int pass = 0, fail = 0, ignored = 0;
        var types = typeof(TestRunnerMain).Assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && t.GetMethods().Any(m => m.GetCustomAttributes().Any(a => a is TestAttribute || a is TestCaseAttribute || a is TestCaseSourceAttribute))).OrderBy(t => t.FullName);
        foreach (var t in types)
        {
            if (filter != null && !t.FullName.Contains(filter)) continue;
            var ms = t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            var setup = ms.Where(m => m.GetCustomAttribute<SetUpAttribute>() != null).ToList();
            var teardown = ms.Where(m => m.GetCustomAttribute<TearDownAttribute>() != null).ToList();
            var once = ms.Where(m => m.GetCustomAttribute<OneTimeSetUpAttribute>() != null).ToList();
            var inst = Activator.CreateInstance(t);
            try { foreach (var o in once) o.Invoke(o.IsStatic ? null : inst, null); }
            catch (Exception e) { Console.WriteLine($"FAIL {t.Name} OneTimeSetUp: {Unwrap(e).Message}"); fail++; continue; }
            foreach (var m in ms.OrderBy(m => m.MetadataToken))
            {
                var cases = new System.Collections.Generic.List<object[]>();
                if (m.GetCustomAttribute<TestAttribute>() != null && m.GetParameters().Length == 0) cases.Add(new object[0]);
                foreach (var tc in m.GetCustomAttributes<TestCaseAttribute>()) cases.Add(tc.Arguments);
                foreach (var src in m.GetCustomAttributes<TestCaseSourceAttribute>())
                {
                    var f = (MemberInfo)t.GetField(src.SourceName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance) ?? (MemberInfo)t.GetProperty(src.SourceName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance) ?? t.GetMethod(src.SourceName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
                    object v = f is FieldInfo fi ? fi.GetValue(inst) : f is PropertyInfo pi ? pi.GetValue(inst) : f is MethodInfo mi ? mi.Invoke(inst, null) : null;
                    if (v is IEnumerable en) foreach (var x in en) cases.Add(x is TestCaseData d ? d.Arguments : x is object[] arr && m.GetParameters().Length != 1 ? arr : new[] { x });
                }
                if (cases.Count == 0) continue;
                var ign = m.GetCustomAttribute<IgnoreAttribute>();
                foreach (var c in cases)
                {
                    var name = $"{t.Name}.{m.Name}" + (c.Length > 0 ? $"({string.Join(",", c.Select(x => x?.ToString()))})" : "");
                    if (ign != null) { ignored++; continue; }
                    try
                    {
                        foreach (var s in setup) s.Invoke(inst, null);
                        var ps = m.GetParameters();
                        var a = c.Select((x, i) => x != null && i < ps.Length && ps[i].ParameterType != x.GetType() && x is IConvertible ? Convert.ChangeType(x, ps[i].ParameterType) : x).ToArray();
                        m.Invoke(m.IsStatic ? null : inst, a);
                        foreach (var s in teardown) s.Invoke(inst, null);
                        pass++;
                    }
                    catch (Exception e)
                    {
                        var u = Unwrap(e);
                        if (u is SuccessException) { pass++; continue; }
                        if (u is IgnoreException || u is InconclusiveException) { ignored++; continue; }
                        fail++; Console.WriteLine($"FAIL {name}: {u.GetType().Name}: {u.Message.Split('\n')[0]}");
                    }
                }
            }
        }
        Console.WriteLine($"tests: {pass} passed, {fail} failed, {ignored} ignored");
        return fail == 0 ? 0 : 1;
    }
    static Exception Unwrap(Exception e) { while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException; return e; }
}
