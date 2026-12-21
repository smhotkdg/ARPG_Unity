// u0.19.0 스타일 규칙 값 (docs/art/style-guide.md와 같은 값 — 둘을 같이 고친다).
// 색·선·층 순서·벽 높이·화면 무게. 카메라 줌 단계는 FeelSettings(FreeZoom), 이펙트 값은 fx.json.
using UnityEngine;

namespace Game.Runtime
{
    public static class InkStyle
    {
        // ---------------- 색 ----------------
        public const uint Paper = 0xF4F1EA;        // 종이 (바닥·판넬·벽 윗면)
        public const uint OutsidePaper = 0xE4DFD4; // 맵 바깥 (조금 더 진한 종이)
        public const uint Ink = 0x1E1B18;          // 잉크 (외곽선·글자)
        public const uint Gray1 = 0x6E6A63;        // 진한 회색 (빗금·장식 소품)
        public const uint Gray2 = 0xB9B4AA;        // 옅은 회색 (그림자·균열·비활성)
        public const uint Muffler = 0xD8302A;      // 플레이어 머플러 빨강 (발밑 원·내가 받은 피해·치명타)
        /// <summary>종이 위 등급 색 (채도를 낮추고 어둡게): 아이콘 테두리·툴팁 이름·바닥 라벨 점에만</summary>
        public static readonly string[] RarityKeys = { "common", "magic", "rare", "unique", "relic" };
        public static readonly uint[] RarityInk = { 0x5A5650, 0x2F5E9E, 0xA87A12, 0xB0541E, 0x8A2E6E };
        /// <summary>등급 키 → 종이 위에서 읽히는 잉크 색 (모르는 키 = 일반)</summary>
        public static uint RarityColor(string key)
        {
            if (key == "runeword" || key == "set") key = "unique";
            for (int i = 0; i < RarityKeys.Length; i++) if (RarityKeys[i] == key) return RarityInk[i];
            return RarityInk[0];
        }
        public const uint Coin = 0xC9A227;         // 골드 동전 점
        /// <summary>정예·보스 이름 = 체력 바 위 이 픽셀 (u0.19.1)</summary>
        public const double NameAboveBar = 4;

        // ---------------- 선 굵기 (1920×1080 화면 px) ----------------
        public const float LineHero = 3, LineBack = 2, LineDeco = 1;

        // ---------------- 층 (아래 → 위). 개체·벽은 깊이 순서(Coords.Order)로 그 사이에 든다 ----------------
        public const int Floor = Coords.FLOOR_ORDER;          // 바닥 타일
        public const int Outside = Floor - 20;                // 맵 바깥 빗금 (바닥보다 아래)
        public const int FloorEdge = Floor - 5;               // 바닥 가장자리 번짐
        public const int FloorDecal = Floor + 1;              // 종이 결·균열·얼룩 (+1 ~ +9)
        public const int PlayerMark = Floor + 10;             // 플레이어 발밑 원
        public const int EntityMin = -31000, EntityMax = 30000;   // 벽 아랫단·개체 (깊이 정렬)
        public const int MyFx = FxView.FXO;                   // 내 이펙트 31000 ~
        public const int EnemyWarn = FxView.FXO + 200;        // 적 경고
        public const int PlayerOverWarn = EnemyWarn + 3;      // 경고 안에 선 플레이어 (u0.19.2 — 빗금이 캐릭터를 지웠다)
        public const int WorldText = 31600;                   // 월드 글자 (피해 숫자·라벨·이름)
        public const int ScreenCover = 32600;                 // 화면 덮개(번쩍임·낙서 번짐)
        /// <summary>스타일 규칙 순서 그대로 (테스트가 오름차순인지 본다)</summary>
        public static readonly (string name, int order)[] Layers =
        {
            ("바깥", Outside), ("바닥 번짐", FloorEdge), ("바닥", Floor), ("바닥 장식·얼룩", FloorDecal), ("발밑 원", PlayerMark),
            ("벽·개체", EntityMin), ("내 이펙트", MyFx), ("적 경고", EnemyWarn), ("경고 속 플레이어", PlayerOverWarn), ("월드 글자", WorldText), ("화면 덮개", ScreenCover),
        };

        // ---------------- 월드 ----------------
        /// <summary>벽 높이 비율 (u0.18 벽 = 1). 윗면은 그대로, 옆면만 낮춘다</summary>
        public const float WallHeightK = 0.45f;
        /// <summary>벽 블록 이음새 선: 몇 칸에 한 번</summary>
        public const int WallSeamEvery = 4;
        /// <summary>장식 소품 사이 최소 거리(칸) — 방당 최대 3개 정도</summary>
        public const int DecorSpacing = 6;
        /// <summary>u0.20.0 벽 색: 회색으로 가라앉혀 길 모양만 (캐릭터보다 먼저 눈에 들어왔다). 플레이어 앞 반투명은 이 색 × 알파</summary>
        public static readonly Color WallTint = new Color(0.82f, 0.8f, 0.77f, 0.6f);
        /// <summary>u0.20.0 깨지는 물건(항아리·상자) 색: 몬스터만큼 하얗게 튀었다 → 회색, 커서를 대면 원래 색</summary>
        public static readonly Color BreakableTint = new Color(0.8f, 0.79f, 0.77f, 0.9f);
        /// <summary>u0.20.0 플레이어 주변 빛: 화면 가운데에서 LightInner(반지름 비율)부터 어두워져 가장자리(LightOuter)에서 LightAlpha. 색 = 잉크</summary>
        public const float LightInner = 0.3f, LightOuter = 1.0f, LightAlpha = 0.7f;
        /// <summary>장식 소품 색 (회색 톤: 깨지는 소품만 진하게)</summary>
        public static readonly Color DecorTint = new Color(0.8f, 0.8f, 0.8f, 0.85f);
        /// <summary>바닥 연필 균열·얼룩 비율 (천 칸당). 화면당 3~5개</summary>
        public const int FloorMarksPerMille = 15, FloorCracksPerMille = 9;
        /// <summary>플레이어 발밑 원 알파</summary>
        public const float PlayerMarkAlpha = 0.25f;
        /// <summary>기본 줌에서 플레이어 키 / 화면 높이 목표 범위</summary>
        public const float PlayerScreenMin = 0.065f, PlayerScreenMax = 0.075f;   // u0.19.2 9~10% → 6.5~7.5% (너무 가까웠다). 휠로 더 가까이·멀리

        public static Color C(uint c, float a = 1) => Coords.Col(c, a);

        // ---------------- u0.19.2 다크 그런지 UI (사용자 결정: 월드는 흑백 잉크 그대로, UI만 어두운 돌·쇠·낡은 양피지) ----------------
        /// <summary>UI 테마: true = 다크 그런지, false = 종이. 프리팹 색은 Tools/UI/Apply Dark Grunge Look · Apply Paper Look이 굽고, 실행 중 색(등급·리치 텍스트·알림)은 ForUi가 고른다</summary>
        public static readonly bool UiDark = true;
        /// <summary>판넬 단계: 바깥 판넬 · 안쪽 칸 · 더 안쪽 칸 (깊이마다 조금씩 밝게 — 돌판 위 홈)</summary>
        public static readonly uint[] PanelDark = { 0x14110E, 0x1D1915, 0x272119 };
        public const uint DarkEdge = 0x4B3E2B;     // 칸·버튼 테 (어두운 청동)
        public const uint DarkEdgeHi = 0x8C7448;   // 바깥 판넬 테·구분선·호버 (탁한 금)
        public const uint DarkText = 0xD6CAB0;     // 본문 (낡은 양피지)
        public const uint DarkDim = 0x8E8472;      // 흐린 글자 (설명·단위)
        public const uint DarkTitle = 0xC9A462;    // 제목·머리글 (탁한 금)
        public const float DarkShade = 0.62f;      // 화면 덮개 (검정 알파)
        public const string FontSerif = "NotoSerifKR SDF";   // 다크 UI 제목 (세리프)
        /// <summary>실행 중 UI 색 (등급·리치 텍스트·알림): 테마에 맞춰</summary>
        public static Color ForUi(Color c) => UiDark ? OnDark(c) : OnPaper(c);
        /// <summary>UI 등급 색: 다크 = 웹 원래 색(어두운 바탕용), 종이 = 등급 잉크</summary>
        public static Color UiRarity(string key) => UiDark ? Coords.Css(Game.Sim.LootModel.RarityCss(key == "common" ? "normal" : key)) : C(RarityColor(key));
        /// <summary>어느 바탕용 색이든 → 어두운 바탕에서 읽히는 색. 등급 잉크는 원래 등급 색으로, 잉크·어두운 무채색은 양피지 글자로, 어두운 유채색은 밝게</summary>
        public static Color OnDark(Color c)
        {
            uint rgb = (uint)Mathf.RoundToInt(c.r * 255) << 16 | (uint)Mathf.RoundToInt(c.g * 255) << 8 | (uint)Mathf.RoundToInt(c.b * 255);
            foreach (var (css, ink) in RarityPaper) if (ink == rgb) { var r = C(css); r.a = c.a; return r; }
            Color.RGBToHSV(c, out var h, out var s, out var v);
            Color o;
            if (s < 0.28f) o = v < 0.25f ? C(DarkText) : v < 0.55f ? C(DarkDim) : c;
            else if (v < 0.62f) o = Color.HSVToRGB(h, s * 0.85f, 0.85f);
            else o = c;
            o.a = c.a; return o;
        }
        /// <summary>판넬 색 → 다크 (종이 단계 → 돌 단계, 옅은 잉크 덮개 → 검은 덮개). 유채색 채움은 그대로</summary>
        public static Color PanelOnDark(Color c, bool large = false)
        {
            if (c.a <= 0 || IsPanelDark(c)) return c;
            for (int i = 0; i < PanelPaper.Length; i++) { var q = C(PanelPaper[i]); if (Mathf.Abs(q.r - c.r) < 0.01f && Mathf.Abs(q.g - c.g) < 0.01f && Mathf.Abs(q.b - c.b) < 0.01f) return C(PanelDark[i], c.a); }
            Color.RGBToHSV(c, out _, out var s, out var v);
            if (large && c.a < 0.75f && s < 0.3f) return new Color(0, 0, 0, DarkShade);   // 화면 덮개
            if (s < 0.2f && v > 0.8f && c.a >= 0.9f) return C(PanelDark[1], c.a);          // 남은 밝은 종이 칸
            return c;
        }
        public static bool IsPanelDark(Color c)
        {
            foreach (var p in PanelDark) { var q = C(p); if (Mathf.Abs(q.r - c.r) < 0.01f && Mathf.Abs(q.g - c.g) < 0.01f && Mathf.Abs(q.b - c.b) < 0.01f) return true; }
            return false;
        }

        // ---------------- u0.19.2 종이 UI ----------------
        /// <summary>판넬 종이 단계: 바깥 판넬 · 안쪽 칸 · 더 안쪽 칸 (깊이마다 조금씩 진하게)</summary>
        public static readonly uint[] PanelPaper = { 0xF4F1EA, 0xECE7DC, 0xE3DDD0 };
        public const float PanelShadow = 4;      // 판넬 그림자 (아래로, 캔버스 단위)
        public const float PanelWobble = 1.2f;   // 잉크 테 흔들림
        public const float PanelBorder = 2;      // 판넬 잉크 테 (1.5~2px)
        /// <summary>UI 글꼴 = 손글씨(제목·배너·숫자 강조) + 고딕(본문) 두 개만</summary>
        public const string FontHand = "Gaegu SDF", FontGothic = "NotoSansKR SDF";

        /// <summary>어두운 바탕용 색 → 종이 위에서 읽히는 색.
        /// 무채색: 밝으면 잉크, 중간이면 회색1, 어두우면 그대로. 유채색: 밝기를 낮추고 채도를 올려 같은 색상으로.</summary>
        /// <summary>u0.19.2 등급 색(LootModel.RarityCss)은 아래 규칙보다 먼저 등급 잉크로 — 금색·주황 규칙이 레어·유니크 이름을 검게 만들었다</summary>
        static readonly (uint css, uint ink)[] RarityPaper =
        {
            (0xd8d8d8, 0x5A5650), (0x6f8cff, 0x2F5E9E), (0xffe14a, 0xA87A12), (0xc8853c, 0xB0541E), (0xff5ad0, 0x8A2E6E),
            (0xd4af37, 0x8C6A0E), (0xff8c1a, 0x9C4A12),
        };
        public static Color OnPaper(Color c)
        {
            uint rgb = (uint)Mathf.RoundToInt(c.r * 255) << 16 | (uint)Mathf.RoundToInt(c.g * 255) << 8 | (uint)Mathf.RoundToInt(c.b * 255);
            foreach (var (css, ink) in RarityPaper) if (css == rgb) { var r = C(ink); r.a = c.a; return r; }
            Color.RGBToHSV(c, out var h, out var s, out var v);
            Color o;
            if (s < 0.28f) o = v > 0.7f ? C(Ink) : v > 0.45f ? C(Gray1) : c;
            else if (h > 0.07f && h < 0.18f && v > 0.45f) o = C(Ink);   // 금색·베이지 장식 글자(제목·버튼) = 잉크. 색 글자는 등급·원소만
            else if (v > 0.5f) o = Color.HSVToRGB(h, Mathf.Max(s, 0.6f), 0.5f);
            else o = c;
            o.a = c.a; return o;
        }
        /// <summary>어두운 바탕 상자 색 → 종이 (depth = 종이 판넬 안에 몇 번 들어갔나). 반투명 어두운 덮개는 옅은 잉크 덮개로</summary>
        public static Color PanelOnPaper(Color c, int depth, bool large = false)
        {
            Color.RGBToHSV(c, out _, out var s, out var v);
            if (c.a <= 0 || IsPanelPaper(c)) return c;   // 이미 종이면 그대로 (중첩 프리팹이 다른 단계로 덮어쓰지 않게)
            if (v < 0.35f && c.a < 0.75f && large) return C(Ink, Mathf.Min(0.25f, c.a * 0.5f));   // 화면 덮개
            if (v < 0.2f && c.a < 0.3f) return c;   // 아주 옅은 그림자·구분 줄은 그대로
            if (v < 0.35f || (s < 0.3f && v < 0.6f)) return C(PanelPaper[Mathf.Clamp(depth, 0, PanelPaper.Length - 1)], 1);
            return c;   // 유채색 채움(체력·등급 띠)은 그대로
        }
        /// <summary>u0.19.2 판넬 색이 스타일 규칙 값인가 (UI 검사)</summary>
        public static bool IsPanelPaper(Color c)
        {
            foreach (var p in PanelPaper) { var q = C(p); if (Mathf.Abs(q.r - c.r) < 0.01f && Mathf.Abs(q.g - c.g) < 0.01f && Mathf.Abs(q.b - c.b) < 0.01f) return true; }
            return false;
        }
    }
}
