// u0.17.1 플레이 시작 시 정적 상태 초기화. Domain Reload를 끈 상태(Enter Play Mode Options)에서는 정적 필드가 지난 플레이 값을 그대로 쥔다.
// 지난 플레이가 만든 Texture·Sprite·Material은 플레이를 멈출 때 사라지지만 정적 캐시는 그 "가짜 null"을 계속 돌려줘
// 맵이 안 보이고 몸통이 대체 그림(옛 칩)으로 떨어졌다. 여기서 [ResetOnPlay] 필드·메서드를 리플렉션으로 모두 되돌린다(DataReload와 같은 방식).
// Domain Reload를 켜도 그대로 돈다(되돌릴 것이 이미 처음 값이라 해가 없다).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    public static class PlaySession
    {
        const BindingFlags SF = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        /// <summary>지금까지 되돌린 횟수 (테스트·로그용, 이 값 자체는 되돌리지 않는다)</summary>
        [KeepOnPlay("되돌린 횟수를 세는 값")] public static int Resets;
        [KeepOnPlay("마지막 결과 요약 (로그용)")] public static string LastSummary;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnPlay() => ResetAll();

        /// <summary>Game.* 어셈블리(에디터·테스트 제외)의 형식들</summary>
        public static IEnumerable<Type> GameTypes()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var n = asm.GetName().Name;
                if (!n.StartsWith("Game.") || n.Contains("Tests") || n == "Game.Editor" || n == "Game.PackageGuard") continue;
                Type[] types; try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types.Where(x => x != null).ToArray(); }
                foreach (var t in types)
                    if (!t.IsGenericTypeDefinition && !t.Name.StartsWith("<") && !t.IsDefined(typeof(CompilerGeneratedAttribute), false)) yield return t;
            }
        }

        /// <summary>모든 [ResetOnPlay] 필드를 되돌리고 [ResetOnPlay] 메서드를 부른다. 돌려준 값 = 되돌린 필드 + 메서드 수</summary>
        public static int ResetAll()
        {
            int fields = 0, methods = 0; var errors = new List<string>();
            var types = GameTypes().ToList();
            foreach (var t in types)
                foreach (var f in t.GetFields(SF))
                {
                    var a = f.GetCustomAttribute<ResetOnPlayAttribute>(false); if (a == null || f.IsLiteral) continue;
                    try { ResetField(f, a); fields++; } catch (Exception e) { errors.Add($"{t.Name}.{f.Name}: {e.Message}"); }
                }
            foreach (var t in types)
                foreach (var m in t.GetMethods(SF))
                {
                    if (!m.IsDefined(typeof(ResetOnPlayAttribute), false) || m.GetParameters().Length != 0) continue;
                    try { m.Invoke(null, null); methods++; } catch (Exception e) { errors.Add($"{t.Name}.{m.Name}(): {(e.InnerException ?? e).Message}"); }
                }
            Resets++;
            LastSummary = $"정적 상태 되돌림: 필드 {fields} · 메서드 {methods}" + (errors.Count > 0 ? " · 실패 " + string.Join(", ", errors) : "");
            if (errors.Count > 0) Debug.LogWarning("[PlaySession] " + LastSummary);
            return fields + methods;
        }

        static void ResetField(FieldInfo f, ResetOnPlayAttribute a)
        {
            var cur = f.GetValue(null);
            if (a.HasValue) { f.SetValue(null, a.Value == null ? null : Convert.ChangeType(a.Value, Nullable.GetUnderlyingType(f.FieldType) ?? f.FieldType)); return; }
            if (cur is IDictionary d) { d.Clear(); return; }
            if (cur is IList l && !l.IsFixedSize) { l.Clear(); return; }
            var clear = cur?.GetType().GetMethod("Clear", Type.EmptyTypes);   // HashSet·Queue 등
            if (clear != null && !(cur is Array)) { clear.Invoke(cur, null); return; }
            if (f.IsInitOnly) throw new InvalidOperationException("readonly 필드는 컬렉션만 되돌릴 수 있다");
            f.SetValue(null, f.FieldType.IsValueType ? Activator.CreateInstance(f.FieldType) : null);
        }
    }

    /// <summary>u0.17.1 정적 캐시 조회 공통 함수: 꺼낸 Unity 오브젝트가 이미 사라졌으면(플레이 정지·에셋 내리기) 지우고 없음으로 돌려준다 → 부른 쪽이 다시 만든다.
    /// Domain Reload를 켜든 끄든 남기는 안전장치</summary>
    public static class UnityCache
    {
        [KeepOnPlay("지운 수를 세는 값 (로그용)")] public static int Purged;
        public static bool Alive(UnityEngine.Object o) => o != null && !(o is Sprite s && s.texture == null);
        public static bool CacheGet<K, V>(Dictionary<K, V> d, K key, out V v) where V : UnityEngine.Object
        {
            // 진짜 null(ReferenceEquals) = "없음"을 기억해 둔 것 → 그대로. Unity null(사라진 오브젝트) = 지우고 다시 만들게
            if (d.TryGetValue(key, out v)) { if (ReferenceEquals(v, null) || Alive(v)) return true; d.Remove(key); Purged++; }
            v = null; return false;
        }
        /// <summary>배열 값 (한 칸이라도 사라졌으면 통째로 다시)</summary>
        public static bool CacheGet<K, V>(Dictionary<K, V[]> d, K key, out V[] v) where V : UnityEngine.Object
        {
            if (d.TryGetValue(key, out v)) { if (v != null && v.All(x => ReferenceEquals(x, null) || Alive(x))) return true; d.Remove(key); Purged++; }
            v = null; return false;
        }
    }
}
