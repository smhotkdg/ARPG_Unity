// u0.12.0 손맛 튜닝 (Settings/Feel/FeelSettings.asset): 카메라·흔들림·히트스톱 배율·번쩍임·피해 숫자·줌 단계·커서.
// 플레이 중에 고치면 바로 반영된다 (코드가 매번 이 값을 읽는다). 기본값 = u0.11.0 코드에 박혀 있던 값 그대로.
// 게임 규칙 수치(피해·쿨다운·흔들림 세기 표 fx.json 등)는 여기 없다 — Data/*.json.
using UnityEngine;

namespace Game.Runtime
{
    [CreateAssetMenu(menuName = "Game/Feel Settings", fileName = "FeelSettings")]
    public class FeelSettings : ScriptableObject
    {
        [Header("카메라")]
        [Tooltip("따라가기: 60fps 한 프레임에 남은 거리의 몇 배를 줄이나 (웹 lerp 0.14)")] public float FollowLerp = 0.14f;
        [Tooltip("커서 쪽 앞당기기 최대 (웹 px)")] public Vector2 LookAhead = new Vector2(90, 55);
        [Tooltip("앞당기기 속도 (초당)")] public float LookAheadSpeed = 5;
        [Tooltip("화면 크기 단계 (Pixel Perfect 기준 해상도): 0 = 보통, 1 = 크게")] public Vector2Int[] ZoomLevels = { new Vector2Int(960, 540), new Vector2Int(640, 360) };
        [Tooltip("u0.14.0 자유 배율 (Pixel Perfect 끔 — 카툰): 단계별 확대 배율. 1 = 세로 540 웹 px가 화면에 들어온다. u0.19.0 기본(0번) = 플레이어 키가 화면 높이의 9~10% (VisualRuleTests)")] public float[] FreeZoom = { 0.72f, 1.06f };   // u0.19.2 플레이 점검: 너무 가까웠다 → 0.955에서 0.72 (플레이어 키 약 7%)
        [Tooltip("u0.19.2 휠 줌: 단계 배율에 곱하는 값의 범위와 한 칸 크기 (1 = 단계 그대로). 작을수록 멀리")] public float WheelZoomMin = 0.7f, WheelZoomMax = 1.6f, WheelZoomStep = 0.1f;
        [Tooltip("자유 배율이 바뀔 때 부드럽게 따라가는 속도 (초당)")] public float FreeZoomLerp = 8;

        [Header("흔들림")]
        [Tooltip("흔들림 세기 배율 (fx.json 세기 × 설정 단계 × 이 값)")] public float ShakeMul = 1;
        [Tooltip("흔들림 감쇠: 0 = 끝까지 같은 세기(웹과 같음), 1 = 끝에서 0까지 줄어듦")] [Range(0, 1)] public float ShakeDecay = 0;

        [Header("타격")]
        [Tooltip("히트스톱 길이 배율 (1 = 그대로, 0 = 끔). 화면 손맛용 — 봇·테스트는 늘 1")] public float HitstopScale = 1;
        [Tooltip("흰 번쩍임 기본 길이 (ms)")] public float FlashMs = 110;
        [Tooltip("화면 번쩍임 최소 길이 (초)")] public float ScreenFlashMin = 0.01f;

        [Header("피해 숫자")]
        public float NumberSize = 22;
        public float CritSize = 36;
        public float ReactionSize = 32;
        [Tooltip("떠오르는 높이 (px): 보통 / 큰 숫자")] public float NumberRise = 38, BigRise = 52;
        [Tooltip("사라지는 시간 (초): 보통 / 큰 숫자")] public float NumberDur = 0.7f, BigDur = 0.9f;
        [Tooltip("큰 숫자가 움직이기 전 멈춤 (초)")] public float BigDelay = 0.12f;
        [Tooltip("처음 x 흩어짐 (px, 정수 ±)")] public int NumberJitter = 10;
        [Tooltip("옆으로 흐르는 거리 (px, 정수 ±)")] public int NumberDrift = 14;
        public Color NumberColor = Color.white;
        public Color CritColor = new Color(0xff / 255f, 0xe1 / 255f, 0x4a / 255f);
        [Tooltip("플레이어가 맞은 숫자")] public Color HurtColor = new Color(0xff / 255f, 0x40 / 255f, 0x40 / 255f);

        [Header("커서")]
        [Tooltip("몬스터·아이템·문 위에서 커서 모양을 바꾼다")] public bool CursorReact = true;

        [Header("u0.13.0 연출 켜고 끄기")]
        [Tooltip("경고 장판·포탈·번쩍임을 가산(ADD)으로 밝게 겹친다. 끄면 일반 알파")] public bool AddBlend = true;
        [Tooltip("줌 펀치 (최종 화면을 순간 확대). 설정의 '줌 연출'도 켜져 있어야 한다. u0.14.0부터 기본 켬 (카툰은 자유 배율이라 도트가 깨지지 않는다)")] public bool ZoomPunch = true;
        [Tooltip("줌 펀치 세기 배율 (fx.json zoomScale × 이 값)")] public float ZoomPunchMul = 1;

        [Header("u0.14.0 카툰 몬스터")]
        [Tooltip("이동할 때 위아래로 튀는 높이 (px)")] public float MonsterBouncePx = 3;
        [Tooltip("튀는 빠르기 (초당 번)")] public float MonsterBounceHz = 4;
        [Tooltip("공격 직전 늘어나기 (세로 배율 +)")] public float MonsterWindupStretch = 0.14f;
        [Tooltip("사망: 작아지며 사라지는 시간 (초)")] public float MonsterPoofSec = 0.28f;
        [Tooltip("이동 프레임 바꾸는 간격 (초)")] public float MonsterStepSec = 0.16f;
        [Tooltip("u0.19.2 맞았을 때 피격 그림(<id>_<dir>_hit)을 보이는 시간 (초)")] public float MonsterHitFrameSec = 0.16f;
        [Tooltip("u0.19.2 사망 그림: 쓰러지는 그림(death_0) 시간 (초)")] public float MonsterDeathFrameSec = 0.14f;
        [Tooltip("u0.19.2 사망 그림: 누운 그림(death_1)까지 합친 전체 시간 (초, 끝 40%에서 흐려진다)")] public float MonsterDeathSec = 0.9f;
    }
}
