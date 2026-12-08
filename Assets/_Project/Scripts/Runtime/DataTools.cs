// u0.12.0 데이터 도구 (Runtime): 불러올 때 검사(콘솔 한 줄씩) · 플레이 중 다시 읽기(F5, Tools/Data/Reload, 디버그 콘솔 reload).
// 다시 읽으면 다음 스폰·다음 층·다음 드롭부터 새 값이 쓰인다. 지금 있는 몬스터·아이템은 그대로.
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    public static class DataTools
    {
        /// <summary>데이터 검사 → 문제마다 경고 한 줄. 돌려준 값 = 문제 수</summary>
        public static int CheckAndLog()
        {
            var issues = DataCheck.Run();
            foreach (var i in issues) Debug.LogWarning("[Data] " + i);
            return issues.Count;
        }

        /// <summary>개발 빌드·에디터에서만</summary>
        public static bool Allowed => Application.isEditor || Debug.isDebugBuild;

        public static string Reload()
        {
            if (!Allowed) return "데이터 다시 읽기는 개발 빌드에서만 됩니다";
            try
            {
                var n = DataReload.ReloadAll();
                var bad = CheckAndLog();
                var msg = $"데이터를 다시 읽었습니다 ({n}곳) — 다음 스폰·층·드롭부터 반영{(bad > 0 ? $" · 문제 {bad}건(콘솔)" : "")}";
                Debug.Log("[Data] " + msg);
                return msg;
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Data] 다시 읽기 실패: " + e.Message);
                return "다시 읽기 실패: " + e.Message;
            }
        }
    }
}
