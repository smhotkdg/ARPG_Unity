// u0.17.1 플레이 시작 시 정적 상태 되돌리기 (Enter Play Mode Options의 "Domain Reload 끔"에서도 매 플레이가 새로 시작하게).
// Core·Sim은 엔진을 모르므로 표시(속성)만 여기 둔다. 실제로 되돌리는 것은 Runtime/PlaySession(RuntimeInitializeOnLoadMethod).
//   [ResetOnPlay]            필드: 컬렉션이면 Clear(), 아니면 기본값(null·0·false)
//   [ResetOnPlay(값)]        필드: 그 값으로 (id 카운터 등 처음 값이 0이 아닌 것)
//   [ResetOnPlay]            static void 메서드(인자 없음): 직접 되돌린다 (새 Rng 만들기 등). 필드 처리 뒤에 부른다
//   [KeepOnPlay("이유")]     필드: 일부러 남긴다 (에셋·에디터 훅·데이터 읽기 함수)
// 규칙: Unity 오브젝트(또는 그것을 담는 컬렉션·클래스)나 대리자를 담는 정적 필드는 둘 중 하나가 꼭 붙어야 한다 (EditMode StaticStateAuditTests).
using System;

namespace Game.Core
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class ResetOnPlayAttribute : Attribute
    {
        public readonly object Value; public readonly bool HasValue;
        public ResetOnPlayAttribute() { }
        public ResetOnPlayAttribute(object value) { Value = value; HasValue = true; }
    }

    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
    public sealed class KeepOnPlayAttribute : Attribute
    {
        public readonly string Why;
        public KeepOnPlayAttribute(string why) { Why = why; }
    }
}
