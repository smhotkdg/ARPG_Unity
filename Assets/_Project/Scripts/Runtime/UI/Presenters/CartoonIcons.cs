// u0.17.2 카툰 아이템 아이콘: 사용자 아이콘 시트(Process Cartoon Sources → Art/Cartoon/icons/) + 무기 그림 자동 + 석판 합성 + 등급 테두리.
//   찾는 순서 (카툰일 때만 — 도트는 지금까지의 코드 아이콘):
//     룬          tablet_<등급> + glyph_<룬 id>  → 석판 합성
//     소모품      icon_cons_<cid> (봉인 석관 = icon_cons_chest<1~3>)
//     유물 무기    relic_<유니크 id> (무기 그림)  → 자동(무기)       유물 장비   icon_relic_<유니크 id> (끝 _a·_b 빼고 한 번 더) → icon_<유니크 id> (u0.18.1)
//     유니크      icon_u_<유니크 id> → (무기면) 바탕 무기 그림 자동
//     무기 바탕    wpn_<바탕 id> → 칸에 맞게 돌려 넣기 (자동(무기))     그 밖 바탕  icon_<바탕 id>
//   없으면 null → ItemArt가 코드 아이콘(대체)을 쓴다. 등급 테두리: 일반·소켓·룬·소모품이 아니면 그림 둘레에 등급 색.
using System.Collections.Generic;
using Game.Art;
using Game.Core;
using UnityEngine;

namespace Game.Runtime.UI
{
    public static class CartoonIcons
    {
        /// <summary>1칸 = 이 픽셀 (UI 1칸 51px의 2.5배 — 4K에서도 선명)</summary>
        public const int CELL_PX = 128;
        public const int OUTLINE_PX = 4;

        public struct Source { public string Kind, Key, Key2; public override string ToString() => Key2 != null ? $"{Kind} {Key}+{Key2}" : $"{Kind} {Key}"; }

        /// <summary>이 아이템 아이콘의 출처: Kind = 그림 · 자동(무기) · 석판 합성 · 대체(코드 아이콘)</summary>
        public static Source Resolve(Item item)
        {
            if (item is RuneItem r)
            {
                var d = GameData.GetRune(r.RuneId); var t = "tablet_" + (d.Tier ?? "lesser"); var g = "glyph_" + r.RuneId;
                return ArtLib.HasCartoon(t) && ArtLib.HasCartoon(g) ? new Source { Kind = "석판 합성", Key = t, Key2 = g } : Fallback(Icons.IconKey(item));
            }
            if (item is ConsumableItem ci)
            {
                var k = ci.Cid == "sealed_chest" ? "icon_cons_chest" + Mathf.Clamp((int)(ci.Tier ?? 1), 1, 3) : "icon_cons_" + ci.Cid;
                return ArtLib.HasCartoon(k) ? new Source { Kind = "그림", Key = k } : Fallback(Icons.IconKey(item));
            }
            var e = (EquipItem)item;
            var b = GameData.GetBase(e.BaseId);
            var weapon = b.Slot == "weapon";
            if (!string.IsNullOrEmpty(e.UniqueId))
            {
                if (Items.IsRelic(e))
                {
                    if (weapon && ArtLib.HasCartoon("relic_" + e.UniqueId)) return new Source { Kind = "자동(무기)", Key = "relic_" + e.UniqueId };
                    var rk = "icon_relic_" + e.UniqueId;
                    if (ArtLib.HasCartoon(rk)) return new Source { Kind = "그림", Key = rk };
                    var trim = TrimPair(rk); if (trim != null && ArtLib.HasCartoon(trim)) return new Source { Kind = "그림", Key = trim };
                    var ik = "icon_" + e.UniqueId;   // u0.18.1 uniques_c 시트 (유물 장비 8, 키 icon_<id>)
                    if (!weapon && ArtLib.HasCartoon(ik)) return new Source { Kind = "그림", Key = ik };
                }
                var uk = "icon_u_" + e.UniqueId;
                if (ArtLib.HasCartoon(uk)) return new Source { Kind = "그림", Key = uk };
            }
            if (weapon) return ArtLib.HasCartoon("wpn_" + e.BaseId) ? new Source { Kind = "자동(무기)", Key = "wpn_" + e.BaseId } : Fallback(Icons.IconKey(item));
            var bk = "icon_" + e.BaseId;
            return ArtLib.HasCartoon(bk) ? new Source { Kind = "그림", Key = bk } : Fallback(Icons.IconKey(item));
        }
        /// <summary>모든 아이콘 경우 (분류, 이름, 아이템): 바탕 전부 · 유니크·유물 · 석판 24 · 소모품. 상태 표·스크린샷·테스트가 쓴다</summary>
        public static List<(string group, string label, Item item)> Catalog()
        {
            var l = new List<(string, string, Item)>();
            foreach (var b in GameData.BASES) l.Add((b.Slot == "weapon" ? "무기 바탕" : "장비 바탕", b.Id, Items.CreateItem(b.Id)));
            foreach (var u in GameData.UNIQUES)
            {
                var it = Items.CreateItem(u.Base, "unique"); it.UniqueId = u.Id;
                l.Add((u.Relic == true ? "유물" : "유니크", u.Id, it));
            }
            foreach (var r in GameData.RUNES) l.Add(("석판", r.Id, Items.CreateRune(r.Id)));
            foreach (var kv in GameData.ECONOMY.Consumables)
            {
                if (kv.Key == "sealed_chest") for (int t = 1; t <= 3; t++) l.Add(("소모품", kv.Key + "_" + t, Items.CreateConsumable(kv.Key, t)));
                else l.Add(("소모품", kv.Key, Items.CreateConsumable(kv.Key)));
            }
            return l;
        }
        static Source Fallback(string key) => new Source { Kind = "대체", Key = key };
        /// <summary>twin_ring_a → twin_ring (짝 유물이 한 그림을 같이 쓴다)</summary>
        public static string TrimPair(string k) => k.EndsWith("_a") || k.EndsWith("_b") ? k.Substring(0, k.Length - 2) : null;

        static readonly Dictionary<string, byte[]> TABLET_INK = new Dictionary<string, byte[]>
        {
            ["lesser"] = new byte[] { 176, 92, 26 }, ["middle"] = new byte[] { 24, 140, 132 }, ["greater"] = new byte[] { 122, 64, 196 },
        };
        /// <summary>테두리가 없는 색 키 (흑백 그대로)</summary>
        static bool Plain(string colorKey) => colorKey == "normal" || colorKey == "socket" || colorKey == "rune" || colorKey == "consumable";

        [ResetOnPlay] static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        /// <summary>카툰 아이콘 텍스처 (카툰이 아니거나 그림이 없으면 null)</summary>
        public static Texture2D Texture(Item item)
        {
            if (!ArtLib.IsCartoon) return null;
            var src = Resolve(item);
            if (src.Kind == "대체") return null;
            var (w, h) = Items.ItemSize(item);
            var colorKey = Items.ItemColorKey(item);
            var ck = $"{src.Key}|{src.Key2}|{w}x{h}|{(Plain(colorKey) ? "" : colorKey)}";
            if (UnityCache.CacheGet(cache, ck, out var t) && t != null) return t;
            var img = Build(item, src, w, h, colorKey);
            if (img == null) return null;
            t = new Texture2D(img.W, img.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "cicon_" + src.Key };
            t.LoadRawTextureData(img.ToBottomUp()); t.Apply(false, true);
            cache[ck] = t; return t;
        }

        /// <summary>합성 (픽셀) — 테스트·도구도 쓴다</summary>
        public static Img Build(Item item, Source src, int w, int h, string colorKey)
        {
            int W = w * CELL_PX, H = h * CELL_PX;
            Img img;
            switch (src.Kind)
            {
                case "석판 합성":
                    var tier = src.Key.Substring("tablet_".Length);
                    img = IconCompose.Tablet(ArtLib.CartoonImage(src.Key), ArtLib.CartoonImage(src.Key2), TABLET_INK.TryGetValue(tier, out var ink) ? ink : TABLET_INK["lesser"], W, H);
                    break;
                case "자동(무기)":
                    var wi = ArtLib.CartoonImage(src.Key); if (wi == null) return null;
                    img = IconCompose.Weapon(wi, W, H, w, h);
                    break;
                default:
                    var pi = ArtLib.CartoonImage(src.Key); if (pi == null) return null;
                    img = IconCompose.Fit(pi, W, H, w * h == 1 ? 0.07 : 0.06);
                    break;
            }
            if (!Plain(colorKey))
            {
                var c = UiColors.RarityColor(colorKey);
                img = IconCompose.Outline(img, OUTLINE_PX, new[] { (byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255) });
            }
            return img;
        }
    }
}
