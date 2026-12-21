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
        /// <summary>플레이 점검(u0.19.1): 깊이 1("연쇄 ×1")은 첫 타격일 뿐이라 숨긴다 — 유물을 끼면 거의 매번 떠 소음이었다</summary>
        public const int MIN_SHOW = 2;
        public int Depth { get; private set; }
        public int Tier { get; private set; }
        double lastHop = -99, popAt = -99, now;
        /// <summary>연쇄 한 번 (깊이). 단계가 오르면 true</summary>
        public bool Hop(int depth, int tier)
        {
            if (now - lastHop > GAP) { Depth = 0; Tier = 0; }
            lastHop = now;
            var up = tier > Tier || Depth == 0;
            var wasHidden = Depth < MIN_SHOW;
            Depth = Math.Max(Depth, depth); if (up || (wasHidden && Depth >= MIN_SHOW)) popAt = now; Tier = Math.Max(Tier, tier);
            return up;
        }
        public void Tick(double dt) { now += dt; }
        /// <summary>보이는가 · 투명도 · 배율</summary>
        public (bool show, double alpha, double scale) Look()
        {
            if (Depth <= 0) return (false, 0, 1);
            var since = now - lastHop;
            if (since > GAP + FADE) { Depth = 0; Tier = 0; return (false, 0, 1); }
            if (Depth < MIN_SHOW) return (false, 0, 1);
            var a = since > GAP ? 1 - (since - GAP) / FADE : 1;
            var p = now - popAt; var sc = p < POP ? 1 + 0.35 * Math.Sin(Math.PI * p / POP) * (1 + Tier * 0.15) : 1 + Tier * 0.06;
            return (true, a, sc);
        }
    }

    public class CascadePresenter
    {
        /// <summary>star_chain 채움: 단계가 하나 오를 때마다 별 한 칸 (그림의 별 3개)</summary>
        public static float StarFill(int tier) => Math.Max(0, Math.Min(3, tier)) / 3f;
        readonly CascadeView v;
        public readonly CascadeCounter Counter = new CascadeCounter();
        string bName = "", bSmall = ""; Color bColor = Color.white; double bT = -1, bDur = 2.2; bool bFirst, bBolt;
        int artState = -1;
        static readonly Color[] TIER = { new Color(0.12f, 0.12f, 0.12f), new Color(0.95f, 0.55f, 0.1f), new Color(0.9f, 0.2f, 0.15f), new Color(1f, 0.82f, 0.1f) };

        public CascadePresenter(CascadeView view) { v = view; if (v) { v.SetCounter("", 0, 1, null); v.SetBanner("", "", 0, 1, Color.white); } }

        public void Hop(int depth) => Counter.Hop(depth, InkRules.Tier(depth).Index);
        public void Combo(string name, bool first, string css)
        {
            bName = name ?? ""; bFirst = first; bSmall = first ? "새 조합 발견!" : "";
            bColor = first ? new Color(1f, 0.8f, 0.2f) : string.IsNullOrEmpty(css) ? Color.white : Coords.Css(css);
            bDur = first ? 1.6 : 1.0; bT = 0; bBolt = IsLightning(name);   // 플레이 점검(u0.19.1): 2.8/1.8초는 전투를 오래 가렸다
        }
        /// <summary>번개 조합인가 (combos.json requires.elements에 lightning)</summary>
        static bool IsLightning(string name)
        {
            foreach (var c in Game.Core.CascadeData.COMBOS)
                if (c.Name == name) return c.Requires?.Elements != null && c.Requires.Elements.Contains("lightning");
            return false;
        }

        public void Update()
        {
            if (!v) return;
            var dt = Time.unscaledDeltaTime; Counter.Tick(dt);
            var (show, a, sc) = Counter.Look();
            // u0.18.1 그림 장식: 카툰 스타일일 때만, 바뀔 때만 켜고 끈다
            var st = (ArtLib.IsCartoon ? 1 : 0) | (bFirst ? 2 : 0) | (bBolt ? 4 : 0);
            if (st != artState) { artState = st; v.SetTagArt(ArtLib.IsCartoon ? ArtLib.UiSprite("ui_banner_combo_small") : null); v.SetArt(ArtLib.IsCartoon, bFirst, bBolt); }
            v.SetCounter(show ? $"연쇄 ×{Counter.Depth}" : "", show ? (float)a : 0, (float)sc, TIER[Math.Min(TIER.Length - 1, Counter.Tier)], StarFill(Counter.Tier));
            if (bT >= 0)
            {
                bT += dt;
                if (bT > bDur + 0.4) { bT = -1; v.SetBanner("", "", 0, 1, bColor); }
                else
                {
                    var k = Math.Min(1, bT / 0.2); var fade = bT > bDur ? 1 - (bT - bDur) / 0.4 : 1;
                    var big = bFirst ? 1.15 : 0.75;   // 이미 본 조합은 작게
                    v.SetBanner(bName, bSmall, (float)(k * fade), (float)(big * (0.8 + 0.2 * k)), bColor);
                }
            }
        }
    }
}
