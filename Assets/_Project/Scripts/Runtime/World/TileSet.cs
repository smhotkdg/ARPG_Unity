// u0.12.0 바이옴별 바닥·벽 타일 (Art/Tiles/TileSet.asset). MapView가 여기서 꺼낸다.
// 바닥 타일은 칸마다 정해진 순서(웹과 같은 식)로 고른다 — 목록 길이를 바꾸면 무늬가 바뀐다.
// 칸이 비어 있으면 코드 그림(ArtLib)으로 만든다 (= u0.11.0). 타일 팔레트: Art/Tiles/Palette.prefab (Tile Palette 창).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Runtime
{
    [CreateAssetMenu(menuName = "Game/Tile Set", fileName = "TileSet")]
    public class TileSet : ScriptableObject
    {
        [Serializable]
        public class Biome
        {
            [Tooltip("depths.json 바이옴 순서 (0 = 지하 1층)")] public int Index;
            public string Name;
            [Tooltip("바닥 타일 (보통 4개)")] public List<TileBase> Floors = new List<TileBase>();
            [Tooltip("벽 그림 (칸마다 스프라이트 — 앞 벽 반투명 때문에 타일이 아니다)")] public Sprite Wall;
            [Header("u0.14.0 카툰 (비면 코드 그림: 종이 칸·잉크 벽)")]
            [Tooltip("카툰 바닥 타일 (경계선 없는 종이 칸)")] public List<TileBase> CartoonFloors = new List<TileBase>();
            [Tooltip("카툰 벽 그림 (흰 면 + 검은 펜 외곽선 + 회색 빗금)")] public Sprite CartoonWall;
        }
        public List<Biome> Biomes = new List<Biome>();

        public Biome Get(int index)
        {
            foreach (var b in Biomes) if (b != null && b.Index == index) return b;
            return null;
        }
    }
}
