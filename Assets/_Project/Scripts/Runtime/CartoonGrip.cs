// u0.16.1 카툰 손 쥐기 규칙 (소울나이트·엔터 더 건전 방식: 주먹이 손잡이를 감싼다).
//   카툰 손 그림 = 옆에서 본 오른손(엄지 위, 손가락 오른쪽). 무기를 들면 hand_fist를 쥐는 점(grip·support) 가운데에 두고
//   무기 각도로 같이 돌린다. 무기가 왼쪽 반원(90°~270°)을 향하면 y배율 −1로 엄지가 늘 위에 오게 한다 (flipX와 섞지 않는다 — 이중 반전 금지).
//   손은 늘 자기 무기보다 위에 그린다(몸 앞·뒤 규칙은 그대로, 그 안에서 무기 → 손).
// 엔진 값 계산만 (HandRigView·테스트가 같이 쓴다).
using System;
using UnityEngine;

namespace Game.Runtime
{
    public static class CartoonGrip
    {
        /// <summary>무기가 왼쪽 반원을 향하나 (Phaser 각도, 시계 방향 +, y 아래 +)</summary>
        public static bool LeftHalf(double phaserDeg) => Math.Cos(phaserDeg * Math.PI / 180) < -1e-9;

        /// <summary>엄지가 가리키는 화면 방향 (y 아래 +). 그림 안 엄지 = 위(0,−1), y배율 flipY면 (0,+1), 그다음 각도만큼 돈다</summary>
        public static Vector2 ThumbDir(double phaserDeg, bool flipY)
        {
            double a = phaserDeg * Math.PI / 180, lx = 0, ly = flipY ? 1 : -1;
            return new Vector2((float)(lx * Math.Cos(a) - ly * Math.Sin(a)), (float)(lx * Math.Sin(a) + ly * Math.Cos(a)));
        }

        /// <summary>그리는 순서 (SortingGroup 안, 몸 = 0). 앞: 무기 3 · 빛 4 · 보조구 5 · 보조 손 6 · 주 손 7 / 뒤: 무기 −5 · 보조구 −4 · 빛 −3 · 보조 손 −2 · 주 손 −1.
        /// 손은 앞·뒤 모두 자기 무기 위. u0.16.2 몸 바로 위 1·2 = 얼굴 가리개·표정, 머플러 꼬리 −6</summary>
        public static (int weapon, int glow, int offImg, int offHand, int mainHand) Order(bool front)
            => front ? (3, 4, 5, 6, 7) : (-5, -3, -4, -2, -1);
        public const int FaceMaskOrder = 1, FaceOrder = 2, ScarfOrder = -6;

        /// <summary>손 그림 배율: 몸통 높이(px) × 비율 ÷ 손 그림 높이(px)</summary>
        public static float HandScale(double bodyHeightPx, double ratio, Sprite hand)
        {
            if (hand == null) return 1;
            var hpx = hand.bounds.size.y * Coords.PPU;
            return hpx <= 0.01 ? 1 : (float)(bodyHeightPx * ratio / hpx);
        }
    }
}
