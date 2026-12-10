// u0.12.0 손 리그 연출 (Settings/Feel/HandRigFeel.asset): 반동·궤적·빛·내려놓기·떨어진 무기. 플레이 중에 고치면 바로 반영.
// 자세·동작 키프레임은 Data/handAnims.json (+ Data/Overrides/handAnims.json, Tools/Art/Hand Rig Editor).
using UnityEngine;

namespace Game.Runtime
{
    public enum ScarfMode { Auto, On, Off }

    [CreateAssetMenu(menuName = "Game/Hand Rig Feel", fileName = "HandRigFeel")]
    public class HandRigFeel : ScriptableObject
    {
        [Header("사격 반동")]
        [Tooltip("반동이 사라지는 시간 (초)")] public float RecoilSec = 0.09f;
        [Tooltip("반동 각도 (도)")] public float RecoilDeg = 8;

        [Header("무기 궤적")]
        [Tooltip("한 프레임 사이를 몇 점으로 나누나")] public int TrailSamples = 6;
        public float TrailOuterWidth = 1.6f, TrailCoreWidth = 0.5f;
        public float TrailOuterAlpha = 0.85f, TrailCoreAlpha = 0.9f;
        [Tooltip("fx.json weaponTrail에 무기가 없을 때")] public Color TrailDefaultColor = new Color(0xff / 255f, 0xf0 / 255f, 0xd0 / 255f);
        public float TrailDefaultWidth = 2;

        [Header("무기 끝 빛 (우클릭 차지)")]
        public Color GlowColor = new Color(0xff / 255f, 0xd2 / 255f, 0x7a / 255f);
        public float GlowAlpha = 0.5f, GlowAlphaPerStage = 0.12f;
        public float GlowScale = 0.25f, GlowScalePerStage = 0.12f;

        [Header("u0.14.0 카툰 몸 (그림 스타일 Cartoon일 때만)")]
        [Tooltip("걸을 때 위아래로 튀는 높이 (px)")] public float CartoonBouncePx = 2.5f;
        [Tooltip("걸을 때 튈 때마다 늘어나는 정도 (세로 배율 +)")] public float CartoonStepStretch = 0.05f;
        [Tooltip("멈출 때 찌그러짐 (세로 배율 −)")] public float CartoonStopSquash = 0.12f;
        [Tooltip("공격할 때 늘어남 (세로 배율 +)")] public float CartoonAttackStretch = 0.10f;
        [Tooltip("찌그러짐이 돌아오는 용수철 세기 / 감쇠")] public float CartoonSpring = 180, CartoonDamping = 14;
        [Tooltip("걸음 프레임 시간 (초) — 걸음 A·B를 번갈아")] public float CartoonStepSec = 0.14f;

        [Header("u0.16.1 카툰 손")]
        [Tooltip("손 크기 = 몸통 높이 × 이 비율 (주먹·편 손 모두)"), Range(0.08f, 0.5f)] public float CartoonHandScale = 0.24f;

        [Header("u0.16.2 카툰 몸통 프레임")]
        [Tooltip("몸통 월드 키(유닛, 기준 = s 대기 0번 프레임). 0 = 자동(도트 칩 키 × 새 그림 세로/가로 비율 반영). 충돌 크기(Sim)는 그대로")] public float CartoonBodyHeight = 0;
        [Tooltip("걷기: 이만큼(px) 움직일 때마다 다음 프레임 — 프레임이 많아도 느려 보이지 않게")] public float CartoonStridePx = 7;
        [Tooltip("대기 프레임 순환 속도 (fps, 대기 칸이 2개 이상일 때). 0 = 클립 fps")] public float CartoonIdleFps = 0;
        [Tooltip("멈출 때 양발이 붙은 프레임을 거쳐 대기로 돌아가는 시간 (초)")] public float CartoonSettleSec = 0.08f;
        [Tooltip("공격할 때 몸통 공격 프레임(attack 클립)을 쓴다")] public bool CartoonAttackFrames = true;

        [Header("u0.16.2 표정")]
        [Tooltip("표정 그림(face_*)이 있으면 몸통 얼굴을 덮어쓴다")] public bool FacesEnabled = true;
        [Tooltip("옆(e) 방향 표정 가로 배율")] public float FaceSideSquash = 0.62f;

        [Header("u0.16.2 빨간 머플러 꼬리 (월드 색 규칙의 유일한 예외)")]
        [Tooltip("Auto = 몸통 그림에 빨간 픽셀이 있을 때만")] public ScarfMode Scarf = ScarfMode.Auto;
        [Tooltip("꼬리 마디 수 (2~3)"), Range(2, 4)] public int ScarfSegments = 3;
        [Tooltip("마디 길이 (px)")] public float ScarfSegmentPx = 3.5f;
        [Tooltip("굵기 (px, 시작 → 끝)")] public float ScarfWidthPx = 5f, ScarfTipWidthPx = 2.5f;
        [Tooltip("이동 반대로 늘어지는 정도 · 대시·넉백 휘날림 배율")] public float ScarfDrag = 0.8f, ScarfDashGust = 2.4f;
        [Tooltip("용수철 세기 / 감쇠")] public float ScarfSpring = 60, ScarfDamping = 9;
        public Color ScarfColor = new Color(0.86f, 0.13f, 0.14f);

        [Header("u0.17.0 무기 계열별 공격 과장 (카툰 무기)")]
        [Tooltip("과장 켜기")] public bool Exaggerate = true;
        [Tooltip("휘두르기: 호 각도 배율 · 넘기는 순간 길이 방향 늘림 · 끝에서 멈춤(초)")] public float SwingArcMul = 1.3f, SwingSmear = 1.15f, SwingHoldSec = 0.05f;
        [Tooltip("내려찍기: 높이 드는 각도(°, 맞기 전) · 맞는 순간 무기 세로 배율 · 몸 찌그러짐")] public float SlamLiftDeg = 35, SlamWeaponSquash = 0.8f, SlamBodySquash = 0.22f;
        [Tooltip("찌르기: 뒤로 당기기(px, 맞기 전) · 뻗을 때 길이 배율")] public float ThrustPullPx = 5, ThrustStretch = 1.2f;
        [Tooltip("총기: 반동 각도 배율 · 큰 총(양손)일 때 몸이 뒤로 밀리는 거리(px)")] public float GunKickMul = 1.6f, GunBodyPushPx = 3;
        [Tooltip("무기를 바꾸면 손에서 '뿅' (초 · 최대 배율)")] public float SwapPopSec = 0.15f, SwapPopScale = 1.35f;

        [Header("기타")]
        [Tooltip("무기 내려놓기 부드러움 (handAnims rig.carry.smooth가 없을 때)")] public float CarrySmooth = 14;
        [Tooltip("가슴 위치 기본값 (칩 메타에 없을 때, px)")] public Vector2 ChestDefault = new Vector2(24, 27);
        [Tooltip("죽을 때 떨어진 무기: 미끄러지는 거리(px) · 남아 있는 시간(초)")] public float DropSlidePx = 22, DropLife = 6;
    }
}
