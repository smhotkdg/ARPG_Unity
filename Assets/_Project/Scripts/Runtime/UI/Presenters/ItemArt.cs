// 아이템 그림 데이터 (Game.Art.Icons → Texture2D) + 아이템 칸 위젯에 넘길 값(문양 글자·각인 홈·고대 주문 선·잠금).
// 웹 ItemIcons/SocketOverlay와 같은 계산. 그리기(위치·크기 적용)는 ItemCellView가 한다.
using System.Collections.Generic;
using Game.Art;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime.UI
{
    public struct IconGlyph { public string Text; public Vector2 Pos; public float Size; public Color Color; public bool Bold; }
    public class SocketData { public Vector2 Pos; public float D; public string Glyph; public Color Border; public bool Full; }
    public class ItemCellData
    {
        public Texture Icon; public int W = 1, H = 1; public float Cell = ItemArt.CELL;
        public Color Rarity = Color.white; public bool RwGlow, Locked, SocketsOnHover;
        public List<IconGlyph> Glyphs = new List<IconGlyph>();
        public List<SocketData> Sockets = new List<SocketData>();
        public List<Vector2> RwLine;
    }
    public class ChoiceCardData { public string Glyph, Cat, Title, CardName, Tag, Desc, Cost, Key, Kind; public Color IconColor; public bool Synergy; public Sprite Icon; public Sprite NewBadge; public Sprite Head; }
    public struct MapIconData { public string Shape; public Vector2 Pos; public float Size; public Color Color; }

    public static class ItemArt
    {
        /// <summary>u0.19.2 빈 장비 칸 실루엣 (Art/Cartoon/ui/ui_slot_*). 카툰이 아니거나 그림이 없으면 null</summary>
        public static Sprite SlotGhost(string slot)
        {
            if (!ArtLib.IsCartoon) return null;
            var key = slot switch { "weapon" => "machete", "helm" => "helmet", "armor" => "jacket", "shield" => "satchel", "ring1" => "ring", "ring2" => "ring", _ => slot };
            return ArtLib.CartoonSpritePpu("ui_slot_" + key, 100);
        }
        public const int CELL = Icons.CELL;
        [ResetOnPlay] static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        public static Texture2D Texture(Item item)
        {
            // u0.16.0 유물: Art/Overrides/relic_<id>.png 가 있으면 그것 (없으면 바탕 아이템 그림)
            if (item is EquipItem eq && Items.IsRelic(eq)) { var ov = ArtLib.OverrideTexture(GameData.GetUnique(eq.UniqueId).Art); if (ov != null) return ov; }
            // u0.17.2 카툰 아이콘 (사용자 시트 · 무기 자동 · 석판 합성 · 등급 테두리). 없으면 코드 아이콘
            var ct = CartoonIcons.Texture(item); if (ct != null) return ct;
            var art = Icons.Of(item);
            if (UnityCache.CacheGet(tex, art.Key, out var t) && t != null) return t;
            t = new Texture2D(art.Canvas.W, art.Canvas.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "icon_" + art.Key };
            t.LoadRawTextureData(art.Canvas.ToBytes(flipY: true)); t.Apply();
            tex[art.Key] = t;
            return t;
        }
        [ResetOnPlay] static readonly Dictionary<Texture2D, Texture2D> sil = new Dictionary<Texture2D, Texture2D>();
        /// <summary>u0.17.0 도감 실루엣: 같은 모양을 어두운 단색으로</summary>
        public static Texture2D Silhouette(Texture2D src)
        {
            if (src == null) return null;
            if (UnityCache.CacheGet(sil, src, out var t) && t != null) return t;
            var px = src.GetPixels32();
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(40, 34, 30, (byte)(px[i].a > 20 ? 230 : 0));
            t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { filterMode = src.filterMode, wrapMode = TextureWrapMode.Clamp, name = src.name + "_sil" };
            t.SetPixels32(px); t.Apply();
            sil[src] = t; return t;
        }
        [ResetOnPlay] static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        /// <summary>바닥 아이템용 (1px = 웹 1px)</summary>
        public static Sprite Sprite(Item item)
        {
            var t = Texture(item);
            var key = t.name + "|" + t.width + "x" + t.height + "|" + Items.ItemColorKey(item);
            if (UnityCache.CacheGet(sprites, key, out var sp) && sp != null) return sp;
            // 1px = 웹 1px: 칸 수 × CELL 폭에 맞춘다 (카툰 아이콘은 해상도가 크다)
            var (w, _) = Items.ItemSize(item);
            sp = UnityEngine.Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), (float)Coords.PPU * t.width / (float)(w * CELL));
            sprites[key] = sp; return sp;
        }
        static readonly Dictionary<string, string> TIER_BORDER = new Dictionary<string, string> { ["lesser"] = "#d8b070", ["middle"] = "#40c8c0", ["greater"] = "#b080ff" };

        /// <summary>칸 그림 값 (px = 1칸 픽셀, 웹 단위)</summary>
        public static ItemCellData Cell(Item item, float px = CELL, bool sockets = true, Settings settings = null)
        {
            var (w, h) = Items.ItemSize(item);
            var art = Icons.Of(item);
            var icon = Texture(item);
            var d = new ItemCellData { Icon = icon, W = w, H = h, Cell = px, Rarity = UiColors.RarityColor(Items.ItemColorKey(item)), Locked = item.Locked == true };
            var codeArt = icon == null || icon.name == "icon_" + art.Key;   // 카툰 아이콘이면 코드 아이콘의 글자(룬 문양 등)는 얹지 않는다
            if (codeArt) foreach (var t in art.Texts)
            {
                var size = (float)t.Size;
                // 웹: 기준선 middle이면 글자 가운데, 아니면 아래 기준 (칸 단위 px, 위 0) → 글자 상자 중심
                var cy = t.Baseline == "middle" ? (float)t.Y : (float)t.Y - size * 0.4f;
                d.Glyphs.Add(new IconGlyph { Text = t.Text, Pos = new Vector2((float)t.X, cy), Size = size, Color = new Color(t.Color.R, t.Color.G, t.Color.B, t.Color.A), Bold = t.Bold });
            }
            if (item is EquipItem e)
            {
                d.RwGlow = e.Runeword != null;
                if (sockets && e.Sockets > 0)
                {
                    var pos = SocketLayout.SocketPositions(w, h, e.Sockets); var dia = (float)SocketLayout.SocketDiameter(w, h, e.Sockets) * CELL;
                    for (int i = 0; i < pos.Count; i++)
                    {
                        var sd = new SocketData { Pos = new Vector2((float)pos[i].X * CELL, (float)pos[i].Y * CELL), D = dia, Full = i < e.Socketed.Count };
                        if (sd.Full) { var rd = GameData.GetRune(e.Socketed[i]); sd.Glyph = rd.Glyph; sd.Border = Coords.Css(rd.Tier != null && TIER_BORDER.TryGetValue(rd.Tier, out var c) ? c : "#d8b070"); }
                        d.Sockets.Add(sd);
                    }
                    if (e.Runeword != null && pos.Count > 1) { d.RwLine = new List<Vector2>(); foreach (var p in pos) d.RwLine.Add(new Vector2((float)p.X * CELL, (float)p.Y * CELL)); }
                    d.SocketsOnHover = settings?.SocketDisplay == "hover";
                }
            }
            return d;
        }
        /// <summary>작은 목록용: ●○</summary>
        public static string SocketDots(Item item) => item is EquipItem e && e.Sockets > 0 ? " <color=#c8bfa8>" + new string('●', e.Socketed.Count) + new string('○', e.Sockets - e.Socketed.Count) + "</color>" : "";
    }
}
