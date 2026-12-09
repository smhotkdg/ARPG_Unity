// u0.15.0 연쇄 HUD: 연쇄 카운터(단계가 오르면 튀어 오름, 0.8초 끊기면 사라짐) + 조합 배너(처음 발견이면 금색·더 크게).
// 시간 계산은 CascadeCounter(순수 — 테스트), 그리기는 CascadeView.
using System;
using UnityEngine;

namespace Game.Runtime.UI
{
    /// <summary>연쇄 카운터 상태 (엔진·UI 없음)</summary>
    public class CascadeCounter
    {
        public const double GAP = 0.8, POP = 0.22, FADE = 0.25;
        public int Depth { get; private set; }
        public int Tier { get; private set; }
        double lastHop = -99, popAt = -99, now;
        /// <summary>연쇄 한 번 (깊이). 단계가 오르면 true</summary>
        public bool Hop(int depth, int tier)
        {
            if (now - lastHop > GAP) { Depth = 0; Tier = 0; }
            lastHop = now;
            var up = tier > Tier || Depth == 0;
            Depth = Math.Max(Depth, depth); if (up) popAt = now; Tier = Math.Max(Tier, tier);
            return up;
        }
        public void Tick(double dt) { now += dt; }
        /// <summary>보이는가 · 투명도 · 배율</summary>
        public (bool show, double alpha, double scale) Look()
        {
            if (Depth <= 0) return (false, 0, 1);
            var since = now - lastHop;
            if (since > GAP + FADE) { Depth = 0; Tier = 0; return (false, 0, 1); }
            var a = since > GAP ? 1 - (since - GAP) / FADE : 1;
            var p = now - popAt; var sc = p < POP ? 1 + 0.35 * Math.Sin(Math.PI * p / POP) * (1 + Tier * 0.15) : 1 + Tier * 0.06;
            return (true, a, sc);
        }
    }

    public class CascadePresenter
    {
        readonly CascadeView v;
        public readonly CascadeCounter Counter = new CascadeCounter();
        string bName = "", bSmall = ""; Color bColor = Color.white; double bT = -1, bDur = 2.2; bool bFirst;
        static readonly Color[] TIER = { new Color(0.12f, 0.12f, 0.12f), new Color(0.95f, 0.55f, 0.1f), new Color(0.9f, 0.2f, 0.15f), new Color(1f, 0.82f, 0.1f) };

        public CascadePresenter(CascadeView view) { v = view; if (v) { v.SetCounter("", 0, 1, null); v.SetBanner("", "", 0, 1, Color.white); } }

        public void Hop(int depth) => Counter.Hop(depth, InkRules.Tier(depth).Index);
        public void Combo(string name, bool first, string css)
        {
            bName = name ?? ""; bFirst = first; bSmall = first ? "새 조합 발견!" : "";
            bColor = first ? new Color(1f, 0.8f, 0.2f) : string.IsNullOrEmpty(css) ? Color.white : Coords.Css(css);
            bDur = first ? 2.8 : 1.8; bT = 0;
        }

        public void Update()
        {
            if (!v) return;
            var dt = Time.unscaledDeltaTime; Counter.Tick(dt);
            var (show, a, sc) = Counter.Look();
            v.SetCounter(show ? $"연쇄 ×{Counter.Depth}" : "", show ? (float)a : 0, (float)sc, TIER[Math.Min(TIER.Length - 1, Counter.Tier)]);
            if (bT >= 0)
            {
                bT += dt;
                if (bT > bDur + 0.4) { bT = -1; v.SetBanner("", "", 0, 1, bColor); }
                else
                {
                    var k = Math.Min(1, bT / 0.2); var fade = bT > bDur ? 1 - (bT - bDur) / 0.4 : 1;
                    var big = bFirst ? 1.15 : 1;
                    v.SetBanner(bName, bSmall, (float)(k * fade), (float)(big * (0.8 + 0.2 * k)), bColor);
                }
            }
        }
    }
}
