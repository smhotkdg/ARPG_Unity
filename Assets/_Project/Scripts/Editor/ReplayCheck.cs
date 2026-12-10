// u0.17.1 다시 플레이 확인 도구: 플레이 중 맵·몸통 상태를 한 줄로 남기고 월드 화면을 찍는다.
//   Tools/Debug/Replay Check (플레이 중) → docs/reports/replay-check.log 에 한 줄 + docs/screenshots/u0.17.1/replay_<n>.png
using System;
using System.IO;
using System.Linq;
using Game.Runtime;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class ReplayCheck
    {
        public const string LOG = "docs/reports/replay-check.log";
        /// <summary>지금 상태 한 줄 (맵이 없으면 원정을 먼저 시작한다)</summary>
        public static string Probe(string label, bool shot = true)
        {
            var g = GameRunner.Instance; if (g == null) return "GameRunner 없음";
            if (g.Map == null) return "맵 없음 (원정 전)";
            var srs = g.Map.Root.GetComponentsInChildren<SpriteRenderer>(true);
            int dead = srs.Count(sr => sr.enabled && !UnityCache.Alive(sr.sprite));
            var body = g.PlayerView?.Body.sprite;
            var line = $"{DateTime.Now:HH:mm:ss} {label} · 바닥 {g.Map.FloorCount} · 벽 {g.Map.WallCount} · 종이 {g.Map.PaperCount} · 렌더러 {srs.Length} · 그림 사라짐 {dead} · 몸통 {(body == null ? "없음" : body.texture == null ? "사라짐" : body.texture.name)} · 스타일 {ArtLib.Style} · 되돌림 {PlaySession.Resets}회 ({PlaySession.LastSummary}) · CacheGet 지움 {UnityCache.Purged}";
            File.AppendAllText(LOG, line + "\n");
            if (shot) { Directory.CreateDirectory("docs/screenshots/u0.17.1"); CaptureTools.RenderCamera($"docs/screenshots/u0.17.1/{label}.png"); }
            return line;
        }
        [MenuItem("Tools/Debug/Replay Check")]
        static void Menu() { if (EditorApplication.isPlaying) Debug.Log("[Replay] " + Probe("replay_" + DateTime.Now.ToString("HHmmss"))); }
    }
}
