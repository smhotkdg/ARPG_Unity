// u0.17.1 정적 상태 누락 검사: Domain Reload를 끄면(Enter Play Mode Options) 정적 필드가 지난 플레이 값을 그대로 쥔다.
// Unity 오브젝트(또는 그것을 담는 컬렉션·Game.* 클래스)·대리자(이벤트)를 담는 정적 필드는 [ResetOnPlay] 또는 [KeepOnPlay("이유")]가 꼭 붙어야 한다.
// 새 정적 캐시를 만들었는데 이 테스트가 실패하면: 캐시면 [ResetOnPlay](+ 조회는 UnityCache.CacheGet), 일부러 남기면 [KeepOnPlay("이유")].
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Core.Tests
{
    public class StaticStateAuditTests
    {
        const BindingFlags SF = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        const BindingFlags IF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>이 형식의 값이 Unity 오브젝트를 쥘 수 있는가 (배열·제네릭 인자·Game.* 클래스의 인스턴스 필드까지)</summary>
        static bool Holds(Type t, HashSet<Type> seen, int depth = 0)
        {
            if (t == null || depth > 4) return false;
            if (typeof(UnityEngine.Object).IsAssignableFrom(t)) return true;
            if (t.IsArray) return Holds(t.GetElementType(), seen, depth + 1);
            if (t.IsGenericType && t.GetGenericArguments().Any(a => Holds(a, seen, depth + 1))) return true;
            if (t.IsPrimitive || t.IsEnum || t == typeof(string) || typeof(Delegate).IsAssignableFrom(t)) return false;
            var asm = t.Assembly.GetName().Name;
            if (!asm.StartsWith("Game.") || !seen.Add(t)) return false;
            return t.GetFields(IF).Any(f => Holds(f.FieldType, seen, depth + 1));
        }

        static IEnumerable<FieldInfo> AuditedFields()
        {
            foreach (var t in PlaySession.GameTypes())
                foreach (var f in t.GetFields(SF))
                {
                    if (f.IsLiteral) continue;
                    if (f.Name.StartsWith("<") && !f.Name.EndsWith("k__BackingField")) continue;   // 람다 캐시는 빼고, 자동 속성 뒷필드는 본다
                    if (typeof(Delegate).IsAssignableFrom(f.FieldType) || Holds(f.FieldType, new HashSet<Type>())) yield return f;
                }
        }

        [Test]
        public void 유니티_오브젝트와_이벤트를_담는_정적_필드는_모두_표시되어_있다()
        {
            var missing = new List<string>();
            int reset = 0, keep = 0;
            foreach (var f in AuditedFields())
            {
                var r = f.IsDefined(typeof(ResetOnPlayAttribute), false);
                var k = f.GetCustomAttribute<KeepOnPlayAttribute>(false);
                if (r) reset++; else if (k != null && !string.IsNullOrWhiteSpace(k.Why)) keep++;
                else missing.Add($"{f.DeclaringType.FullName}.{f.Name} ({f.FieldType.Name})");
            }
            Assert.IsEmpty(missing, "[ResetOnPlay] 또는 [KeepOnPlay(\"이유\")]가 없는 정적 필드:\n" + string.Join("\n", missing));
            Assert.Greater(reset, 20, "검사 대상이 너무 적다 (찾기 규칙이 깨졌는지)");
            TestContext.WriteLine($"되돌림 {reset} · 남김 {keep}");
        }

        [Test]
        public void ResetOnPlay_표시는_되돌릴_수_있는_곳에만()
        {
            var bad = new List<string>();
            foreach (var t in PlaySession.GameTypes())
            {
                foreach (var f in t.GetFields(SF))
                {
                    var a = f.GetCustomAttribute<ResetOnPlayAttribute>(false); if (a == null) continue;
                    var collection = typeof(System.Collections.IDictionary).IsAssignableFrom(f.FieldType) || typeof(System.Collections.IList).IsAssignableFrom(f.FieldType) || f.FieldType.GetMethod("Clear", Type.EmptyTypes) != null;
                    if (f.IsInitOnly && !collection) bad.Add($"{t.Name}.{f.Name}: readonly인데 컬렉션이 아님");
                    if (a.HasValue && a.Value != null) { try { Convert.ChangeType(a.Value, Nullable.GetUnderlyingType(f.FieldType) ?? f.FieldType); } catch { bad.Add($"{t.Name}.{f.Name}: 값 {a.Value}를 {f.FieldType.Name}로 못 바꿈"); } }
                }
                foreach (var m in t.GetMethods(SF))
                    if (m.IsDefined(typeof(ResetOnPlayAttribute), false) && (m.GetParameters().Length != 0 || m.ReturnType != typeof(void))) bad.Add($"{t.Name}.{m.Name}: 인자 없는 void 메서드여야 함");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void ResetAll은_진행_상태를_처음_값으로_되돌린다()
        {
            var uid = typeof(Items).GetField("uidCounter", SF);
            var oldUid = uid.GetValue(null);
            var oldRng = GlobalRng.Instance;
            var oldNoImp = Game.Sim.CascadeEngine.NoImplicits;
            try
            {
                uid.SetValue(null, 777);
                Game.Sim.CascadeEngine.NoImplicits = true;
                var n = PlaySession.ResetAll();
                Assert.Greater(n, 30);
                Assert.AreEqual(1, uid.GetValue(null), "아이템 uid 카운터");
                Assert.IsFalse(Game.Sim.CascadeEngine.NoImplicits);
                Assert.AreNotSame(oldRng, GlobalRng.Instance, "전역 rng는 새로");
                StringAssert.DoesNotContain("실패", PlaySession.LastSummary);
            }
            finally { uid.SetValue(null, oldUid); GlobalRng.Instance = oldRng; Game.Sim.CascadeEngine.NoImplicits = oldNoImp; }
        }

        [Test]
        public void CacheGet은_사라진_오브젝트를_지우고_다시_만들게_한다()
        {
            var d = new Dictionary<string, Texture2D>();
            var t = new Texture2D(2, 2); d["a"] = t; d["none"] = null;
            Assert.IsTrue(UnityCache.CacheGet(d, "a", out var got)); Assert.AreSame(t, got);
            UnityEngine.Object.DestroyImmediate(t);
            Assert.IsFalse(UnityCache.CacheGet(d, "a", out got), "사라진 텍스처는 없음으로");
            Assert.IsFalse(d.ContainsKey("a"), "캐시에서 지운다");
            Assert.IsTrue(UnityCache.CacheGet(d, "none", out got), "진짜 null(없음 기억)은 그대로");
            Assert.IsNull(got);

            var tex = new Texture2D(2, 2); var sp = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.zero);
            var ds = new Dictionary<string, Sprite[]> { ["s"] = new[] { sp, null } };
            Assert.IsTrue(UnityCache.CacheGet(ds, "s", out _));
            UnityEngine.Object.DestroyImmediate(tex);
            Assert.IsFalse(UnityCache.CacheGet(ds, "s", out _), "텍스처가 사라진 스프라이트 배열은 다시");
            UnityEngine.Object.DestroyImmediate(sp);
        }
    }
}
