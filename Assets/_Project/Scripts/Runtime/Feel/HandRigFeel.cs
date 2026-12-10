// u0.12.0 손 리그 연출 (Settings/Feel/HandRigFeel.asset): 반동·궤적·빛·내려놓기·떨어진 무기. 플레이 중에 고치면 바로 반영.
// 자세·동작 키프레임은 Data/handAnims.json (+ Data/Overrides/handAnims.json, Tools/Art/Hand Rig Editor).
using UnityEngine;

namespace Game.Runtime
{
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

        [Header("기타")]
        [Tooltip("무기 내려놓기 부드러움 (handAnims rig.carry.smooth가 없을 때)")] public float CarrySmooth = 14;
        [Tooltip("가슴 위치 기본값 (칩 메타에 없을 때, px)")] public Vector2 ChestDefault = new Vector2(24, 27);
        [Tooltip("죽을 때 떨어진 무기: 미끄러지는 거리(px) · 남아 있는 시간(초)")] public float DropSlidePx = 22, DropLife = 6;
    }
}
