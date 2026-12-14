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
        public const int WorldText = 31600;                   // 월드 글자 (피해 숫자·라벨·이름)
        public const int ScreenCover = 32600;                 // 화면 덮개(번쩍임·낙서 번짐)
        /// <summary>스타일 규칙 순서 그대로 (테스트가 오름차순인지 본다)</summary>
        public static readonly (string name, int order)[] Layers =
        {
            ("바깥", Outside), ("바닥 번짐", FloorEdge), ("바닥", Floor), ("바닥 장식·얼룩", FloorDecal), ("발밑 원", PlayerMark),
            ("벽·개체", EntityMin), ("내 이펙트", MyFx), ("적 경고", EnemyWarn), ("월드 글자", WorldText), ("화면 덮개", ScreenCover),
        };

        // ---------------- 월드 ----------------
        /// <summary>벽 높이 비율 (u0.18 벽 = 1). 윗면은 그대로, 옆면만 낮춘다</summary>
        public const float WallHeightK = 0.45f;
        /// <summary>벽 블록 이음새 선: 몇 칸에 한 번</summary>
        public const int WallSeamEvery = 4;
        /// <summary>장식 소품 사이 최소 거리(칸) — 방당 최대 3개 정도</summary>
        public const int DecorSpacing = 6;
        /// <summary>장식 소품 색 (회색 톤: 깨지는 소품만 진하게)</summary>
        public static readonly Color DecorTint = new Color(0.8f, 0.8f, 0.8f, 0.85f);
        /// <summary>바닥 연필 균열·얼룩 비율 (천 칸당). 화면당 3~5개</summary>
        public const int FloorMarksPerMille = 15, FloorCracksPerMille = 9;
        /// <summary>플레이어 발밑 원 알파</summary>
        public const float PlayerMarkAlpha = 0.25f;
        /// <summary>기본 줌에서 플레이어 키 / 화면 높이 목표 범위</summary>
        public const float PlayerScreenMin = 0.09f, PlayerScreenMax = 0.10f;

        public static Color C(uint c, float a = 1) => Coords.Col(c, a);
    }
}
