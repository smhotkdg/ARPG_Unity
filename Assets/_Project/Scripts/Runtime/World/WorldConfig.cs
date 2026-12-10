using Game.Core;
// u0.12.0 월드 설정 묶음: Resources/WorldConfig.asset 하나가 등록표·튜닝 에셋·타일 세트·재질을 가리킨다.
// 실제 에셋은 World/WorldPrefabs.asset · Settings/Feel/*.asset · Art/Tiles/TileSet.asset 에 있다 (여기서는 연결만).
// 어떤 칸이 비어 있으면 그 기능은 코드 기본값(= u0.11.0 동작)으로 돈다.
using UnityEngine;

namespace Game.Runtime
{
    [CreateAssetMenu(menuName = "Game/World Config", fileName = "WorldConfig")]
    public class WorldConfig : ScriptableObject
    {
        public WorldPrefabs Prefabs;
        public FeelSettings Feel;
        public AudioMix Audio;
        public HandRigFeel Rig;
        public TileSet Tiles;
        [Tooltip("u0.14.0 그림 스타일: Pixel(도트) / Cartoon(흑백 잉크 낙서풍). 실행 중 전환: F1 → 그림 버튼")] public ArtStyleKind ArtStyle = ArtStyleKind.Cartoon;
        [Tooltip("흰색 번쩍임 재질 (Game/SpriteFlash)")] public Material FlashMaterial;
        [Tooltip("선·메시 연출 재질 (URP 2D 기본 스프라이트 재질)")] public Material SpriteMaterial;
        [Tooltip("가산(ADD) 스프라이트 재질 (Game/SpriteAdd) — FeelSettings.AddBlend")] public Material AddMaterial;
        [Tooltip("u0.15.0 잉크 피해 숫자 손글씨 글꼴 (Gaegu SDF, OFL). 비면 기본 글꼴")] public TMPro.TMP_FontAsset InkFont;
        [Tooltip("1×1 흰 점 (피벗 왼쪽 가운데) — 체력바·라벨 바탕·탄피")] public Sprite WhitePixel;

        [ResetOnPlay] static WorldConfig current;   // 다음 I에서 다시 읽는다
        /// <summary>Resources/WorldConfig (없으면 빈 설정 = 코드 기본값)</summary>
        public static WorldConfig I
        {
            get
            {
                if (current == null) current = Resources.Load<WorldConfig>("WorldConfig");
                if (current == null) { current = CreateInstance<WorldConfig>(); current.name = "WorldConfig (기본값)"; }
                return current;
            }
            set => current = value;
        }

        // 비어 있으면 기본값 인스턴스 (값 = 코드에 있던 상수)
        FeelSettings feelDefault; AudioMix audioDefault; HandRigFeel rigDefault;
        public FeelSettings FeelOrDefault => Feel != null ? Feel : feelDefault != null ? feelDefault : (feelDefault = CreateInstance<FeelSettings>());
        public AudioMix AudioOrDefault => Audio != null ? Audio : audioDefault != null ? audioDefault : (audioDefault = CreateInstance<AudioMix>());
        public HandRigFeel RigOrDefault => Rig != null ? Rig : rigDefault != null ? rigDefault : (rigDefault = CreateInstance<HandRigFeel>());
    }

    /// <summary>짧게 쓰는 길: Tune.Feel.ShakeMul …</summary>
    public static class Tune
    {
        public static FeelSettings Feel => WorldConfig.I.FeelOrDefault;
        public static AudioMix Audio => WorldConfig.I.AudioOrDefault;
        public static HandRigFeel Rig => WorldConfig.I.RigOrDefault;
    }
}
