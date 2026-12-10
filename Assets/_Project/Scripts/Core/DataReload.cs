// u0.12.0 데이터 다시 읽기: JSON 캐시를 비우고, 데이터를 읽어 두는 정적 필드(static JObject/List/정의 클래스)를 가진 형식의
// 정적 초기화를 다시 돌린다. 진행 중 상태(읽기 전용이 아닌 정적 필드: id 카운터·Rng·훅)는 원래 값으로 되돌린다.
// 이미 만들어진 개체(몬스터·아이템)는 옛 정의를 그대로 쥐고 있으므로 다음 스폰·다음 층·다음 드롭부터 새 값이 쓰인다.
// 개발용 기능 (에디터·개발 빌드). 정적 초기화를 다시 부르는 것은 Mono에서만 확실하다.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    /// <summary>데이터 다시 읽기(DataReload)에서 값을 되돌려 놓는 진행 중 상태 (id 카운터·Rng·경로·훅)</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class KeepOnReloadAttribute : Attribute { }

    public static class DataReload
    {
        public static int Count { get; private set; }
        /// <summary>다시 읽은 뒤 (뷰·도구가 자기 캐시를 비운다)</summary>
        [field: ResetOnPlay] public static event Action Reloaded;

        const BindingFlags SF = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        static bool Keep(FieldInfo f) => f.IsDefined(typeof(KeepOnReloadAttribute), false) || typeof(Delegate).IsAssignableFrom(f.FieldType);

        static bool IsDataType(Type t)
        {
            if (typeof(JToken).IsAssignableFrom(t)) return true;
            if (t.Assembly == typeof(Db).Assembly && t.IsClass && !t.IsAbstract && t.Namespace == "Game.Core" && !typeof(Delegate).IsAssignableFrom(t)) return true;
            if (t.IsGenericType) return t.GetGenericArguments().Any(IsDataType);
            return false;
        }

        /// <summary>다시 돌릴 형식: 데이터 정적 필드를 가진 Game.* 어셈블리의 형식 (컴파일러가 만든 람다 캐시 형식은 뺀다)</summary>
        public static List<Type> Targets()
        {
            var list = new List<Type>();
#pragma warning disable UAC0005 // Core는 엔진을 참조하지 않는다 (Unity API 대신 AppDomain)
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
#pragma warning restore UAC0005
            {
                var n = asm.GetName().Name;
                if (!n.StartsWith("Game.") || n.Contains("Tests") || n == "Game.Editor") continue;
                Type[] types; try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types.Where(x => x != null).ToArray(); }
                foreach (var t in types)
                {
                    if (t.IsGenericTypeDefinition || t.TypeInitializer == null || t.Name.StartsWith("<") || t.IsDefined(typeof(CompilerGeneratedAttribute), false)) continue;
                    var fs = t.GetFields(SF);
                    var engine = n != "Game.Core" && n != "Game.Sim";
                    if (fs.Any(f => !f.IsLiteral && !Keep(f) && (engine ? typeof(JToken).IsAssignableFrom(f.FieldType) : IsDataType(f.FieldType)))) list.Add(t);
                }
            }
            // GameData 먼저 (다른 형식이 그 목록을 읽는다)
            list.Sort((a, b) => (a == typeof(GameData) ? 0 : 1).CompareTo(b == typeof(GameData) ? 0 : 1));
            return list;
        }

        /// <summary>JSON을 다시 읽는다. 돌려준 값 = 다시 초기화한 형식 수</summary>
        public static int ReloadAll()
        {
            Db.ClearCache();
            var targets = Targets();
            for (int pass = 0; pass < 2; pass++)
                foreach (var t in targets) Rerun(t);
            Count++;
            Reloaded?.Invoke();
            return targets.Count;
        }

        static void Rerun(Type t)
        {
            var keep = new List<(FieldInfo f, object v)>();
            foreach (var f in t.GetFields(SF))
            {
                if (f.IsLiteral) continue;
                if (f.IsInitOnly)
                {
                    if (f.FieldType.IsValueType) continue;   // 값 형식 상수는 다시 돌려도 같은 값
                    throw new InvalidOperationException($"{t.Name}.{f.Name}: 다시 읽는 형식의 참조 정적 필드는 readonly로 두지 않는다 (JIT 상수 접기)");
                }
                // 진행 중 상태 → 되돌린다. 데이터(정의·JSON·모음)는 새로 만든 값을 쓴다
                if (Keep(f) || !IsDataType(f.FieldType)) keep.Add((f, f.GetValue(null)));
            }
            try { t.TypeInitializer.Invoke(null, null); }
            catch (TargetInvocationException e) { throw new InvalidOperationException($"{t.Name} 데이터를 다시 읽지 못했습니다: {e.InnerException?.Message}", e.InnerException); }
            foreach (var (f, v) in keep) f.SetValue(null, v);
        }
    }
}
