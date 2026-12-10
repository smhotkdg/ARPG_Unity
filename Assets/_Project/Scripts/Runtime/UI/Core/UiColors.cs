// 데이터 색 · 커서만 담는 테마 (모양 색은 프리팹이 가진다). UiRoot 프리팹이 참조하면 켜진다.
using System;
using Game.Core;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.UI
{
    [CreateAssetMenu(menuName = "Game/UI Colors", fileName = "UiColors")]
    public class UiColors : ScriptableObject
    {
        [Serializable] public class Pair { public string Key; public Color Color = Color.white; }
        [Tooltip("희귀도 색 덮어쓰기 (normal·magic·rare·unique·runeword·rune·consumable…). 비우면 데이터(웹) 색")]
        public List<Pair> Rarity = new List<Pair>();
        [Serializable] public class CursorPair { public string Key; public Texture2D Texture; public Vector2 Hotspot; }
        [Tooltip("커서 그림 덮어쓰기 (default·attack·item·interact). 비우면 코드 그림")]
        public List<CursorPair> Cursors = new List<CursorPair>();
        [KeepOnPlay("에셋 참조(플레이를 멈춰도 남음). UiRoot.Awake가 다시 넣는다")] public static UiColors Current;

        /// <summary>희귀도 키 → 색 (덮어쓰기 없으면 웹 색)</summary>
        public static Color RarityColor(string key)
        {
            if (Current != null) foreach (var p in Current.Rarity) if (p.Key == key) return p.Color;
            return Coords.Css(Game.Sim.LootModel.RarityCss(key));
        }
        /// <summary>커서 덮어쓰기 (없으면 null)</summary>
        public static CursorPair Cursor(string key)
        {
            if (Current != null) foreach (var c in Current.Cursors) if (c.Key == key && c.Texture) return c;
            return null;
        }
        public static string RarityHex(string key) => "#" + ColorUtility.ToHtmlStringRGB(RarityColor(key));
    }
}
